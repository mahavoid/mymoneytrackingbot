SELECT base_currency    AS BaseCurrency,
       target_currency  AS TargetCurrency,
       rate,
       fetched_at       AS FetchedAt
  FROM exchange_rate_cache
 WHERE base_currency   = @BaseCurrency
   AND target_currency = @TargetCurrency
 ORDER BY fetched_at DESC
 LIMIT 1;
