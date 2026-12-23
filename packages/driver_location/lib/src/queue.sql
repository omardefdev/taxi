-- The queue of the points on the phone. sqlite_point_store.dart reads each statement by the name in
-- the line above it. A change of a table needs a new version of the file there.

-- SQLite then writes zeros over a deleted point.
--: configure
PRAGMA secure_delete = ON

--: create_points
CREATE TABLE points (
    measured_at INTEGER PRIMARY KEY,
    latitude REAL NOT NULL,
    longitude REAL NOT NULL,
    accuracy_metres INTEGER,
    speed_metres_per_second REAL,
    direction_degrees REAL,
    is_mock INTEGER NOT NULL
)

--: create_words
CREATE TABLE words (
    name TEXT PRIMARY KEY,
    value TEXT NOT NULL
)

--: count
SELECT COUNT(*) FROM points

--: remove_before
DELETE FROM points WHERE measured_at < ?
