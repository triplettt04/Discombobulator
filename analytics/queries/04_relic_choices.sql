-- Relic rewards: pick rate when offered, and win rate of runs that ended with the relic (held or slotted)
WITH offered AS (
  SELECT c.item AS relic, count(*) AS offered, sum(c.picked) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'relic'
  GROUP BY c.item
),
ending AS (
  SELECT v.relic, count(DISTINCT v.run_id) AS runs_with, avg(r.victory) AS win_rate, sum(v.slotted) AS times_slotted
  FROM v_relics v JOIN standard_runs r ON r.id = v.run_id
  GROUP BY v.relic
)
SELECT coalesce(o.relic, e.relic) AS relic, coalesce(o.offered, 0) AS offered, coalesce(o.picked, 0) AS picked,
       round(100.0 * o.picked / o.offered, 1) AS pick_pct,
       coalesce(e.runs_with, 0) AS runs_ending_with, coalesce(e.times_slotted, 0) AS ended_slotted,
       round(100.0 * e.win_rate, 1) AS win_pct_with
FROM offered o LEFT JOIN ending e ON e.relic = o.relic
UNION
SELECT e.relic, 0, 0, NULL, e.runs_with, e.times_slotted, round(100.0 * e.win_rate, 1)
FROM ending e WHERE e.relic NOT IN (SELECT relic FROM offered)
ORDER BY runs_ending_with DESC;
