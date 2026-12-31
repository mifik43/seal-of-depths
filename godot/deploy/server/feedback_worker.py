#!/usr/bin/env python3
"""Private queue worker. Only fixed server-side addresses and verified TLS SMTP."""
import email.policy
import fcntl
import json
import os
import re
import smtplib
import ssl
import tempfile
import time
from dataclasses import dataclass
from email.message import EmailMessage
from pathlib import Path

RECEIPT = re.compile(r"[0-9a-f]{64}")
VERSION = re.compile(r"[0-9]{1,6}(?:\.[0-9]{1,6}){1,3}")
MAILBOX = re.compile(r"[A-Za-z0-9.!#$%&'*+/=?^_\x60{|}~-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,63}")
STATES = {"queued", "sending", "smtp_accepted", "failed", "uncertain"}
MAX_ATTEMPTS = 5

@dataclass(frozen=True)
class Config:
    host: str
    port: int
    mode: str
    sender: str
    recipient: str
    user: str
    password: str

    @classmethod
    def from_env(cls):
        def get(name):
            return os.environ.get("DEVELOPER_FEEDBACK_" + name, "")
        c = cls(get("SMTP_HOST"), int(get("SMTP_PORT")), get("SMTP_MODE"),
                get("FROM"), get("TO"), get("SMTP_USER"), get("SMTP_PASSWORD"))
        if (c.mode not in {"ssl", "starttls"} or not 1 <= c.port <= 65535
                or not re.fullmatch(r"[A-Za-z0-9.-]{1,253}", c.host)
                or not MAILBOX.fullmatch(c.sender) or not MAILBOX.fullmatch(c.recipient)
                or bool(c.user) != bool(c.password)):
            raise ValueError("Invalid feedback SMTP configuration")
        return c

def read_record(path):
    if path.is_symlink() or not path.is_file() or path.stat().st_size > 8192:
        raise ValueError("Invalid queue record")
    with path.open(encoding="utf-8") as file:
        r = json.load(file)
    expected = {"schema", "receipt", "account_marker", "app_version", "message", "created_at", "status", "attempts", "next_attempt"}
    if (not isinstance(r, dict) or set(r) != expected or r["schema"] != 1
            or not isinstance(r["receipt"], str) or not RECEIPT.fullmatch(r["receipt"])
            or path.name != r["receipt"] + ".json"
            or not isinstance(r["account_marker"], str) or not RECEIPT.fullmatch(r["account_marker"])
            or not isinstance(r["app_version"], str) or len(r["app_version"]) > 24 or not VERSION.fullmatch(r["app_version"])
            or not isinstance(r["message"], str) or not r["message"].strip()
            or len(r["message"]) > 1000 or len(r["message"].encode("utf-8")) > 2000
            or any((ord(c) < 32 and c not in "\n\t") or 127 <= ord(c) <= 159 for c in r["message"])
            or r["status"] not in STATES
            or any(type(r[k]) != int or r[k] < 0 for k in ("created_at", "attempts", "next_attempt"))
            or r["attempts"] > MAX_ATTEMPTS):
        raise ValueError("Invalid queue record")
    return r

def store(path, record):
    fd, temporary = tempfile.mkstemp(prefix=".worker-", suffix=".tmp", dir=path.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as file:
            json.dump(record, file, ensure_ascii=False, separators=(",", ":"))
            file.flush()
            os.fsync(file.fileno())
        os.replace(temporary, path)
        fd = os.open(path.parent, os.O_DIRECTORY)
        try:
            os.fsync(fd)
        finally:
            os.close(fd)
    finally:
        if os.path.exists(temporary):
            os.unlink(temporary)

def message(record, config):
    mail = EmailMessage(policy=email.policy.SMTP)
    mail["To"] = config.recipient
    mail["From"] = config.sender
    mail["Subject"] = "Seal of Depths — отзыв из игры"
    mail["Message-ID"] = "<feedback-" + record["receipt"] + "@" + config.sender.split("@")[1] + ">"
    mail.set_content("Версия игры: " + record["app_version"] + "\n\n" + record["message"], cte="quoted-printable")
    return mail.as_bytes()

def reply_status(code):
    return "queued" if 400 <= code < 500 else "failed"

def deliver(record, config, context=None):
    context = context or ssl.create_default_context()
    smtp = None
    data_started = False
    try:
        if config.mode == "ssl":
            smtp = smtplib.SMTP_SSL(config.host, config.port, timeout=15, context=context)
            smtp.ehlo()
        elif config.mode == "starttls":
            smtp = smtplib.SMTP(config.host, config.port, timeout=15)
            smtp.ehlo()
            smtp.starttls(context=context)
            smtp.ehlo()
        else:
            return "failed"
        if config.user:
            smtp.login(config.user, config.password)
        code, _ = smtp.mail(config.sender)
        if code != 250:
            return reply_status(code)
        code, _ = smtp.rcpt(config.recipient)
        if code not in (250, 251):
            return reply_status(code)
        data = message(record, config)
        data_started = True
        code, _ = smtp.data(data)
        return "smtp_accepted" if code == 250 else reply_status(code)
    except smtplib.SMTPResponseException as error:
        return reply_status(error.smtp_code)
    except (ssl.SSLCertVerificationError, smtplib.SMTPNotSupportedError):
        return "uncertain" if data_started else "failed"
    except (OSError, smtplib.SMTPException):
        # Disconnect after DATA may mean mail accepted. No automatic duplicate.
        return "uncertain" if data_started else "queued"
    finally:
        if smtp is not None:
            try:
                smtp.close()
            except OSError:
                pass

def process(path, config, now, sender=deliver):
    record = read_record(path)
    if record["status"] == "sending":
        record["status"] = "uncertain"
        store(path, record)
        return
    if record["status"] in {"smtp_accepted", "failed"} and now - record["created_at"] > 30 * 86400:
        path.unlink()
        return
    if record["status"] != "queued" or record["next_attempt"] > now:
        return
    if record["attempts"] >= MAX_ATTEMPTS:
        record["status"] = "failed"
        store(path, record)
        return
    record["status"] = "sending"
    record["attempts"] += 1
    store(path, record)
    status = sender(record, config)
    if status == "queued":
        if record["attempts"] >= MAX_ATTEMPTS:
            status = "failed"
        else:
            record["next_attempt"] = now + min(3600, 60 * 2 ** (record["attempts"] - 1))
    record["status"] = status
    store(path, record)

def run():
    os.umask(0o077)
    config = Config.from_env()
    root = Path(os.environ.get("SEAL_FEEDBACK_OUTBOX", "/feedback"))
    if not root.is_absolute() or not root.is_dir() or root.is_symlink():
        raise ValueError("Invalid feedback outbox")
    root.chmod(0o700)
    fd = os.open(root / ".worker.lock", os.O_CREAT | os.O_RDWR | os.O_NOFOLLOW, 0o600)
    with os.fdopen(fd, "w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        while True:
            paths = sorted(p for p in root.iterdir() if p.suffix == ".json" and RECEIPT.fullmatch(p.stem))
            if len(paths) > 512:
                raise ValueError("Feedback outbox exceeds limit")
            for path in paths:
                try:
                    process(path, config, int(time.time()))
                except (ValueError, KeyError, TypeError, OSError):
                    print("Feedback record unavailable; operator review required", flush=True)
            time.sleep(10)

if __name__ == "__main__":
    try:
        run()
    except Exception:
        raise SystemExit("Feedback worker unavailable; check private configuration and volume") from None
