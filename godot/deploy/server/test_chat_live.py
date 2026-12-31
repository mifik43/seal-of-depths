#!/usr/bin/env python3
"""Actual closed WSS-protocol host over test-only local ws; all accounts synthetic."""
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

project=Path(sys.argv[1]).resolve();checks=0
def check(value,why):
    global checks
    assert value,why
    checks+=1
def send(ws,p):ws.send(json.dumps(p,ensure_ascii=False))
def recv(ws,kind,timeout=3):
    deadline=time.monotonic()+timeout
    while time.monotonic()<deadline:
        p=json.loads(ws.recv(timeout=max(.01,deadline-time.monotonic())))
        if p["type"]==kind:return p
    raise AssertionError("packet type not received: "+kind)
def quiet(ws,period=.22):
    deadline=time.monotonic()+period
    snapshots=0
    while time.monotonic()<deadline:
        try:p=json.loads(ws.recv(timeout=max(.01,deadline-time.monotonic())))
        except TimeoutError:break
        check(not p["type"].startswith("chat_"),"foreign chat leaked")
        if p["type"]=="roam_snapshot":snapshots+=1
    check(snapshots>0,"presence still works while chat is private")
def message(n,channel="common",target="",text="Синтетическое сообщение"):
    return {"type":"chat_send","nonce":format(n,"032x"),"channel":channel,"target":target,"text":text}
position={"world":"unity-0592","area":4,"x":4000,"y":0.12,"z":0,"yaw":0,"run":False,"fly":False,"swim":False,"wings":0}
def enter(ws,key,*,chat=True):
    send(ws,{"type":"login","version":6,"key":key});recv(ws,"profile")
    send(ws,dict(position,type="join_roam",version=6,room="ZLATO",name="Тестовый герой",origin=0,**{"class":0}))
    hello=recv(ws,"roam_welcome")
    check(hello["chat_version"]==1,"feature version")
    if chat:
        send(ws,{"type":"chat_hello"})
        return recv(ws,"chat_roster")["self"]
    return None

