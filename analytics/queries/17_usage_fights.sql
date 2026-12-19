-- Fights in which a card was played, a slotted relic Siphoned or a potion used: how many, how many uses, and the
-- damage taken and turns in those fights. For usage per fight against damage or turns per fight.
SELECT 'card' AS kind, t.item, count(*) AS fights, sum(t.n) AS uses, sum(f.dmg) AS sum_dmg, sum(f.turns) AS sum_turns
FROM v_floor_tally t
JOIN v_floors f ON f.run_id = t.run_id AND f.floor_no = t.floor_no
JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix = 'play' AND f.turns IS NOT NULL
GROUP BY t.item
UNION ALL
SELECT 'slotted', t.item, count(*), sum(t.n), sum(f.dmg), sum(f.turns)
FROM v_floor_tally t
JOIN v_floors f ON f.run_id = t.run_id AND f.floor_no = t.floor_no
JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix = 'siphon' AND f.turns IS NOT NULL
GROUP BY t.item
UNION ALL
SELECT 'potion', u.item, count(*), sum(u.uses), sum(u.dmg), sum(u.turns)
FROM (
  SELECT i.run_id, i.floor_no, i.item, count(*) AS uses, f.dmg, f.turns
  FROM v_floor_items i
  JOIN v_floors f ON f.run_id = i.run_id AND f.floor_no = i.floor_no
  JOIN standard_runs r ON r.id = i.run_id
  WHERE i.what = 'potions_used' AND f.turns IS NOT NULL
  GROUP BY i.run_id, i.floor_no, i.item
) u
GROUP BY u.item;
