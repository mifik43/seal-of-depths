#!/usr/bin/env python3
import json,os,sys,tempfile
from pathlib import Path
sys.path.insert(0,str(Path(sys.argv[1]).resolve()/'deploy/server/auth'))
from qa_service import init_root,context_from_env,MODE

def refused(fn):
    try:fn()
    except (ValueError,KeyError,OSError):return True
    return False
with tempfile.TemporaryDirectory(prefix='qa-config-fixture-') as name:
    tmp=Path(name).resolve();origin='https://fixture.qa.invalid';root,instance=init_root(tmp,origin)
    env={'SEAL_QA_MODE':MODE,'SEAL_QA_SANDBOX':str(root),'SEAL_QA_INSTANCE':instance,'SEAL_QA_ORIGIN':origin}
    sentinel=tmp/'other-synthetic-store.json';sentinel.write_text('{"fixture":"untouched"}');sentinel.chmod(0o600);before=sentinel.read_bytes()
    assert refused(lambda:context_from_env({**env,'SEAL_ACCOUNT_STORE':str(sentinel)})) and sentinel.read_bytes()==before
    print('PASS conflicting account store path rejected without reading/writing fixture store')
    assert refused(lambda:context_from_env({**env,'SEAL_AUTH_DB':str(sentinel)})) and sentinel.read_bytes()==before
    print('PASS conflicting identity DB path rejected without modifying fixture store')
    root2,inst2=init_root(tmp,origin);(root2/'auth').rename(root2/'moved-auth');(root2/'auth').symlink_to(root2/'moved-auth',target_is_directory=True)
    env2={**env,'SEAL_QA_SANDBOX':str(root2),'SEAL_QA_INSTANCE':inst2}
    assert refused(lambda:context_from_env(env2));print('PASS symlinked QA auth directory rejected')
    root3,inst3=init_root(tmp,origin);(root3/'game/accounts.json').chmod(0o644)
    env3={**env,'SEAL_QA_SANDBOX':str(root3),'SEAL_QA_INSTANCE':inst3}
    assert refused(lambda:context_from_env(env3));print('PASS nonprivate QA game file rejected')
print('QA PRIVATE CONFIG: 4 checks passed')
