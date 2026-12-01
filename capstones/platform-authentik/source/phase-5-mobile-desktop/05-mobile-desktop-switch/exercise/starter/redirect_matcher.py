"""Exercise 5: which redirect addresses does the Authentik provider accept? (no Docker needed)

Authentik compares a redirect address with the registered ones: "strict" means identical text,
"regex" means the whole address must match the pattern (re.fullmatch). The kind (authorization or logout) must match too.
Finish is_allowed and read the output.
Run it:  python redirect_matcher.py
"""
import re

REGISTERED = [
    ("authorization", "strict", "http://localhost:4200/auth/callback"),
    ("authorization", "strict", "http://localhost:5173/auth/callback"),
    ("authorization", "strict", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "regex", r"http://127\.0\.0\.1:\d+/callback"),
    ("logout", "strict", "http://localhost:4200/login"),
    ("logout", "strict", "http://localhost:5173/login"),
    ("logout", "strict", "com.code101.tasks:/logout"),
]

CANDIDATES = [
    ("authorization", "http://localhost:4200/auth/callback"),
    ("authorization", "http://localhost:4200/auth/callback/"),
    ("authorization", "http://127.0.0.1:51234/callback"),
    ("authorization", "http://127.0.0.1/callback"),
    ("authorization", "http://127.0.0.1:51234/callback/evil"),
    ("authorization", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "com.code101.tasks:/logout"),
    ("logout", "http://localhost:5173/login"),
]


def is_allowed(kind, uri):
    """True when a registered entry of the same kind accepts the address."""
    # TODO: loop over REGISTERED; skip entries of another kind; for "strict" compare with ==,
    # for "regex" use re.fullmatch(pattern, uri); return True on the first match, False at the end.
    return False


for kind, uri in CANDIDATES:
    print(f"{'ACCEPT' if is_allowed(kind, uri) else 'REFUSE'} {kind} {uri}")
