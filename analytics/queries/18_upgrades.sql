-- Upgraded or not at the end of the run: cards in the final deck (any copy upgraded) and slotted relics (level above 0),
-- with runs, wins and floors reached for each.
SELECT 'card' AS kind, d.card AS item, d.upgraded, count(*) AS runs, coalesce(sum(r.victory), 0) AS wins,
       coalesce(sum(r.floor), 0) AS sum_floor
FROM (SELECT run_id, card, max(upg > 0) AS upgraded FROM v_deck GROUP BY run_id, card) d
JOIN standard_runs r ON r.id = d.run_id
GROUP BY d.card, d.upgraded
UNION ALL
SELECT 'slotted', s.relic, s.level > 0, count(*), coalesce(sum(r.victory), 0), coalesce(sum(r.floor), 0)
FROM v_slotted s JOIN standard_runs r ON r.id = s.run_id
GROUP BY s.relic, s.level > 0;
