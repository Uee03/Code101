"""Exercise 5: which redirect addresses does the Authentik provider accept? (no Docker needed)

Solution. Run it:  python redirect_matcher.py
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
    for registered_kind, mode, pattern in REGISTERED:
        if registered_kind != kind:
            continue
        if mode == "strict" and uri == pattern:
            return True
        if mode == "regex" and re.fullmatch(pattern, uri):
            return True
    return False


for kind, uri in CANDIDATES:
    print(f"{'ACCEPT' if is_allowed(kind, uri) else 'REFUSE'} {kind} {uri}")
