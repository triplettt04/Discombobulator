-- Card plays: among runs that played the card at least once, plays, wins and floors reached. fights is the whole-run
-- fight count of those runs added up (plays / fights: plays per fight in the runs that played it). Played against not
-- played: runs that ended with the card in the deck but never played it (runs_unplayed), with their wins and floors.
WITH played AS (
  SELECT t.item AS card, count(*) AS runs_played, coalesce(sum(r.victory), 0) AS wins_played, coalesce(sum(r.floor), 0) AS floor_played,
         sum(t.n) AS plays, sum(f.n) AS fights
  FROM v_tally t
  JOIN standard_runs r ON r.id = t.run_id
  JOIN v_tally f ON f.run_id = t.run_id AND f.tally_key = 'fights'
  WHERE t.prefix = 'play'
  GROUP BY t.item
),
play_runs AS (
  SELECT DISTINCT run_id, item AS card FROM v_tally WHERE prefix = 'play'
),
unplayed AS (
  SELECT d.card, count(*) AS runs_unplayed, coalesce(sum(r.victory), 0) AS wins_unplayed, coalesce(sum(r.floor), 0) AS floor_unplayed
  FROM (SELECT DISTINCT card, run_id FROM v_deck) d
  JOIN standard_runs r ON r.id = d.run_id
  LEFT JOIN play_runs p ON p.run_id = d.run_id AND p.card = d.card
  WHERE p.run_id IS NULL
  GROUP BY d.card
)
SELECT p.card, p.runs_played, p.wins_played, p.floor_played, p.plays, p.fights,
       coalesce(u.runs_unplayed, 0) AS runs_unplayed, coalesce(u.wins_unplayed, 0) AS wins_unplayed,
       coalesce(u.floor_unplayed, 0) AS floor_unplayed
FROM played p LEFT JOIN unplayed u ON u.card = p.card
ORDER BY p.plays DESC;
