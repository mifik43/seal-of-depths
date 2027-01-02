using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace SealUnity {
    // Private 0.59.6 client candidate. Only exact home server HTTPS routes.
    public sealed class RealmIdentityClient : IDisposable {
#if SEAL_SKY_0596_CLOSED_QA
        public static string Server=>RealmSkyClosedQaPermit.AuthBase;
#else
        public const string Server="https://coop.sssmall75.ru/auth/";
#endif
        const int Limit=2048;
        readonly HttpClient http;
        public RealmIdentityClient():this(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){}
        internal RealmIdentityClient(HttpMessageHandler handler){
            http=new HttpClient(handler,true);http.Timeout=TimeSpan.FromSeconds(15);
        }
        [Serializable] sealed class EmailRequest { public string email; }
        [Serializable] sealed class VerifyRequest { public string challenge,code; }
        [Serializable] sealed class TokenRequest { public string token; }
        [Serializable] sealed class Reply { public string status,challenge,token; }
        public static bool TokenValid(string s){
            if(s==null||s.Length!=64)return false;
            foreach(char c in s) if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;
            return true;
        }
        public static bool ChallengeValid(string s){
            if(s==null||s.Length!=32)return false;
            foreach(char c in s) if(!((c>='0'&&c<='9')||(c>='a'&&c<='z')||(c>='A'&&c<='Z')||c=='-'||c=='_'))return false;
            return true;
        }
        public static bool CodeValid(string s){
            if(s==null||s.Length!=8)return false;
            foreach(char c in s)if(c<'0'||c>'9')return false;
            return true;
        }
        public static bool EmailInputValid(string s){
            if(string.IsNullOrWhiteSpace(s)||s.Length>254||s!=s.Trim())return false;
            int at=s.IndexOf('@');
            if(at<=0||at>64||at!=s.LastIndexOf('@')||at>=s.Length-1||s.IndexOf('.',at)<0)return false;
            foreach(char c in s)if(c<33||c>126)return false;
            return true;
        }
        async Task<Reply> Ask(string path,string json,HttpStatusCode expected,CancellationToken cancel){
            using(var budget=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                budget.CancelAfter(TimeSpan.FromSeconds(15));cancel=budget.Token;
#if SEAL_SKY_0596_CLOSED_QA
                if(!RealmSkyClosedQaPermit.Ready)throw new InvalidOperationException("Closed tester stage unavailable.");
#endif
                using(var message=new HttpRequestMessage(HttpMethod.Post,new Uri(Server+path))){
#if SEAL_SKY_0596_CLOSED_QA
                    RealmSkyClosedQaNetwork.RequireHttp(message);
#endif
                    message.Content=new StringContent(json,Encoding.UTF8,"application/json");
                    using(var reply=await http.SendAsync(message,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false)){
                        if(reply.StatusCode!=expected)return null;
                        if(reply.Content.Headers.ContentLength.HasValue&&reply.Content.Headers.ContentLength.Value>Limit)throw new InvalidDataException("identity response too large");
                        using(var stream=await reply.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using(var output=new MemoryStream()){
                            byte[] buffer=new byte[512];
                            try{
                                while(true){
                                    int n=await stream.ReadAsync(buffer,0,buffer.Length,cancel).ConfigureAwait(false);
                                    if(n==0)break;
                                    if(output.Length+n>Limit)throw new InvalidDataException("identity response too large");
                                    output.Write(buffer,0,n);
                                }
                                return JsonUtility.FromJson<Reply>(new UTF8Encoding(false,true).GetString(output.ToArray()));
                            }finally{Array.Clear(buffer,0,buffer.Length);}
                        }
                    }
                }
            }
        }
        public async Task<string> StartAsync(string email,CancellationToken cancel){
            if(!EmailInputValid(email))throw new ArgumentException("invalid email");
#if SEAL_SKY_0596_CLOSED_QA
            if(!RealmSkyClosedQaPolicy.RealEmail(email))throw new ArgumentException("Enter a real email approved for this closed test.");
#endif
            var r=await Ask("v1/email/start",JsonUtility.ToJson(new EmailRequest{email=email}),HttpStatusCode.Accepted,cancel).ConfigureAwait(false);
            return r?.status=="requested"&&ChallengeValid(r.challenge)?r.challenge:null;
        }
        public async Task<string> ConfirmAsync(string challenge,string code,CancellationToken cancel){
            if(!ChallengeValid(challenge)||!CodeValid(code))throw new ArgumentException("invalid email challenge");
            var r=await Ask("v1/email/verify",JsonUtility.ToJson(new VerifyRequest{challenge=challenge,code=code}),HttpStatusCode.OK,cancel).ConfigureAwait(false);
            return r?.status=="verified"&&TokenValid(r.token)?r.token:null;
        }
        public async Task<bool> LogoutAsync(string token,CancellationToken cancel){
            if(!TokenValid(token))return false;
            var r=await Ask("v1/logout",JsonUtility.ToJson(new TokenRequest{token=token}),HttpStatusCode.OK,cancel).ConfigureAwait(false);
            return r?.status=="ok";
        }
        public void Dispose()=>http.Dispose();
    }
}
