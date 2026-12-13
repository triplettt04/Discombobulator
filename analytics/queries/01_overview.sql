-- Runs and win rate by game mode, mod version and Ascension.
SELECT game_mode, mod_version, ascension, count(*) AS runs, sum(victory) AS wins,
       round(100.0 * avg(victory), 1) AS win_pct, sum(abandoned) AS abandoned,
       round(100.0 * avg(abandoned), 1) AS abandon_pct, round(avg(floor), 1) AS avg_floor,
       count(DISTINCT player_hash) AS players
FROM clean_runs
GROUP BY game_mode, mod_version, ascension
ORDER BY game_mode, mod_version DESC, ascension;
