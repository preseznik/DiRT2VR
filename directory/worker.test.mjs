import { test } from "node:test";
import assert from "node:assert/strict";
import { DatabaseSync } from "node:sqlite";
import { readFileSync } from "node:fs";
import worker from "./worker.mjs";

const room = { Id:"0".repeat(32), Name:"Saturday", Track:"Shibuya", Build:"B".repeat(64),
  Certificate:"C".repeat(64), Players:2, Capacity:8, Racing:false, Live:true };

async function dispatch(request,env) {
  const pending = [];
  const response = await worker.fetch(request,env,{waitUntil:task=>pending.push(task)});
  await Promise.all(pending);
  return response;
}

async function fixture() {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("schema.sql",import.meta.url),"utf8"));
  const env = {
    DB:{
      prepare:sql=>({bind:(...args)=>({
        run:()=>({meta:db.prepare(sql).run(...args)}), all:()=>({results:db.prepare(sql).all(...args)}),
        first:()=>db.prepare(sql).get(...args)
      })}),
      batch:([read,write])=>[read.all(),write.run()]
    },
    LIMIT:{limit:()=>({success:true})}, JOIN:{limit:()=>({success:true})}, REGISTRATION:{limit:()=>({success:true})}
  };
  const pair = await crypto.subtle.generateKey({name:"ECDSA",namedCurve:"P-256"},true,["sign","verify"]);
  const pub = Buffer.from(await crypto.subtle.exportKey("spki",pair.publicKey)).toString("base64");
  let token = "", count = 0;
  const signed = async (method, value, secret="a", ip="192.0.2.1", path="/v1/rooms", access=token) => {
    const body = JSON.stringify(value);
    const seq = path === "/v1/session" ? 0 : ++count;
    const headers = {"CF-Connecting-IP":ip,"X-D2-Key":pub,"X-D2-Sequence":String(seq)};
    if (seq) headers.Authorization = "Bearer " + access;
    if (body) headers["X-Room-Key"] = secret.repeat(64);
    if (body) headers["Content-Length"]=String(Buffer.byteLength(body));
    const message = ["dirt2vr/1",method,path,pub,seq ? access : "",seq,headers["X-Room-Key"],body].join("\n");
    const sig = await crypto.subtle.sign({name:"ECDSA",hash:"SHA-256"},pair.privateKey,Buffer.from(message));
    headers["X-D2-Signature"] = Buffer.from(sig).toString("base64");
    return new Request("https://example.test"+path,{method,headers,body});
  };
  const send = async (...args) => dispatch(await signed(...args),env);
  const register = () => send("POST",undefined,"a",undefined,"/v1/session");
  token = (await (await register()).json()).Token;
  assert.match(token,/^[a-f0-9]{64}$/);
  assert.notEqual(db.prepare("SELECT token_hash FROM directory_sessions").get().token_hash,token);
  const list = async () => (await send("GET")).json();
  const join = id => send("GET",undefined,"a",undefined,"/v1/rooms/"+id);
  return {env,db,pub,token,send,signed,register,list,join};
}

test("legacy and versioned rooms are visible together, with versions on code lookup", async () => {
  const {send,list} = await fixture();
  const versioned = {...room, Build:"D".repeat(64), LauncherVersion:"0.19.10", CodeId:"E".repeat(64), Locked:true};
  assert.equal((await send("PUT",room)).status,200);
  assert.equal((await send("PUT",versioned,"b","192.0.2.2")).status,200);
  const rooms = await list();
  assert.equal(rooms.length,2);
  assert.equal(rooms.find(r=>r.Build===room.Build).LauncherVersion,undefined);
  assert.equal(rooms.find(r=>r.Build===versioned.Build).LauncherVersion,"0.19.10");
  assert.ok(rooms.every(r=>!("CodeId" in r)));
  const lookup = await send("GET",undefined,"a",undefined,"/v1/rooms/code/"+versioned.CodeId);
  assert.equal((await lookup.json()).LauncherVersion,"0.19.10");
  for (const bad of [12,"1.2","0.1.2 test","1.2.3\n","1.2.0003","1.2.1234567"]) {
    assert.equal((await send("PUT",{...room,LauncherVersion:bad})).status,400);
  }
});

test("a valid signature from another installation cannot use a copied token", async () => {
  const {env,token,send} = await fixture();
  const other = await fixture();
  const request = await other.signed("GET",undefined,"a","192.0.2.1","/v1/rooms",token);
  assert.equal((await dispatch(request,env)).status,401);
  assert.equal((await send("GET")).status,200);
});

