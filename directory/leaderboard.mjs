// Online leaderboards. A time is a claim from a player's own PC: check it, keep what a later check needs,
// hold it back when it is doubtful. Reading is public. Every change is signed with the player's own key.
import {authorize, digest, limited, reply} from "./auth.mjs";
import {course, isRelease, knownCar, knownTrack, lowerLimit} from "./courses.mjs";

export const caps = {page:50, considered:2000, batch:40, perDriver:1000, keysPerDriver:8, driversPerDay:200, timesPerDay:5000};
export const flag = {belowLimit:1, farAhead:2, overlap:4, noEvidence:8};
const root = "/v1/leaderboard";
const day = 86400;
const grades = ["", "rookie", "pro", "all-star"];
const views = ["", "desktop", "vr"];
const sources = ["practice", "profile"];
const whole = (v, low, high) => Number.isSafeInteger(v) && v >= low && v <= high;
const refused = (status, error) => reply(status, {error});
const random = bytes => Array.from(crypto.getRandomValues(new Uint8Array(bytes)));

// Boards change slowly. An answer is reused inside this Worker instance; a change here empties it.
const recent = new Map();
function remember(key, now, value) {
  if (recent.size >= 200) recent.clear();
  recent.set(key, {until:now + 30, value});
  return value;
}
export const forget = () => recent.clear();