with tempfile.TemporaryDirectory() as temporary:
    root=Path(temporary);queue=root/"queue";queue.mkdir(mode=0o700)
    keys=[hashlib.sha256(("synthetic chat fixture "+str(i)).encode()).hexdigest() for i in range(5)]
    db=root/"accounts.json";db.write_text(json.dumps({"schema":1,"accounts":{hashlib.sha256(k.encode()).hexdigest():[None]*4 for k in keys}}))
    with socket.socket() as sock:sock.bind(("127.0.0.1",0));port=sock.getsockname()[1]
    env=dict(os.environ,SEAL_PUBLIC_MODE="1",SEAL_ACCOUNT_STORE=str(db),SEAL_FEEDBACK_OUTBOX=str(queue),XDG_DATA_HOME=str(root/"data"),XDG_CONFIG_HOME=str(root/"conf"),XDG_CACHE_HOME=str(root/"cache"))
    log=(root/"server.log").open("w+")
    process=subprocess.Popen(["godot","--headless","--path",str(project),"--script","res://network/server.gd","--","--port",str(port)],env=env,stdout=log,stderr=log)
    def client():return connect("ws://127.0.0.1:"+str(port),open_timeout=3)
    try:
        for i in range(100):
            try:
                with socket.create_connection(("127.0.0.1",port),.15):pass
                break
            except OSError:
                if process.poll() is not None:raise AssertionError("host failed")
                time.sleep(.1)
        else:raise AssertionError("host did not start")
        with client() as anon:
            send(anon,{"type":"chat_hello"});check(recv(anon,"chat_control")["status"]=="auth_required","anonymous denied")
        with client() as only:
            send(only,{"type":"login","version":6,"key":keys[4]});recv(only,"profile")
            send(only,{"type":"chat_hello"});check(recv(only,"chat_control")["status"]=="auth_required","not in real world denied")
        with client() as a,client() as b,client() as c,client() as legacy:
            aid=enter(a,keys[0]);bid=enter(b,keys[1]);cid=enter(c,keys[2]);enter(legacy,keys[3],chat=False)
            check(len({aid,bid,cid})==3 and all(len(i)==32 for i in (aid,bid,cid)),"distinct pseudonyms")
            # Consume roster updates before asserting no chat leak.
            recv(a,"chat_roster");recv(a,"chat_roster");recv(b,"chat_roster")
            send(a,dict(message(1),sender=bid));check(recv(a,"chat_ack")["status"]=="invalid","spoofed sender rejected")
            send(a,message(1,"party"));check(recv(a,"chat_ack")["status"]=="invalid","no fake party channel")
            send(a,message(1,text="x"*241));check(recv(a,"chat_ack")["status"]=="invalid","oversized text")
            send(a,message(1,text="<b>Тест</b>"));ma=recv(a,"chat_message")
            check(recv(a,"chat_ack")["status"]=="accepted","common accepted")
            check(ma["sender"]==aid and ma["label"].startswith("Игрок ") and ma["text"]=="<b>Тест</b>","server identity/plain text")
            check(recv(b,"chat_message")["id"]==ma["id"] and recv(c,"chat_message")["id"]==ma["id"],"closed common broadcast")
            quiet(legacy)
            send(a,message(1,text="<b>Тест</b>"));check(recv(a,"chat_ack")["status"]=="accepted","nonce retry deduplicated")
            quiet(b);quiet(c);quiet(legacy)
            time.sleep(.75)
            send(a,message(2,"direct",bid,"Лично"));dm=recv(a,"chat_message");recv(a,"chat_ack")
            check(recv(b,"chat_message")["id"]==dm["id"] and dm["target"]==bid,"direct recipient only")
            quiet(c);quiet(legacy)
            send(c,{"type":"chat_report","id":dm["id"],"reason":"abuse","app_version":"0.59.4"})
            check(recv(c,"chat_report_receipt")["status"]=="unavailable" and not list(queue.glob("*.json")),"foreign DM report denied")
            time.sleep(1.05)
            send(b,{"type":"chat_report","id":dm["id"],"reason":"abuse","app_version":"0.59.4"})
            check(recv(b,"chat_report_receipt")["status"]=="queued","explicit visible report queued")
            records=list(queue.glob("*.json"));check(len(records)==1,"one report")
            record=json.loads(records[0].read_text())
            check("Лично" in record["message"] and ma["label"] in record["message"] and "Тестовый герой" not in record["message"],"report minimal verified payload")
            check(all(k not in records[0].read_text() and hashlib.sha256(k.encode()).hexdigest() not in records[0].read_text() for k in keys),"no invite/credential digest in queue")
            time.sleep(.55)
            send(b,{"type":"chat_block","target":aid,"blocked":True});check(recv(b,"chat_control")["status"]=="blocked","block")
            check(aid in recv(b,"chat_roster")["blocked"],"server confirms own block")
            send(a,message(3,"direct",bid));check(recv(a,"chat_ack")["status"]=="unavailable","blocked DM")
            send(b,message(1,"direct",aid));check(recv(b,"chat_ack")["status"]=="unavailable","bilateral block")
            time.sleep(.8)
            send(a,message(4));recv(a,"chat_message");recv(a,"chat_ack");recv(c,"chat_message");quiet(b);quiet(legacy)
            # Refresh real presence then prove no chat history replay across reconnect.
            for ws in (a,b,c,legacy):send(ws,dict(position,type="roam_position"))
            b.close();time.sleep(.4);recv(a,"chat_roster");recv(c,"chat_roster")
            with client() as b2:
                check(enter(b2,keys[1])==bid,"stable pseudonym on reconnect")
                recv(a,"chat_roster");recv(c,"chat_roster")
                quiet(b2)
                send(b2,{"type":"chat_roster_request"});time.sleep(.55)
                send(b2,{"type":"chat_roster_request"});check(aid in recv(b2,"chat_roster")["blocked"],"block survives reconnect")
                send(b2,message(2,"direct",aid));check(recv(b2,"chat_ack")["status"] in ("unavailable","rate_limited"),"still blocked after reconnect")
                quiet(legacy)
    finally:
        process.terminate();process.wait(timeout=10);log.seek(0)
        if "SCRIPT ERROR" in log.read():raise RuntimeError("Godot script error in fixture")
        log.close()
print("Actual mixed-version closed chat protocol:",checks,"checks passed")
