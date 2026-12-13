-- Ancient options: how often each is offered and picked, and the win rate of runs that picked it
SELECT a.ancient, a.option, count(*) AS offered, sum(a.picked) AS picked,
       round(100.0 * sum(a.picked) / count(*), 1) AS pick_pct,
       round(100.0 * avg(CASE WHEN a.picked THEN r.victory END), 1) AS win_pct_picked,
       round(avg(a.act), 1) AS avg_act
FROM v_ancient_choices a JOIN standard_runs r ON r.id = a.run_id
GROUP BY a.ancient, a.option
ORDER BY a.ancient, pick_pct DESC;
