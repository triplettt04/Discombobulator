-- Chosen Rerolls: how often each card (or, for potion Rerolls, potion) is offered and picked when a Reroll lets the
-- player choose, and runs that picked it (won, and the floors they reached). kind is 'card' or 'potion'.
SELECT CASE WHEN t.prefix LIKE 'potion_%' THEN 'potion' ELSE 'card' END AS kind,
       t.item AS card,
       coalesce(sum(CASE WHEN t.prefix IN ('reroll_offer', 'potion_reroll_offer') THEN t.n END), 0) AS offered,
       coalesce(sum(CASE WHEN t.prefix IN ('reroll_pick', 'potion_reroll_pick') THEN t.n END), 0) AS picked,
       count(DISTINCT CASE WHEN t.prefix IN ('reroll_pick', 'potion_reroll_pick') THEN t.run_id END) AS runs_picked,
       count(DISTINCT CASE WHEN t.prefix IN ('reroll_pick', 'potion_reroll_pick') AND r.victory = 1 THEN t.run_id END) AS wins_picked,
       coalesce(sum(CASE WHEN t.prefix IN ('reroll_pick', 'potion_reroll_pick') THEN r.floor END), 0) AS floor_picked
FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix IN ('reroll_offer', 'reroll_pick', 'potion_reroll_offer', 'potion_reroll_pick')
GROUP BY 1, t.item
HAVING offered > 0
ORDER BY offered DESC;
