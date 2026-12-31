import {test} from "node:test";
import assert from "node:assert/strict";
import {DatabaseSync} from "node:sqlite";
import {readFileSync} from "node:fs";
import worker from "./worker.mjs";
import {caps, forget, nickname} from "./leaderboard.mjs";
import {commands} from "./moderate.mjs";
import {lowerLimit, stock, stockCars} from "./courses.mjs";

const root = "/v1/leaderboard";
const now = () => Math.floor(Date.now() / 1000);
const time = (changes = {}) => ({Track:"143", Version:"", Car:"sti", CarVersion:"", Grade:"pro", View:"vr", Source:"practice",
  Milliseconds:60000, Driven:now() - 3600, Evidence:{Microseconds:(changes.Milliseconds ?? 60000) * 1000 + 7, Lap:2, Recorded:"0.19.22", Game:"A".repeat(64)}, ...changes});

function database(file) {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL(file, import.meta.url), "utf8"));
  const statement = (sql, args = []) => ({
    bind:(...values) => { assert.ok(values.length <= 100); return statement(sql, values); },
    run:async () => ({meta:db.prepare(sql).run(...args)}), all:async () => ({results:db.prepare(sql).all(...args)}),
    first:async () => db.prepare(sql).get(...args) ?? null, now:() => ({meta:db.prepare(sql).run(...args)})});
  return {db, prepare:sql => statement(sql), batch:async list => {
    db.exec("BEGIN");
    try { const done = list.map(s => s.now()); db.exec("COMMIT"); return done; } catch (error) { db.exec("ROLLBACK"); throw error; }
  }};
}

async function service() {
  forget();
  const pass = {limit:async () => ({success:true})};
  const env = {DB:database("schema.sql"), TIMES:database("leaderboard.sql"), LIMIT:pass, JOIN:pass, REGISTRATION:pass, BOARD:pass, SUBMIT:pass};
  const db = env.TIMES.db;
  const board = async (query, status = 200) => {
    forget();
    const answer = await worker.fetch(new Request("https://example.test" + root + query, {headers:{"CF-Connecting-IP":"192.0.2.1"}}), env);
    assert.equal(answer.status, status, query);
    return answer.json();
  };
  const player = async () => {
    const pair = await crypto.subtle.generateKey({name:"ECDSA", namedCurve:"P-256"}, true, ["sign", "verify"]);
    const pub = Buffer.from(await crypto.subtle.exportKey("spki", pair.publicKey)).toString("base64");
    let token = "", count = 0;
    const signed = async (method, path, value) => {
      const body = value === undefined ? undefined : typeof value === "string" ? value : JSON.stringify(value), opening = path === "/v1/session";
      const seq = opening ? 0 : ++count, target = opening ? path : root + path;
      const headers = {"CF-Connecting-IP":"192.0.2.1", "X-D2-Key":pub, "X-D2-Sequence":String(seq)};
      if (!opening) headers.Authorization = "Bearer " + token;
      if (body) headers["Content-Length"] = String(Buffer.byteLength(body));
      const text = ["dirt2vr/1", method, target, pub, opening ? "" : token, seq, "", body ?? ""].join("\n");
      headers["X-D2-Signature"] = Buffer.from(await crypto.subtle.sign({name:"ECDSA", hash:"SHA-256"}, pair.privateKey, Buffer.from(text))).toString("base64");
      return new Request("https://example.test" + target, {method, headers, body});
    };
    const send = async (method, path, value, status = 200) => {
      const answer = await worker.fetch(await signed(method, path, value), env);
      const data = await answer.json();
      assert.equal(answer.status, status, `${method} ${path} ${JSON.stringify(data)}`);
      return data;
    };
    token = (await send("POST", "/v1/session")).Token;
    const join = (Name, status = 200) => send("PUT", "/driver", {Name, Consent:1}, status);
    const submit = async (...Times) => (await send("POST", "/driver/times", {Launcher:"0.19.22", Times})).Results;
    return {pub, signed, send, join, submit};
  };
  const racer = async (name, ...times) => { const p = await player(); p.id = (await p.join(name)).Id; if (times.length) p.results = await p.submit(...times); return p; };
  return {env, db, board, player, racer, tick:() => worker.scheduled({}, env)};
}

