-- Second-level event picks: which relic a Relic Fence trade or Workbench tune-up hit, Lever outcomes, Lopsided Scale givers and receivers, High Stakes folds, ...
SELECT t.item AS pick, sum(t.n) AS times, count(DISTINCT t.run_id) AS runs,
       count(DISTINCT CASE WHEN r.victory = 1 THEN t.run_id END) AS wins
FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix = 'event_pick'
GROUP BY t.item
ORDER BY t.item;
