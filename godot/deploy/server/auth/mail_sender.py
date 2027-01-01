"""TLS-only verification mail adapter. No network calls in tests.
Configure on the owner's server with an application-specific secret.
"""
from email.message import EmailMessage
import ssl,smtplib
from pathlib import Path
from email_identity import normalize_email,CODE

class VerificationMailer:
    def __init__(self,host:str,username:str,password_file:Path,from_email:str,*,port:int=465,smtp_factory=smtplib.SMTP_SSL):
        if not host or '\n' in host or '\r' in host or port!=465:raise ValueError("TLS SMTP configuration")
        self.host=host;self.user=normalize_email(username);self.sender=normalize_email(from_email)
        if self.user!=self.sender:raise ValueError("Sender must match authenticated mailbox")
        self.password_file=Path(password_file);self.port=port;self.factory=smtp_factory
    def __call__(self,email:str,code:str):
        recipient=normalize_email(email)
        if not CODE.fullmatch(code):raise ValueError("verification code")
        if self.password_file.stat().st_mode & 0o077:raise ValueError("SMTP secret file must be private")
        password=self.password_file.read_text().strip()
        if not password or len(password)>256:raise ValueError("SMTP app password")
        m=EmailMessage()
        m['From']=self.sender;m['To']=recipient
        m['Subject']='Печать глубин — код входа'
        m.set_content(f'Код подтверждения почты: {code}\n\nКод действует 10 минут. Если вы не запрашивали вход, проигнорируйте это письмо.')
        with self.factory(self.host,self.port,timeout=10,context=ssl.create_default_context()) as server:
            server.login(self.user,password);server.send_message(m)
