# Ollama cheat sheet

> **Written for:** Ollama on the author's Windows machine (client 0.40.17; check yours with `ollama --version` and `GET /api/version`). Models in the lessons: `llama3.2:1b` (about 1.3 GB, chat), `nomic-embed-text:v1.5` (about 274 MB, embeddings). Server: `http://127.0.0.1:11434`, loopback only. Official docs: [docs.ollama.com](https://docs.ollama.com/), [API reference](https://docs.ollama.com/api), [Modelfile](https://docs.ollama.com/modelfile), [FAQ](https://docs.ollama.com/faq), [model library](https://ollama.com/library).

## CLI

| I want to | Command |
|-----------|---------|
| Download a model | `ollama pull llama3.2:1b` |
| Chat in the terminal (`/bye` quits) | `ollama run llama3.2:1b` |
| List downloaded / loaded models | `ollama list` / `ollama ps` |
| Unload a model from memory | `ollama stop llama3.2:1b` |
| Delete a model | `ollama rm code101-study:local` |
| Show details / the Modelfile | `ollama show llama3.2:1b`, `ollama show --modelfile llama3.2:1b` |
| Build a local model | `ollama create code101-study:local -f Modelfile` |

`/bye` is typed inside the chat; shell commands go at the terminal prompt. On Windows and macOS `ollama list/ps/run` can start the app if no server answers.

## REST endpoints

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/version` | GET | Is the server up? Which version? |
| `/api/tags` | GET | Downloaded models |
| `/api/ps` | GET | Models loaded in memory |
| `/api/show` | POST | Details of one model |
| `/api/pull` | POST | Download a model (streams progress) |
| `/api/chat` | POST | Chat with `messages` |
| `/api/generate` | POST | One-shot completion with `prompt` |
| `/api/embed` | POST | Embeddings for `input` |
| `/api/create`, `/api/delete` | POST, DELETE | Create / remove a model |
| `/v1/chat/completions`, `/v1/embeddings`, `/v1/models` | POST/GET | OpenAI-compatible endpoints |

```powershell
curl.exe http://127.0.0.1:11434/api/version
```

```json
POST /api/chat
{
  "model": "llama3.2:1b",
  "messages": [{ "role": "user", "content": "Explain PKCE in one sentence." }],
  "stream": false,
  "options": { "num_ctx": 2048, "num_predict": 160 }
}
```

```json
POST /api/embed
{ "model": "nomic-embed-text:v1.5", "input": "a sentence to embed" }
```

`"stream": true` (the default) returns one JSON object per line (NDJSON) until `"done": true`. For structured output, pass a JSON schema in `format` and validate the reply anyway.

## Modelfile

```text
FROM llama3.2:1b
PARAMETER temperature 0.3
PARAMETER num_ctx 2048
PARAMETER stop "###"
SYSTEM """You are a patient study buddy. Answer in at most three sentences."""
MESSAGE user Hello
MESSAGE assistant Hi! What shall we study?
```

Other instructions: `TEMPLATE`, `ADAPTER`, `LICENSE`; other parameters: `num_predict`, `top_p`, `seed`, `repeat_penalty`. Name the result with a tag such as `code101-study:local` so it never looks like a library model.

## Server settings (environment variables)

| Variable | Effect |
|----------|--------|
| `OLLAMA_HOST` | Address and port the server binds to (keep it on loopback unless you add authentication) |
| `OLLAMA_MODELS` | Where models are stored |
| `OLLAMA_KEEP_ALIVE` | How long a model stays loaded |
| `OLLAMA_NUM_PARALLEL`, `OLLAMA_MAX_QUEUE`, `OLLAMA_MAX_LOADED_MODELS` | Concurrency and queue limits |
| `OLLAMA_ORIGINS` | Browser origins allowed (CORS) |

## Common mistakes

> - **Commands typed into the chat**: type `/bye` first, then run shell commands.
> - **`Modelfile.txt` saved by Notepad**: show file extensions and save the exact name `Modelfile`.
> - **`Request failed:` / connection refused**: the server is not running; check `/api/version`, then start it as in lesson 02.
> - **Model not downloaded** (`not downloaded, skipped: <tag>`): `ollama pull <tag>` with the exact tag.
> - **Trusting a model reply as data**: parse and validate it; do not run commands or SQL it writes, and do not send private text to a remote service.

**Learn it:** [What a local LLM is](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md), [Install and check](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/02-install-and-check.md), [REST API](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/04-rest-api.md), [Python chat client](../../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md), [Modelfile in depth](../../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/01-modelfile-in-depth.md), [Structured output](../../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/03-structured-output-and-validation.md), [OpenAI-compatible endpoint](../../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/06-openai-compatible-endpoint.md), [Embeddings in depth](../../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/07-embeddings-in-depth.md). Terms: [Ollama glossary](../../tutorials/ollama/GLOSSARY.md).
