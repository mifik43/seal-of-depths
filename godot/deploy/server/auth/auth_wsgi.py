"""Private WSGI identity adapter for 0.59.6.
Run behind separately reviewed HTTPS reverse proxy. Internal endpoints must not
be published; both trusted route isolation and a 256-bit service credential
are required. The public requests accept no user-provided account IDs.
"""
from __future__ import annotations
import hmac,json,re,secrets
from typing import Callable
from email_identity import IdentityStore,HEX64

MAX_BODY=4096
MAX_RESPONSE=2048
ROUTES={
 '/v1/email/start':{'email'},
 '/v1/email/verify':{'challenge','code'},
 '/v1/logout':{'token'},
 '/internal/session':{'token'},
 '/internal/link':{'challenge','code','account_id'},
}

class AuthApplication:
 def __init__(self,store:IdentityStore,mail:Callable[[str,str],None],internal_secret:str):
  if not isinstance(internal_secret,str) or not HEX64.fullmatch(internal_secret):
   raise ValueError("private internal credential required")
  self.store=store
  self.mail=mail
  self.internal_secret=internal_secret

 @staticmethod
 def _response(start,status,data):
  payload=json.dumps(data,ensure_ascii=False,separators=(',',':')).encode('utf-8')
  if len(payload)>MAX_RESPONSE:raise RuntimeError('response budget')
  start(status,[('Content-Type','application/json; charset=utf-8'),
                ('Cache-Control','no-store'),('Pragma','no-cache'),
                ('X-Content-Type-Options','nosniff'),('Content-Length',str(len(payload)))])
  return [payload]

 @staticmethod
 def _input(env,expected,max_body=MAX_BODY):
  if env.get('CONTENT_TYPE','').split(';',1)[0].strip().lower()!='application/json':raise ValueError('type')
  raw_len=env.get('CONTENT_LENGTH','')
  if not raw_len.isdecimal() or len(raw_len)>len(str(max_body)) or not 1<=int(raw_len)<=max_body:raise ValueError('size')
  raw=env['wsgi.input'].read(int(raw_len))
  if len(raw)!=int(raw_len):raise ValueError('body')
  def unique(pairs):
   out={}
   for k,v in pairs:
    if k in out:raise ValueError("duplicate field")
    out[k]=v
   return out
  d=json.loads(raw,object_pairs_hook=unique)
  if type(d)!=dict or set(d)!=expected or any(type(v)!=str for v in d.values()):raise ValueError('fields')
  return d

 def route_available(self,path):
  return path in ROUTES

 def session_identity(self,token):
  return self.store.introspect(token)

 def logout_identity(self,token):
  self.store.logout(token)

 def __call__(self,env,start):
  path=env.get('PATH_INFO','')
  if path not in ROUTES:return self._response(start,'404 Not Found',{'status':'not_found'})
  if env.get('REQUEST_METHOD')!='POST':return self._response(start,'405 Method Not Allowed',{'status':'method'})
  if env.get('QUERY_STRING',''):return self._response(start,'400 Bad Request',{'status':'invalid'})
  if path.startswith('/internal/'):
   supplied=env.get('HTTP_X_SEAL_INTERNAL','')
   if not isinstance(supplied,str) or not HEX64.fullmatch(supplied) or not hmac.compare_digest(supplied,self.internal_secret):
    return self._response(start,'404 Not Found',{'status':'not_found'})
  try:d=self._input(env,ROUTES[path])
  except (ValueError,TypeError,KeyError,UnicodeError):
   return self._response(start,'400 Bad Request',{'status':'invalid'})
  try:
   if path=='/v1/email/start':
    # REMOTE_ADDR is set by WSGI transport. Never accept forged client header
    # or address from JSON. Deployment must configure trusted proxy handling.
    rid=self.store.request_code(d['email'],env.get('REMOTE_ADDR','unknown'),self.mail)
    # Equal shape for queued, throttled and SMTP failure. Never reveal account existence.
    return self._response(start,'202 Accepted',{'status':'requested','challenge':rid or secrets.token_urlsafe(24)})
   if path=='/v1/email/verify':
    result=self.store.redeem(d['challenge'],d['code'])
    if result is None:return self._response(start,'401 Unauthorized',{'status':'invalid'})
    _,token=result
    return self._response(start,'200 OK',{'status':'verified','token':token})
   if path=='/v1/logout':
    self.logout_identity(d['token'])
    return self._response(start,'200 OK',{'status':'ok'})
   if path=='/internal/session':
    identity=self.session_identity(d['token'])
    if identity is None:return self._response(start,'401 Unauthorized',{'status':'invalid'})
    account,kind=identity
    return self._response(start,'200 OK',{'status':'verified','account_id':account,'account_kind':kind})
   if path=='/internal/link':
    # Only the game service may call this, after authenticating the legacy
    # invitation in the current WSS session. Never expose this route publicly.
    result=self.store.redeem(d['challenge'],d['code'],existing_verified_account_id=d['account_id'])
    if result is None:return self._response(start,'401 Unauthorized',{'status':'invalid'})
    account,token=result
    return self._response(start,'200 OK',{'status':'verified','account_id':account,'account_kind':'legacy','token':token})
  except ValueError:
   return self._response(start,'400 Bad Request',{'status':'invalid'})
  except Exception:
   # Do not log bodies, codes, SMTP secrets or session tokens.
   return self._response(start,'503 Service Unavailable',{'status':'unavailable'})
  return self._response(start,'404 Not Found',{'status':'not_found'})
