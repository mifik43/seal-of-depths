"""Loopback-only JSON test service, stdlib Python 3.11+."""
from __future__ import annotations

import argparse
import json
import logging
import os
import sqlite3
import threading
import time
from collections import defaultdict, deque
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse, parse_qs

from economy import Economy, EconomyError, fail

MAX_BODY = 24 * 1024
LOG = logging.getLogger("unity-market")


class LocalServer(ThreadingHTTPServer):
    daemon_threads = True

    def __init__(self, address, economy, sweep_interval=5):
        self.economy = economy
        self.stop_event = threading.Event()
        self.sweep_interval = sweep_interval
        self.limiter = defaultdict(deque)
        self.limit_lock = threading.Lock()
        super().__init__(address, Handler)
        self.sweeper = threading.Thread(target=self.sweep_loop, daemon=True)
        self.sweeper.start()

    def sweep_loop(self):
        while not self.stop_event.wait(self.sweep_interval):
            try:
                self.economy.sweep()
            except sqlite3.Error:
                LOG.warning("Expiry sweep failed; will retry")

    def server_close(self):
        self.stop_event.set()
        super().server_close()
        if hasattr(self, "sweeper"):
            self.sweeper.join(timeout=2)

    def rate_limit(self, ip, auth):
        # Local test safeguard; production proxy must separately limit
        # account creation, failed sign-ins, connections and request bytes.
        now = time.monotonic()
        limit = 12 if auth else 240
        key = (ip, auth)
        with self.limit_lock:
            for k in list(self.limiter):
                if not self.limiter[k] or self.limiter[k][-1] <= now-60:
                    del self.limiter[k]
            bucket = self.limiter[key]
            while bucket and bucket[0] <= now-60:
                bucket.popleft()
            if len(bucket) >= limit:
                fail(429, "rate_limit", "Too many requests; wait a minute")
            bucket.append(now)


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("Duplicate JSON field")
        result[key] = value
    return result


class Handler(BaseHTTPRequestHandler):
    server_version = "SealMarket/0.1"
    protocol_version = "HTTP/1.1"

    def setup(self):
        self.request.settimeout(8)
        super().setup()

    def log_message(self, fmt, *args):
        # Never log raw request URLs, headers, tokens or passwords.
        LOG.info("market request from local client")

    def send_json(self, status, value):
        raw = json.dumps(value, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Length", str(len(raw)))
        self.send_header("Connection", "close")
        self.end_headers()
        self.wfile.write(raw)
        self.close_connection = True

    def read_body(self):
        if self.headers.get("Transfer-Encoding"):
            fail(400, "invalid_body", "Chunked transfer is unsupported")
        lengths = self.headers.get_all("Content-Length", [])
        if len(lengths) != 1:
            fail(400, "invalid_body", "Content-Length required")
        try:
            length = int(lengths[0])
        except ValueError:
            fail(400, "invalid_body", "Invalid Content-Length")
        if not 1 <= length <= MAX_BODY:
            fail(413, "body_limit", "Request body too large or empty")
        if self.headers.get_content_type() != "application/json":
            fail(415, "media_type", "application/json required")
        try:
            raw = self.rfile.read(length)
            if len(raw) != length:
                raise ValueError("Short body")
            obj = json.loads(raw, object_pairs_hook=unique_object, parse_constant=lambda _: (_ for _ in ()).throw(ValueError()))
        except (ValueError, UnicodeDecodeError, RecursionError, TimeoutError):
            fail(400, "invalid_json", "Malformed JSON body")
        if not isinstance(obj, dict):
            fail(400, "invalid_body", "JSON object required")
        return obj

    def bearer(self):
        headers = self.headers.get_all("Authorization", [])
        if len(headers) != 1 or not headers[0].startswith("Bearer "):
            fail(401, "unauthorized", "Bearer token required")
        return headers[0][7:]

    def handle_api(self, post):
        path = urlparse(self.path)
        if path.scheme or path.netloc or path.fragment or not path.path.startswith("/v1/"):
            fail(404, "not_found", "Not found")
        resource = path.path[4:]
        auth = resource in ("register", "login")
        self.server.rate_limit(self.client_address[0], auth)
        economy = self.server.economy
        if not post:
            if resource == "health" and not path.query:
                return 200, {"ok": True, "service": "virtual-market"}
            try:
                values=parse_qs(path.query, keep_blank_values=True, max_num_fields=4)
            except ValueError:
                fail(400,"invalid_query","Invalid query")
            if any(len(v)!=1 for v in values.values()) or (values and resource not in ("listings","history")):
                fail(400,"invalid_query","Invalid query")
            return 200, economy.read(self.bearer(), resource, {k:v[0] for k,v in values.items()})
        if path.query:
            fail(400, "invalid_query", "POST does not accept query fields")
        body = self.read_body()
        if auth:
            if set(body) != {"username", "password"}:
                fail(400, "invalid_fields", "Expected username and password")
            return (201 if resource=="register" else 200), (economy.register(body["username"], body["password"]) if resource=="register"
                                                           else economy.login(body["username"], body["password"]))
        if resource == "logout":
            if body:
                fail(400,"invalid_fields","Expected empty object")
            return 200,economy.logout(self.bearer())
        return 200,economy.mutate(self.bearer(), resource, body)

    def process(self, post):
        try:
            status,value=self.handle_api(post)
            self.send_json(status,value)
        except EconomyError as e:
            self.send_json(e.status,{"error":e.code,"message":e.message})
        except (BrokenPipeError,ConnectionResetError):
            self.close_connection=True
        except sqlite3.Error:
            LOG.exception("Database failure")
            self.send_json(503,{"error":"unavailable","message":"Database temporarily unavailable"})
        except Exception:
            # Defensive response; never serialize exception text or secrets.
            LOG.exception("Unexpected internal API error")
            self.send_json(500,{"error":"internal","message":"Internal error"})

    def do_GET(self):
        self.process(False)

    def do_POST(self):
        self.process(True)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--db", default="market.sqlite3")
    parser.add_argument("--port", type=int, default=8765)
    args=parser.parse_args()
    if not 1024<=args.port<=65535:
        parser.error("port must be 1024..65535")
    os.umask(0o077)
    logging.basicConfig(level=logging.INFO,format="%(levelname)s %(message)s")
    econ=Economy(Path(args.db))
    with LocalServer(("127.0.0.1",args.port),econ) as http:
        print(f"Virtual market ready on loopback http://127.0.0.1:{args.port}; no real payments",flush=True)
        try:
            http.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__=="__main__":
    main()
