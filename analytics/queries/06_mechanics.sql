-- Mechanic counters: Siphons, Rerolls, Transfers, Cooldowns, potion Rerolls, Slot Relic screens and where they came
-- from (and what Rerolls turned away and into), Siphons and Cooldown reductions wasted because no slotted relic could
-- take them (by source), and extra Siphon triggers (by source and by relic). siphon_fight and reroll_fight items are the exact count in one fight, and total is how many fights had it.
SELECT t.prefix, coalesce(t.item, '') AS item, count(DISTINCT t.run_id) AS runs, sum(t.n) AS total
FROM v_tally t JOIN clean_runs r ON r.id = t.run_id
WHERE t.prefix IN ('reroll', 'transfer', 'transfer_amt', 'siphon_fight', 'reroll_fight', 'fights',
                   'cooldown', 'cooldown_amt', 'cooldown_relic', 'cooldown_src', 'slot_screen', 'slot_empty',
                   'slot_outcome', 'siphon_src', 'potion_reroll_into', 'reroll_into', 'potion_reroll_from', 'reroll_from',
                   'siphon_fizzle', 'cooldown_fizzle', 'siphon_extra', 'siphon_extra_relic')
GROUP BY t.prefix, t.item
ORDER BY t.prefix, CASE WHEN t.prefix LIKE '%_fight' THEN CAST(t.item AS INTEGER) END, total DESC;