test("a time appears once per driver, the fastest first, with filters, paging, own place and find me", async () => {
  const {board, racer} = await service();
  const ana = await racer("Ana", time({Milliseconds:61000}), time({Milliseconds:60500, Car:"e9x", View:"desktop"}));
  await racer("Bor", time({Milliseconds:60500, Grade:"rookie"}));
  const cene = await racer("Čene", time({Milliseconds:62000}));
  assert.deepEqual(ana.results, [{Status:"saved"}, {Status:"saved"}]);
  const all = await board("?track=143");
  assert.deepEqual(all.Rows.map(r => [r.Place, r.Name, r.Milliseconds]), [[1, "Ana", 60500], [1, "Bor", 60500], [3, "Čene", 62000]]);
  assert.deepEqual([all.Total, all.Page, all.Pages, all.Best, all.Me], [3, 1, 1, 60500, null]);
  assert.equal(all.Rows[0].Driven % 86400, 0);
  assert.deepEqual((await board("?track=143&car=sti")).Rows.map(r => r.Name), ["Bor", "Ana", "Čene"]);
  assert.deepEqual((await board("?track=143&view=desktop")).Rows.map(r => r.Name), ["Ana"]);
  assert.deepEqual((await board("?track=143&grade=rookie")).Rows.map(r => r.Name), ["Bor"]);
  assert.equal((await board(`?track=143&me=${cene.id}`)).Me.Place, 3);
  assert.deepEqual((await board("?track=144")).Rows, []);
  const mine = await ana.send("GET", "/driver/times");
  assert.deepEqual(mine.Rows.map(r => [r.Track, r.Car, r.Place, r.Waiting]), [["143", "e9x", 1, false], ["143", "sti", 2, false]]);
  assert.deepEqual((await ana.send("GET", "/driver/times?car=sti")).Total, 1);
});

test("find me opens the right page of a long board", async () => {
  const {db, board} = await service();
  for (let i = 0; i < 120; i++) {
    const id = String(i).padStart(32, "0");
    db.prepare("INSERT INTO drivers(id,name,folded,created) VALUES(?,?,?,0)").run(id, "Driver " + i, "driver" + i);
    db.prepare("INSERT INTO times(driver,track,version,car,car_version,grade,view,source,ms,driven,received,launcher,flags,state,evidence) VALUES(?,'143','','sti','','',1,0,?,1,1,'1.0.0',0,0,'{}')").run(id, 60000 + i);
  }
  const find = await board("?track=143&find=" + "115".padStart(32, "0"));
  assert.deepEqual([find.Found, find.Page, find.Pages, find.Rows.length, find.Rows[0].Place], [true, 3, 3, 20, 101]);
  const absent = await board("?track=143&find=" + "f".repeat(32));
  assert.deepEqual([absent.Found, absent.Page, absent.Rows.length], [false, 1, 50]);
  const second = await board("?track=143&page=2");
  assert.deepEqual([second.Rows[0].Place, second.Rows.at(-1).Place, second.Total], [51, 100, 120]);
  assert.deepEqual([(await board("?track=143&page=9")).Rows.length, (await board("?track=143&page=9")).Total], [0, 120]);
});

test("sending again changes nothing, slower is kept, faster replaces", async () => {
  const {db, racer} = await service();
  const p = await racer("Ana", time());
  assert.deepEqual(await p.submit(time()), [{Status:"kept", Waiting:false}]);
  assert.deepEqual(await p.submit(time({Milliseconds:60001})), [{Status:"kept", Waiting:false}]);
  assert.deepEqual(await p.submit(time({Milliseconds:59000}), time({Milliseconds:58000, Driven:now() - 60})), [{Status:"saved"}, {Status:"saved"}]);
  assert.deepEqual(db.prepare("SELECT ms FROM times").all().map(r => r.ms), [58000]);
  const row = db.prepare("SELECT * FROM times").get();
  assert.deepEqual(JSON.parse(row.evidence), {Microseconds:58000007, Lap:2, Recorded:"0.19.22", Game:"A".repeat(64)});
});

