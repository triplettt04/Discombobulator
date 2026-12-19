-- Where lost runs ended: killing encounter by game mode, act and floor. Abandoned runs are left out (see 14_abandons)
SELECT game_mode, json_extract(payload, '$.acts_reached') AS act, floor, killed_by, count(*) AS losses
FROM clean_runs
WHERE victory = 0 AND abandoned = 0
GROUP BY game_mode, act, floor, killed_by
ORDER BY game_mode, losses DESC;
