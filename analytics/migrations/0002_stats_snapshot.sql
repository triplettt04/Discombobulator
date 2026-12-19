-- The stats site's data (see stats/src/index.ts): the results of every queries/*.sql as one JSON document per mod
-- version, under its version ('v0.4.0'), 'all' for every version together, and '_versions' for the list of versions.
-- The stats Worker rebuilds them on a cron, so visitors read one row instead of running the queries.
CREATE TABLE stats_snapshot (
  version      TEXT NOT NULL PRIMARY KEY,
  generated_at TEXT NOT NULL,
  body         TEXT NOT NULL CHECK (json_valid(body))
);
