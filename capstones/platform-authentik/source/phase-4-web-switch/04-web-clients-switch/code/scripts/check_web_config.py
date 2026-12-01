#!/usr/bin/env python3
"""Check that a web client project was switched from Keycloak to Authentik. Standard library only.

  python scripts/check_web_config.py angular <folder of your web-angular project>
  python scripts/check_web_config.py react <folder of your web-react project>

It only reads text files and looks for the lines chapter 04 tells you to write. Exit code 0 when all are present.
"""
import sys
from pathlib import Path

ISSUER = "http://localhost:9000/application/o/tasks-teams/"
ANGULAR_ENVIRONMENT = [
    f"issuer: '{ISSUER}'",
    "clientId: 'tasks-clients'",
    "offline_access",
]
CHECKS = {
    "angular": [
        (file, text)
        for file in ("src/environments/environment.ts", "src/environments/environment.development.ts")
        for text in ANGULAR_ENVIRONMENT
    ] + [("src/app/auth/auth.config.ts", "strictDiscoveryDocumentValidation: false")],
    "react": [
        (".env", f"VITE_OIDC_AUTHORITY={ISSUER}"),
        (".env", "VITE_OIDC_CLIENT_ID=tasks-clients"),
        ("src/config.ts", "offline_access"),
    ],
}


def main():
    if len(sys.argv) != 3 or sys.argv[1] not in CHECKS:
        print(__doc__)
        return 2
    folder = Path(sys.argv[2])
    checks = CHECKS[sys.argv[1]]
    failed = 0
    for relative, text in checks:
        path = folder / relative
        if not path.is_file():
            print(f"FAIL {relative}: file not found")
            failed += 1
        elif text in path.read_text(encoding="utf-8"):
            print(f"OK   {relative} has {text}")
        else:
            print(f"FAIL {relative} lacks {text}")
            failed += 1
    print(f"{len(checks) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
