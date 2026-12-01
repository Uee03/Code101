# Learning path: AI with Ollama (local models)

Goal: run a language model on your own computer, call it from code, search documents with embeddings, then build a retrieval-augmented generation (RAG) service with citations, tests and guardrails. Everything runs locally; no cloud account is needed. Tick each box as you finish.

Time (first-timer estimate, summed from the front-matter times of the lessons): 25 lessons, about 34 to 44 hours (101: 7 h 40 min to 9 h 20 min, 201: 12 h 30 min to 15 h 50 min, 301: 14 h to 18 h 20 min). Model downloads are extra and depend on your connection. The practice capstone P06 is a separate 8-week sprint.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). Set up your machine with [SETUP](../SETUP.md); Ollama runs natively, not in Docker, and listens on port 11434.

## Step 0: Recommended before you start

Nothing here is required, but the later lessons use these. Ollama 101 lesson 05 uses Python, Ollama 201 lessons 04 and 05 use C# and TypeScript, and Ollama 201 lesson 08 uses Postgres with pgvector.

- Python 101: [01 Hello, Python](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) and the rest of the track (see the [backend path](backend.md)).
- Docker 101 and Databases 101, for the pgvector lessons: [Docker 101 lesson 01](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md), [Databases 101 lesson 01](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md). See the [data and DevOps path](data-and-devops.md).

## Step 1: Ollama 101

- [ ] [01 What a local LLM is](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md)
- [ ] [02 Install and check Ollama on your OS](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/02-install-and-check.md)
- [ ] [03 Pull and chat with a model in the terminal](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/03-pull-and-chat.md)
- [ ] [04 Talking to the REST API with curl and PowerShell](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/04-rest-api.md)
- [ ] [05 Python: a chat client with the standard library](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md)
- [ ] [06 Prompting basics: roles, examples and structured JSON](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/06-prompting-basics.md)
- [ ] [07 Embeddings and a tiny semantic search](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/07-embeddings-search.md)
- [ ] [08 Project: a command-line assistant with conversation memory](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/08-conversation-assistant.md)

## Step 2: Ollama 201

- [ ] [01 Modelfile in depth: parameters, system prompt and template](../../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/01-modelfile-in-depth.md)
- [ ] [02 Choosing and comparing models: size, quantisation, context length](../../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/02-choosing-and-comparing-models.md)
- [ ] [03 Structured output with JSON schema, and validating it anyway](../../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/03-structured-output-and-validation.md)
- [ ] [04 Calling Ollama from C#: HttpClient and streaming](../../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/04-calling-ollama-from-csharp.md)
- [ ] [05 Calling Ollama from TypeScript: fetch and streaming NDJSON](../../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/05-calling-ollama-from-typescript.md)
- [ ] [06 The OpenAI-compatible endpoint, and when to use it](../../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/06-openai-compatible-endpoint.md)
- [ ] [07 Embeddings in depth: similarity, normalisation and chunk size](../../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/07-embeddings-in-depth.md)
- [ ] [08 Vector search with Postgres and pgvector](../../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/08-vector-search-with-pgvector.md)
- [ ] [09 Project: a local semantic search CLI](../../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/09-project-semantic-search-cli.md)

## Step 3: Ollama 301

- [ ] [01 RAG architecture: ingest, chunk, embed, retrieve, generate, and how each stage fails](../../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/01-rag-architecture.md)
- [ ] [02 Building the RAG pipeline with citations](../../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/02-pipeline-with-citations.md)
- [ ] [03 Evaluating RAG: golden questions, hit rate, MRR and answer checks](../../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/03-evaluation.md)
- [ ] [04 Tool calling with Ollama: schemas, the loop, and safe tool design](../../tutorials/ollama/301-super-hero-to-legendary/phase-2-agents-and-tools/04-tool-calling.md)
- [ ] [05 Guardrails: prompt injection, output validation, privacy and logging policy](../../tutorials/ollama/301-super-hero-to-legendary/phase-2-agents-and-tools/05-guardrails-and-privacy.md)
- [ ] [06 Serving and scaling a local model service](../../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/06-serving-and-scaling.md)
- [ ] [07 Security and deployment: loopback, a reverse proxy with auth and rate limits](../../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/07-security-and-deployment.md)
- [ ] [08 Capstone: a RAG service over the Tasks and Teams docs](../../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/08-capstone-rag-service.md)

## Step 4: Practice capstone P06

- [ ] [P06: Document search and question answering (local RAG with Ollama and pgvector)](../../capstones/_practice/P06-document-search-and-rag/TDD.md) (8 sprint weeks, about 10 to 12 hours per week). It is a design document with no source code: you build it yourself, using the lessons above as reference. See the [practice capstones](../../capstones/_practice/README.md) for how to use one.

## Optional side trips

- [Databases 301 lesson 09: pgvector and search](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/09-pgvector-and-search.md), the database side of vector search.
- [Design path](design.md): System Architecture and Design Patterns, for the design side of a service like this.
- [Ollama track README](../../tutorials/ollama/README.md) (the track's own notes).
