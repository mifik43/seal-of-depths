using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SealUnity
{
    // Private protocol-6 presence transport for the existing Unity world.
    // Only visual position and appearance metadata cross this boundary.
    // Unity UI must obtain user's confirmation of the exact remote endpoint
    // before dialing; no certificate callbacks or disabled verification.
    public sealed class RealmCoopTransport : IDisposable
    {
        public const int Protocol=6, MaximumOutgoing=512, MaximumIncoming=65536;
        readonly ClientWebSocket socket=new ClientWebSocket();
        readonly SemaphoreSlim sending=new SemaphoreSlim(1,1);
        readonly byte[] fragment=new byte[4096];
        readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
        bool disposed;
#if SEAL_SKY_0596_CLOSED_QA
        bool stageConnected;
#endif
        public WebSocketState State=>socket.State;

        public static bool ValidEndpoint(string text,bool allowLoopback)
        {
            if(string.IsNullOrEmpty(text)||text.Length>300||text.Trim()!=text||text.Contains("\\")||text.Contains("..")||text.Contains("%")||!Uri.TryCreate(text,UriKind.Absolute,out var uri))return false;
            if(!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))return false;
            if(uri.Scheme=="ws")return allowLoopback&&uri.IsLoopback&&(uri.Host=="127.0.0.1"||uri.Host=="localhost")&&uri.Port>=1024&&uri.Port<=65535&&uri.AbsolutePath=="/";
            if(uri.Scheme!="wss"||uri.Port<1||uri.Port>65535||uri.AbsolutePath.Length>129||uri.AbsolutePath.Contains("..")||text.Contains("%"))return false;
            foreach(char c in uri.Host)if(!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='.'||c=='-'))return false;
            foreach(string label in uri.Host.Split('.'))if(label.Length==0||label.Length>63||label.StartsWith("-")||label.EndsWith("-"))return false;
            foreach(char c in uri.AbsolutePath)if(!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='.'||c=='-'||c=='_'||c=='/'))return false;
            return true;
        }
#if SEAL_SKY_0596_CLOSED_QA
        public async Task ConnectAsync(string endpoint,bool confirmedRemote,CancellationToken cancel,bool allowLoopback=false){
            stageConnected=false;
            if(allowLoopback||!confirmedRemote||!ValidEndpoint(endpoint,false)||endpoint!=RealmSkyClosedQaPermit.PresenceEndpoint)
                throw new InvalidOperationException("Closed tester exact approved TLS endpoint required.");
            using(var budget=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                budget.CancelAfter(TimeSpan.FromSeconds(15));var ct=budget.Token;
                try{
                    RealmSkyClosedQaNetwork.RequireRealStageConnection(endpoint);
                    socket.Options.SetRequestHeader("Origin",RealmSkyClosedQaPermit.Origin);
                    await socket.ConnectAsync(new Uri(endpoint),ct).ConfigureAwait(false);
                    if(socket.State!=WebSocketState.Open)throw new InvalidOperationException("Closed tester TLS connection not open.");
                    stageConnected=true;
                }catch{stageConnected=false;socket.Abort();throw;}
            }
        }
#else
        public Task ConnectAsync(string endpoint,bool confirmedRemote,CancellationToken cancel,bool allowLoopback=false)
        {
            if(!ValidEndpoint(endpoint,allowLoopback))throw new ArgumentException("Invalid multiplayer endpoint.");
            if(endpoint.StartsWith("wss:",StringComparison.OrdinalIgnoreCase)&&!confirmedRemote)throw new InvalidOperationException("Confirm server address before connecting.");
            return socket.ConnectAsync(new Uri(endpoint),cancel);
        }
