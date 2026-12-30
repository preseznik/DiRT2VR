// The owner's tool for the online leaderboards. It uses your own Wrangler login; the Worker has no administrator route.
//   node moderate.mjs waiting            times that wait for a decision
//   node moderate.mjs flagged            shown times with a remark, newest first
//   node moderate.mjs driver <id>        one driver and all their times
//   node moderate.mjs approve|remove <time>
//   node moderate.mjs rename|hide|show|block|delete <driver>
// Add --local to work on Wrangler's local test database.
import {execFileSync} from "node:child_process";
import {fileURLToPath} from "node:url";

const slot = ["driver", "track", "version", "car", "car_version", "grade", "view", "source"].map(c => `s.${c}=w.${c}`).join(" AND ");
const stale = where => `INSERT INTO stale_boards(track,version) SELECT DISTINCT track,version FROM times WHERE ${where} ON CONFLICT DO NOTHING;`;
const list = where => `SELECT t.id,d.name,t.driver,t.track,t.version,t.car,t.car_version,t.grade,t.view,t.source,t.ms,t.flags,t.state,` +
  `datetime(t.driven,'unixepoch') AS driven,datetime(t.received,'unixepoch') AS received,t.launcher,t.evidence ` +
  `FROM times t JOIN drivers d ON d.id=t.driver WHERE ${where} LIMIT 200;`;

// Commands are built from checked ids only. No name or other text from a player ever becomes part of one.
export function commands(action, id) {
  const time = /^[1-9]\d{0,15}$/.test(id ?? ""), driver = /^[0-9a-f]{32}$/.test(id ?? "");
  switch (action) {
    case "waiting": return list("t.state=1 ORDER BY t.received");
    case "flagged": return list("t.state=0 AND t.flags>0 AND t.flags<>8 ORDER BY t.received DESC");
  }
  if (time) switch (action) {
    case "approve": return `DELETE FROM times WHERE id IN (SELECT s.id FROM times s JOIN times w ON w.id=${id} AND w.state=1 AND s.state=0 AND s.ms>=w.ms AND ${slot});` +
      `UPDATE OR IGNORE times SET state=0 WHERE id=${id} AND state=1;DELETE FROM times WHERE id=${id} AND state=1;` + stale(`id=${id}`);
    case "remove": return stale(`id=${id} AND state=0`) + `UPDATE times SET state=2 WHERE id=${id};`;
  }
  if (driver) switch (action) {
    case "driver": return `SELECT id,name,datetime(created,'unixepoch') AS created,state,(SELECT COUNT(*) FROM driver_keys WHERE driver=drivers.id) AS pcs FROM drivers WHERE id='${id}';` +
      list(`t.driver='${id}' ORDER BY t.track,t.ms`);
    case "rename": return `UPDATE drivers SET name='Driver '||substr(id,1,8),folded='driver'||substr(id,1,8),renamed=unixepoch() WHERE id='${id}';`;
    case "hide": case "show": case "block":
      return `UPDATE drivers SET state=${["show", "hide", "block"].indexOf(action)} WHERE id='${id}';` + stale(`driver='${id}'`);
    case "delete": return stale(`driver='${id}' AND state=0`) + ["times", "link_codes", "driver_keys"].map(t => `DELETE FROM ${t} WHERE driver='${id}';`).join("") +
      `DELETE FROM drivers WHERE id='${id}';`;
  }
  return null;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const local = process.argv.includes("--local");
  const [action, id] = process.argv.slice(2).filter(a => a !== "--local");
  const sql = commands(action, id);
  if (!sql) {
    console.error("Use: waiting | flagged | driver <id> | approve|remove <time> | rename|hide|show|block|delete <driver> [--local]");
    process.exit(1);
  }
  const here = name => fileURLToPath(new URL(name, import.meta.url));
  const output = execFileSync(process.execPath, [here("node_modules/wrangler/bin/wrangler.js"), "d1", "execute", "dirt2vr-leaderboard",
    local ? "--local" : "--remote", "--config", here(local ? "wrangler.jsonc" : "wrangler.local.jsonc"), "--json", "--command", sql],
    {encoding:"utf8", cwd:here("."), stdio:["ignore", "pipe", "inherit"]});
  for (const {results, meta} of JSON.parse(output)) {
    if (results?.length) for (const row of results) console.log(Object.entries(row).map(([k, v]) => `${k}=${v}`).join("  "));
    else console.log(sql.startsWith("SELECT") ? "none" : `${meta?.changes ?? 0} changed`);
  }
}
