-- Transfers and Cooldown changes in one fight: for each measure, how many fights had each exact value (fights with none
-- count as 0). transfers / transferred: how many Transfers and the amount moved; cuts / cut_amt and raises / raise_amt:
-- how many Cooldown reductions and increases and by how much; mushroom_apps / mushroom_stacks / mushroom_triggered (and
-- herb_…): how many times Mushroom was applied, the stacks applied, and the stacks triggered (one effect each). Standard
-- and Daily runs only.
WITH fights AS (
  SELECT f.run_id, f.floor_no
  FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
  WHERE f.turns IS NOT NULL
), per AS (
  SELECT x.run_id, x.floor_no,
         coalesce(sum(CASE WHEN t.prefix = 'transfer' THEN t.n END), 0) AS transfers,
         coalesce(sum(CASE WHEN t.prefix = 'transfer_amt' THEN t.n END), 0) AS transferred,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cuts,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'cut_%' THEN t.n END), 0) AS cut_amt,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS raises,
         coalesce(sum(CASE WHEN t.prefix = 'cooldown_amt' AND t.item LIKE 'raise_%' THEN t.n END), 0) AS raise_amt,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_apply' THEN t.n END), 0) AS mushroom_apps,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_apply_amt' THEN t.n END), 0) AS mushroom_stacks,
         coalesce(sum(CASE WHEN t.prefix = 'mushroom_trigger' THEN t.n END), 0) AS mushroom_triggered,
         coalesce(sum(CASE WHEN t.prefix = 'herb_apply' THEN t.n END), 0) AS herb_apps,
         coalesce(sum(CASE WHEN t.prefix = 'herb_apply_amt' THEN t.n END), 0) AS herb_stacks,
         coalesce(sum(CASE WHEN t.prefix = 'herb_trigger' THEN t.n END), 0) AS herb_triggered
  FROM fights x LEFT JOIN v_floor_tally t ON t.run_id = x.run_id AND t.floor_no = x.floor_no
  GROUP BY x.run_id, x.floor_no
)
-- One row per measure and fight, from a list rather than a UNION of twelve SELECTs (D1 caps compound SELECTs)
SELECT m.value AS measure,
       CASE m.value WHEN 'transfers' THEN p.transfers WHEN 'transferred' THEN p.transferred WHEN 'cuts' THEN p.cuts
                    WHEN 'cut_amt' THEN p.cut_amt WHEN 'raises' THEN p.raises WHEN 'raise_amt' THEN p.raise_amt
                    WHEN 'mushroom_apps' THEN p.mushroom_apps WHEN 'mushroom_stacks' THEN p.mushroom_stacks
                    WHEN 'mushroom_triggered' THEN p.mushroom_triggered WHEN 'herb_apps' THEN p.herb_apps
                    WHEN 'herb_stacks' THEN p.herb_stacks ELSE p.herb_triggered END AS value,
       count(*) AS fights
FROM per p, json_each('["transfers","transferred","cuts","cut_amt","raises","raise_amt","mushroom_apps","mushroom_stacks","mushroom_triggered","herb_apps","herb_stacks","herb_triggered"]') m
GROUP BY 1, 2
ORDER BY 1, 2;