test("unsigned requests, tampering, replay, expiry, revoked keys and separate limits", async () => {
  const {env,db,pub,send,signed,register,join} = await fixture();
  for (const path of ["/v1/rooms","/v1/rooms/"+room.Id,"/v1/session"]) {
    const res = await dispatch(new Request("https://example.test"+path,{
      method:path.endsWith("session")?"POST":"GET",headers:{"CF-Connecting-IP":"192.0.2.1"}}),env);
    assert.equal(res.status,401);
    assert.equal(res.headers.get("Cache-Control"),"no-store");
  }
  const get = await signed("GET");
  assert.equal((await dispatch(new Request(get.url+"/"+room.Id,get),env)).status,401);
  const put = await signed("PUT",room);
  assert.equal((await dispatch(new Request(put,{body:JSON.stringify({...room,Capacity:9})}),env)).status,401);
  const altered = await signed("PUT",room);
  altered.headers.set("X-Room-Key","c".repeat(64));
  assert.equal((await dispatch(altered,env)).status,401);
  const copy = await signed("GET");
  copy.headers.set("X-D2-Key",(await fixture()).pub);
  assert.equal((await dispatch(copy,env)).status,401);
  const original = await signed("GET");
  const replay = await Promise.all([dispatch(original,env),dispatch(original.clone(),env)]);
  assert.deepEqual(replay.map(r=>r.status).sort(),[200,401]);
  env.JOIN.limit = ()=>({success:false});
  assert.equal((await join(room.Id)).status,429);
  assert.equal((await send("GET")).status,200);
  db.prepare("INSERT INTO revoked_keys VALUES(?)").run(pub);
  assert.equal((await send("GET")).status,401);
  assert.equal((await register()).status,403);
  db.exec("DELETE FROM revoked_keys; UPDATE directory_sessions SET expires=0");
  assert.equal((await send("GET")).status,401);
  await worker.scheduled({},env);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM directory_sessions").get().n,0);
  env.REGISTRATION.limit = ()=>({success:false});
  assert.equal((await register()).status,429);
});

test("advertise, refresh, resolve, release and expire without leaking private fields", async () => {
  const {db,env,send,join,list} = await fixture();
  const input = {...room, Address:"10.1.1.2", Port:500, Code:"PRIVATE", Region:"US", EdgePing:20};
  assert.equal((await send("PUT",input)).status,200);
  const [advert] = await list();
  const {Id,...rest} = room;
  assert.notEqual(advert.Id,Id);
  assert.deepEqual(advert,{...rest,Id:advert.Id});
  assert.deepEqual(await (await join(advert.Id)).json(),{Address:"192.0.2.1",Certificate:room.Certificate});
  assert.equal((await send("PUT",input,"b")).status,409);
  await send("DELETE",{},"b");
  assert.deepEqual(await list(),[advert]);
  await send("PUT",{...room,Racing:true});
  assert.deepEqual(await list(),[{...advert,Racing:true}]);
  await send("DELETE",{});
  assert.equal((await join(advert.Id)).status,404);
  await send("PUT",room,"c");
  assert.notEqual((await list())[0].Id,advert.Id);
  db.exec("UPDATE rooms SET expires=0");
  assert.deepEqual(await list(),[]);
  await worker.scheduled({},env);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM rooms").get().n,0);
});

test("private code lookup, optional password flag, ambiguity and expiry",async () => {
  const {send,list,join,db,env} = await fixture();
  const CodeId = "A".repeat(64);
  const input = {...room,Locked:true,CodeId,Password:"secret"};
  const lookup = () => join("code/"+CodeId);
  assert.equal((await send("PUT",{...input,CodeId:"bad"})).status,400);
  assert.equal((await send("PUT",{...input,Locked:1})).status,400);
  assert.equal((await send("PUT",input)).status,200);
  const [advert] = await list();
  assert.equal(advert.Locked,true);
  assert.equal(advert.CodeId,undefined);
  assert.equal(advert.Password,undefined);
  assert.deepEqual(await (await lookup()).json(),advert);
  assert.equal((await join("code/"+"B".repeat(64))).status,404);
  await send("PUT",input,"b","192.0.2.2");
  assert.equal((await lookup()).status,404);
  await send("DELETE",{},"b","192.0.2.2");
  await send("PUT",{...input,Locked:false});
  assert.equal((await (await lookup()).json()).Locked,false);
  db.exec("UPDATE rooms SET expires=0");
  assert.equal((await lookup()).status,404);
  env.JOIN.limit = ()=>({success:false});
  assert.equal((await lookup()).status,429);
});

test("reject unsafe addresses, invalid listings, full grids and oversized bodies",async () => {
  const {send,list} = await fixture();
  for(const ip of ["10.0.0.1","127.0.0.1","192.168.3.2","172.31.5.1","100.65.1.2","::1","224.0.0.1","012.1.2.3"])
    assert.equal((await send("PUT",room,"a",ip)).status,400);
  for(const bad of [{Name:""},{Track:"bad\nname"},{Certificate:"not a pin"},{Build:null},{Players:8},{Players:0},{Capacity:9},{Live:1}])
    assert.equal((await send("PUT",{...room,...bad})).status,400);
  assert.equal((await send("PUT",{...room,extra:"x".repeat(2048)})).status,413);
  assert.deepEqual(await list(),[]);
});
