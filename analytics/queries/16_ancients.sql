-- Ancient options: how often each is offered and picked, and the runs that were offered it, split into the ones that
-- took it (runs_picked) and the ones that didn't (runs_skipped), with the wins and floors reached of each.
WITH per_run AS (
  SELECT a.ancient, a.option, a.run_id, count(*) AS offered, coalesce(sum(a.picked), 0) AS picked, sum(a.act) AS sum_act
  FROM v_ancient_choices a JOIN standard_runs r ON r.id = a.run_id
  GROUP BY a.ancient, a.option, a.run_id
)
SELECT p.ancient, p.option, sum(p.offered) AS offered, sum(p.picked) AS picked, sum(p.sum_act) AS sum_act,
       sum(p.picked > 0) AS runs_picked, coalesce(sum(CASE WHEN p.picked > 0 THEN r.victory END), 0) AS wins_picked,
       coalesce(sum(CASE WHEN p.picked > 0 THEN r.floor END), 0) AS floor_picked,
       sum(p.picked = 0) AS runs_skipped, coalesce(sum(CASE WHEN p.picked = 0 THEN r.victory END), 0) AS wins_skipped,
       coalesce(sum(CASE WHEN p.picked = 0 THEN r.floor END), 0) AS floor_skipped
FROM per_run p JOIN standard_runs r ON r.id = p.run_id
GROUP BY p.ancient, p.option
ORDER BY p.ancient, picked DESC;
