#!/usr/bin/env python3
"""Look at and drive the team deletion saga through the gateway, as alice (admin). Standard library only.

  python scripts/saga.py list [--state holding]            the newest sagas
  python scripts/saga.py wait <sagaId> [--timeout 180]     print each state change until the saga ends
  python scripts/saga.py demo [--stop tasks-service] [--restart-after 5] [--compose-project code101-ms]

demo creates a team with a project, deletes the team, follows the saga and then checks what the callers can see.
With --stop it stops one service before the DELETE and starts it again when the saga ended (or after --restart-after seconds):
that is the failure drill of chapter 6.

The saga id is in the X-Saga-Id header of the DELETE /v1/teams/{id} answer.
Exit code of wait and demo: 0 completed, 2 compensated, 1 anything else.
"""
import argparse
import json
import os
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid

from call import BASE_URL, token_for

FINAL = {"completed": 0, "compensated": 2}
BOB = "b0b00000-0000-4000-8000-000000000002"


def send(method, path, body=None, extra=None):
    headers = {"Authorization": f"Bearer {token_for('alice')}", "Accept": "application/json", **(extra or {})}
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    request = urllib.request.Request(BASE_URL + path, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, received, raw = response.status, response.headers, response.read()
    except urllib.error.HTTPError as err:
        status, received, raw = err.code, err.headers, err.read()
    return status, received, (json.loads(raw) if raw else None)


def describe(saga):
    return (f"{saga['id']}  team={saga['teamName']!r}  state={saga['state']}  "
            f"projects={saga['projectCount']}  tasks={saga['taskCount']}  reason={saga['reason']}")


def watch(saga_id, timeout, on_tick=None):
    started = time.monotonic()
    last = None
    while True:
        elapsed = time.monotonic() - started
        saga = send("GET", f"/v1/admin/sagas/{saga_id}")[2]
        if saga["state"] != last:
            print(f"{elapsed:6.1f}s  {describe(saga)}")
            last = saga["state"]
        if saga["state"] in FINAL:
            return saga["state"]
        if elapsed >= timeout:
            print("The saga is still running.")
            return None
        if on_tick:
            on_tick(elapsed)
        time.sleep(2)


def require(ok, message):
    if not ok:
        sys.exit(message)


def compose(project, *args):
    subprocess.call(["docker", "compose", "-p", project, *args])


def demo(args):
    suffix = uuid.uuid4().hex[:6]
    status, _, team = send("POST", "/v1/teams", {"name": f"Saga demo {suffix}"}, {"Idempotency-Key": f"saga-demo-{suffix}-team"})
    require(status == 201, f"Creating the team answered {status}")
    team_id = team["id"]
    status, _, _ = send("PUT", f"/v1/teams/{team_id}/members/{BOB}", {"role": "member"})
    require(status in (200, 201), f"Adding bob answered {status}")
    status, _, project = send("POST", f"/v1/teams/{team_id}/projects", {"key": "SAGA", "name": "Saga demo project"},
                              {"Idempotency-Key": f"saga-demo-{suffix}-project"})
    require(status == 201, f"Creating the project answered {status}")
    project_id = project["id"]
    print(f"team {team_id}, project {project_id}")

    if args.stop:
        compose(args.compose_project, "stop", args.stop)
        print(f"stopped {args.stop}")
    status, headers, _ = send("DELETE", f"/v1/teams/{team_id}")
    require(status == 204, f"The DELETE answered {status}")
    saga_id = headers["X-Saga-Id"]
    print(f"DELETE answered {status}, saga {saga_id}")
    print(f"team right after the DELETE: {send('GET', f'/v1/teams/{team_id}')[0]}")

    stopped = bool(args.stop)

    def tick(elapsed):
        nonlocal stopped
        if stopped and args.restart_after is not None and elapsed >= args.restart_after:
            compose(args.compose_project, "start", args.stop)
            stopped = False

    state = watch(saga_id, args.timeout, tick)
    print(f"saga ended: {state}")
    if stopped:
        compose(args.compose_project, "start", args.stop)

    print(f"team after the saga: {send('GET', f'/v1/teams/{team_id}')[0]}")
    expected = 404 if state == "completed" else 200
    until = time.monotonic() + 90
    code = None
    while time.monotonic() < until:
        code = send("GET", f"/v1/projects/{project_id}")[0]
        if code == expected:
            break
        time.sleep(2)
    print(f"project after the saga: {code}")
    return FINAL.get(state, 1)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    listing = sub.add_parser("list")
    listing.add_argument("--state", choices=["holding", "completed", "compensated"])
    waiting = sub.add_parser("wait")
    waiting.add_argument("saga_id")
    waiting.add_argument("--timeout", type=int, default=180)
    demonstration = sub.add_parser("demo")
    demonstration.add_argument("--stop", help="a compose service to stop before the DELETE, for example tasks-service")
    demonstration.add_argument("--restart-after", type=int, help="seconds after the DELETE to start the stopped service again")
    demonstration.add_argument("--timeout", type=int, default=180)
    demonstration.add_argument("--compose-project", default=os.environ.get("COMPOSE_PROJECT_NAME", "code101-ms"))
    args = parser.parse_args()

    if args.command == "list":
        query = f"?state={args.state}" if args.state else ""
        for saga in send("GET", f"/v1/admin/sagas{query}")[2]["items"]:
            print(describe(saga))
        return 0
    if args.command == "wait":
        return FINAL.get(watch(args.saga_id, args.timeout), 1)
    return demo(args)


if __name__ == "__main__":
    sys.exit(main())
