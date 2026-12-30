-- Online leaderboards, a database of its own (binding TIMES). No addresses, no contact details.
CREATE TABLE IF NOT EXISTS drivers (
    id TEXT PRIMARY KEY,
    name TEXT NOT NULL,
    folded TEXT NOT NULL UNIQUE,
    created INTEGER NOT NULL,
    renamed INTEGER NOT NULL DEFAULT 0,
    state INTEGER NOT NULL DEFAULT 0          -- 0 normal, 1 hidden by the owner, 2 blocked
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS driver_keys (
    public_key TEXT PRIMARY KEY,
    driver TEXT NOT NULL REFERENCES drivers(id)
) WITHOUT ROWID;
CREATE INDEX IF NOT EXISTS keys_of_driver ON driver_keys(driver);

CREATE TABLE IF NOT EXISTS blocked_keys (public_key TEXT PRIMARY KEY) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS link_codes (
    code TEXT PRIMARY KEY,                    -- SHA-256 of the code
    driver TEXT NOT NULL UNIQUE REFERENCES drivers(id),
    expires INTEGER NOT NULL
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS times (
    id INTEGER PRIMARY KEY,
    driver TEXT NOT NULL REFERENCES drivers(id),
    track TEXT NOT NULL,
    version TEXT NOT NULL,
    car TEXT NOT NULL,
    car_version TEXT NOT NULL,
    grade TEXT NOT NULL,
    view INTEGER NOT NULL,                    -- 0 not recorded, 1 desktop, 2 VR
    source INTEGER NOT NULL,                  -- 0 Direct practice, 1 the game's own profile
    ms INTEGER NOT NULL,
    driven INTEGER NOT NULL,                  -- 0 for the game's profile, which keeps no date
    received INTEGER NOT NULL,
    launcher TEXT NOT NULL,
    flags INTEGER NOT NULL,                   -- 1 below the lower limit, 2 far ahead of the board, 4 overlaps another drive, 8 no check data
    state INTEGER NOT NULL,                   -- 0 shown, 1 waiting for the owner, 2 removed by the owner
    evidence TEXT NOT NULL
);
-- One shown and one waiting time per combination. Removed times all stay, so that they are not accepted again.
CREATE UNIQUE INDEX IF NOT EXISTS one_per_combination ON times(driver, track, version, car, car_version, grade, view, source, state) WHERE state < 2;
CREATE INDEX IF NOT EXISTS times_of_driver ON times(driver);
CREATE INDEX IF NOT EXISTS board ON times(track, version, state, ms);
CREATE INDEX IF NOT EXISTS board_by_car ON times(track, version, car, state, ms);

-- One row per board, and per car on it, for the list of tracks. The scheduled run renews the boards named in stale_boards.
CREATE TABLE IF NOT EXISTS boards (
    car TEXT NOT NULL,                        -- '' for all cars
    track TEXT NOT NULL,
    version TEXT NOT NULL,
    drivers INTEGER NOT NULL,
    leader INTEGER NOT NULL,                  -- times.id
    PRIMARY KEY (car, track, version)
) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS stale_boards (
    track TEXT NOT NULL,
    version TEXT NOT NULL,
    PRIMARY KEY (track, version)
) WITHOUT ROWID;

CREATE TABLE IF NOT EXISTS daily (
    day INTEGER PRIMARY KEY,
    drivers INTEGER NOT NULL DEFAULT 0,
    times INTEGER NOT NULL DEFAULT 0
);
