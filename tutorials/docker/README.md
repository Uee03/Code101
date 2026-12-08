# Docker: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Linux containers for local development and small deployments, in three levels. 101 teaches images, containers, a first Dockerfile, volumes and Compose. 201 covers better images, Compose in depth and workflows (dev containers, CI). 301 covers supply-chain security, registries, a Kubernetes introduction and operations. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 8 of 8 labs pass; 201: 10 of 10 labs pass; 301: 9 of 9 labs pass. Last run 2026-12-02, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What to install

All of it is installed once, in [101 lesson 01](101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) (60+ minutes). You need nothing else for 101; 201 and 301 list their extra tools in each lesson's *Before you start*.

| Tool | Version the lessons use | Why you need it | Official download |
|---|---|---|---|
| Docker Desktop (Windows, macOS) | 4.99.0 (newer 4.x works) | Runs the Docker engine in a Linux virtual machine; includes the `docker` command and Compose | [Windows](https://docs.docker.com/desktop/setup/install/windows-install/), [macOS](https://docs.docker.com/desktop/setup/install/mac-install/) |
| Docker Engine (Ubuntu) | 29.9.3 (newer 29.x works) | The engine and `docker` command on Linux, with the Compose plugin | [Ubuntu](https://docs.docker.com/engine/install/ubuntu/), [other Linux](https://docs.docker.com/engine/install/) |
| Docker Compose | v5.7.0 (newer v5.x works) | The `docker compose` command (lesson 05 onward); bundled with both routes above | included |
| WSL 2 (Windows only) | 2.1.5 or newer (author: 3.0.5) | Docker Desktop's Linux virtual machine runs on it | [Microsoft guide](https://learn.microsoft.com/en-us/windows/wsl/install) |
| A plain-text editor | any | To save the files the lessons show | Notepad, TextEdit (plain-text mode), nano or VS Code |

| System | Install (full steps in lesson 01) | Check (run in a new terminal) | Expected output |
|---|---|---|---|
| Windows 10 22H2 / 11 23H2 or newer, 8 GB RAM, virtualization on | PowerShell as administrator: `wsl --install -d Ubuntu-26.04`, then install Docker Desktop (installer or `winget install -e --id Docker.DockerDesktop`) | `docker --version` | `Docker version 29.9.3, build ...` (or newer) |
| macOS (current or two previous releases), 4 GB RAM | Installer `Docker.dmg`, or `brew install --cask docker-desktop` | `docker compose version` | `Docker Compose version v5.7.0` (or newer) |
| Ubuntu 22.04, 24.04, 26.04 or 26.10 (64-bit) | Docker's apt repository (lesson 01, Step 4) | `sudo docker info --format "{{.ServerVersion}} \| {{.OSType}}"` | `29.9.3 \| linux` (or a newer 29.x) |

On Windows and macOS start Docker Desktop first and wait until it shows the engine as running. Linux containers only.

**Ports the 101 lessons use on your computer:** 8080 (every web lesson; the lesson 02 exercise uses 8081). Run one lesson at a time. Postgres is never published to your computer.
**Cleanup:** every lesson ends with the exact commands that remove its containers, volumes and images; Compose lessons use `docker compose -p <project> down -v --remove-orphans`. Nothing stays running after a lesson.

## What you learn
- **101:** what a container is and how to install Docker, images and containers, a Dockerfile, volumes, environment variables and secrets, networks and Compose, healthchecks, a two-service app.
- **201:** multi-stage builds, build cache and BuildKit, non-root and hardened containers, image scanning, Compose profiles and overrides, secrets and configs, networking and limits, dev containers, CI with GitHub Actions, backups and upgrades.
- **301:** a container threat model, provenance, SBOM and signing, runtime hardening, registries and promotion, from Compose to Kubernetes, Helm and Kustomize, observability, resources and autoscaling, production readiness.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field. Lesson 01 installs Docker (60+ min) |
| 201 | Run containers, write a Dockerfile and a Compose file (everything in 101) and have 1 to 2 years of general experience |
| 301 | Know multi-stage builds, hardening, Compose in depth and CI builds (everything in 201) |

## Levels and lessons

### 101 Zero to Hero (8 lessons, about 6 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. What is a container + install Docker](101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) | 60+ min (two sittings) |
| 1 | [02. Images and containers](101-zero-to-hero/phase-1-containers/02-images-and-containers.md) | 30 min |
| 1 | [03. Your first Dockerfile](101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md) | 30 min |
| 1 | [04. Data that survives](101-zero-to-hero/phase-1-containers/04-data-that-survives.md) | 30 min |
| 2 | [05. Environment variables and secrets](101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md) | 40 min |
| 2 | [06. Networks and Compose basics](101-zero-to-hero/phase-2-compose/06-networks-and-compose.md) | 40 min |
| 2 | [07. Healthchecks, logs and cleaning up](101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md) | 40 min |
| 2 | [08. Project: a two-service app](101-zero-to-hero/phase-2-compose/08-two-service-project.md) | 75 min (two sittings) |

### 201 Hero to Super Hero (10 lessons, about 6 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Multi-stage builds](201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md) | 30 min |
| 1 | [02. Build cache, BuildKit and .dockerignore tuning](201-hero-to-super-hero/phase-1-better-images/02-build-cache-and-buildkit.md) | 30 min |
| 1 | [03. Non-root users, read-only filesystems, capabilities and hardening](201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md) | 30 min |
| 1 | [04. Image scanning and supply-chain basics](201-hero-to-super-hero/phase-1-better-images/04-scanning-and-supply-chain.md) | 30 min |
| 2 | [05. Compose profiles, overrides and extension fields](201-hero-to-super-hero/phase-2-compose-in-depth/05-profiles-overrides-extensions.md) | 35 min |
| 2 | [06. Secrets and configs](201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md) | 35 min |
| 2 | [07. Networking in depth and resource limits](201-hero-to-super-hero/phase-2-compose-in-depth/07-networking-and-limits.md) | 40 min |
| 3 | [08. Dev containers and bind-mount dev loops](201-hero-to-super-hero/phase-3-workflows/08-dev-containers.md) | 40 min |
| 3 | [09. CI builds with GitHub Actions and registries](201-hero-to-super-hero/phase-3-workflows/09-ci-with-github-actions.md) | 40 min |
| 3 | [10. Backups, upgrades and cleanup](201-hero-to-super-hero/phase-3-workflows/10-backups-and-upgrades.md) | 40 min |

### 301 Super Hero to Legendary (9 lessons, about 14 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Threat model for containers and images](301-super-hero-to-legendary/phase-1-secure-supply-chain/01-threat-model-for-containers.md) | 60 min |
| 1 | [02. Image provenance: SBOM, signing, digest pinning and base-image policy](301-super-hero-to-legendary/phase-1-secure-supply-chain/02-image-provenance-sbom-and-signing.md) | 75 min |
| 1 | [03. Runtime hardening: seccomp, AppArmor, user namespaces, rootless Docker](301-super-hero-to-legendary/phase-1-secure-supply-chain/03-runtime-hardening.md) | 90 min |
| 2 | [04. Registries and promotion pipelines](301-super-hero-to-legendary/phase-2-registries-and-orchestration/04-registries-and-promotion-pipelines.md) | 90 min |
| 2 | [05. From Compose to Kubernetes](301-super-hero-to-legendary/phase-2-registries-and-orchestration/05-from-compose-to-kubernetes.md) | 100 min |
| 2 | [06. Helm, Kustomize and rollout strategies](301-super-hero-to-legendary/phase-2-registries-and-orchestration/06-helm-kustomize-and-rollouts.md) | 100 min |
| 3 | [07. Observability for containers: Prometheus, Grafana and an OpenTelemetry collector](301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md) | 110 min |
| 3 | [08. Resource management, autoscaling concepts and cost](301-super-hero-to-legendary/phase-3-operations/08-resources-autoscaling-and-cost.md) | 100 min |
| 3 | [09. Production readiness: runbooks, restore drills, upgrades and a review](301-super-hero-to-legendary/phase-3-operations/09-production-readiness.md) | 120 min |

Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/docker.zip`](../../packs/docker.zip): unzip it once and open `docker/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/docker/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- Linux containers only. Versions the lessons use: Docker Engine/CLI 29.9.3, Compose v5.7.0, Docker Desktop 4.99.0 (WSL2 on Windows 11). Lesson 101/01 installs Docker for Windows, macOS and Ubuntu.
- 301 pins image tags such as `registry:3.1.2`, `prom/prometheus:v3.16.0`, `grafana/grafana:12.4.15` and `otel/opentelemetry-collector:0.165.0`. Kubernetes, kind and Helm versions are not pinned (current stable). Tags age; if a pull fails, look up the nearest newer tag on the image's Docker Hub page.
- Lessons use example files only (`.env.example`); never put real secrets in a lab.

Terms are defined in the [glossary](GLOSSARY.md).
