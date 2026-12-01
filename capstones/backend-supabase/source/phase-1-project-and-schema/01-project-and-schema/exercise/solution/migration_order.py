"""Exercise 01: check migration file names the way the Supabase CLI orders them."""
import re

NAME = re.compile(r"^\d{14}_[a-z0-9_]+\.sql$")


def problems(names):
    """Return a list of messages; an empty list means the folder is fine."""
    found = []
    seen = set()
    for name in names:
        if not NAME.match(name):
            found.append(f"bad name: {name}")
            continue
        version = name[:14]
        if version in seen:
            found.append(f"duplicate version: {version}")
        seen.add(version)
    valid = [name for name in names if NAME.match(name)]
    for earlier, later in zip(valid, valid[1:]):
        if later < earlier:
            found.append(f"out of order: {later}")
    return found


if __name__ == "__main__":
    good = ["20261201000100_platform_baseline.sql", "20261201000200_api_support.sql"]
    bad = [
        "20261201000200_api_support.sql",
        "20261201000100_platform_baseline.sql",
        "2026-12-01_notes.sql",
        "20261201000200_again.sql",
    ]
    print("good:", problems(good))
    print("bad:", problems(bad))
