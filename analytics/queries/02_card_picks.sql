-- Card rewards: how often each card is offered and picked, and how many runs ending with it in the deck won, with the
-- floors those runs reached added up. Picked against skipped: of the runs that were offered it, the ones that took it
-- at least once (runs_picked) and the ones that never did (runs_skipped), with the wins and floors of each.
WITH offered AS (
  SELECT c.item AS card, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'card'
  GROUP BY c.item
),
per_run AS (
  SELECT c.item AS card, c.run_id, max(coalesce(c.picked, 0)) AS took
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'card'
  GROUP BY c.item, c.run_id
),
split AS (
  SELECT p.card,
         sum(p.took) AS runs_picked, sum(p.took * r.victory) AS wins_picked, sum(p.took * r.floor) AS floor_picked,
         sum(1 - p.took) AS runs_skipped, sum((1 - p.took) * r.victory) AS wins_skipped, sum((1 - p.took) * r.floor) AS floor_skipped
  FROM per_run p JOIN standard_runs r ON r.id = p.run_id
  GROUP BY p.card
),
in_deck AS (
  SELECT d.card, count(*) AS runs_with, coalesce(sum(r.victory), 0) AS wins_with, coalesce(sum(r.floor), 0) AS floor_with
  FROM (SELECT DISTINCT card, run_id FROM v_deck) d JOIN standard_runs r ON r.id = d.run_id
  GROUP BY d.card
)
SELECT o.card, o.offered, o.picked, coalesce(d.runs_with, 0) AS runs_with, coalesce(d.wins_with, 0) AS wins_with,
       coalesce(d.floor_with, 0) AS floor_with,
       s.runs_picked, s.wins_picked, s.floor_picked, s.runs_skipped, s.wins_skipped, s.floor_skipped
FROM offered o LEFT JOIN in_deck d ON d.card = o.card JOIN split s ON s.card = o.card
ORDER BY o.offered DESC;
