#!/usr/bin/env python3
"""Verify Code101 lessons: run each lesson's verify.json in a clean temp copy.

Usage:
    python scripts/verify_labs.py                 # every lesson under source/
    python scripts/verify_labs.py python          # only paths containing "python"
    python scripts/verify_labs.py source/python/101-zero-to-hero/phase-1-foundations/01-hello-python

verify.json (in each lesson folder):
{
  "requires": ["python"],                      # tools that must be on PATH; missing => UNVERIFIED, not FAIL
  "steps": [
    {"name": "run", "cwd": "code", "cmd": "{python} main.py",
     "stdin": "Ada\\n", "expect_exit": 0,
     "expect_stdout": "exact text",            # optional, compared after normalising newlines/trailing spaces
     "expect_contains": ["fragment"],          # optional
     "bg": true, "wait": 3,                    # optional: start in the background (servers), wait N seconds, killed at the end
     "retries": 20, "retry_delay": 1}          # optional: repeat until the step passes (health checks)
  ],
  "cleanup": [                                 # ALWAYS run after the steps, even when a step fails (Docker down, etc.)
    {"name": "stop", "cmd": "docker compose -p {project} down -v --remove-orphans", "cwd": "code"}
  ],
  "skip_lesson_check": ["code/data.csv"]       # files not expected verbatim in the lesson text
  "exclusive": "tasksteams"                    # optional: named cross-process lock; labs sharing host ports (8000, 8180, 5432) must use the same name
  "ports": [5434]                              # optional: host ports the lab binds; busy => UNVERIFIED (names the Docker container holding it)
}

Placeholders: {python} = the interpreter running this script; {project} = a throwaway Docker Compose project name
(code101-verify-<lesson>). Verification is a smoke test: run the code once with small input; do not run test suites.
Docker labs must be temporary: start under `-p {project}` and remove everything in `cleanup`.

Checks per lesson:
  1. every step runs in a temp copy and meets its expectations
  2. every expect_stdout / expect_contains text appears in the lesson markdown (the "Expected output" is real)
  3. every non-blank line of every text file in code/ appears in the lesson markdown (text matches code)
"""
from __future__ import annotations

import json
import os
import re
import shutil
import subprocess
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from verify_state import record_result, write_report  # noqa: E402
import verify_docker as vd  # noqa: E402
ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "source"
WORK_BASE = ROOT / ".scratch-verify"  # git-ignored (.scratch*/)
CAPSTONES = ROOT / "capstones"
TEXT_EXT = {".py", ".cs", ".c", ".h", ".cpp", ".hpp", ".go", ".rs", ".ts", ".tsx", ".js", ".html", ".css",
            ".sql", ".dart", ".kt", ".yml", ".yaml", ".toml", ".txt", ".md", ".json", ".sh", ".ps1", ".csproj", ".env", ".example",
            ".mod", ".sum", ".conf", ".dockerignore", ".gitignore", ".xml", ".props", ".sln", ".slnx",
            ".proto", ".mmd", ".drawio", ".kts", ".gradle", ".properties", ".ini", ".cfg", ".lock", ".tf", ".service", ".mjs", ".cjs", ".vue", ".scss", ".gitattributes"}
TEXT_NAMES = {"Dockerfile", "Makefile", "Caddyfile", ".gitignore", ".dockerignore", ".editorconfig", ".gitattributes", ".env.example", "Jenkinsfile", "Containerfile"}
IGNORE_DIRS = {"__pycache__", "node_modules", "bin", "obj", ".venv", ".pytest_cache", ".mypy_cache", "target", ".angular", ".gradle", ".dart_tool"}
STATIC_ONLY = False
DOCKER_MODE = False       # --docker: run SDK steps of a service capstone inside its tools container
ACTIVE_TOOLCHAIN = None   # the vd.Toolchain of the lab that is running in Docker mode
# Tool output that differs by tool state but means the same thing: Dart prints "Changed N dependencies!" when
# `flutter pub get` changed something (the first run) and "Got dependencies!" when nothing changed.
OUTPUT_ALIASES = {"Got dependencies!": [r"Changed \d+ dependencies!"]}


