-- Runs by game mode, Ascension and party size. Sums only, so mod versions can be added together.
SELECT game_mode, ascension, num_players, count(*) AS runs, coalesce(sum(victory), 0) AS wins,
       coalesce(sum(abandoned), 0) AS abandoned, coalesce(sum(floor), 0) AS sum_floor
FROM clean_runs
GROUP BY game_mode, ascension, num_players
ORDER BY game_mode, ascension, num_players;
