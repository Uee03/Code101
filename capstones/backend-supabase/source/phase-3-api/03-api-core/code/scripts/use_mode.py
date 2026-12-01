#!/usr/bin/env python3
"""Choose how the API verifies tokens: copy the matching example to supabase/functions/.env. Standard library only.

  python scripts/use_mode.py supabase    tokens issued by Supabase Auth (self-contained stack)
  python scripts/use_mode.py oidc        tokens issued by Keycloak or Authentik (the clients work unchanged)

Restart the stack afterwards: supabase stop, then supabase start (the function environment is read at start).
"""
import shutil
import sys
from pathlib import Path

FUNCTIONS = Path(__file__).resolve().parent.parent / "supabase" / "functions"


def main(argv):
    if len(argv) != 2 or argv[1] not in ("supabase", "oidc"):
        print(__doc__)
        return 2
    source = FUNCTIONS / f".env.{argv[1]}.example"
    target = FUNCTIONS / ".env"
    shutil.copyfile(source, target)
    print(f"mode {argv[1]}: copied {source.name} to {target.name}; restart the stack (supabase stop, supabase start)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
