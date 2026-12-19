-- Merchant: services bought (with gold paid) and items bought. Shop visits are in the snapshot's summary.
SELECT 'service' AS kind, t.item,
       coalesce(sum(CASE WHEN t.prefix = 'service' THEN t.n END), 0) AS bought,
       coalesce(sum(CASE WHEN t.prefix = 'service_gold' THEN t.n END), 0) AS gold
FROM v_tally t JOIN clean_runs r ON r.id = t.run_id
WHERE t.prefix IN ('service', 'service_gold')
GROUP BY t.item
UNION ALL
SELECT CASE i.what WHEN 'bought_relics' THEN 'relic' WHEN 'bought_potions' THEN 'potion' ELSE 'card' END, i.item,
       count(*), NULL
FROM v_floor_items i JOIN clean_runs r ON r.id = i.run_id
WHERE i.what IN ('bought_relics', 'bought_potions', 'bought_colorless')
GROUP BY i.what, i.item
ORDER BY bought DESC;
