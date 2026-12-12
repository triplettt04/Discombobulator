-- Merchant services: uptake per shop visit and average price paid
WITH shops AS (
  SELECT count(*) AS visits FROM v_floors f JOIN clean_runs r ON r.id = f.run_id WHERE f.type = 'Shop'
)
SELECT t.item AS service,
       sum(CASE WHEN t.prefix = 'service' THEN t.n END) AS bought,
       round(100.0 * sum(CASE WHEN t.prefix = 'service' THEN t.n END) / (SELECT visits FROM shops), 1) AS pct_of_shop_visits,
       round(1.0 * sum(CASE WHEN t.prefix = 'service_gold' THEN t.n END)
             / nullif(sum(CASE WHEN t.prefix = 'service' THEN t.n END), 0), 0) AS avg_gold
FROM v_tally t JOIN clean_runs r ON r.id = t.run_id
WHERE t.prefix IN ('service', 'service_gold')
GROUP BY t.item
ORDER BY bought DESC;
