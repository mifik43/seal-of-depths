using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SealUnity
{
    // Private protocol-6 transport for the existing server-authoritative
    // expedition. No solo save or local balance crosses this boundary.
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
        public Task ConnectAsync(string endpoint,bool confirmedRemote,CancellationToken cancel,bool allowLoopback=false)
        {
            if(!ValidEndpoint(endpoint,allowLoopback))throw new ArgumentException("Invalid multiplayer endpoint.");
            if(endpoint.StartsWith("wss:",StringComparison.OrdinalIgnoreCase)&&!confirmedRemote)throw new InvalidOperationException("Confirm server address before connecting.");
            return socket.ConnectAsync(new Uri(endpoint),cancel);
        }
        static bool Key(string k){if(k==null||k.Length!=64)return false;foreach(char c in k)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;return true;}
        static bool Room(string k){if(k==null||k.Length<3||k.Length>12)return false;foreach(char c in k)if(!((c>='0'&&c<='9')||(c>='A'&&c<='Z')))return false;return true;}
        static bool Role(string r)=>r=="warrior"||r=="mage"||r=="ranger"||r=="cleric";
        static bool HeroName(string value){if(string.IsNullOrEmpty(value)||value.Length>24||value.Trim()!=value)return false;foreach(char c in value)if(char.IsControl(c)||char.IsSurrogate(c))return false;return true;}
        static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
        static void Slot(int slot){if(slot<0||slot>3)throw new ArgumentOutOfRangeException(nameof(slot));}
        public Task LoginAsync(string key,CancellationToken cancel){if(!Key(key))throw new ArgumentException("Invalid invitation key.");return SendAsync("{\"type\":\"login\",\"version\":6,\"key\":"+Quote(key)+"}",cancel);}
        public Task CreateAsync(int slot,string name,string role,CancellationToken cancel){Slot(slot);if(!HeroName(name)||!Role(role))throw new ArgumentException("Invalid expedition hero.");return SendAsync("{\"type\":\"create_hero\",\"slot\":"+slot+",\"name\":"+Quote(name)+",\"role\":"+Quote(role)+"}",cancel);}
        public Task JoinAsync(int slot,string room,CancellationToken cancel){Slot(slot);if(!Room(room))throw new ArgumentException("Invalid room.");return SendAsync("{\"type\":\"join_account\",\"version\":6,\"slot\":"+slot+",\"room\":"+Quote(room)+"}",cancel);}
        public Task MoveAsync(int x,int z,bool run,CancellationToken cancel){if(x< -1||x>1||z< -1||z>1)throw new ArgumentOutOfRangeException("axis");return SendAsync("{\"type\":\"input\",\"x\":"+x+",\"z\":"+z+",\"run\":"+(run?"true":"false")+"}",cancel);}
        // Small explicit first playable action surface. Never permits direct
        // player positions, HP, currency, inventory or damage.
        public Task ActionAsync(string kind,string target,int epoch,CancellationToken cancel){
            if(kind!="quest"&&kind!="engage"&&kind!="attack"&&kind!="skill"&&kind!="guard"&&kind!="potion"&&kind!="retreat"&&kind!="rest"&&kind!="claim")throw new ArgumentException("Unsupported expedition action.");
            if(target==null||target.Length>32||epoch<0)throw new ArgumentException("Invalid action target.");
            foreach(char c in target)if(!((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='_'))throw new ArgumentException("Invalid target.");
            return SendAsync("{\"type\":\"action\",\"action\":"+Quote(kind)+",\"target\":"+Quote(target)+",\"epoch\":"+epoch+"}",cancel);
        }
        async Task SendAsync(string text,CancellationToken cancel)
        {
            if(disposed||socket.State!=WebSocketState.Open)throw new InvalidOperationException("Expedition is disconnected.");
            byte[] data=utf8.GetBytes(text);
            if(data.Length>MaximumOutgoing){Array.Clear(data,0,data.Length);throw new ArgumentException("Oversized expedition input.");}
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
        public void Dispose(){if(disposed)return;disposed=true;socket.Abort();socket.Dispose();}
    }
}
