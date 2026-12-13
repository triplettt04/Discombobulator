-- Where runs end: killing encounter by game mode and act. Abandoned runs are left out (see 14_abandons)
SELECT r.game_mode, r.acts_reached AS act, r.killed_by, count(*) AS deaths,
       round(100.0 * count(*) / (SELECT count(*) FROM clean_runs c
                                 WHERE c.victory = 0 AND c.abandoned = 0 AND c.game_mode = r.game_mode), 1)
         AS pct_of_mode_deaths
FROM (SELECT *, json_extract(payload, '$.acts_reached') AS acts_reached FROM clean_runs) r
WHERE r.victory = 0 AND r.abandoned = 0
GROUP BY r.game_mode, r.acts_reached, r.killed_by
ORDER BY r.game_mode, deaths DESC;