test("bad entries are refused one by one, bad requests as a whole", async () => {
  const {db, racer} = await service();
  const p = await racer("Ana");
  const bad = [{Track:"999"}, {Track:"143", Version:"1.0.0"}, {Track:"external-track-x/../y", Version:"1.0.0"}, {Track:"external-track-a/b", Version:""}, {Track:{}},
    {Car:"zzz"}, {Car:"f04"}, {Car:"sti", CarVersion:"1.0.0"}, {Grade:"hero"}, {Grade:null}, {View:"tv"}, {Source:"x"}, {Milliseconds:999}, {Milliseconds:7200001},
    {Milliseconds:60000.5}, {Milliseconds:"60000"}, {Driven:0}, {Driven:-1}, {Driven:now() + 2 * 86400}, {Evidence:[]}, {Evidence:{Microseconds:1}}, {Evidence:{Game:"x"}},
    {Source:"profile", View:""}, {Evidence:{Lap:"1"}}];
  const results = [];
  for (let i = 0; i < bad.length; i += 12) results.push(...await p.submit(...bad.slice(i, i + 12).map(time)));
  assert.ok(results.every(r => r.Status === "refused" && r.Reason), JSON.stringify(results));
  assert.equal(results[18].Reason, "clock");
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM times").get().n, 0);
  for (const body of ["{", "[]", "null", {Launcher:"0.19", Times:[time()]}, {Launcher:"0.19.22", Times:[]}, {Launcher:"0.19.22", Times:Array(caps.batch + 1).fill({})}])
    await p.send("POST", "/driver/times", body, 400);
  await p.send("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()], extra:"x".repeat(33000)}, 413);
  const extra = await p.submit(time({Evidence:{Note:"C:\\Users\\someone", Lap:1}, Address:"private"}));
  assert.equal(extra[0].Status, "saved");
  assert.equal(db.prepare("SELECT evidence FROM times").get().evidence, '{"Lap":1}');
});

test("conversions, External content and one course under several ids", async () => {
  const {db, board, racer} = await service();
  const p = await racer("Ana", time({Track:"nordschleife-evening", Version:"1.0.0", Milliseconds:500000}), time({Track:"external-track-nml/war-zone", Version:"1.2.0", Car:"external-car-sensy", CarVersion:"1.0.0"}),
    time({Track:"misty-loch", Version:"1.0.0", Milliseconds:200000, Car:"f04", CarVersion:"1.0.0"}), time({Source:"profile", View:"", Driven:0}));
  assert.ok(p.results.every(r => r.Status === "saved"), JSON.stringify(p.results));
  assert.deepEqual(db.prepare("SELECT track,version FROM times WHERE id=1").get().version, "1.0.1");
  assert.equal((await board("?track=nordschleife-daylight&version=1.0.0")).Total, 1);
  assert.equal((await board("?track=nordschleife-standard&version=1.0.1")).Total, 1);
  assert.equal((await board("?track=external-track-nml/war-zone&version=1.2.0")).Total, 1);
  assert.equal((await board("?track=external-track-nml/war-zone&version=1.2.1")).Total, 0);
  const [profile] = (await board("?track=143")).Rows;
  assert.deepEqual([profile.Source, profile.View, profile.Driven], ["profile", "", 0]);
});

test("queries accept known names and values only", async () => {
  const {board} = await service();
  for (const query of ["", "?track=1", "?track=143&x=1", "?track=143&track=144", "?track=143&page=0", "?track=143&page=1e3", "?track=143&me=1", "?track=143&find=%27",
    "?track=143&grade=x", "?track=143&view=x", "?track=143&car=%27--", "?track=143&version=1.0.0", "?track=143&car=" + "a".repeat(600), "/tracks?track=143&page=x", "/tracks?car=a'"])
    await board(query, 400);
  await board("/other", 404);
  await board("/driver", 401);
  await board("/driver/times", 401);
});

test("nicknames are plain, unique and changed once a day", async () => {
  const {db, player, racer} = await service();
  for (const good of ["Ana", "Žan 77", "Jean-Luc", "O'Neil", "Владимир", "山田太郎", "a.b_c"]) assert.ok(nickname(good), good);
  for (const bad of [null, 5, "", "A", "x".repeat(25), "<b>x</b>", "a\nb", "a\u202eb", "a\u200bb", "  ", "a  b", "Админ x", "http://x", "DiRT2VR", "D i R T 2 V R", "admin", "Moderator 1", "\u0301ab", "a\u0301\u0301\u0301\u0301", "..", "a@b.c"])
    assert.equal(nickname(bad), null, JSON.stringify(bad));
  const ana = await racer("Ana Banana");
  const other = await player();
  assert.equal((await other.join("ana-banana", 409)).error, "name-taken");
  assert.equal((await other.join("ANA BANANA", 409)).error, "name-taken");
  assert.equal((await other.join("<x>", 400)).error, "name");
  assert.equal((await other.send("PUT", "/driver", {Name:"Bor"}, 400)).error, "consent");
  assert.equal((await other.send("GET", "/driver", undefined, 404)).error, "not-joined");
  await other.send("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()]}, 404);
  assert.equal((await ana.join("Ana B")).Name, "Ana B");
  assert.equal((await ana.join("Ana C", 409)).error, "renamed-today");
  await other.join("Ana Banana");
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM drivers").get().n, 2);
  assert.deepEqual(db.prepare("PRAGMA table_info(drivers)").all().map(c => c.name), ["id", "name", "folded", "created", "renamed", "state"]);
});

test("another PC joins with a code that works once, and can leave alone", async () => {
  const {db, env, player, racer} = await service();
  const first = await racer("Ana", time());
  const {Code} = await first.send("POST", "/driver/link");
  assert.match(Code, /^[A-HJ-NP-Z2-9]{12}$/);
  assert.equal(JSON.stringify(db.prepare("SELECT * FROM link_codes").all()).includes(Code), false);
  const second = await player(), third = await player();
  await second.send("PUT", "/driver/link", {Code:"A".repeat(12)}, 404);
  assert.equal((await second.send("PUT", "/driver/link", {Code})).Id, first.id);
  assert.equal((await third.send("PUT", "/driver/link", {Code}, 404)).error, "code");
  assert.equal((await second.send("GET", "/driver")).Pcs, 2);
  assert.equal((await second.submit(time()))[0].Status, "kept");
  await second.send("PUT", "/driver/link", {Code}, 409);
  await second.send("DELETE", "/driver/link");
  await second.send("GET", "/driver", undefined, 404);
  assert.equal((await first.send("DELETE", "/driver/link", undefined, 409)).error, "last-key");
  const late = (await first.send("POST", "/driver/link")).Code;
  db.exec("UPDATE link_codes SET expires=1");
  await third.send("PUT", "/driver/link", {Code:late}, 404);
  env.JOIN = {limit:async () => ({success:false})};
  await third.send("PUT", "/driver/link", {Code:late}, 429);
});

test("doubtful times wait, stay out of the board and are decided by the owner", async () => {
  const {db, board, racer, tick} = await service();
  const p = await racer("Ana", time({Milliseconds:59000}), time({Milliseconds:30000}));
  assert.deepEqual(p.results, [{Status:"saved"}, {Status:"waiting"}]);
  assert.equal((await board("?track=143")).Rows[0].Milliseconds, 59000);
  assert.deepEqual((await p.send("GET", "/driver/times")).Rows.map(r => [r.Milliseconds, r.Waiting, r.Place]), [[30000, true, 0], [59000, false, 1]]);
  assert.equal((await p.send("GET", "/driver")).Waiting, 1);
  assert.deepEqual(await p.submit(time({Milliseconds:30000})), [{Status:"kept", Waiting:true}]);
  const waiting = db.prepare(commands("waiting")).all();
  assert.equal(waiting.length, 1);
  db.exec(commands("approve", String(waiting[0].id)));
  assert.deepEqual((await board("?track=143")).Rows.map(r => r.Milliseconds), [30000]);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM times").get().n, 1);
  db.exec(commands("remove", String(waiting[0].id)));
  assert.equal((await board("?track=143")).Total, 0);
  assert.deepEqual(await p.submit(time({Milliseconds:30000})), [{Status:"refused", Reason:"removed"}]);
  assert.deepEqual(await p.submit(time({Milliseconds:59000})), [{Status:"saved"}]);
  await tick();
  // Hidden drivers disappear for everyone, a rename gives a neutral name, blocking also refuses the key.
  db.exec(commands("hide", p.id)); assert.equal((await board("?track=143")).Total, 0);
  db.exec(commands("show", p.id)); assert.equal((await board("?track=143")).Total, 1);
  db.exec(commands("rename", p.id)); assert.equal((await board("?track=143")).Rows[0].Name, "Driver " + p.id.slice(0, 8));
  db.exec(commands("block", p.id));
  assert.equal((await p.send("GET", "/driver", undefined, 403)).error, "blocked");
  await p.send("DELETE", "/driver");
  assert.equal((await p.join("Again", 403)).error, "blocked");
  for (const [action, id] of [["approve", "1;DROP"], ["remove", undefined], ["hide", "x"], ["hide", "'".repeat(32)], ["delete", "5"], ["nothing", "5"]]) assert.equal(commands(action, id), null);
});

test("flags: limits, far ahead of an established board, overlapping drives", async () => {
  const {db, racer} = await service();
  assert.equal(lowerLimit("143", "sti"), Math.round(53097 * 0.75));
  assert.equal(lowerLimit("143", "external-car-x"), Math.round(1600 / 75 * 1000));
  assert.equal(lowerLimit("external-track-a/b", "sti"), 0);
  assert.equal(Object.keys(stock).length, 41);
  assert.equal(stockCars.size, 50);
  const track = {Track:"external-track-a/b", Version:"1.0.0"};
  for (let i = 0; i < 5; i++) await racer("Driver no " + i, time({...track, Milliseconds:100000 + i}));
  assert.equal((await racer("Quick", time({...track, Milliseconds:79000}))).results[0].Status, "waiting");
  assert.equal((await racer("Good", time({...track, Milliseconds:81000}))).results[0].Status, "saved");
  const when = now() - 5000;
  const p = await racer("Twice", time({Driven:when, Milliseconds:60000}), time({Track:"144", Driven:when + 20, Milliseconds:62000}), time({Track:"145", Driven:when + 3000, Milliseconds:90000}));
  assert.ok(p.results.every(r => r.Status === "saved"));
  assert.deepEqual(db.prepare("SELECT flags FROM times WHERE driver=? ORDER BY track").all(p.id).map(r => r.flags), [0, 4, 0]);
  assert.equal(db.prepare(commands("flagged")).all().length, 1);
});

test("a player removes one time or everything; nothing is left", async () => {
  const {db, env, board, racer, tick} = await service();
  const p = await racer("Ana", time(), time({Track:"144"})), q = await racer("Bor", time());
  await p.send("POST", "/driver/link");
  const [row] = (await p.send("GET", "/driver/times?track=144")).Rows;
  await q.send("DELETE", "/driver/times/" + row.Id, undefined, 404);
  await p.send("DELETE", "/driver/times/" + row.Id);
  await p.send("DELETE", "/driver/times/" + row.Id, undefined, 404);
  await tick();
  assert.deepEqual((await board("/tracks")).map(t => [t.Track, t.Drivers, t.Leader.Name]), [["143", 2, "Ana"]]);
  env.LEADERBOARD = "read";
  await p.send("DELETE", "/driver");
  await p.send("DELETE", "/driver");
  for (const table of ["times", "driver_keys", "link_codes", "drivers"])
    assert.equal(JSON.stringify(db.prepare("SELECT * FROM " + table).all()).includes(p.id), false, table);
  assert.equal(JSON.stringify(db.prepare("SELECT * FROM driver_keys").all()).includes(p.pub), false);
  await tick();
  assert.deepEqual((await board("/tracks")).map(t => [t.Track, t.Drivers, t.Leader.Name]), [["143", 1, "Bor"]]);
});

test("the list of tracks counts drivers per car", async () => {
  const {board, racer, tick} = await service();
  await racer("Ana", time({Milliseconds:59000}), time({Car:"e9x", Milliseconds:58000}));
  await racer("Bor", time({Milliseconds:58500}));
  await tick();
  assert.deepEqual((await board("/tracks")).map(t => [t.Drivers, t.Leader.Name, t.Leader.Car]), [[2, "Ana", "e9x"]]);
  assert.deepEqual((await board("/tracks?car=sti")).map(t => [t.Drivers, t.Leader.Name, t.Leader.Milliseconds]), [[2, "Bor", 58500]]);
  assert.deepEqual(await board("/tracks?car=dal"), []);
});

test("limits per day, per driver and per minute", async () => {
  const {db, env, player, racer} = await service();
  const p = await racer("Ana");
  const today = Math.floor(now() / 86400);
  db.prepare("UPDATE daily SET times=? WHERE day=?").run(caps.timesPerDay, today);
  assert.equal((await p.send("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()]}, 429)).error, "full-today");
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM times").get().n, 0);
  db.prepare("UPDATE daily SET drivers=?,times=0 WHERE day=?").run(caps.driversPerDay, today);
  const q = await player();
  assert.equal((await q.join("Bor", 429)).error, "full-today");
  const add = db.prepare("INSERT INTO times(driver,track,version,car,car_version,grade,view,source,ms,driven,received,launcher,flags,state,evidence) VALUES(?,?,'1.0.0','sti','','',1,0,60000,1,1,'1.0.0',0,0,'{}')");
  for (let i = 0; i < caps.perDriver; i++) add.run(p.id, "external-track-a/t" + i);
  assert.deepEqual(await p.submit(time()), [{Status:"refused", Reason:"too-many"}]);
  env.SUBMIT = {limit:async () => ({success:false})};
  await p.send("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()]}, 429);
  assert.equal((await p.send("GET", "/driver")).Times, caps.perDriver);
  env.BOARD = {limit:async () => ({success:false})};
  await p.send("GET", "/driver", undefined, 429);
});

test("signatures cover the query and the body, a replay fails", async () => {
  const {env, racer} = await service();
  const p = await racer("Ana");
  const post = await p.signed("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()]});
  const changed = JSON.stringify({Launcher:"0.19.22", Times:[time({Milliseconds:55000})]});
  const headers = new Headers(post.headers);
  headers.set("Content-Length", String(Buffer.byteLength(changed)));
  assert.equal((await worker.fetch(new Request(post.url, {method:"POST", headers, body:changed}), env)).status, 401);
  assert.equal((await worker.fetch(post.clone(), env)).status, 200);
  assert.equal((await worker.fetch(post, env)).status, 401);
  const get = await p.signed("GET", "/driver/times?track=143");
  assert.equal((await worker.fetch(new Request(get.url + "&page=2", get), env)).status, 401);
});

test("paused, missing or failing leaderboards leave the rooms alone", async () => {
  const {env, player, board, racer} = await service();
  const p = await racer("Ana", time());
  env.LEADERBOARD = "read";
  assert.equal((await board("?track=143")).Total, 1);
  assert.equal((await p.send("POST", "/driver/times", {Launcher:"0.19.22", Times:[time()]}, 503)).error, "paused");
  env.LEADERBOARD = "off";
  await board("?track=143", 503);
  env.LEADERBOARD = "on";
  const times = env.TIMES;
  env.TIMES = undefined;
  await board("?track=143", 503);
  await worker.scheduled({}, env);
  env.TIMES = {prepare() { throw new Error("D1 daily limit"); }};
  assert.equal((await board("?track=143", 503)).error, "unavailable");
  env.DB.db.exec("INSERT INTO rooms VALUES('192.0.2.1','o','{}',1)");
  await assert.rejects(worker.scheduled({}, env));
  assert.equal(env.DB.db.prepare("SELECT COUNT(*) AS n FROM rooms").get().n, 0);
  env.TIMES = times;
  await player();
});

test("daily clean-up removes drivers without times after thirty days", async t => {
  const {env, db, racer} = await service();
  const kept = await racer("Ana", time()), idle = await racer("Bor"), fresh = await racer("Cene");
  await idle.send("POST", "/driver/link");
  db.prepare("UPDATE drivers SET created=1 WHERE id IN (?,?)").run(kept.id, idle.id);
  t.mock.timers.enable({apis:["Date"], now:Math.ceil(Date.now() / 86400000) * 86400000 + 60000});
  await worker.scheduled({}, env);
  assert.deepEqual(db.prepare("SELECT name FROM drivers ORDER BY name").all().map(r => r.name), ["Ana", "Cene"]);
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM driver_keys").get().n, 2);
  assert.ok(fresh.id);
});

test("an answer is reused for half a minute and dropped after a change", async () => {
  const {env, racer} = await service();
  const p = await racer("Ana", time());
  const read = async () => (await worker.fetch(new Request("https://example.test" + root + "?track=143", {headers:{"CF-Connecting-IP":"192.0.2.1"}}), env)).json();
  assert.equal((await read()).Total, 1);
  env.TIMES.db.exec("DELETE FROM times");
  assert.equal((await read()).Total, 1);
  await p.submit(time({Track:"144"}));
  assert.equal((await read()).Total, 0);
});

test("a sent time is in the list of tracks at once, a deleted one is gone at once", async () => {
  const {board, racer, db, tick} = await service();
  const list = async (query = "") => (await board("/tracks" + query)).map(t => [t.Track, t.Leader.Name, t.Leader.Milliseconds]);
  const times = Array.from({length:30}, (_, i) => time({Track:String(127 + i), Milliseconds:300000}));
  const ana = await racer("Ana", ...times);
  assert.equal((await list()).length, 30);
  const bor = await racer("Bor", time({Milliseconds:299000, Car:"e9x"}), time({Track:"144", Milliseconds:301000}));
  assert.deepEqual((await list()).filter(t => t[0] === "143" || t[0] === "144"), [["143", "Bor", 299000], ["144", "Ana", 300000]]);
  assert.deepEqual((await list("?car=sti")).filter(t => t[0] === "143"), [["143", "Ana", 300000]]);
  assert.deepEqual(await list("?car=e9x"), [["143", "Bor", 299000]]);
  // A time that waits, and one of a hidden driver, stay out.
  assert.equal((await ana.submit(time({Milliseconds:1000})))[0].Status, "waiting");
  assert.equal((await list()).find(t => t[0] === "143")[2], 299000);
  const cene = await racer("Čene");
  db.prepare("UPDATE drivers SET state=1 WHERE id=?").run(cene.id);
  await cene.submit(time({Milliseconds:298000}), time({Track:"170", Milliseconds:300000}));
  assert.deepEqual((await list()).filter(t => t[0] === "143" || t[0] === "170"), [["143", "Bor", 299000]]);
  const mine = (await bor.send("GET", "/driver/times?track=143")).Rows[0];
  await bor.send("DELETE", "/driver/times/" + mine.Id);
  assert.deepEqual((await list()).find(t => t[0] === "143"), ["143", "Ana", 300000]);
  assert.deepEqual(await list("?car=e9x"), []);
  // The scheduled run agrees and counts the drivers.
  const before = await list(); await tick();
  assert.deepEqual((await list()).sort(), before.sort());
  assert.equal((await board("/tracks")).find(t => t.Track === "144").Drivers, 2);
});
