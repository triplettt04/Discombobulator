-- Fights tied to an item, with the damage taken and turns in them, for measures against damage or turns per fight.
-- kind:
--   card, slotted, potion: fights in which the card was played, the slotted relic Siphoned or the potion used (uses:
--     how many times in those fights). For Usage per fight.
--   deck_card, deck_relic: fights fought while the card was in the deck or the relic was held, from the floor after it
--     was gained (a card from any source; a relic picked from a reward or bought) until it was removed. Starting cards
--     and relics are not counted. uses is 0. For Pick rate against damage or turns per fight.
WITH card_in AS (
  SELECT i.run_id, i.item, min(i.floor_no) AS from_floor
  FROM v_floor_items i JOIN standard_runs r ON r.id = i.run_id
  WHERE i.what = 'cards_gained'
  GROUP BY i.run_id, i.item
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
held AS (
  SELECT 'deck_card' AS kind, i.run_id, i.item, i.from_floor,
         (SELECT min(o.floor_no) FROM v_floor_items o
          WHERE o.what = 'cards_removed' AND o.run_id = i.run_id AND o.item = i.item AND o.floor_no > i.from_floor) AS to_floor
  FROM card_in i
  UNION ALL
  SELECT 'deck_relic', i.run_id, i.item, i.from_floor,
         (SELECT min(o.floor_no) FROM v_floor_items o
          WHERE o.what = 'relics_removed' AND o.run_id = i.run_id AND o.item = i.item AND o.floor_no > i.from_floor)
  FROM relic_in i
),
used AS (
  -- One row per fight and item: card plays and Siphons from the fight's counters, potion uses from its item list
  SELECT CASE t.prefix WHEN 'play' THEN 'card' ELSE 'slotted' END AS kind, t.run_id, t.floor_no, t.item, t.n AS uses
  FROM v_floor_tally t JOIN standard_runs r ON r.id = t.run_id
  WHERE t.prefix IN ('play', 'siphon')
  UNION ALL
  SELECT 'potion', i.run_id, i.floor_no, i.item, count(*)
  FROM v_floor_items i JOIN standard_runs r ON r.id = i.run_id
  WHERE i.what = 'potions_used'
  GROUP BY i.run_id, i.floor_no, i.item
)
SELECT u.kind, u.item, count(*) AS fights, sum(u.uses) AS uses, coalesce(sum(f.dmg), 0) AS sum_dmg,
       coalesce(sum(f.turns), 0) AS sum_turns
FROM used u JOIN v_floors f ON f.run_id = u.run_id AND f.floor_no = u.floor_no
WHERE f.turns IS NOT NULL
GROUP BY u.kind, u.item
UNION ALL
SELECT h.kind, h.item, count(*), 0, coalesce(sum(f.dmg), 0), coalesce(sum(f.turns), 0)
FROM held h
JOIN v_floors f ON f.run_id = h.run_id AND f.floor_no > h.from_floor AND (h.to_floor IS NULL OR f.floor_no < h.to_floor)
WHERE f.turns IS NOT NULL
GROUP BY h.kind, h.item;
