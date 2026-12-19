-- Relic rewards: offered and picked, and runs that ended with the relic (held or slotted) and won.
WITH offered AS (
  SELECT c.item AS relic, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'relic'
  GROUP BY c.item
),
ending AS (
  SELECT v.relic, count(DISTINCT v.run_id) AS runs_with,
         count(DISTINCT CASE WHEN r.victory = 1 THEN v.run_id END) AS wins_with,
         sum(v.slotted) AS ended_slotted
  FROM v_relics v JOIN standard_runs r ON r.id = v.run_id
  GROUP BY v.relic
)
SELECT o.relic, o.offered, o.picked, coalesce(e.runs_with, 0) AS runs_with, coalesce(e.wins_with, 0) AS wins_with,
       coalesce(e.ended_slotted, 0) AS ended_slotted
FROM offered o LEFT JOIN ending e ON e.relic = o.relic
UNION ALL
SELECT e.relic, 0, 0, e.runs_with, e.wins_with, e.ended_slotted
FROM ending e WHERE e.relic NOT IN (SELECT relic FROM offered)
ORDER BY runs_with DESC;
