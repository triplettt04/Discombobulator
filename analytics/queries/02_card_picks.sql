-- Card rewards: how often each card is offered and picked, and how many runs ending with it in the deck won, with the
-- floors those runs reached added up.
WITH offered AS (
  SELECT c.item AS card, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'card'
  GROUP BY c.item
),
in_deck AS (
  SELECT d.card, count(*) AS runs_with, coalesce(sum(r.victory), 0) AS wins_with, coalesce(sum(r.floor), 0) AS floor_with
  FROM (SELECT DISTINCT card, run_id FROM v_deck) d JOIN standard_runs r ON r.id = d.run_id
  GROUP BY d.card
)
SELECT o.card, o.offered, o.picked, coalesce(d.runs_with, 0) AS runs_with, coalesce(d.wins_with, 0) AS wins_with,
       coalesce(d.floor_with, 0) AS floor_with
FROM offered o LEFT JOIN in_deck d ON d.card = o.card
ORDER BY o.offered DESC;
