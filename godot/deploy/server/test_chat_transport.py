#!/usr/bin/env python3
"""Actual C# transport against both current and old localhost servers."""
import hashlib
import json
import os
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path
new,old,exe,dll=map(Path,sys.argv[1:5])
exe=exe.resolve();dll=dll.resolve()
for project,mode in ((new,"new"),(old,"old"),(new,"disabled")):
    with tempfile.TemporaryDirectory() as temporary:
        root=Path(temporary);keys=[hashlib.sha256((mode+str(i)).encode()).hexdigest() for i in range(2)]
        key_file=root/"synthetic-fixture";key_file.write_text("\n".join(keys));key_file.chmod(0o600)
        db=root/"accounts.json";db.write_text(json.dumps({"schema":1,"accounts":{hashlib.sha256(k.encode()).hexdigest():[None]*4 for k in keys}}))
        with socket.socket() as sock:sock.bind(("127.0.0.1",0));port=sock.getsockname()[1]
        env=dict(os.environ,SEAL_PUBLIC_MODE="1",SEAL_ACCOUNT_STORE=str(db),XDG_DATA_HOME=str(root/"data"),XDG_CONFIG_HOME=str(root/"config"),XDG_CACHE_HOME=str(root/"cache"))
        if mode=="disabled":env["SEAL_CHAT_ENABLED"]="0"
        with (root/"server.log").open("w+") as log:
            process=subprocess.Popen(["godot","--headless","--path",str(project.resolve()),"--script","res://network/server.gd","--","--port",str(port)],env=env,stdout=log,stderr=log)
            try:
                for _ in range(100):
                    try:
                        with socket.create_connection(("127.0.0.1",port),.15):pass
                        break
                    except OSError:
                        if process.poll() is not None:raise AssertionError("host failed")
                        time.sleep(.1)
                else:raise AssertionError("host did not start")
                subprocess.run([str(exe),str(dll),"ws://127.0.0.1:"+str(port)+"/",str(key_file),mode],check=True,timeout=25)
            finally:
                process.terminate();process.wait(timeout=10);log.seek(0)
                if "SCRIPT ERROR" in log.read():raise RuntimeError("Godot script error")
