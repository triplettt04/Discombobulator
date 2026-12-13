-- Chosen Rerolls: how often each card is offered and picked when a Reroll lets the player choose
SELECT t.item AS card, t.item LIKE 'DISCOMBOBULATOR-%' AS mod_card,
       sum(CASE WHEN t.prefix = 'reroll_offer' THEN t.n END) AS offered,
       coalesce(sum(CASE WHEN t.prefix = 'reroll_pick' THEN t.n END), 0) AS picked,
       round(100.0 * coalesce(sum(CASE WHEN t.prefix = 'reroll_pick' THEN t.n END), 0)
             / sum(CASE WHEN t.prefix = 'reroll_offer' THEN t.n END), 1) AS pick_pct
FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix IN ('reroll_offer', 'reroll_pick')
GROUP BY t.item
HAVING offered > 0
ORDER BY offered DESC;
