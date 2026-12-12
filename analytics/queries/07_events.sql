-- Events: how often each option is picked, and the win rate of runs that picked it
SELECT e.event, e.option, count(*) AS picks, count(DISTINCT e.run_id) AS runs,
       round(100.0 * avg(r.victory), 1) AS win_pct, round(avg(e.act), 1) AS avg_act
FROM v_event_choices e JOIN standard_runs r ON r.id = e.run_id
GROUP BY e.event, e.option
ORDER BY e.event, picks DESC;
