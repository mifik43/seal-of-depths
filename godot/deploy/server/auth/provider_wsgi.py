"""Optional scoped provider endpoints for the already-reviewed email WSGI adapter.
Default absent. Both provider-specific gate and X-Seal-Proxy transport proof
are required; the outer ScopedApplication enforces loopback before this code.
"""
from __future__ import annotations
import urllib.parse
from auth_wsgi import AuthApplication,ROUTES
from provider_auth import ProviderFlow,Refused,Pending

PROVIDER_BODY=12288
GOOGLE_START='/v1/provider/google/start'
GOOGLE_FINISH='/v1/provider/google/finish'
YANDEX_START='/v1/provider/yandex/start'
YANDEX_CALLBACK='/v1/provider/yandex/callback'
YANDEX_FINISH='/v1/provider/yandex/finish'
PROVIDER_ROUTES={
 GOOGLE_START:("google",set()),
 GOOGLE_FINISH:("google",{"challenge","binding","id_token"}),
 YANDEX_START:("yandex",set()),
 YANDEX_CALLBACK:("yandex",set()),
 YANDEX_FINISH:("yandex",{"challenge","binding"}),
}

class ProviderApplication(AuthApplication):
 def __init__(self,store,mail,internal_secret,flow:ProviderFlow,*,allowed_origin):
  super().__init__(store,mail,internal_secret)
  if flow.store.path.resolve()!=store.path.resolve():raise ValueError("provider tables and email identity must share the private database")
  if flow.store.key==store.key:raise ValueError("distinct provider HMAC secret required")
  u=urllib.parse.urlsplit(allowed_origin)
  if u.scheme!="https" or not u.hostname or u.username or u.password or u.path or u.query or u.fragment or allowed_origin!="https://"+u.netloc:raise ValueError("exact HTTPS game origin required")
  self.flow=flow;self.allowed_origin=allowed_origin
 def enabled(self,provider):
  adapter=self.flow.google if provider=="google" else self.flow.yandex if provider=="yandex" else None
  return adapter is not None and adapter.enabled is True
 def route_available(self,path):
  if path in ROUTES:return True
  info=PROVIDER_ROUTES.get(path)
  return info is not None and self.enabled(info[0])
 def session_identity(self,token):
  # Email and provider stores independently reject any shared ID/token collision.
  email=super().session_identity(token)
  provider=self.flow.store.introspect_detail(token)
  if email is not None and provider is not None:return None
  if email is not None:return email
  if provider is not None and self.enabled(provider[1]):return provider[0],"provider"
  return None
 def logout_identity(self,token):
  # Base logout deletes both session tables, even if provider route disabled.
  super().logout_identity(token)
 @staticmethod
 def callback_page(start,ok):
  # Fixed HTML only. No account data, provider claims, challenge, or code.
  html=("<!doctype html><meta charset=utf-8><title>Печать глубин</title><p>"+
        ("Подтверждение получено. Закройте окно и вернитесь в игру." if ok else "Вход не завершён. Закройте окно и повторите в игре.")+"</p>").encode("utf-8")
  start("200 OK" if ok else "400 Bad Request",[("Content-Type","text/html; charset=utf-8"),("Content-Length",str(len(html))),("Cache-Control","no-store"),("Pragma","no-cache"),("Referrer-Policy","no-referrer"),("X-Content-Type-Options","nosniff"),("Content-Security-Policy","default-src 'none'; frame-ancestors 'none'")])
  return [html]
 def callback(self,env,start):
  if env.get("REQUEST_METHOD")!="GET":return self._response(start,"405 Method Not Allowed",{"status":"method"})
  raw=env.get("QUERY_STRING","")
  if not isinstance(raw,str) or not 1<=len(raw)<=2048:return self.callback_page(start,False)
  try:
   pairs=urllib.parse.parse_qsl(raw,strict_parsing=True,keep_blank_values=False,max_num_fields=4,encoding="utf-8",errors="strict")
   data=dict(pairs)
   if len(pairs)!=len(data) or set(data)!={"state","code"}:return self.callback_page(start,False)
   self.flow.capture_yandex_callback(data["state"],data["code"])
  except (ValueError,TypeError,UnicodeError):return self.callback_page(start,False)
  except Exception:return self.callback_page(start,False)
  return self.callback_page(start,True)
 def __call__(self,env,start):
  path=env.get("PATH_INFO","")
  if path not in PROVIDER_ROUTES:return super().__call__(env,start)
  if not self.route_available(path):return self._response(start,"404 Not Found",{"status":"not_found"})
  origin=env.get("HTTP_ORIGIN","")
  # Origin is a defense-in-depth browser allowlist, NOT provider authentication.
  # Native HTTPS requests may omit Origin. State/PKCE/binding are mandatory.
  origins=("",self.allowed_origin,"https://oauth.yandex.ru") if path==YANDEX_CALLBACK else ("",self.allowed_origin)
  if origin not in origins:return self._response(start,"403 Forbidden",{"status":"invalid"})
  if path==YANDEX_CALLBACK:return self.callback(env,start)
  if env.get("REQUEST_METHOD")!="POST":return self._response(start,"405 Method Not Allowed",{"status":"method"})
  if env.get("QUERY_STRING",""):return self._response(start,"400 Bad Request",{"status":"invalid"})
  try:d=self._input(env,PROVIDER_ROUTES[path][1],max_body=PROVIDER_BODY)
  except (ValueError,TypeError,KeyError,UnicodeError):return self._response(start,"400 Bad Request",{"status":"invalid"})
  try:
   if path==GOOGLE_START:return self._response(start,"202 Accepted",{"status":"requested",**self.flow.begin_google(env.get("REMOTE_ADDR","unknown"))})
   if path==YANDEX_START:return self._response(start,"202 Accepted",{"status":"requested",**self.flow.begin_yandex(env.get("REMOTE_ADDR","unknown"))})
   if path==GOOGLE_FINISH:
    _,token=self.flow.finish_google(d["challenge"],d["binding"],d["id_token"])
    return self._response(start,"200 OK",{"status":"verified","token":token})
   if path==YANDEX_FINISH:
    _,token=self.flow.finish_yandex(d["challenge"],d["binding"])
    return self._response(start,"200 OK",{"status":"verified","token":token})
  except Pending:return self._response(start,"202 Accepted",{"status":"pending"})
  except (Refused,ValueError,TypeError,KeyError):return self._response(start,"401 Unauthorized",{"status":"invalid"})
  except Exception:return self._response(start,"503 Service Unavailable",{"status":"unavailable"})
  return self._response(start,"404 Not Found",{"status":"not_found"})
