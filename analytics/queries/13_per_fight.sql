-- Per fight, by act: totals of Siphons, Rerolls, Transfers, amount transferred, Cooldown reductions and increases (count
-- and amount) and card plays over every
-- fight in Standard and Daily runs (fights with none count as 0), and the most in one fight.
WITH fights AS (
  SELECT f.run_id, f.floor_no, f.act
  FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
  WHERE f.turns IS NOT NULL
), per_fight AS (
  SELECT x.act,
         coalesce(sum(CASE WHEN t.prefix = 'siphon' THEN t.n END), 0) AS siphons,
         coalesce(sum(CASE WHEN t.prefix = 'reroll' AND t.item IN ('random', 'chosen', 'forced') THEN t.n END), 0) AS rerolls,
         coalesce(sum(CASE WHEN t.prefix = 'transfer' THEN t.n END), 0) AS transfers,
         coalesce(sum(CASE WHEN t.prefix = 'transfer_amt' THEN t.n END), 0) AS transferred,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cooldown_cuts,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cut_amt,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS cooldown_raises,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS raise_amt,
         coalesce(sum(CASE WHEN t.prefix = 'play' AND t.item LIKE 'DISCOMBOBULATOR-%' THEN t.n END), 0) AS mod_card_plays,
         coalesce(sum(CASE WHEN t.prefix = 'play' THEN t.n END), 0) AS card_plays
  FROM fights x LEFT JOIN v_floor_tally t ON t.run_id = x.run_id AND t.floor_no = x.floor_no
  GROUP BY x.run_id, x.floor_no
)
SELECT act, count(*) AS fights, sum(siphons) AS siphons, max(siphons) AS max_siphons, sum(rerolls) AS rerolls,
       max(rerolls) AS max_rerolls, sum(transfers) AS transfers, sum(transferred) AS transferred,
       sum(cooldown_cuts) AS cooldown_cuts, sum(cut_amt) AS cut_amt, sum(cooldown_raises) AS cooldown_raises,
       sum(raise_amt) AS raise_amt, sum(mod_card_plays) AS mod_card_plays, sum(card_plays) AS card_plays
FROM per_fight
GROUP BY act
ORDER BY act;
