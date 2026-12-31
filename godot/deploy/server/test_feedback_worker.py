#!/usr/bin/env python3
"""Actual loopback TLS SMTP fixture. No external servers, user data or real recipients."""
import email
import email.policy
import json
import socket
import ssl
import subprocess
import tempfile
import threading
from pathlib import Path
from feedback_worker import Config, deliver, process, read_record, store

checks=0
def check(value):
    global checks
    assert value
    checks+=1

with tempfile.TemporaryDirectory() as directory:
    root=Path(directory)
    cert=root/"fixture.crt"; key=root/"fixture.key"
    subprocess.run(["openssl","req","-x509","-newkey","rsa:2048","-nodes","-days","1","-subj","/CN=localhost","-addext","subjectAltName=DNS:localhost","-keyout",str(key),"-out",str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    trusted=ssl.create_default_context(cafile=str(cert))
    server_context=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    server_context.load_cert_chain(cert,key)
    r={"schema":1,"receipt":"a"*64,"account_marker":"b"*64,"app_version":"0.59.3","message":"Синтетический отзыв\nTo: other@example.invalid","created_at":100,"status":"queued","attempts":0,"next_attempt":100}
    path=root/(r["receipt"]+".json")
    store(path,r)
    check(read_record(path)==r)
    check(path.stat().st_mode & 0o777==0o600)
    def exchange(outcome,context=trusted,mode="ssl"):
        sock=socket.socket()
        sock.bind(("127.0.0.1",0));sock.listen(1);sock.settimeout(4)
        port=sock.getsockname()[1]
        received=[]
        def fixture():
            try:
                raw,_=sock.accept();raw.settimeout(4)
                connection=server_context.wrap_socket(raw,server_side=True) if mode=="ssl" else raw
                file=connection.makefile("rwb")
                def respond(data):
                    file.write(data+b"\r\n");file.flush()
                respond(b"220 fixture")
                while True:
                    line=file.readline()
                    if not line:break
                    received.append(line)
                    command=line.split(b" ",1)[0].strip().upper()
                    if command==b"EHLO":
                        respond(b"250-hello\r\n250 STARTTLS" if mode=="starttls" and not isinstance(connection,ssl.SSLSocket) else b"250 hello")
                    elif command==b"STARTTLS":
                        respond(b"220 begin");file.close();connection=server_context.wrap_socket(connection,server_side=True);file=connection.makefile("rwb")
                    elif command==b"MAIL":respond(b"250 sender")
                    elif command==b"RCPT":respond(b"450 no" if outcome=="rcpt-451" else b"250 recipient")
                    elif command==b"DATA":
                        respond(b"354 end with dot");data=b""
                        while True:
                            part=file.readline()
                            if part==b".\r\n" or not part:break
                            data+=part
                        received.append(data)
                        if outcome=="disconnect":break
                        respond(b"451 retry" if outcome=="data-451" else b"250 accepted")
                    else:respond(b"250 fine")
                file.close();connection.close()
            except (OSError,ssl.SSLError):
                pass
            finally:sock.close()
        worker=threading.Thread(target=fixture,daemon=True);worker.start()
        config=Config("localhost",port,mode,"game@example.invalid","developer@example.invalid","","")
        result=deliver(r,config,context)
        worker.join(timeout=5)
        check(not worker.is_alive())
        return result,received
    status,lines=exchange("ok")
    check(status=="smtp_accepted")
    check(b"rcpt to:<developer@example.invalid>" in b"".join(lines).lower())
    payload=email.message_from_bytes(lines[-1],policy=email.policy.default)
    check(payload["To"]=="developer@example.invalid")
    check(payload["From"]=="game@example.invalid")
    check("Синтетический отзыв" in payload.get_content())
    check("Версия игры: 0.59.3" in payload.get_content())
    check(r["account_marker"] not in lines[-1].decode("ascii"))
    check(exchange("ok",mode="starttls")[0]=="smtp_accepted")
    check(exchange("ok",ssl.create_default_context())[0]=="failed")
    check(exchange("rcpt-451")[0]=="queued")
    check(exchange("data-451")[0]=="queued")
    check(exchange("disconnect")[0]=="uncertain")
    config=Config("localhost",465,"ssl","game@example.invalid","developer@example.invalid","","")
    calls=[]
    def retry(record,config):calls.append(1);return "queued"
    process(path,config,100,retry);check(read_record(path)["next_attempt"]==160)
    process(path,config,101,retry);check(len(calls)==1)
    for now in [160,280,520,1000]:process(path,config,now,retry)
    check(read_record(path)["status"]=="failed" and len(calls)==5)
    store(path,dict(r,status="sending",attempts=1))
    process(path,config,110,retry);check(read_record(path)["status"]=="uncertain")
    process(path,config,120,retry);check(len(calls)==5)
    store(path,r)
    process(path,config,100,lambda *_:"smtp_accepted")
    process(path,config,101,retry)
    check(read_record(path)["status"]=="smtp_accepted" and len(calls)==5)
    store(path,dict(r,recipient="bad@example.invalid"))
    try: read_record(path);raise AssertionError("extra recipient accepted")
    except ValueError:check(True)
print("Private TLS SMTP feedback worker:",checks,"checks passed")
