-- Fights: average damage taken and turns, by encounter
SELECT f.act, f.room AS encounter, f.room_type, count(*) AS fights,
       round(avg(f.dmg), 1) AS avg_dmg, round(avg(f.turns), 1) AS avg_turns
FROM v_floors f JOIN clean_runs r ON r.id = f.run_id
WHERE f.turns IS NOT NULL
GROUP BY f.act, f.room, f.room_type
ORDER BY f.act, avg_dmg DESC;
