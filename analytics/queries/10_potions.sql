-- Potions: offered and picked as rewards, used, discarded, bought, Rerolled into, and runs that used one (won, and the
-- floors they reached).
WITH choice AS (
  SELECT c.item AS potion, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id WHERE c.kind = 'potion' GROUP BY c.item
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
       coalesce(i.wins_used, 0) AS wins_used, coalesce(u.floor_used, 0) AS floor_used
FROM potions p LEFT JOIN choice c ON c.potion = p.potion LEFT JOIN items i ON i.potion = p.potion
LEFT JOIN used_runs u ON u.potion = p.potion
LEFT JOIN rerolled x ON x.potion = p.potion
ORDER BY used DESC;
