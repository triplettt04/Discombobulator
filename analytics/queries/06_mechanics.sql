-- Mechanic volumes per run: Siphons, Rerolls, Transfers, Cooldowns, potion Rerolls, and Slot Relic screens.
-- siphon_fight and reroll_fight items are the exact count in one fight, n is how many fights had it.
SELECT t.prefix, coalesce(t.item, '') AS item, count(DISTINCT t.run_id) AS runs, sum(t.n) AS total,
       round(1.0 * sum(t.n) / nullif((SELECT count(*) FROM clean_runs), 0), 2) AS per_run
FROM v_tally t JOIN clean_runs r ON r.id = t.run_id
WHERE t.prefix IN ('reroll', 'transfer', 'transfer_amt', 'siphon_fight', 'reroll_fight', 'fights',
                   'cooldown', 'cooldown_amt', 'cooldown_relic', 'cooldown_src', 'slot_screen', 'slot_empty',
                   'slot_outcome', 'siphon_src', 'potion_reroll_into', 'reroll_into')
GROUP BY t.prefix, t.item
ORDER BY t.prefix, CASE WHEN t.prefix LIKE '%_fight' THEN CAST(t.item AS INTEGER) END, total DESC;
