#!/usr/bin/env python3
"""Ask Jaeger and Prometheus about the running stack (needs the observability profile). Standard library only.

  python scripts/observe.py trace --service gateway --operation DELETE --expect teams-service,tasks-service,notifications-service
  python scripts/observe.py metric outbox_published_total
  python scripts/observe.py metric "sum by (service_name) (outbox_pending)"

trace   finds the newest traces of --service whose spans include --operation, prints the one that crosses the most services,
        and exits 1 when a service named in --expect is not part of it.
metric  runs an instant query against Prometheus and prints every series; exit 1 when there is none.

JAEGER_URL (default http://127.0.0.1:16686) and PROMETHEUS_URL (default http://127.0.0.1:9090) change the addresses.
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request

JAEGER = os.environ.get("JAEGER_URL", "http://127.0.0.1:16686").rstrip("/")
PROMETHEUS = os.environ.get("PROMETHEUS_URL", "http://127.0.0.1:9090").rstrip("/")
HIDDEN_LABELS = {"__name__", "job", "instance", "otel_scope_name", "otel_scope_version"}


def get_json(url):
    try:
        with urllib.request.urlopen(url, timeout=15) as response:
            return json.load(response)
    except (urllib.error.URLError, OSError) as err:
        sys.exit(f"Cannot reach {url}: {err}")


def trace(args):
    query = urllib.parse.urlencode({"service": args.service, "lookback": args.lookback, "limit": 50})
    traces = get_json(f"{JAEGER}/api/traces?{query}").get("data") or []
    best = None
    for item in traces:
        spans = item["spans"]
        if args.operation and not any(args.operation in span["operationName"] for span in spans):
            continue
        services = {item["processes"][span["processID"]]["serviceName"] for span in spans}
        if best is None or len(services) > len(best[1]):
            best = (item, services)
    if best is None:
        print(f"No trace of {args.service} with an operation containing '{args.operation}' was found.")
        return 1

    item, services = best
    print(f"trace {item['traceID']}: {len(item['spans'])} spans in {len(services)} services")
    for span in sorted(item["spans"], key=lambda s: s["startTime"]):
        print(f"  {item['processes'][span['processID']]['serviceName']:<22} {span['operationName']}")
    print("services: " + ", ".join(sorted(services)))
    missing = [name for name in args.expect.split(",") if name and name not in services]
    if missing:
        print("missing: " + ", ".join(missing))
        return 1
    return 0


def metric(args):
    url = f"{PROMETHEUS}/api/v1/query?{urllib.parse.urlencode({'query': args.query})}"
    result = get_json(url)["data"]["result"]
    for series in result:
        labels = ",".join(f'{k}="{v}"' for k, v in sorted(series["metric"].items()) if k not in HIDDEN_LABELS)
        print(f"{series['metric'].get('__name__', args.query)}{{{labels}}} = {series['value'][1]}")
    if not result:
        print("No series yet. Metrics are exported every 10 seconds and scraped every 10 seconds.")
        return 1
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    traces = sub.add_parser("trace")
    traces.add_argument("--service", default="gateway")
    traces.add_argument("--operation", default="")
    traces.add_argument("--expect", default="", help="comma separated service names the trace must contain")
    traces.add_argument("--lookback", default="1h")
    metrics = sub.add_parser("metric")
    metrics.add_argument("query")
    args = parser.parse_args()
    return trace(args) if args.command == "trace" else metric(args)


if __name__ == "__main__":
    sys.exit(main())
