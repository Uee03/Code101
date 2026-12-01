"""Exercise 02: mirror the row level security policy private.can_see_team in Python."""

ALICE = {"role": "authenticated", "roles": ["admin"]}
BOB = {"role": "authenticated", "roles": ["member"]}
ANON = {"role": "anon"}
BOB_TEAMS = {"1", "2"}


def can_see_team(claims, member_of, team_id):
    """claims is the decoded token (a dict); member_of is the set of team ids the user belongs to."""
    # TODO 1: return False unless claims.get("role") == "authenticated" (anonymous callers have no GRANT at all)
    # TODO 2: return True when "admin" is in claims.get("roles", [])
    # TODO 3: otherwise return True only when team_id is in member_of
    return None


def can_write_through_data_api(claims, table):
    """The Data API only gets SELECT (migration 20261201000300); every write goes through the Edge Function."""
    # TODO 4: return the right answer for every caller and table
    return None


if __name__ == "__main__":
    print("alice sees team 1:", can_see_team(ALICE, set(), "1"))
    print("bob sees team 1:", can_see_team(BOB, BOB_TEAMS, "1"))
    print("bob sees team 3:", can_see_team(BOB, BOB_TEAMS, "3"))
    print("anonymous sees team 1:", can_see_team(ANON, BOB_TEAMS, "1"))
    print("bob writes tasks through the Data API:", can_write_through_data_api(BOB, "tasks"))
