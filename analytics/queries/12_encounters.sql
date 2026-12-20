-- Fights by encounter in Standard and Daily runs (like the damage and turns baselines): how many, damage taken and
-- turns in total, and how many ended a lost run.
SELECT f.act, f.room AS encounter, f.room_type, count(*) AS fights, sum(f.dmg) AS sum_dmg, sum(f.turns) AS sum_turns,
       sum(f.floor_no = r.floor AND r.victory = 0 AND r.abandoned = 0) AS losses
FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
WHERE f.turns IS NOT NULL
GROUP BY f.act, f.room, f.room_type
ORDER BY f.act, fights DESC;
