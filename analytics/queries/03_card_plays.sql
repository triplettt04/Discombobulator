-- Card plays: among runs that played the card at least once, plays, fights, wins and floors reached.
SELECT t.item AS card, count(*) AS runs_played, coalesce(sum(r.victory), 0) AS wins_played, coalesce(sum(r.floor), 0) AS floor_played,
       sum(t.n) AS plays, sum(f.n) AS fights
FROM v_tally t
JOIN standard_runs r ON r.id = t.run_id
JOIN v_tally f ON f.run_id = t.run_id AND f.tally_key = 'fights'
WHERE t.prefix = 'play'
GROUP BY t.item
ORDER BY plays DESC;