def refresh_windows_path() -> None:
    """Reload PATH from the registry so tools installed after this terminal opened are found."""
    if os.name != "nt":
        return
    try:
        import winreg
        parts = []
        for hive, sub in ((winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
                          (winreg.HKEY_CURRENT_USER, "Environment")):
            with winreg.OpenKey(hive, sub) as key:
                value, _ = winreg.QueryValueEx(key, "Path")
                parts.append(os.path.expandvars(value))
        os.environ["PATH"] = ";".join(parts + [os.environ.get("PATH", "")])
        # Variables set after this terminal opened (for example VCPKG_ROOT) are missing too.
        for hive, sub in ((winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
                          (winreg.HKEY_CURRENT_USER, "Environment")):
            with winreg.OpenKey(hive, sub) as key:
                index = 0
                while True:
                    try:
                        name, value, _ = winreg.EnumValue(key, index)
                    except OSError:
                        break
                    index += 1
                    if name.upper() != "PATH" and isinstance(value, str) and name not in os.environ:
                        os.environ[name] = os.path.expandvars(value)
    except OSError:
        pass


TOOLS_DIR = ROOT / ".tools"  # git-ignored; small helper tools installed for verification only
GO_TOOLS = {
    "buf": "github.com/bufbuild/buf/cmd/buf@latest",
    "protoc-gen-go": "google.golang.org/protobuf/cmd/protoc-gen-go@latest",
    "protoc-gen-go-grpc": "google.golang.org/grpc/cmd/protoc-gen-go-grpc@latest",
    "kind": "sigs.k8s.io/kind@latest",
    "helm": "helm.sh/helm/v4/cmd/helm@latest",
}


def add_project_tools_to_path() -> None:
    """Make tools installed by this script (or by `go install`) findable without editing the system PATH."""
    extra = [TOOLS_DIR / "bin", TOOLS_DIR / "venv" / ("Scripts" if os.name == "nt" else "bin")]
    gopath = os.environ.get("GOPATH") or str(Path.home() / "go")
    extra.append(Path(gopath) / "bin")
    existing = os.environ.get("PATH", "").split(os.pathsep)
    add = [str(p) for p in extra if p.is_dir() and str(p) not in existing]
    if add:
        os.environ["PATH"] = os.pathsep.join(add + [os.environ.get("PATH", "")])


def install_missing_tool(tool: str) -> bool:
    """Install uv (into a venv) or a Go tool into .tools. Returns True when the tool can be found afterwards."""
    if tool == "uv":
        venv = TOOLS_DIR / "venv"
        if not venv.exists():
            subprocess.run([sys.executable, "-m", "venv", str(venv)], check=False, capture_output=True)
        python = venv / ("Scripts/python.exe" if os.name == "nt" else "bin/python")
        subprocess.run([str(python), "-m", "pip", "install", "--quiet", "--disable-pip-version-check", "uv"], check=False, capture_output=True)
    elif tool in GO_TOOLS and shutil.which("go"):
        (TOOLS_DIR / "bin").mkdir(parents=True, exist_ok=True)
        print(f"    installing {tool} into .tools/bin (go install) ...", flush=True)
        subprocess.run(["go", "install", GO_TOOLS[tool]], check=False, capture_output=True,
                       env=dict(os.environ, GOBIN=str(TOOLS_DIR / "bin")))
    else:
        return False
    add_project_tools_to_path()
    return shutil.which(tool) is not None


def norm(text: str) -> str:
    return "\n".join(line.rstrip() for line in text.replace("\r\n", "\n").split("\n")).strip("\n")


def find_lessons(filters: list[str]) -> list[Path]:
    found = []
    for base in (SOURCE, CAPSTONES):
        if base.exists():
            found += [p.parent for p in base.rglob("verify.json")]
    out = []
    for lesson in sorted(found):
        rel = lesson.relative_to(ROOT).as_posix()
        if not filters or any(f.replace("\\", "/").strip("/") in rel for f in filters):
            out.append(lesson)
    return out


def lesson_markdown(lesson: Path) -> Path | None:
    """source/<track>/<lvl>/<phase>/<NN-slug>  ->  tutorials/<track>/<lvl>/<phase>/<NN-slug>.md"""
    rel = lesson.relative_to(ROOT)
    parts = rel.parts
    if parts[0] == "source":
        md = ROOT / "tutorials" / Path(*parts[1:-1]) / (parts[-1] + ".md")
        return md if md.exists() else None
    if parts[0] == "capstones":  # capstones/Cxx/source/<phase>/<NN-slug> -> capstones/Cxx/tutorials/<phase>/<NN-slug>.md
        try:
            i = parts.index("source")
        except ValueError:
            return None
        md = ROOT.joinpath(*parts[:i], "tutorials", *parts[i + 1:-1], parts[-1] + ".md")
        return md if md.exists() else None
    return None


GRADLE_WRAPPER_SOURCE = ROOT / "scripts" / "gradle-wrapper"
GRADLE_WRAPPER_FILES = ("gradlew", "gradlew.bat", "gradle/wrapper/gradle-wrapper.jar")


def is_gradle_output(path: Path, root: Path) -> bool:
    """True for a Gradle `build/` folder (the folder next to a build.gradle[.kts]) left behind by an earlier run."""
    for parent in path.relative_to(root).parents:
        if parent.name == "build" and any((root / parent.parent / n).exists() for n in ("build.gradle.kts", "build.gradle")):
            return True
    return False


def copy_clean(lesson: Path, dest: Path) -> None:
    def ignore(directory: str, names: list[str]) -> set[str]:
        skipped = {n for n in names if n in IGNORE_DIRS}
        if "build" in names and ({"build.gradle.kts", "build.gradle"} & set(names)):
            skipped.add("build")
        return skipped
    shutil.copytree(lesson, dest, ignore=ignore)
    # Shell scripts run in Linux containers: a CRLF checkout (Git for Windows with core.autocrlf) breaks them.
    for script in dest.rglob("*.sh"):
        data = script.read_bytes()
        if b"\r\n" in data:
            script.write_bytes(data.replace(b"\r\n", b"\n"))
    # Android Studio creates the Gradle wrapper for learners, so lessons do not ship gradlew or its jar.
    # Lend the verifier a copy from scripts/gradle-wrapper; the lesson's own gradle-wrapper.properties still chooses the Gradle version.
    code = dest / "code"
    if (code / "gradle" / "wrapper" / "gradle-wrapper.properties").exists() and not (code / "gradlew.bat").exists():
        for name in GRADLE_WRAPPER_FILES:
            source = GRADLE_WRAPPER_SOURCE / name
            if source.exists():
                (code / name).parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(source, code / name)
    # Steps that overlay exercise/solution onto code/ copy files with their old modification times (copytree, copy_directory),
    # and build tools then think nothing changed and reuse the old build. A future time makes the overlaid files look newer.
    future = time.time() + 3600
    for path in (dest / "exercise").rglob("*"):
        if path.is_file():
            os.utime(path, (future, future))


def project_name(workdir: Path) -> str:
    return "code101-verify-" + re.sub(r"[^a-z0-9-]", "-", workdir.name.lower())[:40]


def kill_tree(proc: subprocess.Popen) -> None:
    if proc.poll() is not None:
        return
    if os.name == "nt":
        subprocess.run(["taskkill", "/PID", str(proc.pid), "/T", "/F"], capture_output=True)
    else:
        proc.kill()


def run_step_once(step: dict, workdir: Path, background: list[subprocess.Popen]) -> list[str]:
    errors: list[str] = []
    cmd = step["cmd"].replace("{python}", f'"{sys.executable}"').replace("{project}", project_name(workdir))
    cwd = workdir / step.get("cwd", ".")
    env = dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONUTF8="1", NO_COLOR="1")
    # Lessons must not inherit stack settings exported in your terminal (for example POSTGRES_PORT from docs/STACK.md):
    # a variable in the environment overrides the lesson's own .env file in Docker Compose.
    for leaked in ("POSTGRES_PORT", "POSTGRES_USER", "POSTGRES_PASSWORD", "POSTGRES_DB", "COMPOSE_PROJECT_NAME", "COMPOSE_FILE"):
        env.pop(leaked, None)
    # Also drop every variable the lesson itself defines in an .env.example (for example COMPOSE_PORT_HTTP), so its own file wins.
    for example in {workdir / "code" / ".env.example", cwd / ".env.example"}:
        if example.is_file():
            for line in example.read_text(encoding="utf-8", errors="replace").splitlines():
                key = line.split("=", 1)[0].strip()
                if "=" in line and key and not key.startswith("#"):
                    env.pop(key, None)
    if "ANDROID_HOME" not in env and "ANDROID_SDK_ROOT" not in env:
        # Android Studio's default SDK folder; Gradle cannot find it by itself without local.properties or this variable.
        for candidate in (Path(os.environ.get("LOCALAPPDATA", "")) / "Android" / "Sdk", Path.home() / "Library" / "Android" / "sdk",
                          Path.home() / "Android" / "Sdk"):
            if candidate.is_dir():
                env["ANDROID_HOME"] = str(candidate)
                break
    if os.name == "nt" and "PUB_CACHE" not in env:
        # Kotlin's incremental compiler fails ("Could not close incremental caches") when a Flutter plugin's sources (the pub cache,
        # on C: by default) and the project are on different drives. Keep the cache on the same drive as this repository.
        env["PUB_CACHE"] = str(ROOT / ".tools" / "pub-cache")
    name = step.get("name", cmd)
    toolchain = ACTIVE_TOOLCHAIN
    argv: list[str] | None = None
    if toolchain is not None and toolchain.routes(step, step["cmd"]):
        project = project_name(workdir)
        if step.get("bg"):
            logname = f"bg-{len(background)}-{re.sub(r'[^a-z0-9]+', '-', name.lower())}.log"
            started = subprocess.run(toolchain.argv(step["cmd"], step.get("cwd", "."), project, detach_log=f"/work/{logname}"),
                                     capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=120, env=toolchain.env)
            background.append(None)  # keeps the bg-N numbering; the process lives and dies with the tools container
            if started.returncode != 0:
                return [f"{name}: could not start in the tools container\n{started.stderr.strip()}"]
            time.sleep(step.get("wait", 2))
            return []
        argv = toolchain.argv(step["cmd"], step.get("cwd", "."), project)
        env = toolchain.env
    if argv is None and step.get("bg"):
        # Output goes to a log next to the work folder so a later failed step can show why the server did not answer.
        log = open(workdir.parent / f"bg-{len(background)}-{re.sub(r'[^a-z0-9]+', '-', name.lower())}.log", "wb")
        proc = subprocess.Popen(cmd, cwd=cwd, shell=True, env=env, stdout=log, stderr=subprocess.STDOUT,
                                stdin=subprocess.DEVNULL)
        log.close()
        background.append(proc)
        time.sleep(step.get("wait", 2))
        return [f"{name}: background process exited early with code {proc.returncode}"] if proc.poll() is not None else []
    try:
        proc = subprocess.run(argv if argv is not None else cmd, cwd=None if argv is not None else cwd, shell=argv is None,
                              input=step.get("stdin", ""), capture_output=True, text=True, encoding="utf-8", errors="replace",
                              timeout=step.get("timeout", 180), env=env)
    except subprocess.TimeoutExpired:
        return [f"{name}: timed out"]
    out = norm(proc.stdout)
    both = out + "\n" + norm(proc.stderr)  # steps that expect a failure (a refused DROP, a 4xx from curl -f) print their message on stderr
    expected_exit = step.get("expect_exit", 0)
    if proc.returncode != expected_exit:
        errors.append(f"{name}: exit {proc.returncode}, expected {expected_exit}\n--- stdout\n{out}\n--- stderr\n{norm(proc.stderr)}")
    if "expect_stdout" in step and out != norm(step["expect_stdout"]):
        errors.append(f"{name}: stdout differs\n--- expected\n{norm(step['expect_stdout'])}\n--- actual\n{out}")
    for frag in step.get("expect_contains", []):
        if frag not in both and not any(re.search(alt, both) for alt in OUTPUT_ALIASES.get(frag, [])):
            errors.append(f"{name}: output missing {frag!r}\n--- stdout\n{out[-600:]}\n--- stderr\n{norm(proc.stderr)[-600:]}")
    return errors


def run_step(step: dict, workdir: Path, background: list[subprocess.Popen]) -> list[str]:
    attempts = max(1, step.get("retries", 1))
    errors: list[str] = []
    for attempt in range(attempts):
        errors = run_step_once(step, workdir, background)
        if not errors:
            return []
        if attempt + 1 < attempts:
            time.sleep(step.get("retry_delay", 1))
    return errors


def check_lesson_text(lesson: Path, spec: dict, steps: list[dict]) -> list[str]:
    md_path = lesson_markdown(lesson)
    if md_path is None:
        return ["no matching lesson markdown found under tutorials/"]
    md = norm(md_path.read_text(encoding="utf-8")).replace("\r", "")
    md_lines = {line.strip() for line in md.split("\n")}
    errors: list[str] = []
    for step in steps:
        if "expect_stdout" in step and norm(step["expect_stdout"]) not in md:
            errors.append(f"lesson text does not contain the expected output of step {step.get('name')!r}")
        for frag in step.get("expect_contains", []):
            if frag not in md:
                errors.append(f"lesson text does not contain expected fragment {frag!r}")
    skip = {s.replace("\\", "/") for s in spec.get("skip_lesson_check", [])}
    code_dir = lesson / "code"
    if code_dir.exists():
        for f in sorted(code_dir.rglob("*")):
            rel = f.relative_to(lesson).as_posix()
            if not f.is_file() or rel in skip or IGNORE_DIRS & set(f.parts) or is_gradle_output(f, lesson):
                continue
            if f.suffix.lower() not in TEXT_EXT and f.name not in TEXT_NAMES:
                continue
            missing = [ln.strip() for ln in f.read_text(encoding="utf-8", errors="replace").splitlines()
                       if ln.strip() and ln.strip() not in md_lines]
            if missing:
                errors.append(f"{rel}: {len(missing)} line(s) not in lesson text, first: {missing[0]!r}")
    return errors


def port_holder(port: int) -> str:
    """Return a description of what listens on 127.0.0.1:port, or an empty string when it is free."""
    import socket
    with socket.socket() as probe:
        probe.settimeout(0.5)
        if probe.connect_ex(("127.0.0.1", port)) != 0:
            return ""
    try:
        listing = subprocess.run(["docker", "ps", "--format", "{{.Names}}|{{.Ports}}"], capture_output=True, text=True, timeout=20).stdout
        for line in listing.splitlines():
            if f":{port}->" in line:
                return "Docker container " + line.split("|")[0]
    except (OSError, subprocess.SubprocessError):
        pass
    return "another program"


def capstone_dir(lesson: Path) -> Path:
    """capstones/<name>/source/<phase>/<NN-slug> -> capstones/<name>"""
    parts = lesson.resolve().relative_to(ROOT).parts
    return ROOT / parts[0] / parts[1]


def verify(lesson: Path) -> tuple[str, list[str]]:
    spec = json.loads((lesson / "verify.json").read_text(encoding="utf-8"))
    if STATIC_ONLY:
        # No execution: only check that lesson text contains the code files and expected outputs.
        errors = check_lesson_text(lesson, spec, spec.get("steps", []))
        return ("FAIL" if errors else "STATIC"), errors
    if DOCKER_MODE:
        parts = lesson.resolve().relative_to(ROOT).parts
        if parts[0] != "capstones" or not vd.Toolchain.exists(capstone_dir(lesson)):
            return "UNVERIFIED", ["no Docker toolchain for this lab (capstones/<name>/toolchain/); --docker covers the service capstones"]
        if not vd.available():
            return "UNVERIFIED", ["Docker is not running"]
    if "docker" in spec.get("requires", []) and not vd.ensure_engine():
        return "UNVERIFIED", ["the Docker engine is not running and Docker Desktop could not be started; start it and run this lesson again"]
    for tool in spec.get("requires", []):
        if DOCKER_MODE and tool in ("dotnet", "go", "cargo", "node", "npm", "npx", "deno", "git", "python", "supabase"):
            continue  # provided by the tools container
        if tool != "python" and shutil.which(tool) is None and not install_missing_tool(tool):
            return "UNVERIFIED", [f"tool not installed: {tool}"]
    for port in spec.get("ports", []):
        holder = port_holder(port)
        if holder:
            return "UNVERIFIED", [f"host port {port} is in use ({holder}); stop it and run this lesson again"]
    exclusive = spec.get("exclusive")
    if exclusive:
        from stack_lock import stack_lock
        with stack_lock(exclusive):
            return _verify_locked(lesson, spec)
    return _verify_locked(lesson, spec)


def _verify_locked(lesson: Path, spec: dict) -> tuple[str, list[str]]:
    errors: list[str] = []
    background: list[subprocess.Popen] = []
    # On Windows the MSVC PDB server (mspdbsrv) can keep the build folder open for a while after the build.
    # The work folder is not under the OS temp folder: MSBuild does not track changes reliably there (warning MSB8029),
    # so a header changed by the "overlay the exercise solution" step would not be rebuilt.
    WORK_BASE.mkdir(exist_ok=True)
    # Not tempfile.TemporaryDirectory: on Windows it creates the folder with an owner-only ACL, and Docker Desktop
    # then cannot bind-mount files from it ("Access is denied").
    run_dir = WORK_BASE / f"code101-{os.urandom(4).hex()}"
    run_dir.mkdir()
    try:
        work = run_dir / lesson.name
        copy_clean(lesson, work)
        global ACTIVE_TOOLCHAIN
        toolchain = None
        if DOCKER_MODE:
            toolchain = vd.Toolchain(capstone_dir(lesson), work, project_name(work), spec["steps"])
            start_errors = toolchain.up()
            errors += start_errors
            ACTIVE_TOOLCHAIN = toolchain if not start_errors else None
        try:
            if not errors:
                for step in spec["steps"]:
                    errors += run_step(step, work, background)
        finally:
            for proc in background:
                if proc is not None:
                    kill_tree(proc)
            if errors:
                for log in sorted(list(run_dir.glob("bg-*.log")) + list(work.glob("bg-*.log"))):
                    tail = log.read_text(encoding="utf-8", errors="replace").strip().splitlines()[-15:]
                    errors.append(f"background output {log.name}:\n" + "\n".join(tail))
            for step in spec.get("cleanup", []):
                cleanup_errors = run_step(step, work, background)
                if cleanup_errors:
                    errors += [f"CLEANUP FAILED: {e}" for e in cleanup_errors]
            if toolchain is not None:
                ACTIVE_TOOLCHAIN = None
                toolchain.down()
    finally:
        shutil.rmtree(run_dir, ignore_errors=True)
    errors += check_lesson_text(lesson, spec, spec["steps"])
    return ("FAIL" if errors else "PASS"), errors


def main() -> int:
    global STATIC_ONLY, DOCKER_MODE
    refresh_windows_path()
    add_project_tools_to_path()
    flags = {"--static", "--docker", "--keep-images"}
    args = [a for a in sys.argv[1:] if a not in flags]
    STATIC_ONLY = "--static" in sys.argv[1:]
    DOCKER_MODE = "--docker" in sys.argv[1:]
    keep_images = "--keep-images" in sys.argv[1:]
    lessons = find_lessons(args)
    if not lessons:
        print("no lessons with verify.json found")
        return 1
    counts = {"PASS": 0, "STATIC": 0, "FAIL": 0, "UNVERIFIED": 0}
    cleanup = not STATIC_ONLY and vd.available()
    images_before: set[str] = set()
    if cleanup:
        images_before = vd.snapshot_images()
        vd.sweep()  # leftovers of an interrupted run (stopped containers, their volumes and networks)
    try:
        for lesson in lessons:
            status, errors = verify(lesson)
            counts[status] += 1
            print(f"[{status:10}] {lesson.relative_to(ROOT).as_posix()}" + ("  (docker mode)" if DOCKER_MODE else ""))
            for e in errors:
                print("    - " + e.replace("\n", "\n      "))
            if not STATIC_ONLY:
                record_result(lesson, status, errors, mode="docker" if DOCKER_MODE else "host")
    finally:
        if cleanup:
            vd.sweep()
            if not keep_images:
                removed = vd.remove_new_images(images_before)
                print(f"\nDocker cleanup: removed {removed} image(s) pulled or built by this run and the build cache (--keep-images to keep them)")
        if not STATIC_ONLY:
            try:
                totals = write_report()
                print(f"\nRecorded in docs/verify-results.json; report: docs/VERIFY-STATUS.md "
                      f"({totals['pass'] + totals['stale']} passed, {totals['fail']} failing, {totals['none']} never run, across all lessons)")
            except Exception as exc:
                print(f"\n(could not write docs/VERIFY-STATUS.md: {exc})")
    print(f"\n{counts['PASS']} passed, {counts['STATIC']} static-checked (not run), {counts['FAIL']} failed, {counts['UNVERIFIED']} unverified (missing tools)")
    return 1 if counts["FAIL"] else 0


if __name__ == "__main__":
    sys.exit(main())
