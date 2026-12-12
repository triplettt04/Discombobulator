-- Mod cards: how often offered, picked when offered, and win rate of runs that ended with the card in the deck
WITH offered AS (
  SELECT c.item AS card, count(*) AS offered, sum(c.picked) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'card' AND c.item LIKE 'DISCOMBOBULATOR-%'
  GROUP BY c.item
),
in_deck AS (
  SELECT d.card, count(DISTINCT d.run_id) AS runs_with, avg(r.victory) AS win_rate
  FROM v_deck d JOIN standard_runs r ON r.id = d.run_id
  GROUP BY d.card
),
baseline AS (SELECT avg(victory) AS win_rate FROM standard_runs)
SELECT o.card, o.offered, o.picked, round(100.0 * o.picked / o.offered, 1) AS pick_pct,
       coalesce(d.runs_with, 0) AS runs_ending_with,
       round(100.0 * d.win_rate, 1) AS win_pct_with,
       round(100.0 * (d.win_rate - b.win_rate), 1) AS win_pct_vs_all
FROM offered o LEFT JOIN in_deck d ON d.card = o.card, baseline b
ORDER BY pick_pct DESC;
