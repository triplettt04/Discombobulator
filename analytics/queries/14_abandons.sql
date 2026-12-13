-- Abandoned runs: where they were abandoned by game mode and Ascension
SELECT r.game_mode, r.ascension, json_extract(r.payload, '$.acts_reached') AS act, r.floor,
       json_extract(f.floor_json, '$.room') AS last_room, f.type AS last_type, count(*) AS abandons
FROM clean_runs r
LEFT JOIN v_floors f ON f.run_id = r.id AND f.floor_no = r.floor
WHERE r.abandoned = 1
GROUP BY r.game_mode, r.ascension, act, r.floor, last_room, last_type
ORDER BY r.game_mode, abandons DESC;