#endif
        static bool Key(string k)=>RealmCoopInvite.ValidKey(k);
        static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
        public Task LoginAsync(string key,CancellationToken cancel){
#if SEAL_SKY_0596_CLOSED_QA
            throw new InvalidOperationException("Closed tester uses approved real-email sessions only.");
#else
            if(!Key(key))throw new ArgumentException("Invalid invitation key.");return SendAsync("{\"type\":\"login\",\"version\":6,\"key\":"+Quote(key)+"}",cancel);
#endif
        }
        public Task LoginSessionAsync(string token,CancellationToken cancel){
            if(!RealmIdentityClient.TokenValid(token))throw new ArgumentException("Invalid session token.");
            return SendAsync("{\"type\":\"login_session\",\"version\":6,\"token\":"+Quote(token)+"}",cancel);
        }
        static string Number(float value)=>value.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
        static string Flag(bool value)=>value?"true":"false";
        static string PositionFields(RealmCoopPresence.State p,string world=RealmCoopPresence.World){
            if(!RealmCoopPresence.Valid(p))throw new ArgumentException("Invalid existing-world presence");
            return "\"world\":"+Quote(world)+",\"area\":"+p.Area+",\"x\":"+Number(p.X)+",\"y\":"+Number(p.Y)+",\"z\":"+Number(p.Z)+",\"yaw\":"+Number(p.Yaw)+",\"wings\":"+p.Wings+",\"run\":"+Flag(p.Run)+",\"fly\":"+Flag(p.Fly)+",\"swim\":"+Flag(p.Swim);
        }
        public Task JoinRoamAsync(string name,int origin,int profession,RealmCoopPresence.State state,CancellationToken cancel){
            if(!RealmCoopPresence.ValidName(name)||!RealmCoopPresence.ValidAppearance(origin,profession))throw new ArgumentException("Invalid presence appearance");
            return SendAsync("{\"type\":\"join_roam\",\"version\":"+Protocol+",\"room\":"+Quote(RealmCoopInvite.Room)+",\"name\":"+Quote(name)+",\"origin\":"+origin+",\"class\":"+profession+","+PositionFields(state)+"}",cancel);
        }
        public Task PresenceAsync(RealmCoopPresence.State state,CancellationToken cancel){
#if SEAL_CLOSED_PRESENCE_R3
            return SendAsync("{\"type\":\"roam_position\","+ClosedEarthFields(state)+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
#else
            return SendAsync("{\"type\":\"roam_position\","+PositionFields(state)+"}",cancel);
#endif
        }
        #if SEAL_CLOSED_PRESENCE_R3
        static string ClosedEarthFields(RealmCoopPresence.State state){
            return PositionFields(state,RealmSkyPresence.EarthWorld);
        }
#endif
        // Opt-in extensions. No field added to the legacy methods.
        public Task JoinRoamWithSkyProbeAsync(string name,int origin,int profession,RealmCoopPresence.State state,CancellationToken cancel){
            if(!RealmCoopPresence.ValidName(name)||!RealmCoopPresence.ValidAppearance(origin,profession))throw new ArgumentException("Invalid presence appearance");
            #if SEAL_CLOSED_PRESENCE_R3
            return SendAsync("{\"type\":\"join_roam\",\"version\":"+Protocol+",\"room\":"+Quote(RealmCoopInvite.Room)+",\"name\":"+Quote(name)+",\"origin\":"+origin+",\"class\":"+profession+","+ClosedEarthFields(state)+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
#else
            return SendAsync("{\"type\":\"join_roam\",\"version\":"+Protocol+",\"room\":"+Quote(RealmCoopInvite.Room)+",\"name\":"+Quote(name)+",\"origin\":"+origin+",\"class\":"+profession+","+PositionFields(state)+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
#endif
        }
        static string SkyPositionFields(RealmCoopPresence.State p){
            if(!RealmSkyPresence.Valid(RealmSkyPresence.World,p))throw new ArgumentException("Invalid Sky presence");
            return "\"world\":"+Quote(RealmSkyPresence.World)+",\"area\":"+p.Area+",\"x\":"+Number(p.X)+",\"y\":"+Number(p.Y)+",\"z\":"+Number(p.Z)+",\"yaw\":"+Number(p.Yaw)+",\"wings\":"+p.Wings+",\"run\":"+Flag(p.Run)+",\"fly\":"+Flag(p.Fly)+",\"swim\":"+Flag(p.Swim);
        }
        public Task JoinSkyRoamAsync(string name,int origin,int profession,RealmCoopPresence.State state,CancellationToken cancel){
            if(!RealmCoopPresence.ValidName(name)||!RealmCoopPresence.ValidAppearance(origin,profession))throw new ArgumentException("Invalid presence appearance");
            return SendAsync("{\"type\":\"join_roam\",\"version\":"+Protocol+",\"room\":"+Quote(RealmCoopInvite.Room)+",\"name\":"+Quote(name)+",\"origin\":"+origin+",\"class\":"+profession+","+SkyPositionFields(state)+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
        }
        public Task SkyPresenceAsync(RealmCoopPresence.State state,CancellationToken cancel)=>SendAsync("{\"type\":\"roam_position\","+SkyPositionFields(state)+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
        public Task SwitchRoamAsync(string from,string target,int transition,RealmCoopPresence.State state,CancellationToken cancel){
            if(!RealmSkyPresence.Known(from)||!RealmSkyPresence.Known(target)||from==target||transition<1||!RealmSkyPresence.Valid(target,state))throw new ArgumentException("Invalid presence scope switch");
            #if SEAL_CLOSED_PRESENCE_R3
            string fields=target==RealmSkyPresence.World?SkyPositionFields(state):ClosedEarthFields(state);
#else
            string fields=target==RealmSkyPresence.World?SkyPositionFields(state):PositionFields(state);
#endif
            return SendAsync("{\"type\":\"roam_switch\",\"version\":"+Protocol+",\"from_world\":"+Quote(from)+",\"transition\":"+transition+","+fields+",\"sky_revision\":"+RealmSkyPresence.Revision+"}",cancel);
        }
        public Task FeedbackAsync(string id,string version,string text,CancellationToken cancel){
#if SEAL_SKY_0596_CLOSED_QA
            throw new InvalidOperationException("External developer mail is disabled in the closed tester stage.");
#else
            return SendAsync(RealmFeedbackDraft.Packet(id,version,text),cancel,RealmFeedbackDraft.MaximumPacket);
#endif
        }
        public Task ChatHelloAsync(CancellationToken cancel)=>SendAsync("{\"type\":\"chat_hello\"}",cancel);
        public Task ChatAsync(string nonce,string channel,string target,string text,CancellationToken cancel)=>SendAsync(RealmChatModel.SendPacket(nonce,channel,target,text),cancel,RealmChatModel.MaximumPacket);
        public Task ChatBlockAsync(string target,bool value,CancellationToken cancel)=>SendAsync(RealmChatModel.BlockPacket(target,value),cancel);
        public Task ChatReportAsync(string id,string reason,string version,CancellationToken cancel){
#if SEAL_SKY_0596_CLOSED_QA
            throw new InvalidOperationException("External report delivery is disabled in the closed tester stage.");
#else
            return SendAsync(RealmChatModel.ReportPacket(id,reason,version),cancel);
#endif
        }
        async Task SendAsync(string text,CancellationToken cancel,int maximum=MaximumOutgoing)
        {
#if SEAL_SKY_0596_CLOSED_QA
            if(!stageConnected||!RealmSkyClosedQaPermit.Ready)
                throw new InvalidOperationException("Closed tester WSS not connected to the approved stage; no credential or message sent.");
#endif
            if(disposed||socket.State!=WebSocketState.Open)throw new InvalidOperationException("Expedition is disconnected.");
            byte[] data=utf8.GetBytes(text);
            if(data.Length>maximum){Array.Clear(data,0,data.Length);throw new ArgumentException("Oversized expedition input.");}
            try{await sending.WaitAsync(cancel).ConfigureAwait(false);try{await socket.SendAsync(new ArraySegment<byte>(data),WebSocketMessageType.Text,true,cancel).ConfigureAwait(false);}finally{sending.Release();}}
            finally{Array.Clear(data,0,data.Length);}
        }
        // Exactly one receiver loop per connection. Bounds fragmented messages
        // before decoding; no credentials, packets or remote payloads logged.
        public async Task<string> ReceiveAsync(CancellationToken cancel)
        {
            using(var output=new MemoryStream()){
                while(true){
                    var part=await socket.ReceiveAsync(new ArraySegment<byte>(fragment),cancel).ConfigureAwait(false);
                    if(part.MessageType==WebSocketMessageType.Close)return null;
                    if(part.MessageType!=WebSocketMessageType.Text||output.Length+part.Count>MaximumIncoming){socket.Abort();throw new InvalidDataException("Invalid multiplayer packet.");}
                    output.Write(fragment,0,part.Count);
                    if(part.EndOfMessage)return utf8.GetString(output.ToArray());
                }
            }
        }
        public Task CloseAsync(CancellationToken cancel){
            if(disposed||socket.State!=WebSocketState.Open)return Task.CompletedTask;
            return socket.CloseAsync(WebSocketCloseStatus.NormalClosure,"",cancel);
        }
        public void Dispose(){if(disposed)return;disposed=true;socket.Abort();socket.Dispose();}
    }
}
