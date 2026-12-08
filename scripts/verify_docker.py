#!/usr/bin/env python3
"""Docker helpers for scripts/verify_labs.py: the per-capstone tools container, and cleanup that leaves nothing behind.

Tools container (verify_labs.py --docker)
    Each service capstone has capstones/<name>/toolchain/ with a Dockerfile, an entrypoint, compose.toolchain.yaml and
    toolchain.json. The verifier starts the `tools` service for a lab, runs the steps that need an SDK (dotnet, go, cargo,
    npm, node, deno, git, python scripts) inside it, and removes the container, its volumes and its image afterwards.
    docker, docker compose and curl steps stay on the host: compose bind-mounts must resolve on the host, and curl treats
    "localhost" as the loopback of the machine it runs on.
    The entrypoint maps `localhost` to the host's gateway address, so code in the container reaches the Postgres, Keycloak and
    API ports that the host publishes under the same `localhost:<port>` URLs the chapters use (token issuers must match exactly).

Cleanup (every mode)
    sweep()            removes containers, volumes, networks and images named code101-verify-* (left by an interrupted run)
    snapshot_images()  / remove_new_images()  remove images that this run pulled or built, unless a container still uses them
"""
from __future__ import annotations

import json
import os
import re
import subprocess
import time
from pathlib import Path

PREFIX = "code101-verify-"
EXTRA_NETWORKS = ("tasksteams-net",)  # created by the capstone compose files; removed only when nothing is attached
DEFAULT_ROUTE = ("dotnet", "go", "cargo", "rustc", "npm", "npx", "node", "deno", "git", "{python}")


def docker(*args: str, timeout: int = 300, env: dict | None = None) -> subprocess.CompletedProcess:
    return subprocess.run(["docker", *args], capture_output=True, text=True, encoding="utf-8", errors="replace",
                          timeout=timeout, env=env)


def available() -> bool:
    try:
        return docker("info", timeout=60).returncode == 0
    except (OSError, subprocess.SubprocessError):
        return False


_ENGINE_UP = False


def ensure_engine(wait_seconds: int = 300) -> bool:
    """True when the Docker engine answers. Starts Docker Desktop first when it is installed but not running,
    so a stopped Docker Desktop never turns into failing labs."""
    global _ENGINE_UP
    if _ENGINE_UP or available():
        _ENGINE_UP = True
        return True
    candidates = [Path(os.environ.get("LOCALAPPDATA", "")) / "Programs" / "DockerDesktop" / "Docker Desktop.exe",
                  Path(os.environ.get("ProgramFiles", "")) / "Docker" / "Docker" / "Docker Desktop.exe"]
    exe = next((c for c in candidates if c.exists()), None)
    if exe is None:
        return False
    print("Docker is not running: starting Docker Desktop (waiting for the engine)...", flush=True)
    subprocess.Popen([str(exe)], close_fds=True)
    deadline = time.time() + wait_seconds
    while time.time() < deadline:
        time.sleep(5)
        if available():
            _ENGINE_UP = True
            return True
    return False


def _lines(*args: str) -> list[str]:
    try:
        out = docker(*args, timeout=120)
    except (OSError, subprocess.SubprocessError):
        return []
    return [ln.strip() for ln in out.stdout.splitlines() if ln.strip()] if out.returncode == 0 else []


def sweep(prefix: str = PREFIX) -> int:
    """Remove stopped containers, unused volumes and networks, and unused images named like a lab (leftovers of an interrupted run).

    Running containers are left alone so that another verification running at the same time is not disturbed; Docker refuses to
    remove a volume, network or image that a running container uses.
    """
    removed = 0
    for name in _lines("ps", "-a", "--filter", "status=exited", "--filter", "status=created", "--filter", "status=dead",
                       "--format", "{{.Names}}"):
        if name.startswith(prefix):
            removed += docker("rm", "-f", "-v", name).returncode == 0
    for name in _lines("network", "ls", "--format", "{{.Name}}"):
        if name.startswith(prefix):
            removed += docker("network", "rm", name).returncode == 0
    for name in _lines("volume", "ls", "-q"):
        if name.startswith(prefix):
            removed += docker("volume", "rm", "-f", name).returncode == 0
    for line in _lines("image", "ls", "--format", "{{.Repository}}|{{.ID}}"):
        repo, _, image_id = line.partition("|")
        if repo.startswith(prefix):
            removed += docker("image", "rm", "-f", image_id).returncode == 0
    for name in EXTRA_NETWORKS:
        attached = docker("network", "inspect", name, "--format", "{{len .Containers}}")
        if attached.returncode == 0 and attached.stdout.strip() == "0":
            removed += docker("network", "rm", name).returncode == 0
    return removed