const reserved = /^(?:dirt2vr|admin|moderator|official|system$|owner$|mod$|anonymous$|you$|me$)/;
export function nickname(value) {
  if (typeof value !== "string" || value.length > 60) return null;
  const name = value.normalize("NFC").trim();
  const length = [...name].length;
  if (length < 2 || length > 24 || !/^[\p{L}\p{N}][\p{L}\p{M}\p{N} ._'-]*$/u.test(name) || /\p{M}{3}| {2}/u.test(name)) return null;
  // Letters of these scripts look alike; one name uses one of them.
  if (["Latin", "Cyrillic", "Greek"].filter(s => new RegExp(`\\p{Script=${s}}`, "u").test(name)).length > 1) return null;
  const folded = name.normalize("NFKC").toLowerCase().replace(/[^\p{L}\p{M}\p{N}]/gu, "");
  return [...folded].length < 2 || reserved.test(folded) ? null : {name, folded};
}

// Only known fields are kept, so nothing else a client might send is ever stored.
function evidence(input, ms) {
  if (input === undefined || input === null) return {};
  if (typeof input !== "object" || Array.isArray(input)) return null;
  const {Microseconds, Lap, Recorded, ...hashes} = input, kept = {};
  if (Microseconds !== undefined) {
    if (!whole(Microseconds, 1, 7200000000) || Math.floor(Microseconds / 1000) !== ms) return null;
    kept.Microseconds = Microseconds;
  }
  if (Lap !== undefined) { if (!whole(Lap, 1, 20)) return null; kept.Lap = Lap; }
  if (Recorded !== undefined) { if (!isRelease(Recorded)) return null; kept.Recorded = Recorded; }
  for (const name of ["Game", "Mod", "TrackPack", "CarPack", "Replay"]) {
    if (hashes[name] === undefined) continue;
    if (typeof hashes[name] !== "string" || !/^[A-F0-9]{64}$/.test(hashes[name])) return null;
    kept[name] = hashes[name];
  }
  return kept;
}

export function entry(input, now) {
  if (!input || typeof input !== "object" || Array.isArray(input)) return {reason:"invalid"};
  const {Track, Version, Car, CarVersion, Grade, View, Source, Milliseconds, Driven} = input;
  const place = typeof Track === "string" && typeof Version === "string" ? course(Track, Version) : {};
  if (!knownTrack(place.track, place.version)) return {reason:"unknown-track"};
  if (!knownCar(Car, CarVersion)) return {reason:"unknown-car"};
  const view = views.indexOf(View), source = sources.indexOf(Source), check = evidence(input.Evidence, Milliseconds);
  if (!grades.includes(Grade) || view < 0 || source < 0 || !whole(Milliseconds, 1000, 7200000) || !check ||
      // The game's profile keeps no date.
      (source ? Driven !== 0 : !whole(Driven, 1577836800, Number.MAX_SAFE_INTEGER))) return {reason:"invalid"};
  if (Driven > now + day) return {reason:"clock"};
  return {...place, car:Car, carVersion:CarVersion, grade:Grade, view, source, ms:Milliseconds, driven:Math.min(Driven, now), check};
}
const same = (a, b) => ["track", "version", "car", "carVersion", "grade", "view", "source"].every(k => a[k] === b[k]);
// Two drives of one person can't have run at the same time. Allow a little for rounding and the clock.
const overlaps = (a, b) => a.source === 0 && b.source === 0 && !(same(a, b) && a.ms === b.ms) &&
  a.driven - a.ms / 1000 < b.driven - 5 && b.driven - b.ms / 1000 < a.driven - 5;

const describe = row => ({Place:row.place, Driver:row.driver, Name:row.name, Car:row.car, CarVersion:row.car_version, Grade:row.grade,
  View:views[row.view], Source:sources[row.source], Milliseconds:row.ms, Driven:row.driven - row.driven % day});
const columns = "t.driver,d.name,t.car,t.car_version,t.grade,t.view,t.source,t.ms,t.driven";

// Query values: every name at most once, nothing unknown.
function query(url, names) {
  if (url.search.length > 500) return null;
  const values = {};
  for (const [name, value] of url.searchParams) {
    if (!names.includes(name) || name in values) return null;
    values[name] = value;
  }
  if (values.page !== undefined && !/^[1-9]\d{0,3}$/.test(values.page)) return null;
  for (const id of ["me", "find"]) if (values[id] !== undefined && !/^[0-9a-f]{32}$/.test(values[id])) return null;
  if (values.grade !== undefined && !grades.includes(values.grade)) return null;
  if (values.view !== undefined && !views.includes(values.view)) return null;
  if (values.car !== undefined && !/^[a-z0-9-]{3,61}$/.test(values.car)) return null;
  if (values.track !== undefined || values.version !== undefined) {
    const place = course(values.track ?? "", values.version ?? "");
    if (!knownTrack(place.track, place.version)) return null;
    Object.assign(values, place);
  }
  return values;
}
function filters(values, bind) {
  let sql = "";
  if (values.car) { sql += " AND t.car=?"; bind.push(values.car); }
  if (values.grade !== undefined) { sql += " AND t.grade=?"; bind.push(values.grade); }
  if (values.view !== undefined) { sql += " AND t.view=?"; bind.push(views.indexOf(values.view)); }
  return sql;
}

async function board(url, env) {
  const values = query(url, ["track", "version", "car", "grade", "view", "page", "find", "me"]);
  if (!values?.track) return refused(400, "invalid");
  const bind = [values.track, values.version], where = filters(values, bind);
  const page = values.find ? `COALESCE((SELECT (line-1)/${caps.page} FROM board WHERE driver=?),0)` : "?";
  bind.push(caps.considered, values.find ?? Number(values.page ?? 1) - 1, values.me ?? "", values.find ?? "");
  const {results} = await env.TIMES.prepare(
    `WITH fastest AS (SELECT t.id,${columns} FROM times t JOIN drivers d ON d.id=t.driver
       WHERE t.track=? AND t.version=? AND t.state=0 AND d.state=0${where} ORDER BY t.ms,t.driven,t.id LIMIT ?),
     own AS (SELECT *,ROW_NUMBER() OVER (PARTITION BY driver ORDER BY ms,driven,id) AS nth FROM fastest),
     board AS (SELECT *,RANK() OVER (ORDER BY ms) AS place,ROW_NUMBER() OVER (ORDER BY ms,driven,id) AS line,COUNT(*) OVER () AS total FROM own WHERE nth=1)
     SELECT * FROM board WHERE (line-1)/${caps.page}=${page} OR driver=? OR driver=? OR line=1 ORDER BY line`).bind(...bind).all();
  const total = results[0]?.total ?? 0, pages = Math.max(1, Math.ceil(total / caps.page));
  const found = values.find ? results.find(r => r.driver === values.find) : null;
  const shown = values.find ? (found ? Math.floor((found.line - 1) / caps.page) : 0) : Number(values.page ?? 1) - 1;
  const mine = results.find(r => r.driver === values.me);
  return reply(200, {Page:shown + 1, Pages:pages, Total:total, Found:!!found, Me:mine ? describe(mine) : null, Best:results[0]?.ms ?? 0,
    Rows:results.filter(r => Math.floor((r.line - 1) / caps.page) === shown).map(describe)});
}

async function tracks(url, env) {
  const values = query(url, ["car"]);
  if (!values) return refused(400, "invalid");
  const {results} = await env.TIMES.prepare(
    `SELECT b.track,b.version,b.drivers,1 AS place,${columns} FROM boards b JOIN times t ON t.id=b.leader AND t.state=0
     JOIN drivers d ON d.id=t.driver AND d.state=0 WHERE b.car=? ORDER BY b.drivers DESC,b.track,b.version LIMIT 1000`).bind(values.car ?? "").all();
  return reply(200, results.map(r => ({Track:r.track, Version:r.version, Drivers:r.drivers, Leader:describe(r)})));
}

// The caller's own times, also those that wait. The place counts drivers with the same car on that track.
async function own(url, env, driver) {
  const values = query(url, ["track", "version", "car", "grade", "view", "page"]);
  if (!values) return refused(400, "invalid");
  const bind = [driver.id];
  let where = filters(values, bind);
  if (values.track) { where += " AND t.track=? AND t.version=?"; bind.push(values.track, values.version); }
  const page = Number(values.page ?? 1) - 1;
  const {results} = await env.TIMES.prepare(
    `WITH mine AS (SELECT t.*,COUNT(*) OVER () AS total FROM times t WHERE t.driver=?${where} AND t.state<2
       ORDER BY t.track,t.version,t.ms,t.id LIMIT ? OFFSET ?)
     SELECT mine.*,(SELECT COUNT(DISTINCT o.driver)+1 FROM times o JOIN drivers d ON d.id=o.driver AND d.state=0
       WHERE o.track=mine.track AND o.version=mine.version AND o.car=mine.car AND o.state=0 AND o.ms<mine.ms AND o.driver<>mine.driver) AS place
     FROM mine ORDER BY track,version,ms,id`).bind(...bind, caps.page, page * caps.page).all();
  const total = results[0]?.total ?? 0;
  return reply(200, {Page:page + 1, Pages:Math.max(1, Math.ceil(total / caps.page)), Total:total, Rows:results.map(r => ({
    ...describe({...r, name:driver.name}), Place:r.state ? 0 : r.place, Driven:r.driven, Id:r.id, Track:r.track, Version:r.version, Waiting:r.state === 1}))});
}

const stale = (env, track, version) => env.TIMES.prepare("INSERT INTO stale_boards(track,version) VALUES(?,?) ON CONFLICT DO NOTHING").bind(track, version);
const staleOf = (env, driver) => env.TIMES.prepare(
  "INSERT INTO stale_boards(track,version) SELECT DISTINCT track,version FROM times WHERE driver=? AND state=0 ON CONFLICT DO NOTHING").bind(driver);
// A stored time enters the list of tracks at once, as the board's first or fastest one. The scheduled run counts the drivers.
const lead = (env, driver, time) => env.TIMES.prepare(
  `INSERT INTO boards(car,track,version,drivers,leader) SELECT c.car,t.track,t.version,1,t.id FROM times t JOIN (SELECT '' AS car UNION ALL SELECT ?) c
     WHERE t.driver=? AND t.track=? AND t.version=? AND t.car=? AND t.car_version=? AND t.grade=? AND t.view=? AND t.source=? AND t.state=0
   ON CONFLICT(car,track,version) DO UPDATE SET leader=excluded.leader WHERE (SELECT ms FROM times WHERE id=excluded.leader)<COALESCE(
     (SELECT o.ms FROM times o JOIN drivers d ON d.id=o.driver AND d.state=0 WHERE o.id=boards.leader AND o.state=0),9000000000000)`)
  .bind(time.car, driver.id, time.track, time.version, time.car, time.carVersion, time.grade, time.view, time.source);
const count = (env, now, drivers, times) => env.TIMES.prepare(
  "INSERT INTO daily(day,drivers,times) VALUES(?,?,?) ON CONFLICT(day) DO UPDATE SET drivers=drivers+excluded.drivers,times=times+excluded.times")
  .bind(Math.floor(now / day), drivers, times);
const today = (env, now) => env.TIMES.prepare("SELECT drivers,times FROM daily WHERE day=?").bind(Math.floor(now / day)).first();

async function join(env, pub, driver, input, now) {
  const wanted = nickname(input?.Name);
  if (!wanted) return refused(400, "name");
  if (input.Consent !== 1) return refused(400, "consent");
  const holder = await env.TIMES.prepare("SELECT id FROM drivers WHERE folded=?").bind(wanted.folded).first();
  if (holder && holder.id !== driver?.id) return refused(409, "name-taken");
  try {
    if (driver) {
      if (driver.name === wanted.name) return reply(200, {Id:driver.id, Name:driver.name});
      if (driver.renamed > now - day) return refused(409, "renamed-today");
      await env.TIMES.prepare("UPDATE drivers SET name=?,folded=?,renamed=? WHERE id=?").bind(wanted.name, wanted.folded, now, driver.id).run();
      return reply(200, {Id:driver.id, Name:wanted.name});
    }
    if (((await today(env, now))?.drivers ?? 0) >= caps.driversPerDay) return refused(429, "full-today");
    const id = random(16).map(b => b.toString(16).padStart(2, "0")).join("");
    await env.TIMES.batch([
      env.TIMES.prepare("INSERT INTO drivers(id,name,folded,created) VALUES(?,?,?,?)").bind(id, wanted.name, wanted.folded, now),
      env.TIMES.prepare("INSERT INTO driver_keys(public_key,driver) VALUES(?,?)").bind(pub, id), count(env, now, 1, 0)]);
    return reply(200, {Id:id, Name:wanted.name});
  } catch (error) {
    // Two requests at once. The database's unique keys decide; nothing of the later one is kept.
    if (/UNIQUE/i.test(String(error))) return refused(409, "name-taken");
    throw error;
  }
}

async function submit(env, driver, input, now) {
  if (!isRelease(input?.Launcher) || !Array.isArray(input.Times) || input.Times.length < 1 || input.Times.length > caps.batch) return refused(400, "invalid");
  const {results} = await env.TIMES.prepare(
    "SELECT id,track,version,car,car_version AS carVersion,grade,view,source,ms,driven,state FROM times WHERE driver=? LIMIT ?")
    .bind(driver.id, caps.perDriver * 3).all();
  const kept = [...results], answers = [], writes = [], fields = new Map();
  let combinations = kept.filter(r => r.state < 2).length;
  const accepted = [];
  for (const item of input.Times) {
    const time = entry(item, now);
    if (time.reason) { answers.push({Status:"refused", Reason:time.reason}); continue; }
    const earlier = kept.filter(r => same(r, time));
    if (earlier.some(r => r.state === 2 && r.ms === time.ms)) { answers.push({Status:"refused", Reason:"removed"}); continue; }
    if (earlier.some(r => r.state === 0 && r.ms <= time.ms) || earlier.some(r => r.state === 1 && r.ms === time.ms)) {
      answers.push({Status:"kept", Waiting:!earlier.some(r => r.state === 0 && r.ms <= time.ms)}); continue;
    }
    const key = time.track + "|" + time.version;
    if (!fields.has(key)) fields.set(key, await env.TIMES.prepare(
      "SELECT COUNT(DISTINCT driver) AS drivers,MIN(ms) AS best FROM (SELECT driver,ms FROM times WHERE track=? AND version=? AND state=0 ORDER BY ms LIMIT 200)")
      .bind(time.track, time.version).first());
    const field = fields.get(key);
    let flags = 0;
    if (time.ms < lowerLimit(time.track, time.car)) flags |= flag.belowLimit;
    if (field.drivers >= 5 && time.ms < field.best * 0.8) flags |= flag.farAhead;
    if (kept.some(r => r.state < 2 && overlaps(r, time))) flags |= flag.overlap;
    if (time.check.Microseconds === undefined) flags |= flag.noEvidence;
    const state = flags & (flag.belowLimit | flag.farAhead) ? 1 : 0;
    // A waiting time never pushes a shown one off the board: both may exist until the owner has decided.
    const slot = earlier.find(r => r.state === state);
    if (slot && slot.ms <= time.ms) { answers.push({Status:"kept", Waiting:true}); continue; }
    if (!slot && combinations >= caps.perDriver) { answers.push({Status:"refused", Reason:"too-many"}); continue; }
    if (!slot) combinations++;
    writes.push(env.TIMES.prepare(
      "INSERT INTO times(driver,track,version,car,car_version,grade,view,source,ms,driven,received,launcher,flags,state,evidence) " +
      "VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?) ON CONFLICT(driver,track,version,car,car_version,grade,view,source,state) WHERE state<2 DO UPDATE SET " +
      "ms=excluded.ms,driven=excluded.driven,received=excluded.received,launcher=excluded.launcher,flags=excluded.flags,evidence=excluded.evidence " +
      "WHERE excluded.ms<times.ms").bind(driver.id, time.track, time.version, time.car, time.carVersion, time.grade, time.view, time.source,
      time.ms, time.driven, now, input.Launcher, flags, state, JSON.stringify(time.check)));
    if (state === 0) writes.push(stale(env, time.track, time.version), ...(driver.state === 0 ? [lead(env, driver, time)] : []));
    if (slot) Object.assign(slot, {ms:time.ms, driven:time.driven}); else kept.push({...time, state});
    accepted.push(time);
    answers.push({Status:state ? "waiting" : "saved"});
  }
  if (writes.length) {
    if (((await today(env, now))?.times ?? 0) + accepted.length > caps.timesPerDay) return refused(429, "full-today");
    await env.TIMES.batch([...writes, count(env, now, 0, accepted.length)]);
    forget();
  }
  return reply(200, {Results:answers});
}

async function leave(env, driver) {
  const remove = (table, column = "driver") => env.TIMES.prepare(`DELETE FROM ${table} WHERE ${column}=?`).bind(driver.id);
  await env.TIMES.batch([
    ...(driver.state === 2 ? [env.TIMES.prepare("INSERT INTO blocked_keys(public_key) SELECT public_key FROM driver_keys WHERE driver=? ON CONFLICT DO NOTHING").bind(driver.id)] : []),
    staleOf(env, driver.id), remove("times"), remove("link_codes"), remove("driver_keys"), remove("drivers", "id")]);
  forget();
  return reply(200, {removed:true});
}

const alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
async function link(env, method, pub, driver, input, now, ip) {
  if (method === "POST") {
    if (!driver) return refused(404, "not-joined");
    const code = random(12).map(b => alphabet[b % 32]).join("");
    await env.TIMES.batch([env.TIMES.prepare("DELETE FROM link_codes WHERE driver=?").bind(driver.id),
      env.TIMES.prepare("INSERT INTO link_codes(code,driver,expires) VALUES(?,?,?)").bind(await digest("leaderboard/" + code), driver.id, now + day)]);
    return reply(200, {Code:code, Seconds:day});
  }
  if (method === "DELETE") {
    if (!driver) return refused(404, "not-joined");
    const {meta} = await env.TIMES.prepare("DELETE FROM driver_keys WHERE public_key=? AND (SELECT COUNT(*) FROM driver_keys WHERE driver=?)>1").bind(pub, driver.id).run();
    return meta.changes ? reply(200, {removed:true}) : refused(409, "last-key");
  }
  if (driver) return refused(409, "already-joined");
  if (!(await env.JOIN.limit({key:"link/" + ip})).success) return limited();
  if (typeof input?.Code !== "string" || !/^[A-HJ-NP-Z2-9]{12}$/.test(input.Code)) return refused(404, "code");
  const code = await digest("leaderboard/" + input.Code);
  const target = await env.TIMES.prepare("SELECT d.id,d.name,d.state FROM link_codes c JOIN drivers d ON d.id=c.driver WHERE c.code=? AND c.expires>?").bind(code, now).first();
  if (!target || target.state === 2) return refused(404, "code");
  // The key is only added while the code still exists, and the code goes in the same transaction: it works once.
  const [added] = await env.TIMES.batch([
    env.TIMES.prepare("INSERT INTO driver_keys(public_key,driver) SELECT ?,driver FROM link_codes WHERE code=? AND (SELECT COUNT(*) FROM driver_keys WHERE driver=?)<? ON CONFLICT DO NOTHING")
      .bind(pub, code, target.id, caps.keysPerDriver),
    env.TIMES.prepare("DELETE FROM link_codes WHERE code=?").bind(code)]);
  return added.meta.changes ? reply(200, {Id:target.id, Name:target.name}) : refused(409, "too-many-pcs");
}

export const handles = path => path === root || path.startsWith(root + "/");
export async function leaderboard(request, env, url) {
  const method = request.method, path = url.pathname.slice(root.length);
  const single = path.match(/^\/driver\/times\/([1-9]\d{0,15})$/);
  const known = single ? method === "DELETE" : ({"":["GET"], "/tracks":["GET"], "/driver":["GET", "PUT", "DELETE"],
    "/driver/times":["GET", "POST"], "/driver/link":["POST", "PUT", "DELETE"]})[path]?.includes(method);
  if (url.protocol !== "https:" || !known || (url.search && method !== "GET")) return refused(404, "Unknown route");
  const mode = env.TIMES ? env.LEADERBOARD ?? "on" : "off";
  if (mode === "off" || (mode === "read" && method !== "GET" && method !== "DELETE")) return refused(503, "paused");
  const ip = request.headers.get("CF-Connecting-IP");
  if (!ip || !(await env.BOARD.limit({key:ip})).success) return limited();
  const now = Math.floor(Date.now() / 1000);

  if (path === "" || path === "/tracks") {
    const kept = recent.get(url.pathname + url.search);
    if (kept && kept.until > now) return new Response(kept.value, {headers:{"Content-Type":"application/json", "Cache-Control":"no-store"}});
    const answer = path ? await tracks(url, env) : await board(url, env);
    if (answer.status !== 200) return answer;
    return new Response(remember(url.pathname + url.search, now, await answer.text()), answer);
  }

  const reads = method === "GET", size = Number(request.headers.get("Content-Length"));
  const wantsBody = path === "/driver/times" ? method === "POST" : method === "PUT";
  if (wantsBody && !whole(size, 1, method === "POST" ? 32768 : 1024)) return refused(413, "size");
  const body = wantsBody ? await request.text() : "";
  const pub = request.headers.get("X-D2-Key") ?? "";
  if (!reads && !(await env.SUBMIT.limit({key:ip})).success) return limited();
  const denied = await authorize(request, env, ip, url.pathname + url.search, body, now);
  if (denied) return denied;
  if (!(await (reads ? env.BOARD : env.SUBMIT).limit({key:pub})).success) return limited();
  if (await env.TIMES.prepare("SELECT 1 AS found FROM blocked_keys WHERE public_key=?").bind(pub).first()) return refused(403, "blocked");
  let input;
  if (wantsBody) try { input = JSON.parse(body); } catch { return refused(400, "invalid"); }
  const driver = await env.TIMES.prepare("SELECT d.* FROM driver_keys k JOIN drivers d ON d.id=k.driver WHERE k.public_key=?").bind(pub).first();

  if (method === "DELETE" && path === "/driver") return driver ? leave(env, driver) : reply(200, {removed:true});
  if (driver?.state === 2) return refused(403, "blocked");
  if (path === "/driver/link") return link(env, method, pub, driver, input, now, ip);
  if (path === "/driver" && method === "PUT") return join(env, pub, driver, input, now);
  if (!driver) return refused(404, "not-joined");
  if (path === "/driver") {
    const totals = await env.TIMES.prepare("SELECT COUNT(*) AS times,COALESCE(SUM(state=1),0) AS waiting FROM times WHERE driver=? AND state<2").bind(driver.id).first();
    const {pcs} = await env.TIMES.prepare("SELECT COUNT(*) AS pcs FROM driver_keys WHERE driver=?").bind(driver.id).first();
    return reply(200, {Id:driver.id, Name:driver.name, Times:totals.times, Waiting:totals.waiting, Pcs:pcs});
  }
  if (single) {
    const time = await env.TIMES.prepare("SELECT track,version,state FROM times WHERE id=? AND driver=? AND state<2").bind(Number(single[1]), driver.id).first();
    if (!time) return refused(404, "unknown-time");
    await env.TIMES.batch([env.TIMES.prepare("DELETE FROM times WHERE id=? AND driver=? AND state<2").bind(Number(single[1]), driver.id),
      ...(time.state === 0 ? renew(env, time.track, time.version) : [])]);
    forget();
    return reply(200, {removed:true});
  }
  return reads ? own(url, env, driver) : submit(env, driver, input, now);
}

function renew(env, track, version) {
  const shown = "FROM times t JOIN drivers d ON d.id=t.driver AND d.state=0 WHERE t.track=? AND t.version=? AND t.state=0";
  return [
    env.TIMES.prepare("DELETE FROM stale_boards WHERE track=? AND version=?").bind(track, version),
    env.TIMES.prepare("DELETE FROM boards WHERE track=? AND version=?").bind(track, version),
    // A bare column beside MIN() comes from the row with the minimum: a documented property of SQLite.
    env.TIMES.prepare(`INSERT INTO boards(car,track,version,drivers,leader) SELECT car,track,version,drivers,leader FROM
      (SELECT t.car,t.track,t.version,COUNT(DISTINCT t.driver) AS drivers,t.id AS leader,MIN(t.ms) ${shown} GROUP BY t.car)`).bind(track, version),
    env.TIMES.prepare(`INSERT INTO boards(car,track,version,drivers,leader) SELECT '',track,version,drivers,leader FROM
      (SELECT t.track,t.version,COUNT(DISTINCT t.driver) AS drivers,t.id AS leader,MIN(t.ms) ${shown} HAVING COUNT(*)>0)`).bind(track, version)];
}

// Every five minutes: renew the list of tracks where something changed. Once a day: remove what is no longer needed.
export async function maintain(env, now) {
  if (!env.TIMES) return;
  const {results} = await env.TIMES.prepare("SELECT track,version FROM stale_boards LIMIT 40").all();
  for (const {track, version} of results) await env.TIMES.batch(renew(env, track, version));
  if (now % day >= 300) return;
  await env.TIMES.batch([
    env.TIMES.prepare("DELETE FROM link_codes WHERE expires<=?").bind(now),
    env.TIMES.prepare("DELETE FROM daily WHERE day<?").bind(Math.floor(now / day) - 7),
    env.TIMES.prepare(`DELETE FROM driver_keys WHERE driver IN (SELECT id FROM drivers d WHERE d.state=0 AND d.created<? AND NOT EXISTS (SELECT 1 FROM times WHERE driver=d.id))`).bind(now - 30 * day),
    env.TIMES.prepare("DELETE FROM link_codes WHERE driver NOT IN (SELECT driver FROM driver_keys)"),
    env.TIMES.prepare("DELETE FROM drivers WHERE state=0 AND created<? AND NOT EXISTS (SELECT 1 FROM times WHERE driver=drivers.id) AND NOT EXISTS (SELECT 1 FROM driver_keys WHERE driver=drivers.id)").bind(now - 30 * day)]);
}
