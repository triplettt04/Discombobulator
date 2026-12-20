-- Second-level event picks: which relic a Relic Fence trade or Workbench tune-up hit, Lever outcomes, Lopsided Scale
-- givers and receivers, High Stakes folds, The Mycologist's prunes and cultivates, ... (item '<event>:<choice>:<detail>'),
-- with the runs that made each one, how many of those won, and the floors they reached.
SELECT p.pick, sum(p.times) AS times, count(*) AS runs, coalesce(sum(r.victory), 0) AS wins,
       coalesce(sum(r.floor), 0) AS floor
FROM (SELECT run_id, item AS pick, sum(n) AS times FROM v_tally WHERE prefix = 'event_pick' GROUP BY run_id, item) p
JOIN standard_runs r ON r.id = p.run_id
GROUP BY p.pick
ORDER BY p.pick;
