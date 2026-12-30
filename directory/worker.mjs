// Directory only. Never accept a destination from a listing or connect to a player.
import {authorize, digest, limited, reply} from "./auth.mjs";
import {handles, leaderboard, maintain} from "./leaderboard.mjs";

const hash = v => typeof v === "string" && /^[A-F0-9]{64}$/.test(v);
const text = (v, max) => typeof v === "string" && v.length <= max && v.trim() && !/[\p{C}<>]/u.test(v);
function listing(input) {
  const {Name, Track, Build, Certificate, Players, Capacity, Racing, Live} = input ?? {};
  if (!text(Name,32) || !text(Track,96) || !hash(Build) || !hash(Certificate) ||
      !Number.isInteger(Players) || !Number.isInteger(Capacity) || Players < 1 ||
      Capacity < 2 || Capacity > 8 || Players >= Capacity ||
      typeof Racing !== "boolean" || typeof Live !== "boolean") return null;
  const result = {Name, Track, Build, Certificate, Players, Capacity, Racing, Live};
  // Display only. Older hosts advertise just the build fingerprint.
  if (input.LauncherVersion != null) {
    if (typeof input.LauncherVersion !== "string" ||
        !/^(?:0|[1-9]\d{0,5})(?:\.(?:0|[1-9]\d{0,5})){2}$/.test(input.LauncherVersion)) return null;
    result.LauncherVersion = input.LauncherVersion;
  }
  if (input.CodeId !== undefined || input.Locked !== undefined) {
    if (!hash(input.CodeId) || typeof input.Locked !== "boolean") return null;
    result.Locked = input.Locked;
    result.CodeId = input.CodeId;
  }
  return result;
}

function publicRoom(advert) {
  const {CodeId, ...room} = JSON.parse(advert);
  return room;
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const {pathname, search, protocol} = url;
    // A database of its own: whatever happens there, the rooms below keep working.
    if (handles(pathname)) try { return await leaderboard(request,env,url); } catch { return reply(503,{error:"unavailable"}); }
    const method = request.method;
    const join = pathname.match(/^\/v1\/rooms\/([0-9a-f]{32})$/);
    const code = pathname.match(/^\/v1\/rooms\/code\/([A-F0-9]{64})$/);
    if (protocol !== "https:" || search || !(join || code ? method === "GET" :
        pathname === "/v1/session" ? method === "POST" :
        pathname === "/v1/rooms" && ["GET","PUT","DELETE"].includes(method)))
      return reply(404,{error:"Unknown route"});
    const ip = request.headers.get("CF-Connecting-IP");
    if (!ip || !(await env.LIMIT.limit({key:ip})).success) return limited();
    const now = Math.floor(Date.now()/1000);
    const updating = method === "PUT" || method === "DELETE";
    const length = Number(request.headers.get("Content-Length"));
    if (updating && (!Number.isInteger(length) || length < 1 || length > 2048))
      return reply(413,{error:"Invalid size"});
    const body = updating ? await request.text() : "";
    const denied = await authorize(request,env,ip,pathname,body,now);
    if (denied) return denied;
    if (code) {
      // Separate from the paged browser. A lookup never grants admission.
      const {results} = await env.DB.prepare(
        "SELECT advert FROM rooms WHERE json_extract(advert,'$.CodeId')=? AND expires>? LIMIT 2")
        .bind(code[1],now).all();
      return results.length === 1 ? reply(200,publicRoom(results[0].advert)) : reply(404,{error:"Room unavailable"});
    }
    if (join) {
      const row = await env.DB.prepare(
        "SELECT ip, json_extract(advert,'$.Certificate') AS pin FROM rooms WHERE json_extract(advert,'$.Id')=? AND expires>?")
        .bind(join[1],now).first();
      return row ? reply(200,{Address:row.ip, Certificate:row.pin}) : reply(404,{error:"Room closed"});
    }
    if (method === "GET") {
      const {results} = await env.DB.prepare(
        "SELECT advert FROM rooms WHERE expires>? ORDER BY expires DESC LIMIT 128").bind(now).all();
      return reply(200,results.map(row => publicRoom(row.advert)));
    }
    if (!/^\d{1,3}(?:\.\d{1,3}){3}$/.test(ip) || ip.split(".").some(x=>Number(x)>255 || String(Number(x))!==x) ||
        /^(?:0|10|127|169\.254|172\.(?:1[6-9]|2\d|3[01])|192\.168|100\.(?:6[4-9]|[7-9]\d|1[01]\d|12[0-7])|2(?:2[4-9]|[3-5]\d))\./.test(ip))
      return reply(400,{error:"Public IPv4 required"});
    const key = request.headers.get("X-Room-Key");
    if (!/^[0-9a-f]{64}$/.test(key ?? "")) return reply(400,{error:"Missing room key"});
    const owner = await digest("Bearer " + key);
    if (method === "DELETE") {
      await env.DB.prepare("DELETE FROM rooms WHERE ip=? AND owner=?").bind(ip,owner).run();
      return reply(200,{removed:true});
    }
    let input;
    try { input = JSON.parse(body); } catch { return reply(400,{error:"Invalid JSON"}); }
    const room = listing(input);
    if (!room) return reply(400,{error:"Invalid listing"});
    room.Id = (await digest([owner,ip,room.Certificate].join("/"))).slice(0,32);
    const cf = request.cf;
    if (cf?.country === "US") room.Region = "US";
    else if (["EU","NA","SA","AS","AF","OC","AN"].includes(cf?.continent)) room.Region = cf.continent;
    const rtt = cf?.clientTcpRtt || cf?.clientQuicRtt;
    if (Number.isFinite(rtt) && rtt>0 && rtt<=9999) room.EdgePing = Math.max(1,Math.round(rtt));
    // Direct uses one fixed TCP port. Only the same lease can refresh it until expiry.
    const write = await env.DB.prepare(
      "INSERT INTO rooms(ip,owner,advert,expires) VALUES(?,?,?,?) " +
      "ON CONFLICT(ip) DO UPDATE SET owner=excluded.owner,advert=excluded.advert,expires=excluded.expires " +
      "WHERE rooms.owner=excluded.owner OR rooms.expires<=?")
      .bind(ip,owner,JSON.stringify(room),now+180,now).run();
    return write.meta.changes ? reply(200,{leaseSeconds:180}) : reply(409,{error:"Endpoint already listed"});
  },
  async scheduled(_event, env) {
    const now = Math.floor(Date.now()/1000);
    await env.DB.prepare("DELETE FROM rooms WHERE expires<=?").bind(now).run();
    await env.DB.prepare("DELETE FROM directory_sessions WHERE expires<=?").bind(now).run();
    await maintain(env,now);
  }
};
