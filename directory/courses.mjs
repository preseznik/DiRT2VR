// What the leaderboard accepts. Stock routes: length in metres and the game's own record in milliseconds.
// Built-in conversions: length where it is known, otherwise 0. External tracks and cars go by the form of their id.
// tests/launcher checks these lists against the launcher's own.
export const stock = {
  127:[2000,56568],  128:[2600,69400],  129:[5800,163879],  130:[3100,96863],  131:[6000,157439],
  132:[5200,168650],  133:[5300,164492],  134:[2900,91858],  135:[8800,201457],  136:[8800,201324],
  137:[6400,193178],  138:[3200,106055],  139:[3200,89606],  140:[4200,92284],  141:[2000,60572],
  142:[2000,61850],  143:[1600,53097],  144:[1700,54037],  145:[2900,87236],  146:[2600,73806],
  147:[7200,210742],  148:[3600,104742],  149:[3700,108346],  150:[5000,130853],  151:[2400,68226],
  152:[2300,65299],  153:[6700,200049],  154:[3200,88399],  155:[5000,150797],  156:[4800,157635],
  157:[7000,186034],  158:[7000,181793],  159:[2600,67513],  160:[2400,61013],  161:[8700,190130],
  162:[8700,187650],  168:[2700,86515],  169:[4200,109810],  170:[4300,114395],  171:[1600,53028],
  182:[2700,81250],
};

export const conversions = {
  "aspen-lakeside":0, "aspen-lake-view":0, "aspen-snowmass-sprint":0, "aspen-snowmass-loop":0, "aspen-eagle-hill-rise":0,
  "aspen-eagle-hill-loop":0, "aspen-brush-creek-sprint":0, "aspen-brush-creek-dash":0, "aspen-buttermilk-descent":0, "aspen-buttermilk-climb":0,
  "smelter-county-loop":0, "smelter-portage-canal":0, "smelter-houghton-sprint":0, "smelter-waterfront-park":0, "smelter-copper-run":0,
  "smelter-maple-woods":0, "smelter-atlantic-mill":0, "smelter-coles-creek":0, "smelter-dredger-duel":0, "smelter-furnace-duel":0,
  "nordschleife-standard":20800, "mizu-mountain":10400, "misty-loch":6450, "misty-loch-evening":6450, "misty-loch-morning-fog":6450,
  "spa-francorchamps":7000, "pikes-peak-tarmac":0, "pikes-peak-gravel-day":0, "pikes-peak-gravel-alt":0, "pikes-peak-gravel-wet":0
};

export const stockCars = new Set(("stx stt n12 n1x n1t hhx tfj hon hsb prc dej ick lan vwt bow hh3 350 35x 35t sor sox sot bmw bmx bmt " +
  "ecl ecx ect cme e9r e9x e9t kin pfl por drt cr4 crx crt mer mex met sti 6r4 dal rs2 p92 iro 555 drb").split(" "));
export const customCar = "f04";

// The launcher's TimedLayout and CompatibleVersion: the same course under several ids or versions.
export function course(track, version) {
  if (/^nordschleife-(?:daylight|overcast|evening)$/.test(track)) track = "nordschleife-standard";
  if (track === "nordschleife-standard" && version === "1.0.0") version = "1.0.1";
  return {track, version};
}

const release = /^(?:0|[1-9]\d{0,5})(?:\.(?:0|[1-9]\d{0,5})){2}$/;
export const isRelease = v => typeof v === "string" && release.test(v);
export function knownTrack(track, version) {
  if (typeof track !== "string" || typeof version !== "string") return false;
  if (Object.hasOwn(stock, track)) return version === "";
  return isRelease(version) && (Object.hasOwn(conversions, track) ||
    /^external-track-[a-z0-9][a-z0-9-]{0,47}\/[a-z0-9][a-z0-9-]{0,47}$/.test(track));
}
export function knownCar(car, version) {
  if (typeof car !== "string" || typeof version !== "string") return false;
  if (stockCars.has(car)) return version === "";
  return isRelease(version) && (car === customCar || /^external-car-[a-z0-9][a-z0-9-]{0,47}$/.test(car));
}

// Below this a time waits for the owner. Stock cars: three quarters of the game's own record. Others may be faster
// than any DiRT 2 car: an average of 75 m/s over the whole course. 0 where nothing is known.
export function lowerLimit(track, car) {
  const [length, record] = stock[track] ?? [conversions[track] ?? 0, 0];
  return record && stockCars.has(car) ? Math.round(record * 0.75) : Math.round(length / 75 * 1000);
}
