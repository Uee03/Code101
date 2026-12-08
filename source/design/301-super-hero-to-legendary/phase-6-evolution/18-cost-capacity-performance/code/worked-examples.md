# Worked examples from the TDDs

Each example uses only numbers stated in a design document, and says which. None is a measurement of a running system.

## Example A: the per-user ceiling of the platform
Source: platform TDD, rate limits: 100 requests per 60 seconds per user.
- Sustained ceiling per user: 100 / 60 requests per second, which is about 1.67 requests per second.
- For U users all at their limit at once, the ceiling is U x 1.67 requests per second. This is an upper bound for planning the worst case, not an estimate of real traffic. Real traffic needs the measured inputs a, r and k from the worksheet.

## Example B: orders in flight in P07
Source: P07 non-functional requirements N-01 (20 orders per second sustained) and N-02 (p95 end-to-end confirmation under 2 seconds).
- Little's law: L = lambda x W.
- If every order took the full 2 seconds, L = 20 x 2 = 40 orders in flight at once.
- The true mean is normally lower than the p95 target, so 40 is a planning ceiling, provided the mean is not larger than the p95 target. Check this with measured data.

## Example C: broker traffic for the P07 load run
Sources: P07 N-01 (20 orders per second for 300 seconds), the event table of section 7.3, the queue bindings of section 7.4 and the transition table of section 7.6.1.
- Orders in a 5-minute run: 20 x 300 = 6,000.
- Events published for one confirmed order: OrderPlaced 1, StockReserved 1, PaymentCaptured 1, ShipmentCreated 1, OrderConfirmed 1 and OrderStatusChanged 3 (pending to reserved, reserved to paid, paid to confirmed; the fourth timeline entry of AT-23 comes from OrderPlaced). That is 1 + 1 + 1 + 1 + 1 + 3 = 8.
- Events published per second: 20 x 8 = 160.
- Events published in the run: 6,000 x 8 = 48,000.
- Messages delivered per confirmed order, one copy for each queue bound to the event: OrderPlaced 2 (inventory, order-view), OrderStatusChanged 3 x 1 (order-view), OrderConfirmed 1 (fulfilment), StockReserved 2 (payments, orders), PaymentCaptured 2 (fulfilment, orders), ShipmentCreated 1 (orders). That is 2 + 3 + 1 + 2 + 2 + 1 = 11.
- Deliveries per second: 20 x 11 = 220. Deliveries in the run: 6,000 x 11 = 66,000.
- Failure paths, retries and replays add more. The figures are a lower bound for the happy path.

## Example D: the shape of a cost estimate (no prices)
- Compute: instances x hours x price per instance-hour.
- Storage: gigabytes x months x price per gigabyte-month, multiplied by copies.
- Transfer: gigabytes out x price per gigabyte.
- Observability: log and trace volume x price per unit. This is often forgotten and can be large.
- People: hours of operation and on-call time.
Fill every price from the provider's price page on a dated check, and record the date.
