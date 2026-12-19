-- Herbs and Mushrooms, in Standard and Daily runs (like 13_per_fight). Every key is listed in ModAnalytics.Keys. Rows:
--   act 1-4, prefix 'fights': the act's fights (fights = total = that count).
--   act 1-4, prefix 'mushroom_…' or 'herb_…': the counter over the act's fights. fights: fights that had it; runs: runs
--     that had it in that act; total: its sum.
--   act 0: the same counters over whole runs, plus The Mycologist's offers (myco_offer, item 'prune:<power>' or
--     'cultivate:<power>') and picks (event_pick, item '<event>:prune:<power>'). runs: runs that had it; wins: of those, won.
-- Items: _apply and _apply_amt are '<target>'; _effect and _effect_amt are '<target>:<power>' (target self, ally or
-- enemy, seen from whoever applied it); _trigger is 'turn_start' or the card or potion; _turn is how many stacks
-- triggered on one turn start (counted per turn start); _turn_no is the turn of the fight (10 is 10 or later).
WITH fights AS (
  SELECT f.run_id, f.floor_no, f.act
  FROM v_floors f JOIN standard_runs r ON r.id = f.run_id
  WHERE f.turns IS NOT NULL
)
SELECT act, 'fights' AS prefix, '' AS item, count(*) AS fights, 0 AS runs, 0 AS wins, count(*) AS total
FROM fights
GROUP BY act
UNION ALL
SELECT x.act, t.prefix, t.item, count(*) AS fights, count(DISTINCT x.run_id) AS runs, 0 AS wins, sum(t.n) AS total
FROM fights x JOIN v_floor_tally t ON t.run_id = x.run_id AND t.floor_no = x.floor_no
WHERE t.prefix LIKE 'mushroom\_%' ESCAPE '\' OR t.prefix LIKE 'herb\_%' ESCAPE '\'
GROUP BY x.act, t.prefix, t.item
UNION ALL
SELECT 0 AS act, t.prefix, t.item, 0 AS fights, count(DISTINCT t.run_id) AS runs,
       count(DISTINCT CASE WHEN r.victory = 1 THEN t.run_id END) AS wins, sum(t.n) AS total
FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
WHERE t.prefix LIKE 'mushroom\_%' ESCAPE '\' OR t.prefix LIKE 'herb\_%' ESCAPE '\' OR t.prefix = 'myco_offer'
   OR (t.prefix = 'event_pick' AND t.item LIKE '%MYCOLOGIST:%')
GROUP BY t.prefix, t.item
ORDER BY 1, 2, 3;
