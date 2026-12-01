"""Exercise 1: every published port of a Compose file must be bound to 127.0.0.1.

Finish the two TODOs. Run it from this folder (the path points at the finished stack):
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
    # TODO 1: when the entry does not start with "127.0.0.1:", append it to the list bad.
    pass

# TODO 2: when bad is empty print "OK all published ports are loopback only" and exit with code 0.
# Otherwise print every bad entry (one per line) and exit with code 1.
