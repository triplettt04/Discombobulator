-- Potions: offered and picked as rewards, used, discarded, bought, Rerolled into, and runs that used one (won, and the
-- floors they reached). Picked against skipped: of the runs offered it as a reward, the ones that took it at least once
-- and the ones that never did, with the wins and floors of each.
WITH choice AS (
  SELECT c.item AS potion, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id WHERE c.kind = 'potion' GROUP BY c.item
),
per_run AS (
  SELECT c.item AS potion, c.run_id, max(coalesce(c.picked, 0)) AS took
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id WHERE c.kind = 'potion' GROUP BY c.item, c.run_id
),
split AS (
  SELECT p.potion,
         sum(p.took) AS runs_picked, sum(p.took * r.victory) AS wins_picked, sum(p.took * r.floor) AS floor_picked,
         sum(1 - p.took) AS runs_skipped, sum((1 - p.took) * r.victory) AS wins_skipped, sum((1 - p.took) * r.floor) AS floor_skipped
  FROM per_run p JOIN standard_runs r ON r.id = p.run_id
  GROUP BY p.potion
),
items AS (
  SELECT i.item AS potion,
         sum(i.what = 'potions_used') AS used, sum(i.what = 'potions_discarded') AS discarded,
         sum(i.what = 'bought_potions') AS bought,
         count(DISTINCT CASE WHEN i.what = 'potions_used' THEN i.run_id END) AS runs_used,
         count(DISTINCT CASE WHEN i.what = 'potions_used' AND r.victory = 1 THEN i.run_id END) AS wins_used
  FROM v_floor_items i JOIN standard_runs r ON r.id = i.run_id
  WHERE i.what IN ('potions_used', 'potions_discarded', 'bought_potions')
  GROUP BY i.item
),
used_runs AS (
  SELECT u.potion, coalesce(sum(r.floor), 0) AS floor_used
  FROM (SELECT DISTINCT item AS potion, run_id FROM v_floor_items WHERE what = 'potions_used') u
  JOIN standard_runs r ON r.id = u.run_id
  GROUP BY u.potion
),
rerolled AS (
  SELECT t.item AS potion, sum(t.n) AS rerolled_into
  FROM v_tally t JOIN standard_runs r ON r.id = t.run_id WHERE t.prefix = 'potion_reroll_into' GROUP BY t.item
),
potions AS (SELECT potion FROM choice UNION SELECT potion FROM items UNION SELECT potion FROM rerolled)
SELECT p.potion, coalesce(c.offered, 0) AS offered, coalesce(c.picked, 0) AS picked,
       coalesce(i.used, 0) AS used, coalesce(i.discarded, 0) AS discarded, coalesce(i.bought, 0) AS bought,
       coalesce(x.rerolled_into, 0) AS rerolled_into, coalesce(i.runs_used, 0) AS runs_used,
       coalesce(i.wins_used, 0) AS wins_used, coalesce(u.floor_used, 0) AS floor_used,
       coalesce(s.runs_picked, 0) AS runs_picked, coalesce(s.wins_picked, 0) AS wins_picked,
       coalesce(s.floor_picked, 0) AS floor_picked, coalesce(s.runs_skipped, 0) AS runs_skipped,
       coalesce(s.wins_skipped, 0) AS wins_skipped, coalesce(s.floor_skipped, 0) AS floor_skipped
FROM potions p LEFT JOIN choice c ON c.potion = p.potion LEFT JOIN items i ON i.potion = p.potion
LEFT JOIN used_runs u ON u.potion = p.potion
LEFT JOIN rerolled x ON x.potion = p.potion
LEFT JOIN split s ON s.potion = p.potion
ORDER BY used DESC;
