-- Mechanic counters: Siphons, Rerolls, Transfers, Cooldowns, potion Rerolls, Slot Relic screens and where they came
-- from (and what Rerolls turned away and into), Siphons and Cooldown reductions wasted because no slotted relic could
-- take them (by source), extra Siphon triggers (by source and by relic) and how each Siphoned relic was picked.
-- Transfers by source, giving and receiving card, cards reached, bonus source and allies' cards; Rerolls by source,
-- options shown and what changed them, skipped and caused on allies' cards; relic and slotted relic upgrades by source. siphon_fight and reroll_fight items are the exact count in one fight, and total is how many fights had it.
SELECT t.prefix, coalesce(t.item, '') AS item, count(DISTINCT t.run_id) AS runs, sum(t.n) AS total
FROM v_tally t JOIN clean_runs r ON r.id = t.run_id
WHERE t.prefix IN ('reroll', 'transfer', 'transfer_amt', 'siphon_fight', 'reroll_fight', 'fights',
                   'cooldown', 'cooldown_amt', 'cooldown_relic', 'cooldown_src', 'slot_screen', 'slot_empty',
                   'slot_outcome', 'siphon_src', 'potion_reroll_into', 'reroll_into', 'potion_reroll_from', 'reroll_from',
                   'siphon_fizzle', 'cooldown_fizzle', 'siphon_extra', 'siphon_extra_relic', 'siphon_pick',
                   'transfer_src', 'transfer_src_amt', 'transfer_give', 'transfer_recv', 'transfer_fanout',
                   'transfer_bonus', 'transfer_ally', 'transfer_ally_amt',
                   'reroll_src', 'reroll_options', 'reroll_opt_src', 'reroll_skip', 'reroll_ally', 'potion_reroll_src',
                   'relic_upgrade', 'relic_upgrade_src', 'slot_upgrade_src')
GROUP BY t.prefix, t.item
ORDER BY t.prefix, CASE WHEN t.prefix LIKE '%_fight' THEN CAST(t.item AS INTEGER) END, total DESC;
