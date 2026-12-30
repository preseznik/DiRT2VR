// A token is only usable with its Windows installation key. The server advances
// the signed sequence atomically, so retries and concurrent replays cannot both win.
const utf8 = new TextEncoder();
const curve = { name:"ECDSA", namedCurve:"P-256" };
const hex = bytes => Array.from(bytes, b => b.toString(16).padStart(2,"0")).join("");
const decode = s => Uint8Array.from(atob(s), c => c.charCodeAt(0));
export const digest = async s => hex(new Uint8Array(await crypto.subtle.digest("SHA-256", utf8.encode(s))));
export const reply = (status, data) => Response.json(data, { status, headers: { "Cache-Control":"no-store" } });
export const limited = () => reply(429, {error:"Try again later"});
const denied = () => reply(401, {error:"Launcher authentication required"});
const ttl = 900;

export async function authorize(request, env, ip, path, body, now) {
  const opening = path === "/v1/session";
  const get = name => request.headers.get(name) ?? "";
  const pub = get("X-D2-Key");
  const sig = get("X-D2-Signature");
  const seq = get("X-D2-Sequence");
  const token = get("Authorization").match(/^Bearer ([0-9a-f]{64})$/)?.[1] ?? "";
  if (pub.length !== 124 || sig.length !== 88 ||
      (opening ? seq !== "0" || get("Authorization") : !token || !/^[1-9][0-9]{0,9}$/.test(seq))) return denied();
  const data = ["dirt2vr/1",request.method,path,pub,token,seq,get("X-Room-Key"),body].join("\n");
  try {
    const key = await crypto.subtle.importKey("spki",decode(pub),curve,true,["verify"]);
    // Only the canonical encoding may identify a key in the revocation table.
    if (btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.exportKey("spki",key)))) !== pub ||
        !await crypto.subtle.verify({name:"ECDSA",hash:"SHA-256"},key,decode(sig),utf8.encode(data))) return denied();
  } catch { return denied(); }

  if (opening) {
    if (!(await env.REGISTRATION.limit({key:ip})).success ||
        !(await env.REGISTRATION.limit({key:pub})).success) return limited();
    const value = hex(crypto.getRandomValues(new Uint8Array(32)));
    const write = await env.DB.prepare(
      "INSERT INTO directory_sessions(token_hash,public_key,expires) SELECT ?,?,? " +
      "WHERE NOT EXISTS (SELECT 1 FROM revoked_keys WHERE public_key=?)")
      .bind(await digest(value),pub,now+ttl,pub).run();
    return write.meta.changes ? reply(200,{Token:value,Seconds:ttl}) : reply(403,{error:"Access revoked"});
  }

  const write = await env.DB.prepare(
    "UPDATE directory_sessions SET sequence=? WHERE token_hash=? AND public_key=? AND expires>? AND sequence<? " +
    "AND NOT EXISTS (SELECT 1 FROM revoked_keys WHERE public_key=?)")
    .bind(Number(seq),await digest(token),pub,now,Number(seq),pub).run();
  if (!write.meta.changes) return denied();
  if (path.startsWith("/v1/rooms/") &&
      (!(await env.JOIN.limit({key:ip})).success || !(await env.JOIN.limit({key:pub})).success)) return limited();
  return null;
}
