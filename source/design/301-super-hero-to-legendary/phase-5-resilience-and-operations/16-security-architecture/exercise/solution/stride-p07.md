# STRIDE for P07

| Flow or element | Category | Threat | Mitigation in the design | Open question |
|---|---|---|---|---|
| A service publishes events to the broker | Spoofing and tampering | A rogue process publishes a forged PaymentCaptured event | Each service has its own broker user whose topic permissions allow only its own routing keys, and consumers validate every message against its schema | A leaked broker password still allows false content under that service's own keys: how would you detect it? |
| Payments calls the payment fake | Information disclosure | Card data or tokens leak through logs, events or traces | No card data in the system at all, as P07 requires; events and logs carry identifiers and amounts only; tokens are never logged; the fake accepts only a service token with its own audience | Is plain HTTP between services acceptable outside a laptop? |
| An operator replays dead-lettered messages | Repudiation and elevation of privilege | A replay changes orders and nobody can say who did it | Dead letters are read and replayed only through the broker's `admin` login, following the runbook; nothing replays automatically; a replayed message passes the inbox and natural keys, so it cannot apply twice | The `admin` login is shared and no replay record is kept: who may replay payment events, and where is it written down? |
