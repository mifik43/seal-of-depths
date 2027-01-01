"""Private 0.59.6 identity-store candidate; not an HTTP endpoint or deployment.
Game server remains the sole writer of the character/account store.
A production adapter must supply trusted connection metadata, HTTPS and mail config.
"""
from __future__ import annotations
import hashlib, hmac, os, re, secrets, sqlite3, stat, time
from pathlib import Path
from typing import Callable

_EMAIL=re.compile(r"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)+$")
HEX64=re.compile(r"^[0-9a-f]{64}$")
CODE=re.compile(r"^[0-9]{8}$")
TTL=600
SESSION_TTL=30*24*3600
MAX_TRIES=5

def normalize_email(value:str)->str:
    if not isinstance(value,str): raise ValueError("email")
    value=value.strip()
    if len(value)>254 or not _EMAIL.fullmatch(value) or len(value.split('@',1)[0])>64: raise ValueError("email")
    local,domain=value.rsplit('@',1)
    if local.startswith('.') or local.endswith('.') or '..' in local or any(not part or part.startswith('-') or part.endswith('-') or len(part)>63 for part in domain.split('.')):
        raise ValueError("email")
    # Keep local part unchanged. Do not silently merge aliases or provider addresses.
    return local+'@'+domain.lower()

def sha(value:str)->str:
    return hashlib.sha256(value.encode("ascii")).hexdigest()

