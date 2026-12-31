#!/usr/bin/env python3
"""Synthetic live Godot WebSocket test. Requires websockets and imported project."""
import hashlib
import json
import os
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path
from websockets.sync.client import connect

project = Path(sys.argv[1]).resolve()
with tempfile.TemporaryDirectory() as temporary:
    root = Path(temporary)
    queue = root / "queue"
    queue.mkdir(mode=0o700)
    accounts = root / "accounts.json"
    key = hashlib.sha256(b"synthetic invite only").hexdigest()
    other = hashlib.sha256(b"second synthetic invite only").hexdigest()
    third = hashlib.sha256(b"third synthetic invite only").hexdigest()
    accounts.write_text(json.dumps({"schema":1,"accounts":{hashlib.sha256(k.encode()).hexdigest():[None]*4 for k in (key,other,third)}}))
    with socket.socket() as sock:
        sock.bind(("127.0.0.1",0))
        port=sock.getsockname()[1]
    env = dict(os.environ, SEAL_PUBLIC_MODE="1", SEAL_ACCOUNT_STORE=str(accounts),
               SEAL_FEEDBACK_OUTBOX=str(queue), XDG_DATA_HOME=str(root/"data"),
               XDG_CONFIG_HOME=str(root/"config"), XDG_CACHE_HOME=str(root/"cache"))
    def start():
        process=subprocess.Popen(["godot","--headless","--path",str(project),"--script","res://network/server.gd","--","--port",str(port)],env=env,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
        for _ in range(100):
            try:
                with socket.create_connection(("127.0.0.1",port),.15):pass
                return process
            except OSError:
                if process.poll() is not None:break
                time.sleep(.1)
        if process.poll() is None:process.terminate();process.wait(timeout=10)
        raise RuntimeError(process.stderr.read().decode()[:2000])
    def stop(process):
        process.terminate();process.wait(timeout=10)
        errors=process.stderr.read().decode()
        if "SCRIPT ERROR" in errors: raise RuntimeError(errors)
    def client():
        return connect("ws://127.0.0.1:"+str(port),open_timeout=3)
    def send(ws, payload):
        ws.send(json.dumps(payload,ensure_ascii=False))
        return json.loads(ws.recv(timeout=4))
    def login(ws, invitation):
        assert send(ws,{"type":"login","version":6,"key":invitation})["type"]=="profile"
    def msg(i,body="Синтетическое сообщение"):
        return {"type":"developer_feedback","id":format(i,"032x"),"app_version":"0.59.3","message":body}
    count=0
    def check(value):
        global count
        assert value
        count+=1
    process=start()
    print("Local test host ready",flush=True)
    try:
        with client() as anon:
            check(send(anon,msg(1))["status"]=="auth_required")
            check(not list(queue.glob("*.json")))
        with client() as ws:
            login(ws,key)
            check(send(ws,dict(msg(1),recipient="attacker@example.invalid"))["status"]=="invalid")
            check(send(ws,msg(1,"a"*1001))["status"]=="invalid")
            check(send(ws,msg(1,"x\r\n"))["status"]=="invalid")
            check(send(ws,msg(1,"Я"*600))["status"]=="queued")
            time.sleep(.55)
            check(send(ws,msg(1,"Я"*600))["status"]=="queued")
            time.sleep(.55)
            check(send(ws,msg(1,"другое"))["status"]=="conflict")
            for i in [2,3]:
                time.sleep(.55);check(send(ws,msg(i))["status"]=="queued")
            time.sleep(.55);check(send(ws,msg(4))["status"]=="rate_limited")
            check(len(list(queue.glob("*.json")))==3)
    finally:
        stop(process)
    process=start()
    print("Local test host ready",flush=True)
    try:
        with client() as ws:
            login(ws,key)
            check(send(ws,msg(4))["status"]=="rate_limited")
            time.sleep(.55);check(send(ws,msg(2))["status"]=="queued")
        with client() as ws:
            login(ws,other)
            time.sleep(.55);check(send(ws,msg(2))["status"]=="queued")
            check(len(list(queue.glob("*.json")))==4)
        if len(sys.argv)==4:
            print("Testing actual C# transport",flush=True)
            time.sleep(.6)
            key_path=root/"synthetic.key";key_path.write_text(third);key_path.chmod(0o600)
            subprocess.run([sys.argv[2],sys.argv[3],"ws://127.0.0.1:"+str(port)+"/",str(key_path)],check=True,timeout=25)
            key_path.unlink()
            check(len(list(queue.glob("*.json")))==5)
        # Fill queue with synthetic placeholders and verify hard bounded rejection.
        for i in range(512-len(list(queue.glob("*.json")))):
            (queue/("fixture-%04d.tmp"%i)).write_text("")
        with client() as ws:
            login(ws,other);time.sleep(.55);check(send(ws,msg(6))["status"]=="full")
        for file in queue.glob("fixture-*.tmp"):file.unlink()
    finally:
        stop(process)
    for path in queue.glob("*.json"):
        record=json.loads(path.read_text())
        check(set(record)=={"schema","receipt","account_marker","app_version","message","created_at","status","attempts","next_attempt"})
        check(all(k not in path.read_text() and hashlib.sha256(k.encode()).hexdigest() not in path.read_text() for k in (key,other,third)))
        check(path.stat().st_mode & 0o777==0o600)
    print("Live Godot authenticated feedback:",count,"checks passed")
