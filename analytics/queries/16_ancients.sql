-- Ancient options: how often each is offered and picked, how many runs that picked it won, and the floors they reached.
SELECT a.ancient, a.option, count(*) AS offered, coalesce(sum(a.picked), 0) AS picked,
       coalesce(sum(CASE WHEN a.picked THEN r.victory END), 0) AS wins_picked,
       coalesce(sum(CASE WHEN a.picked THEN r.floor END), 0) AS floor_picked, sum(a.act) AS sum_act
FROM v_ancient_choices a JOIN standard_runs r ON r.id = a.run_id
GROUP BY a.ancient, a.option
ORDER BY a.ancient, picked DESC;
