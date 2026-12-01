#!/usr/bin/env python3
"""Look at and poke the message broker through its management HTTP API. Standard library only.

  python scripts/mq.py queues                                   queues with ready and unacknowledged message counts
  python scripts/mq.py peek notifications-service.events.dlq    show messages without removing them
  python scripts/mq.py publish task.assigned --body-file requests/task-assigned.json [--id <uuid>]
  python scripts/mq.py replay notifications-service.events.dlq  move every dead-lettered message back to the exchange

Login: RABBITMQ_USER and RABBITMQ_PASSWORD from the environment (the defaults match .env.example).
Management port: RABBITMQ_MANAGEMENT_PORT (default 15672). The vhost is the default one, "/".
"""
import argparse
import base64
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid

BASE = f"http://127.0.0.1:{os.environ.get('RABBITMQ_MANAGEMENT_PORT', '15672')}/api"
USER = os.environ.get("RABBITMQ_USER", "tasksteams")
PASSWORD = os.environ.get("RABBITMQ_PASSWORD", "tasksteams_mq_local_only")
EXCHANGE = "tasksteams.events"
VHOST = urllib.parse.quote("/", safe="")


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(BASE + path, data=data, method=method)
    request.add_header("Authorization", "Basic " + base64.b64encode(f"{USER}:{PASSWORD}".encode()).decode())
    request.add_header("Content-Type", "application/json")
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return json.load(response)
    except urllib.error.HTTPError as err:
        sys.exit(f"The broker answered {err.code}: {err.read().decode(errors='replace')[:300]}")
    except urllib.error.URLError as err:
        sys.exit(f"Cannot reach the management API at {BASE}: {err.reason}")


def get_messages(queue, count, requeue):
    body = {"count": count, "ackmode": "ack_requeue_true" if requeue else "ack_requeue_false", "encoding": "auto"}
    return call("POST", f"/queues/{VHOST}/{urllib.parse.quote(queue, safe='')}/get", body)


def publish(routing_key, payload, properties):
    body = {"properties": properties, "routing_key": routing_key, "payload": payload, "payload_encoding": "string"}
    return call("POST", f"/exchanges/{VHOST}/{EXCHANGE}/publish", body)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("queues")
    peek = sub.add_parser("peek")
    peek.add_argument("queue")
    peek.add_argument("--count", type=int, default=5)
    pub = sub.add_parser("publish")
    pub.add_argument("type", help="the event type, which is also the routing key, for example task.assigned")
    pub.add_argument("--body", help="payload as a JSON string")
    pub.add_argument("--body-file", help="payload from a file")
    pub.add_argument("--id", default=None, help="message id (a uuid); reuse one to simulate a duplicate delivery")
    replay = sub.add_parser("replay")
    replay.add_argument("queue", help="a dead-letter queue, for example notifications-service.events.dlq")
    args = parser.parse_args()

    if args.command == "queues":
        for queue in sorted(call("GET", f"/queues/{VHOST}"), key=lambda q: q["name"]):
            print(f"{queue['name']:<45} ready={queue.get('messages_ready', 0):<4} unacked={queue.get('messages_unacknowledged', 0):<4} consumers={queue.get('consumers', 0)}")
    elif args.command == "peek":
        messages = get_messages(args.queue, args.count, requeue=True)
        for message in messages:
            props = message.get("properties", {})
            print(f"{props.get('type')}  id={props.get('message_id')}  {message['payload']}")
        print(f"{len(messages)} message(s) shown; nothing was removed")
    elif args.command == "publish":
        text = args.body
        if args.body_file:
            with open(args.body_file, encoding="utf-8") as handle:
                text = handle.read()
        if text is None:
            sys.exit("Give --body or --body-file")
        properties = {
            "message_id": args.id or str(uuid.uuid4()),
            "type": args.type,
            "delivery_mode": 2,
            "content_type": "application/json",
            "headers": {"schema": 1},
        }
        result = publish(args.type, text, properties)
        print(f"message {properties['message_id']} routed: {result.get('routed')}")
    elif args.command == "replay":
        moved = 0
        for message in get_messages(args.queue, 1000, requeue=False):
            props = message.get("properties", {})
            if publish(props.get("type") or message["routing_key"], message["payload"], props).get("routed"):
                moved += 1
        print(f"{moved} message(s) moved back to {EXCHANGE}")


if __name__ == "__main__":
    main()
