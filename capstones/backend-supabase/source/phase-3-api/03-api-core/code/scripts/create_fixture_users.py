#!/usr/bin/env python3
"""Create alice, bob and carol in Supabase Auth with the platform's user ids. Safe to run twice. Standard library only.

  python scripts/create_fixture_users.py

The ids are the ones in supabase/seed.sql, so the token's `sub` is the users.id of the database.
Run it again after every `supabase db reset` (a reset also empties Auth).
"""
import json
import os
import sys
import urllib.error
import urllib.request

import supabase_env as env

env.load()
API_URL = env.need("API_URL").rstrip("/")
SECRET_KEY = env.need("SECRET_KEY")
SERVICE_ROLE_KEY = env.need("SERVICE_ROLE_KEY")

USERS = [
    ("a11ce000-0000-4000-8000-000000000001", "alice", "Alice Admin", os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake")),
    ("b0b00000-0000-4000-8000-000000000002", "bob", "Bob Member", os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake")),
    ("ca401000-0000-4000-8000-000000000003", "carol", "Carol Member", os.environ.get("SMOKE_CAROL_PASSWORD", "carol-local-fake")),
]


def create(user_id, username, display_name, password):
    body = {
        "id": user_id,
        "email": f"{username}@tasksteams.test",
        "password": password,
        "email_confirm": True,
        "user_metadata": {"username": username, "full_name": display_name},
    }
    request = urllib.request.Request(
        f"{API_URL}/auth/v1/admin/users",
        data=json.dumps(body).encode(),
        method="POST",
        headers={
            "Content-Type": "application/json",
            "apikey": SECRET_KEY,
            "Authorization": f"Bearer {SERVICE_ROLE_KEY}",
        },
    )
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return response.status, ""
    except urllib.error.HTTPError as err:
        return err.code, err.read().decode("utf-8", errors="replace")[:200]


def main():
    failed = 0
    for user_id, username, display_name, password in USERS:
        status, detail = create(user_id, username, display_name, password)
        if status == 200:
            print(f"created {username} ({user_id})")
        elif status in (409, 422):
            print(f"exists  {username} ({user_id})")
        else:
            failed += 1
            print(f"FAIL    {username}: HTTP {status} {detail}")
    if failed:
        return 1
    print(f"fixture users ready: {len(USERS)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