def snapshot_images() -> set[str]:
    return set(_lines("image", "ls", "-q", "--no-trunc"))


def remove_new_images(before: set[str]) -> int:
    """Remove images that did not exist before the run and that no container uses; then drop the build cache."""
    in_use: set[str] = set()
    containers = _lines("container", "ls", "-a", "-q")
    if containers:
        in_use = set(_lines("inspect", "--format", "{{.Image}}", *containers))
    removed = 0
    for image_id in snapshot_images() - before - in_use:
        removed += docker("image", "rm", "-f", image_id).returncode == 0
    docker("builder", "prune", "-af")
    return removed


class Toolchain:
    """The `tools` container of one capstone for one lab."""

    def __init__(self, capstone_dir: Path, workdir: Path, project: str, steps: list[dict] | None = None):
        self.dir = capstone_dir / "toolchain"
        self.compose = self.dir / "compose.toolchain.yaml"
        self.config = json.loads((self.dir / "toolchain.json").read_text(encoding="utf-8"))
        self.project = f"{project}-tools"
        self.route = set(self.config.get("route", DEFAULT_ROUTE))
        self.env = dict(os.environ, WORK_DIR=str(workdir).replace("\\", "/"), COMPOSE_PROJECT_NAME=self.project)
        # Publish the container's server ports only when a step starts a server in it (otherwise they could collide with a
        # stack whose own API container publishes the same host port). toolchain.json: "ports": {"TOOLS_API_PORT": 8000}
        forward = [int(p) for p in self.config.get("forward", [])]
        if any(s.get("bg") and self.routes(s, s.get("cmd", "")) for s in (steps or [])):
            for variable, port in self.config.get("ports", {}).items():
                self.env[variable] = str(port)
                forward = [p for p in forward if p != int(port)]  # the server in the container owns this port itself
        self.env["FORWARD_PORTS"] = " ".join(str(p) for p in forward)

    @staticmethod
    def exists(capstone_dir: Path) -> bool:
        return (capstone_dir / "toolchain" / "toolchain.json").is_file() and (capstone_dir / "toolchain" / "compose.toolchain.yaml").is_file()

    def _compose(self, *args: str) -> list[str]:
        return ["docker", "compose", "-p", self.project, "-f", str(self.compose), *args]

    def up(self) -> list[str]:
        done = subprocess.run(self._compose("up", "-d", "--build", "--wait", "tools"), capture_output=True, text=True,
                              encoding="utf-8", errors="replace", timeout=1800, env=self.env)
        if done.returncode != 0:
            return [f"tools container: could not start\n--- stdout\n{done.stdout.strip()}\n--- stderr\n{done.stderr.strip()}"]
        return []

    def down(self) -> None:
        subprocess.run(self._compose("down", "-v", "--rmi", "local", "--remove-orphans"), capture_output=True, text=True,
                       encoding="utf-8", errors="replace", timeout=600, env=self.env)

    def routes(self, step: dict, cmd: str) -> bool:
        where = step.get("on")
        if where in ("host", "tools"):
            return where == "tools"
        body = re.sub(r'^(?:set\s+"[^"]*"\s*&&\s*)+', "", cmd.strip())
        first = body.split()[0] if body.split() else ""
        if first not in self.route:
            return False
        # A python step that drives Docker itself (subprocess.call(["docker", ...])) must run where Docker's paths are valid.
        return not (first == "{python}" and re.search(r"docker|subprocess", body))

    @staticmethod
    def shell_command(cmd: str, project: str) -> str:
        """Turn a lab command written for cmd.exe into one for sh."""
        out = cmd.replace("{python}", "python3").replace("{project}", project)
        env = []
        while True:
            m = re.match(r'\s*set\s+"(\w+)=([^"]*)"\s*&&\s*', out)
            if not m:
                break
            env.append(f"{m.group(1)}='{m.group(2)}'")
            out = out[m.end():]
        return " ".join(env + [out]) if env else out

    def argv(self, cmd: str, cwd_rel: str, project: str, detach_log: str | None = None) -> list[str]:
        inner = self.shell_command(cmd, project)
        if detach_log:
            inner = f"{inner} > {detach_log} 2>&1"
        workdir = "/work" + ("/" + cwd_rel.strip("/\\").replace("\\", "/") if cwd_rel.strip("/\\.") else "")
        return self._compose("exec", *(["-d"] if detach_log else []), "-T", "-w", workdir, "tools", "sh", "-c", inner)
