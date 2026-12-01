"""Exercise 2: the claims logic of the blueprint, as plain Python (no Docker needed).

The scope mapping "Tasks claims (scope openid)" turns a user into claims. Finish the two functions.
Run it:  python claims_for.py
"""
ROLE_FOR_GROUP = {"tasks-admins": "admin", "tasks-members": "member"}

USERS = {
    "alice": {"groups": ["tasks-admins"], "attributes": {"tasks_user_id": "a11ce000-0000-4000-8000-000000000001"},
              "uuid": "11111111-1111-4111-8111-111111111111"},
    "bob": {"groups": ["tasks-members"], "attributes": {"tasks_user_id": "b0b00000-0000-4000-8000-000000000002"},
            "uuid": "22222222-2222-4222-8222-222222222222"},
    "dave": {"groups": ["tasks-members", "book-club"], "attributes": {},
             "uuid": "44444444-4444-4444-8444-444444444444"},
    "erin": {"groups": ["book-club"], "attributes": {},
             "uuid": "55555555-5555-4555-8555-555555555555"},
}


def roles_for(groups):
    """Return the sorted list of roles for the group names; groups without a role are ignored."""
    # TODO 1: look every group name up in ROLE_FOR_GROUP, keep the ones that exist, remove duplicates, sort.
    return []


def subject_for(user):
    """Return the value of the sub claim: attributes.tasks_user_id when it is set, otherwise the user UUID."""
    # TODO 2: use the attribute when it is present and not empty, otherwise the uuid.
    return ""


for name, user in USERS.items():
    print(f"{name} roles={roles_for(user['groups'])} sub={subject_for(user)}")
