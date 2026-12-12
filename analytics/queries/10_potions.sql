-- Potions: offered and picked as rewards, used, discarded, bought, and Rerolled into
WITH choice AS (
  SELECT c.item AS potion, count(*) AS offered, sum(c.picked) AS picked
  FROM v_choices c JOIN clean_runs r ON r.id = c.run_id WHERE c.kind = 'potion' GROUP BY c.item
),
items AS (
  SELECT i.item AS potion,
         sum(i.what = 'potions_used') AS used, sum(i.what = 'potions_discarded') AS discarded,
         sum(i.what = 'bought_potions') AS bought
  FROM v_floor_items i JOIN clean_runs r ON r.id = i.run_id
  WHERE i.what IN ('potions_used', 'potions_discarded', 'bought_potions')
  GROUP BY i.item
),
rerolled AS (
  SELECT t.item AS potion, sum(t.n) AS rerolled_into
  FROM v_tally t JOIN clean_runs r ON r.id = t.run_id WHERE t.prefix = 'potion_reroll_into' GROUP BY t.item
)
SELECT i.potion, coalesce(c.offered, 0) AS offered, coalesce(c.picked, 0) AS picked,
       round(100.0 * c.picked / c.offered, 1) AS pick_pct,
       i.used, i.discarded, i.bought, coalesce(x.rerolled_into, 0) AS rerolled_into
FROM items i LEFT JOIN choice c ON c.potion = i.potion LEFT JOIN rerolled x ON x.potion = i.potion
ORDER BY i.used DESC;
