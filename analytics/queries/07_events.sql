-- Event options: how often each is picked, by how many runs, how many of those runs won, and the floors they reached.
SELECT e.event, e.option, sum(e.picks) AS picks, count(*) AS runs, coalesce(sum(r.victory), 0) AS wins,
       coalesce(sum(r.floor), 0) AS floor, sum(e.sum_act) AS sum_act
FROM (SELECT event, option, run_id, count(*) AS picks, sum(act) AS sum_act
      FROM v_event_choices GROUP BY event, option, run_id) e
JOIN standard_runs r ON r.id = e.run_id
GROUP BY e.event, e.option
ORDER BY e.event, picks DESC;
