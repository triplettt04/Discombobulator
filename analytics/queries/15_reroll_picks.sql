-- Chosen Rerolls: how often each card (or, for potion Rerolls, potion) is offered and picked when a Reroll lets the
-- player choose, and the runs that were offered it, split into the ones that picked it (runs_picked) and the ones that
-- never did (runs_skipped), with the wins and floors reached of each. kind is 'card' or 'potion'.
WITH per_run AS (
  SELECT CASE WHEN t.prefix LIKE 'potion_%' THEN 'potion' ELSE 'card' END AS kind, t.item AS card, t.run_id,
         coalesce(sum(CASE WHEN t.prefix IN ('reroll_offer', 'potion_reroll_offer') THEN t.n END), 0) AS offered,
         coalesce(sum(CASE WHEN t.prefix IN ('reroll_pick', 'potion_reroll_pick') THEN t.n END), 0) AS picked
  FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
  WHERE t.prefix IN ('reroll_offer', 'reroll_pick', 'potion_reroll_offer', 'potion_reroll_pick')
  GROUP BY 1, 2, 3
)
SELECT p.kind, p.card, sum(p.offered) AS offered, sum(p.picked) AS picked,
       sum(p.picked > 0) AS runs_picked, coalesce(sum(CASE WHEN p.picked > 0 THEN r.victory END), 0) AS wins_picked,
       coalesce(sum(CASE WHEN p.picked > 0 THEN r.floor END), 0) AS floor_picked,
       sum(p.offered > 0 AND p.picked = 0) AS runs_skipped,
       coalesce(sum(CASE WHEN p.offered > 0 AND p.picked = 0 THEN r.victory END), 0) AS wins_skipped,
       coalesce(sum(CASE WHEN p.offered > 0 AND p.picked = 0 THEN r.floor END), 0) AS floor_skipped
FROM per_run p JOIN standard_runs r ON r.id = p.run_id
GROUP BY p.kind, p.card
HAVING sum(p.offered) > 0
ORDER BY offered DESC;
