"""Exercise 01: check migration file names the way the Supabase CLI orders them."""
import re

NAME = re.compile(r"^TODO$")  # TODO 1: 14 digits, an underscore, a lowercase slug, then .sql


def problems(names):
    """Return a list of messages; an empty list means the folder is fine."""
    found = []
    seen = set()
    for name in names:
        # TODO 2: add 'bad name: <name>' and continue when the name does not match NAME
        # TODO 3: add 'duplicate version: <version>' when an earlier name has the same first 14 digits
        pass
    valid = [name for name in names if NAME.match(name)]
    # TODO 4: add 'out of order: <name>' for every valid name that sorts before the valid name before it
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
