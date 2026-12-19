-- The floor each run ended on, by game mode, Ascension and outcome. For the survival curve.
SELECT game_mode, ascension, floor, victory, abandoned, count(*) AS runs
FROM clean_runs
GROUP BY game_mode, ascension, floor, victory, abandoned
ORDER BY game_mode, ascension, floor;
