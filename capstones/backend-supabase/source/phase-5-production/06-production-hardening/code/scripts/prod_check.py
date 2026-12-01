#!/usr/bin/env python3
"""Check a production settings file before `supabase secrets set`. Standard library only.

  python scripts/prod_check.py --file .env.production.example

Every check prints PASS or FAIL. Exit code 0 means the file is ready; the template itself fails on purpose
because its <placeholders> are not filled in yet.
"""
import argparse
import sys
from urllib.parse import urlparse


def parse(text):
    values = {}
    for line in text.splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip()
    return values


def https_url(value):
    return value.startswith("https://") and "<" not in value and urlparse(value).hostname is not None


def cors_ok(value):
    origins = [item.strip() for item in value.split(",") if item.strip()]
    return bool(origins) and all(
        origin != "*" and https_url(origin) and urlparse(origin).hostname not in ("localhost", "127.0.0.1") and urlparse(origin).path == ""
        for origin in origins
    )


def database_ok(value):
    parts = urlparse(value)
    return (
        parts.scheme == "postgresql" and "<" not in value and (parts.username or "").startswith("tasks_app")
        and parts.password not in (None, "", "tasks_app_local_only", "postgres")
    )


def checks(values):
    return [
        ("AUTH_MODE is supabase or oidc", values.get("AUTH_MODE") in ("supabase", "oidc")),
        ("TOKEN_ISSUER is a filled-in https URL", https_url(values.get("TOKEN_ISSUER", ""))),
        ("JWKS_URL is a filled-in https URL", https_url(values.get("JWKS_URL", ""))),
        ("PUBLIC_BASE_URL is a filled-in https URL", https_url(values.get("PUBLIC_BASE_URL", ""))),
        ("CORS_ORIGINS has only https origins, no wildcard, no localhost", cors_ok(values.get("CORS_ORIGINS", ""))),
        ("TASKS_APP_DATABASE_URL uses the tasks_app role and a real password", database_ok(values.get("TASKS_APP_DATABASE_URL", ""))),
        ("no SUPABASE_ names and no service key in the file", not any(key.startswith("SUPABASE_") for key in values)
         and not any("service_role" in value or "sb_secret_" in value for value in values.values())),
    ]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--file", default=".env.production", help="the settings file to check")
    args = parser.parse_args()
    try:
        with open(args.file, encoding="utf-8") as handle:
            values = parse(handle.read())
    except OSError as err:
        print(f"cannot read {args.file}: {err}")
        return 2
    results = checks(values)
    for name, passed in results:
        print(("PASS  " if passed else "FAIL  ") + name)
    failed = sum(1 for _, passed in results if not passed)
    print(f"{len(results) - failed} passed, {failed} failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
