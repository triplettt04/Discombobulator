-- Fights fought while a card was in the deck or a relic was held: from the floor after it was gained (a card from any
-- source; a relic picked from a reward or bought) until it was removed. The damage taken and turns in those fights,
-- for Pick rate against damage or turns per fight. Starting cards and relics are not counted.
WITH card_in AS (
  SELECT i.run_id, i.item, min(i.floor_no) AS from_floor
  FROM v_floor_items i JOIN standard_runs r ON r.id = i.run_id
  WHERE i.what = 'cards_gained'
  GROUP BY i.run_id, i.item
),
card_out AS (
  SELECT run_id, item, floor_no FROM v_floor_items WHERE what = 'cards_removed'
),
relic_in AS (
  SELECT g.run_id, g.item, min(g.floor_no) AS from_floor
  FROM (
    SELECT c.run_id, c.item, c.floor_no FROM v_choices c WHERE c.kind = 'relic' AND c.picked = 1
    UNION ALL
    SELECT i.run_id, i.item, i.floor_no FROM v_floor_items i WHERE i.what = 'bought_relics'
  ) g JOIN standard_runs r ON r.id = g.run_id
  GROUP BY g.run_id, g.item
),
relic_out AS (
  SELECT run_id, item, floor_no FROM v_floor_items WHERE what = 'relics_removed'
),
held AS (
  SELECT 'card' AS kind, i.run_id, i.item, i.from_floor,
         (SELECT min(o.floor_no) FROM card_out o WHERE o.run_id = i.run_id AND o.item = i.item AND o.floor_no > i.from_floor) AS to_floor
  FROM card_in i
  UNION ALL
  SELECT 'relic', i.run_id, i.item, i.from_floor,
         (SELECT min(o.floor_no) FROM relic_out o WHERE o.run_id = i.run_id AND o.item = i.item AND o.floor_no > i.from_floor)
  FROM relic_in i
)
SELECT h.kind, h.item, count(*) AS fights, coalesce(sum(f.dmg), 0) AS sum_dmg, coalesce(sum(f.turns), 0) AS sum_turns
FROM held h
JOIN v_floors f ON f.run_id = h.run_id AND f.floor_no > h.from_floor AND (h.to_floor IS NULL OR f.floor_no < h.to_floor)
WHERE f.turns IS NOT NULL
GROUP BY h.kind, h.item;
