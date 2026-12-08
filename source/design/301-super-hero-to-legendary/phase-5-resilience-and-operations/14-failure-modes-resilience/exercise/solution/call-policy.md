# Call policy

| Call | Timeout basis | Retries (allowed? how?) | Circuit breaker | Fallback |
|---|---|---|---|---|
| Platform API reads one task from PostgreSQL | Measured p99 of a normal read with margin, shorter than the client's timeout | At most one retry for a read, only on a connection error | Not needed for a single database; a bounded pool protects it | Return 503 with Retry-After |
| P07 Payments asks the payment fake to charge an order | Measured latency of the provider's slowest normal answers | Yes, retries with backoff and jitter, safe because the call carries the payment id in its address, so a repeat returns the stored answer | Yes, to stop retry storms when the provider is failing | Leave the payment pending; the worker retries later, and Orders cancels the order when its deadline passes |
| P07 Fulfilment asks the courier fake to create a shipment | Longer than the payment call but bounded, from measured courier latency | Yes, safe because the call carries the shipment id in its address, with backoff between tries | Yes | Keep the shipment pending and tell Orders only when a final result exists; new orders are still accepted meanwhile |
