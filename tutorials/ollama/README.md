# Ollama: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Run large language models on your own computer with Ollama, in three levels. 101 installs Ollama, chats in the terminal, calls the REST API and builds a small Python assistant. 201 covers Modelfiles, choosing models, structured output, calling Ollama from C# and TypeScript, embeddings and pgvector. 301 covers RAG with citations and evaluation, tool calling, guardrails, serving, security and a RAG service. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** All 25 lessons (8 in 101, 9 in 201, 8 in 301) say `verified: not yet run`. They were prepared from the official documentation by reading the code; nothing was executed yet and no model output is claimed. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** what a local LLM is, install and check Ollama, pull and chat, the REST API, a Python chat client, prompting and JSON output, embeddings and a tiny semantic search, an assistant with conversation memory.
- **201:** Modelfile in depth, comparing models (size, quantisation, context), structured output and validation, C# and TypeScript clients with streaming, the OpenAI-compatible endpoint, embeddings in depth, vector search with pgvector, a semantic search CLI.
- **301:** RAG architecture, a pipeline with citations, evaluation (hit rate, MRR), tool calling, guardrails and privacy, serving and scaling, security and deployment, a RAG service over the Tasks and Teams docs.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing for lessons 01 to 04, which need no coding. Lessons 05 to 08 use Python, so [Python 101](../python/README.md) first helps |
| 201 | Run models and call the REST API, write Python (everything in 101); lessons 04 and 05 use C# and TypeScript, so [C#](../csharp/README.md) and [Web](../web/README.md) help there; Docker helps for lesson 08 |
| 301 | Know Modelfiles, structured output, embeddings and pgvector (everything in 201); Docker is used for Postgres and nginx |

## Levels and lessons

### 101 Zero to Hero (8 lessons, about 8 to 9 h plus downloads)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. What a local LLM is](101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md) | 30 min |
| 1 | [02. Install and check Ollama on your OS](101-zero-to-hero/phase-1-first-steps/02-install-and-check.md) | 60-75 min |
| 1 | [03. Pull and chat with a model in the terminal](101-zero-to-hero/phase-1-first-steps/03-pull-and-chat.md) | 40-50 min plus download |
| 1 | [04. Talking to the REST API with curl and PowerShell](101-zero-to-hero/phase-1-first-steps/04-rest-api.md) | 55-65 min |
| 2 | [05. Python: a chat client with the standard library](101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md) | 60-75 min |
| 2 | [06. Prompting basics: roles, examples and structured JSON](101-zero-to-hero/phase-2-building-with-ollama/06-prompting-basics.md) | 65-80 min |
| 2 | [07. Embeddings and a tiny semantic search](101-zero-to-hero/phase-2-building-with-ollama/07-embeddings-search.md) | 70-85 min plus download |
| 2 | [08. Project: a command-line assistant with conversation memory](101-zero-to-hero/phase-2-building-with-ollama/08-conversation-assistant.md) | 80-100 min (two sittings) |

### 201 Hero to Super Hero (9 lessons, about 12.5 to 16 h plus downloads)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Modelfile in depth: parameters, system prompt and template](201-hero-to-super-hero/phase-1-customising/01-modelfile-in-depth.md) | 70-90 min |
| 1 | [02. Choosing and comparing models: size, quantisation, context length](201-hero-to-super-hero/phase-1-customising/02-choosing-and-comparing-models.md) | 80-100 min |
| 1 | [03. Structured output with JSON schema, and validating it anyway](201-hero-to-super-hero/phase-1-customising/03-structured-output-and-validation.md) | 75-95 min |
| 2 | [04. Calling Ollama from C#: HttpClient and streaming](201-hero-to-super-hero/phase-2-integrating/04-calling-ollama-from-csharp.md) | 80-100 min |
| 2 | [05. Calling Ollama from TypeScript: fetch and streaming NDJSON](201-hero-to-super-hero/phase-2-integrating/05-calling-ollama-from-typescript.md) | 80-100 min |
| 2 | [06. The OpenAI-compatible endpoint, and when to use it](201-hero-to-super-hero/phase-2-integrating/06-openai-compatible-endpoint.md) | 70-90 min |
| 3 | [07. Embeddings in depth: similarity, normalisation and chunk size](201-hero-to-super-hero/phase-3-embeddings/07-embeddings-in-depth.md) | 85-105 min |
| 3 | [08. Vector search with Postgres and pgvector](201-hero-to-super-hero/phase-3-embeddings/08-vector-search-with-pgvector.md) | 90-120 min (two sittings) |
| 3 | [09. Project: a local semantic search CLI](201-hero-to-super-hero/phase-3-embeddings/09-project-semantic-search-cli.md) | 120-150 min (two sittings) |

### 301 Super Hero to Legendary (8 lessons, about 14 to 18 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. RAG architecture: ingest, chunk, embed, retrieve, generate, and how each stage fails](301-super-hero-to-legendary/phase-1-rag/01-rag-architecture.md) | 80-100 min |
| 1 | [02. Building the RAG pipeline with citations](301-super-hero-to-legendary/phase-1-rag/02-pipeline-with-citations.md) | 100-130 min (two sittings) |
| 1 | [03. Evaluating RAG: golden questions, hit rate, MRR and answer checks](301-super-hero-to-legendary/phase-1-rag/03-evaluation.md) | 100-130 min (two sittings) |
| 2 | [04. Tool calling with Ollama: schemas, the loop, and safe tool design](301-super-hero-to-legendary/phase-2-agents-and-tools/04-tool-calling.md) | 90-120 min |
| 2 | [05. Guardrails: prompt injection, output validation, privacy and logging policy](301-super-hero-to-legendary/phase-2-agents-and-tools/05-guardrails-and-privacy.md) | 90-120 min |
| 3 | [06. Serving and scaling a local model service](301-super-hero-to-legendary/phase-3-operating/06-serving-and-scaling.md) | 100-130 min (two sittings) |
| 3 | [07. Security and deployment: loopback, a reverse proxy with auth and rate limits](301-super-hero-to-legendary/phase-3-operating/07-security-and-deployment.md) | 100-130 min (two sittings) |
| 3 | [08. Capstone: a RAG service over the Tasks and Teams docs](301-super-hero-to-legendary/phase-3-operating/08-capstone-rag-service.md) | 180-240 min (three sittings) |

Times are first-timer estimates from the lesson front matter, without model downloads; 301 times include your own measurements.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `ollama-<level>-phase-<n>-<slug>.zip`, and one per level: `ollama-101-all.zip`, `ollama-201-all.zip`, `ollama-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/ollama/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- Ollama is installed **natively** on Windows, macOS or Linux, never in Docker (lesson 101/02). CPU-only is valid; no claim is made that every GPU is supported.
- Models: `llama3.2:1b` (about 1.3 GB, [library page](https://ollama.com/library/llama3.2)) and `nomic-embed-text:v1.5` (about 274 MB, [library page](https://ollama.com/library/nomic-embed-text)). 201 also uses `llama3.2:3b` (2.0 GB) and the 808 MB `llama3.2:1b-instruct-q4_K_M`; 301 uses `llama3.2:3b` for tool calling.
- 201 and 301 run Postgres with pgvector (and 301 nginx) in temporary Docker containers; the [Docker 101 install lesson](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) covers Docker.

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

Terms are defined in the [glossary](GLOSSARY.md).
