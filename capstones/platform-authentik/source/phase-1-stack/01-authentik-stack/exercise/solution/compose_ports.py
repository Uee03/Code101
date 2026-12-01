"""Exercise 1: every published port of a Compose file must be bound to 127.0.0.1.

Solution. Run it from this folder (the path points at the finished stack):
  python compose_ports.py ../../code/docker-compose.yml
"""
import re
import sys
from pathlib import Path

path = Path(sys.argv[1] if len(sys.argv) > 1 else "docker-compose.yml")
text = path.read_text(encoding="utf-8")

# A published port is a list item that ends in :digits, optionally inside double quotes.
published = re.findall(r'^\s+-\s+"?([^"\s]+:\d+)"?\s*$', text, flags=re.MULTILINE)
print(f"{len(published)} published port line(s) found")

bad = []
for entry in published:
    if not entry.startswith("127.0.0.1:"):
        bad.append(entry)

if not bad:
    print("OK all published ports are loopback only")
    sys.exit(0)
for entry in bad:
    print(f"NOT loopback only: {entry}")
sys.exit(1)
