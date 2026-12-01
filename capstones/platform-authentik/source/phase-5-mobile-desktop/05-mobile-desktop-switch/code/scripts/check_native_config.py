#!/usr/bin/env python3
"""Check that a mobile or desktop client project was switched from Keycloak to Authentik. Standard library only.

  python scripts/check_native_config.py flutter <folder of your mobile-flutter project>
  python scripts/check_native_config.py kotlin <folder of your mobile-kotlin project>
  python scripts/check_native_config.py desktop-c <folder of your desktop-c project>
  python scripts/check_native_config.py desktop-cpp <folder of your desktop-cpp project>

It only reads text files and looks for the lines chapter 05 tells you to write. Exit code 0 when all are present.
"""
import sys
from pathlib import Path

ISSUER = "http://localhost:9000/application/o/tasks-teams/"
SCOPES = "openid profile email offline_access tasks:read tasks:write"
CHECKS = {
    "flutter": [
        (file, text)
        for file in ("config/dev.json", "config/usb.json")
        for text in (f'"OIDC_ISSUER": "{ISSUER}"', '"OIDC_CLIENT_ID": "tasks-clients"')
    ],
    "kotlin": [
        ("app/build.gradle.kts", r'buildConfigField("String", "OIDC_CLIENT_ID", "\"tasks-clients\"")'),
        ("app/build.gradle.kts", 'buildConfigField("String", "OIDC_ISSUER", "\\"' + ISSUER + '\\"")'),
    ],
    "desktop-c": [
        ("src/config.h", f'#define TS_SCOPES "{SCOPES}"'),
        ("src/auth.c", '"%s%s.well-known/openid-configuration"'),
    ],
    "desktop-cpp": [
        ("src/core/Config.hpp", 'clientId{"tasks-clients"}'),
        ("src/core/Config.hpp", "offline_access"),
        ("src/auth/OidcClient.cpp", "ends_with('/')"),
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
