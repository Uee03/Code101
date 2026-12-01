# Learning path: Data and DevOps (Databases and Docker)

Goal: design and run a PostgreSQL database, and package and ship software in containers. Databases and Docker go together: the Databases lessons run Postgres in Docker, so this path starts with Docker 101 and then alternates between the two tracks. Tick each box as you finish. Ollama (local AI) is an optional extra at the end.

Time (first-timer estimate, summed from the front-matter times of the lessons): 60 lessons, about 59 hours. Databases take about 33 hours (101: 6 h 10 min, 201: 10 h 15 min, 301: 16 h 30 min) and Docker about 26 hours (101: 5 h 45 min, 201: 5 h 50 min, 301: 14 h 5 min). You can stop after any step: each level is complete on its own.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). Set up your machine with [SETUP](../SETUP.md): this path needs Docker Desktop (with WSL 2 on Windows) and nothing else.

## Step 1: Docker 101

- [ ] [01 What is a container + install Docker](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)
- [ ] [02 Images and containers](../../tutorials/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers.md)
- [ ] [03 Your first Dockerfile](../../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md)
- [ ] [04 Data that survives](../../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md)
- [ ] [05 Environment variables and secrets](../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md)
- [ ] [06 Networks and Compose basics](../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md)
- [ ] [07 Healthchecks, logs and cleaning up](../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md)
- [ ] [08 Project: a two-service app](../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md)

## Step 2: Databases 101

- [ ] [01 What a database is](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md)
- [ ] [02 Connect with a tool](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md)
- [ ] [03 Tables and data types](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/03-tables-and-data-types.md)
- [ ] [04 Reading data](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/04-reading-data.md)
- [ ] [05 Changing data](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/05-changing-data.md)
- [ ] [06 Keys and relationships](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md)
- [ ] [07 Joining tables](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md)
- [ ] [08 Summaries](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/08-summaries.md)
- [ ] [09 Good design](../../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md)
- [ ] [10 Transactions](../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md)
- [ ] [11 Indexes and EXPLAIN](../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md)
- [ ] [12 Project: a library database](../../tutorials/databases/101-zero-to-hero/phase-3-designing/12-library-project.md)

## Step 3: Databases 201

- [ ] [01 Data modeling and normalization to 3NF](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/01-data-modeling-and-3nf.md)
- [ ] [02 Constraints, domains, enums and types done right](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md)
- [ ] [03 Migrations with plain SQL and a small runner](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md)
- [ ] [04 CTEs and recursive queries](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/04-ctes-and-recursive-queries.md)
- [ ] [05 Window functions](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/05-window-functions.md)
- [ ] [06 JSONB without abandoning a schema](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb.md)
- [ ] [07 Indexes in depth and reading EXPLAIN](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md)
- [ ] [08 Views and materialized views](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/08-views-and-materialized-views.md)
- [ ] [09 Functions and stored procedures](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md)
- [ ] [10 Triggers for updated_at and an audit trail](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md)
- [ ] [11 Roles, row-level security, backups and pooling](../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md)

## Step 4: Docker 201

- [ ] [01 Multi-stage builds](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md)
- [ ] [02 Build cache, BuildKit and .dockerignore tuning](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/02-build-cache-and-buildkit.md)
- [ ] [03 Non-root users, read-only filesystems, capabilities and hardening](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md)
- [ ] [04 Image scanning and supply-chain basics](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/04-scanning-and-supply-chain.md)
- [ ] [05 Compose profiles, overrides and extension fields](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/05-profiles-overrides-extensions.md)
- [ ] [06 Secrets and configs](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md)
- [ ] [07 Networking in depth and resource limits](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/07-networking-and-limits.md)
- [ ] [08 Dev containers and bind-mount dev loops](../../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/08-dev-containers.md)
- [ ] [09 CI builds with GitHub Actions and registries](../../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/09-ci-with-github-actions.md)
- [ ] [10 Backups, upgrades and cleanup](../../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/10-backups-and-upgrades.md)

## Step 5: Apply it (optional)

The platform capstone puts a real schema, stored functions and a Keycloak container to work:

- [ ] [02 The database and stored procedures](../../capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md) (75 min)

## Step 6: Databases 301

- [ ] [01 Query tuning as a method: pg_stat_statements, EXPLAIN (ANALYZE, BUFFERS) and anti-patterns](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/01-query-tuning-method.md)
- [ ] [02 Statistics, vacuum, autovacuum and bloat](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/02-statistics-vacuum-and-bloat.md)
- [ ] [03 Partitioning: range, list, hash, pruning and maintenance](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md)
- [ ] [04 Transactions, isolation levels and locking](../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md)
- [ ] [05 Connection pooling: PgBouncer concepts and pool sizing by reasoning](../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md)
- [ ] [06 Row-level security in depth: policies, performance rules and testing](../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md)
- [ ] [07 Multi-tenant designs: shared tables, schema per tenant, database per tenant](../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md)
- [ ] [08 Replication and high availability: streaming replication, failover and WAL/PITR backups](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/08-replication-and-high-availability.md)
- [ ] [09 pgvector and search: embeddings, ivfflat and hnsw indexes, full-text search](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/09-pgvector-and-search.md)
- [ ] [10 Other engines: SQL Server and SQLite differences, and a production readiness review](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/10-other-engines-and-readiness.md)

