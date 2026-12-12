-- Mod cards: plays per run and per fight, among runs that played the card at least once
SELECT t.item AS card, count(*) AS runs_played, sum(t.n) AS plays,
       round(1.0 * sum(t.n) / count(*), 1) AS plays_per_run,
       round(1.0 * sum(t.n) / sum(f.n), 2) AS plays_per_fight
FROM v_tally t
JOIN clean_runs r ON r.id = t.run_id
JOIN v_tally f ON f.run_id = t.run_id AND f.tally_key = 'fights'
WHERE t.prefix = 'play'
GROUP BY t.item
ORDER BY plays_per_fight DESC;
