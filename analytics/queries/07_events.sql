-- Event options: how often each is picked, by how many runs, and how many of those runs won.
SELECT e.event, e.option, count(*) AS picks, count(DISTINCT e.run_id) AS runs,
       count(DISTINCT CASE WHEN r.victory = 1 THEN e.run_id END) AS wins, sum(e.act) AS sum_act
FROM v_event_choices e JOIN standard_runs r ON r.id = e.run_id
GROUP BY e.event, e.option
ORDER BY e.event, picks DESC;