## Step 7: Docker 301

- [ ] [01 Threat model for containers and images](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/01-threat-model-for-containers.md)
- [ ] [02 Image provenance - SBOM, signing, digest pinning and base-image policy](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/02-image-provenance-sbom-and-signing.md)
- [ ] [03 Runtime hardening - seccomp, AppArmor, user namespaces, rootless Docker and read-only roots](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/03-runtime-hardening.md)
- [ ] [04 Registries and promotion pipelines - tags, digests, retention and private registries](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/04-registries-and-promotion-pipelines.md)
- [ ] [05 From Compose to Kubernetes - the mental model with every manifest in full](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/05-from-compose-to-kubernetes.md)
- [ ] [06 Helm, Kustomize and rollout strategies](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/06-helm-kustomize-and-rollouts.md)
- [ ] [07 Observability for containers - logs, metrics and traces with Prometheus, Grafana and an OpenTelemetry collector](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md)
- [ ] [08 Resource management, autoscaling concepts and cost](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/08-resources-autoscaling-and-cost.md)
- [ ] [09 Production readiness - runbooks, backup and restore drills, upgrades and a review](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/09-production-readiness.md)

## Step 8 (optional): Supabase, Postgres as a backend

Supabase builds an API, sign-in, storage and realtime on top of PostgreSQL. Do Databases 101 and 201 first (they are recommended, not required). It runs locally in Docker through the Supabase CLI; see [SETUP](../SETUP.md).

- [ ] [01 What is Supabase, and your first project](../../tutorials/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project.md)
- [ ] [02 Tables and the SQL editor](../../tutorials/supabase/101-zero-to-hero/phase-1-first-project/02-tables-and-the-sql-editor.md)
- [ ] [03 Querying with the Data API](../../tutorials/supabase/101-zero-to-hero/phase-1-first-project/03-querying-with-the-data-api.md)
- [ ] [04 Auth: sign up and sign in](../../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/04-auth-sign-up-and-sign-in.md)
- [ ] [05 Row Level Security basics](../../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/05-row-level-security-basics.md)
- [ ] [06 Storage buckets and policies](../../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/06-storage-buckets-and-policies.md)
- [ ] [07 Realtime basics](../../tutorials/supabase/101-zero-to-hero/phase-3-realtime-and-app/07-realtime-basics.md)
- [ ] [08 Project: a task app](../../tutorials/supabase/101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app.md)

- [ ] [01 Local development with the CLI](../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md)
- [ ] [02 Migrations and environments](../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments.md)
- [ ] [03 Database functions, triggers and RPC](../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/03-database-functions-triggers-and-rpc.md)
- [ ] [04 RLS design patterns and performance](../../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/04-rls-design-patterns-and-performance.md)
- [ ] [05 Testing RLS with pgTAP](../../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/05-testing-rls-with-pgtap.md)
- [ ] [06 Auth deep dive: JWT claims and hooks](../../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks.md)
- [ ] [07 Edge Functions](../../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/07-edge-functions.md)
- [ ] [08 Realtime: Presence and Broadcast](../../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/08-realtime-presence-and-broadcast.md)
- [ ] [09 Security and performance checklist](../../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/09-security-and-performance-checklist.md)
- [ ] [10 Project: multi-tenant task board](../../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/10-project-multi-tenant-task-board.md)

Then try the [Supabase capstone](../../capstones/backend-supabase/README.md).

## Step 9 (optional): Ollama, a local AI model

Ollama runs natively, not in Docker. The Docker and Databases tracks do not need it, but Databases 301 lesson 09 (pgvector) and Ollama 201 lesson 08 meet in vector search. Ollama 101 takes about 7 h 40 min to 9 h 20 min. For the whole Ollama track, see the [AI path](ai.md).

- [ ] [01 What a local LLM is](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md)
- [ ] [02 Install and check Ollama on your OS](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/02-install-and-check.md)
- [ ] [03 Pull and chat with a model in the terminal](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/03-pull-and-chat.md)
- [ ] [04 Talking to the REST API with curl and PowerShell](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/04-rest-api.md)
- [ ] [05 Python: a chat client with the standard library](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md)
- [ ] [06 Prompting basics: roles, examples and structured JSON](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/06-prompting-basics.md)
- [ ] [07 Embeddings and a tiny semantic search](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/07-embeddings-search.md)
- [ ] [08 Project: a command-line assistant with conversation memory](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/08-conversation-assistant.md)

## Where to go next

- [Backend path](backend.md): use a language to talk to the database you now know.
- [Identity path](identity.md): Keycloak and Authentik run as containers.
- [Design path](design.md): architecture decisions about data and deployment.
- Capstones: [capstones](../../capstones/README.md).