class IdentityStore:
    def __init__(self,path:Path,key:bytes,clock:Callable[[],float]=time.time):
        if len(key)<32: raise ValueError("at least 256 bits of private HMAC material")
        self.path=Path(path);self.key=key;self.clock=clock
        self.path.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
        if self.path.parent.stat().st_mode & 0o077: raise ValueError("identity directory must be private")
        try:
            fd=os.open(self.path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600);os.close(fd)
        except FileExistsError: pass
        info=self.path.lstat()
        if not stat.S_ISREG(info.st_mode) or info.st_mode & 0o077: raise ValueError("identity store must be private regular file")
        with self._connect() as con:
            con.executescript("""
            CREATE TABLE IF NOT EXISTS identities(
                id TEXT PRIMARY KEY, email TEXT NOT NULL UNIQUE, created INTEGER NOT NULL,
                kind TEXT NOT NULL CHECK(kind IN ('legacy','email')));
            CREATE TABLE IF NOT EXISTS challenges(
                id TEXT PRIMARY KEY, email TEXT NOT NULL, digest TEXT NOT NULL,
                expires INTEGER NOT NULL, attempts INTEGER NOT NULL DEFAULT 0,
                ready INTEGER NOT NULL DEFAULT 0, used INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS mail_limits(
                email TEXT NOT NULL, source TEXT NOT NULL, time INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS mail_limits_time ON mail_limits(time);
            CREATE TABLE IF NOT EXISTS sessions(
                digest TEXT PRIMARY KEY, account_id TEXT NOT NULL REFERENCES identities(id),
                expires INTEGER NOT NULL);
            """)
            if "kind" not in {row[1] for row in con.execute("PRAGMA table_info(identities)")}:
                raise ValueError("identity store requires explicit account kind; old prototype data must be migrated offline")
    def _connect(self):
        con=sqlite3.connect(self.path,timeout=10,isolation_level=None)
        con.execute("PRAGMA foreign_keys=ON")
        con.execute("PRAGMA busy_timeout=10000")
        return con
    def _digest_code(self,request_id:str,email:str,code:str)->str:
        return hmac.new(self.key,(request_id+"\0"+email+"\0"+code).encode(),hashlib.sha256).hexdigest()
    def request_code(self,email:str,source:str,send_mail:Callable[[str,str],None])->str|None:
        """Return opaque challenge ID (or None). Adapter must use generic public response.
        source is trusted reverse-proxy connection identity, never client-supplied.
        No user account exists until a valid challenge is redeemed.
        """
        email=normalize_email(email)
        if not isinstance(source,str) or not source or len(source)>128: raise ValueError("source")
        now=int(self.clock()); rid=secrets.token_urlsafe(24);code=f"{secrets.randbelow(10**8):08d}"
        source=hmac.new(self.key,source.encode(),hashlib.sha256).hexdigest()
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            con.execute("DELETE FROM mail_limits WHERE time<?",(now-900,))
            con.execute("DELETE FROM challenges WHERE expires<?",(now-900,))
            con.execute("DELETE FROM sessions WHERE expires<?",(now,))
            if (con.execute("SELECT COUNT(*) FROM mail_limits WHERE email=?",(email,)).fetchone()[0]>=3
                or con.execute("SELECT COUNT(*) FROM mail_limits WHERE source=? AND time>=?",(source,now-600)).fetchone()[0]>=5
                or con.execute("SELECT COUNT(*) FROM mail_limits WHERE time>=?",(now-60,)).fetchone()[0]>=30):
                con.rollback();return None
            con.execute("INSERT INTO mail_limits VALUES(?,?,?)",(email,source,now))
            # Only the newest issued code is redeemable; older codes remain invalid.
            con.execute("UPDATE challenges SET used=1 WHERE email=? AND used=0",(email,))
            con.execute("INSERT INTO challenges(id,email,digest,expires) VALUES(?,?,?,?)",(rid,email,self._digest_code(rid,email,code),now+TTL))
            con.commit()
        try:
            send_mail(email,code)
        except Exception:
            # Do not log recipient, code or SMTP credentials.
            with self._connect() as con: con.execute("UPDATE challenges SET used=1 WHERE id=?",(rid,))
            return None
        with self._connect() as con:
            if con.execute("UPDATE challenges SET ready=1 WHERE id=? AND used=0",(rid,)).rowcount!=1:return None
        return rid
    def redeem(self,request_id:str,code:str,*,existing_verified_account_id:str|None=None)->tuple[str,str]|None:
        """One-time code -> session. Existing ID is internal only; game server must
        authenticate the legacy invitation before allowing link. Never accept it
        from client JSON. Reject a conflicting existing email/account mapping.
        """
        if not isinstance(request_id,str) or len(request_id)!=32 or not isinstance(code,str) or not CODE.fullmatch(code):return None
        if existing_verified_account_id is not None and not HEX64.fullmatch(existing_verified_account_id):raise ValueError("account ID")
        now=int(self.clock()); token=secrets.token_hex(32)
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            row=con.execute("SELECT email,digest,expires,attempts,ready,used FROM challenges WHERE id=?",(request_id,)).fetchone()
            if not row or row[2]<=now or row[3]>=MAX_TRIES or not row[4] or row[5]:con.rollback();return None
            email,digest,*_=row
            con.execute("UPDATE challenges SET attempts=attempts+1 WHERE id=?",(request_id,))
            if not hmac.compare_digest(digest,self._digest_code(request_id,email,code)):con.commit();return None
            # Consume even if link conflicts, to prevent cross-account retries.
            con.execute("UPDATE challenges SET used=1 WHERE id=?",(request_id,))
            existing=con.execute("SELECT id,kind FROM identities WHERE email=?",(email,)).fetchone()
            if existing_verified_account_id is not None:
                if existing and (existing[0]!=existing_verified_account_id or existing[1]!="legacy"):con.commit();return None
                bound=con.execute("SELECT email FROM identities WHERE id=?",(existing_verified_account_id,)).fetchone()
                if bound and bound[0]!=email:con.commit();return None
            account_id=existing[0] if existing else (existing_verified_account_id or secrets.token_hex(32))
            has_provider=con.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='provider_accounts'").fetchone()
            if has_provider and con.execute("SELECT 1 FROM provider_accounts WHERE id=?",(account_id,)).fetchone():
                con.commit();return None
            if has_provider and con.execute("SELECT 1 FROM provider_sessions WHERE digest=?",(sha(token),)).fetchone():
                con.commit();return None
            if not existing:
                # Explicit kind protects against accidental reuse of a legacy digest as a new email identity.
                kind="legacy" if existing_verified_account_id is not None else "email"
                if con.execute("SELECT 1 FROM identities WHERE id=?",(account_id,)).fetchone():con.commit();return None
                con.execute("INSERT INTO identities VALUES(?,?,?,?)",(account_id,email,now,kind))
            con.execute("INSERT INTO sessions VALUES(?,?,?)",(sha(token),account_id,now+SESSION_TTL))
            con.commit()
        return account_id,token
    def authenticate(self,token:str)->str|None:
        row=self.introspect(token)
        return row[0] if row else None
    def introspect(self,token:str)->tuple[str,str]|None:
        if not isinstance(token,str) or not HEX64.fullmatch(token):return None
        with self._connect() as con:
            row=con.execute("SELECT identities.id,identities.kind FROM sessions JOIN identities ON sessions.account_id=identities.id WHERE sessions.digest=? AND sessions.expires>?",(sha(token),int(self.clock()))).fetchone()
            if row and con.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='provider_accounts'").fetchone():
                if con.execute("SELECT 1 FROM provider_accounts WHERE id=?",(row[0],)).fetchone():return None
                if con.execute("SELECT 1 FROM provider_sessions WHERE digest=?",(sha(token),)).fetchone():return None
        return tuple(row) if row else None
    def logout(self,token:str)->None:
        if isinstance(token,str) and HEX64.fullmatch(token):
            with self._connect() as con:
                con.execute("BEGIN IMMEDIATE")
                con.execute("DELETE FROM sessions WHERE digest=?",(sha(token),))
                if con.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='provider_sessions'").fetchone():
                    con.execute("DELETE FROM provider_sessions WHERE digest=?",(sha(token),))
                con.commit()
