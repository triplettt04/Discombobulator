-- Relic rewards: offered and picked, and runs that ended with the relic (held or slotted), won, and the floors they
-- reached.
WITH offered AS (
  SELECT c.item AS relic, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'relic'
  GROUP BY c.item
),
ending AS (
  SELECT v.relic, count(*) AS runs_with, coalesce(sum(r.victory), 0) AS wins_with,
         coalesce(sum(r.floor), 0) AS floor_with, sum(v.slotted) AS ended_slotted
  FROM (SELECT relic, run_id, sum(slotted) AS slotted FROM v_relics GROUP BY relic, run_id) v
  JOIN standard_runs r ON r.id = v.run_id
  GROUP BY v.relic
)
SELECT o.relic, o.offered, o.picked, coalesce(e.runs_with, 0) AS runs_with, coalesce(e.wins_with, 0) AS wins_with,
       coalesce(e.floor_with, 0) AS floor_with, coalesce(e.ended_slotted, 0) AS ended_slotted
FROM offered o LEFT JOIN ending e ON e.relic = o.relic
UNION ALL
SELECT e.relic, 0, 0, e.runs_with, e.wins_with, e.floor_with, e.ended_slotted
FROM ending e WHERE e.relic NOT IN (SELECT relic FROM offered)
ORDER BY runs_with DESC;
