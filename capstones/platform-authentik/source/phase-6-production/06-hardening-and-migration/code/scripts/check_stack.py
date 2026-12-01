#!/usr/bin/env python3
"""Check that the local Authentik stack answers. Standard library only.

  python scripts/check_stack.py [base_url]

Asks /-/health/live/ and /-/health/ready/ (both answer HTTP 200 when healthy).
Exit code 0 when both answer 200.
"""
import sys
import urllib.error
import urllib.request

BASE_URL = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:9000").rstrip("/")


def status(url):
    try:
        with urllib.request.urlopen(url, timeout=10) as response:
            return response.status
    except urllib.error.HTTPError as err:  # the server answered with an error status
        return err.code
    except OSError as err:  # connection refused, timeout, reset
        return f"no answer ({err})"


def main():
    healthy = True
    for name in ("live", "ready"):
        url = f"{BASE_URL}/-/health/{name}/"
        code = status(url)
        print(f"{name:<5} {url} {code}")
        healthy = healthy and code == 200
    return 0 if healthy else 1


if __name__ == "__main__":
    sys.exit(main())
