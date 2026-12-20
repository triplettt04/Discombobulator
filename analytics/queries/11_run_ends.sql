-- How every run ended, by game mode, Ascension, act and floor: won, lost or abandoned. Feeds Win rate's neighbours in
-- Runs & fights: the survival curve (every row), Run ends' losses (killed_by: the encounter that killed the party) and
-- abandons (last_room and last_type: the room the run was left in). Every mode, so modes can be shown side by side.
SELECT r.game_mode, r.ascension, json_extract(r.payload, '$.acts_reached') AS act, r.floor, r.victory, r.abandoned,
       CASE WHEN r.victory = 0 AND r.abandoned = 0 THEN r.killed_by END AS killed_by,
       CASE WHEN r.abandoned = 1 THEN (SELECT json_extract(f.floor_json, '$.room') FROM v_floors f
                                       WHERE f.run_id = r.id AND f.floor_no = r.floor) END AS last_room,
       CASE WHEN r.abandoned = 1 THEN (SELECT f.type FROM v_floors f WHERE f.run_id = r.id AND f.floor_no = r.floor) END AS last_type,
       count(*) AS runs
FROM clean_runs r
GROUP BY r.game_mode, r.ascension, act, r.floor, r.victory, r.abandoned, killed_by, last_room, last_type
ORDER BY r.game_mode, r.ascension, r.floor;
