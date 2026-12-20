-- Counts in one fight, by act: for each measure, how many fights in that act had each exact value (fights with none
-- count as 0), over every fight in Standard and Daily runs. The page adds the acts up for histograms, and reads each
-- act's total (value times fights), most in one fight (largest value) and fights (any one measure's fights) from it.
-- Measures:
--   siphons, rerolls (random, chosen and forced): how many in the fight
--   transfers / transferred: how many Transfers, and the amount moved
--   cuts / cut_amt, raises / raise_amt: how many Cooldown reductions and increases, and by how much
--   card_plays: every card played; mod_card_plays: of those, the Discombobulator's own cards
--   mushroom_apps / mushroom_stacks / mushroom_triggered (and herb_...): how many times Mushroom was applied, the
--   stacks applied, and the stacks triggered (one effect each)
WITH fights AS (
  SELECT f.run_id, f.floor_no, f.act
  FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
  WHERE f.turns IS NOT NULL
), per AS (
  SELECT x.act,
         coalesce(sum(CASE WHEN t.prefix = 'siphon' THEN t.n END), 0) AS siphons,
         coalesce(sum(CASE WHEN t.prefix = 'reroll' AND t.item IN ('random', 'chosen', 'forced') THEN t.n END), 0) AS rerolls,
         coalesce(sum(CASE WHEN t.prefix = 'transfer' THEN t.n END), 0) AS transfers,
         coalesce(sum(CASE WHEN t.prefix = 'transfer_amt' THEN t.n END), 0) AS transferred,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cuts,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cut_amt,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS raises,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS raise_amt,
         coalesce(sum(CASE WHEN t.prefix = 'play' THEN t.n END), 0) AS card_plays,
         coalesce(sum(CASE WHEN t.prefix = 'play' AND t.item LIKE 'DISCOMBOBULATOR-%' THEN t.n END), 0) AS mod_card_plays,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_apply' THEN t.n END), 0) AS mushroom_apps,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_apply_amt' THEN t.n END), 0) AS mushroom_stacks,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_trigger' THEN t.n END), 0) AS mushroom_triggered,
         coalesce(sum(CASE WHEN t.prefix = 'herb_apply' THEN t.n END), 0) AS herb_apps,
         coalesce(sum(CASE WHEN t.prefix = 'herb_apply_amt' THEN t.n END), 0) AS herb_stacks,
         coalesce(sum(CASE WHEN t.prefix = 'herb_trigger' THEN t.n END), 0) AS herb_triggered
  FROM fights x LEFT JOIN v_floor_tally t ON t.run_id = x.run_id AND t.floor_no = x.floor_no
  GROUP BY x.run_id, x.floor_no
)
-- One row per measure and fight, from a list rather than a UNION of SELECTs (D1 caps compound SELECTs)
SELECT p.act, m.value AS measure,
       CASE m.value WHEN 'siphons' THEN p.siphons WHEN 'rerolls' THEN p.rerolls
                    WHEN 'transfers' THEN p.transfers WHEN 'transferred' THEN p.transferred WHEN 'cuts' THEN p.cuts
                    WHEN 'cut_amt' THEN p.cut_amt WHEN 'raises' THEN p.raises WHEN 'raise_amt' THEN p.raise_amt
                    WHEN 'card_plays' THEN p.card_plays WHEN 'mod_card_plays' THEN p.mod_card_plays
                    WHEN 'mushroom_apps' THEN p.mushroom_apps WHEN 'mushroom_stacks' THEN p.mushroom_stacks
                    WHEN 'mushroom_triggered' THEN p.mushroom_triggered WHEN 'herb_apps' THEN p.herb_apps
                    WHEN 'herb_stacks' THEN p.herb_stacks ELSE p.herb_triggered END AS value,
       count(*) AS fights
FROM per p, json_each('["siphons","rerolls","transfers","transferred","cuts","cut_amt","raises","raise_amt","card_plays","mod_card_plays","mushroom_apps","mushroom_stacks","mushroom_triggered","herb_apps","herb_stacks","herb_triggered"]') m
GROUP BY 1, 2, 3
ORDER BY 1, 2, 3;
