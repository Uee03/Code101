#!/usr/bin/env python3
"""Measure what the stack uses on YOUR machine. Standard library only. The course promises no numbers: you write yours down.

  python scripts/footprint.py [--compose-project code101-ms] [--requests 50]

Prints one line per container of the Compose project (CPU, memory, processes, from "docker stats --no-stream"), and with
--requests N the latency of N authenticated GET /v1/teams calls through the gateway (milliseconds).
The gateway allows 100 requests per minute per user, so N is limited to 90.
"""
import argparse
import os
import statistics
import subprocess
import sys
import time
import urllib.request

from call import BASE_URL, token_for


def docker(*args):
    result = subprocess.run(["docker", *args], capture_output=True, text=True)
    if result.returncode != 0:
        sys.exit(result.stderr.strip() or "docker failed")
    return result.stdout


def containers(project):
    return docker("ps", "--filter", f"label=com.docker.compose.project={project}", "--format", "{{.ID}}").split()


def latency(count):
    token = token_for("alice")
    timings = []
    for _ in range(count):
        request = urllib.request.Request(f"{BASE_URL}/v1/teams", headers={"Authorization": f"Bearer {token}"})
        started = time.perf_counter()
        with urllib.request.urlopen(request, timeout=15) as response:
            response.read()
        timings.append((time.perf_counter() - started) * 1000)
    timings.sort()
    return timings


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--compose-project", default=os.environ.get("COMPOSE_PROJECT_NAME", "code101-ms"))
    parser.add_argument("--requests", type=int, default=0)
    args = parser.parse_args()
    if not 0 <= args.requests <= 90:
        sys.exit("--requests must be between 0 and 90")

    ids = containers(args.compose_project)
    if not ids:
        sys.exit(f"No running container belongs to the project {args.compose_project}.")
    print(f"{'container':<42} {'cpu':>8} {'memory (used / limit)':>26} {'pids':>6}")
    rows = docker("stats", "--no-stream", "--format", "{{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.PIDs}}", *ids)
    for row in sorted(rows.strip().splitlines()):
        name, cpu, memory, pids = row.split("\t")
        print(f"{name:<42} {cpu:>8} {memory:>26} {pids:>6}")

    if args.requests:
        timings = latency(args.requests)
        print(f"\n{args.requests} x GET /v1/teams through the gateway (ms): "
              f"min {timings[0]:.1f}, median {statistics.median(timings):.1f}, "
              f"p95 {timings[max(0, int(len(timings) * 0.95) - 1)]:.1f}, max {timings[-1]:.1f}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
