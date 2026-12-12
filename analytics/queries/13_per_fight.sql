-- Per fight: how many Siphons, Rerolls and Transfers each fight had, and how much was transferred, by act.
-- Every fight is counted, including ones with none of these (they count as 0).
WITH fights AS (
  SELECT f.run_id, f.floor_no, f.act, f.room
  FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
  WHERE f.turns IS NOT NULL
), per_fight AS (
  SELECT x.run_id, x.floor_no, x.act, x.room,
         coalesce(sum(CASE WHEN t.prefix = 'siphon' THEN t.n END), 0) AS siphons,
         coalesce(sum(CASE WHEN t.prefix = 'reroll' AND t.item IN ('random', 'chosen') THEN t.n END), 0) AS rerolls,
         coalesce(sum(CASE WHEN t.prefix = 'transfer' THEN t.n END), 0) AS transfers,
         coalesce(sum(CASE WHEN t.prefix = 'transfer_amt' THEN t.n END), 0) AS transferred,
         coalesce(sum(CASE WHEN t.prefix = 'play' THEN t.n END), 0) AS mod_card_plays
  FROM fights x LEFT JOIN v_floor_tally t ON t.run_id = x.run_id AND t.floor_no = x.floor_no
  GROUP BY x.run_id, x.floor_no
)
SELECT act, count(*) AS fights,
       round(avg(siphons), 2) AS avg_siphons, max(siphons) AS max_siphons,
       round(avg(rerolls), 2) AS avg_rerolls, max(rerolls) AS max_rerolls,
       round(avg(transfers), 2) AS avg_transfers, round(avg(transferred), 1) AS avg_transferred,
       round(avg(mod_card_plays), 2) AS avg_mod_card_plays
FROM per_fight
GROUP BY act
ORDER BY act;
