using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SealUnity
{
    // Private online-world chat only. Ephemeral transcript; no save or prefs
    // writes. Identities/receipts come from the authenticated server.
    public sealed class RealmChatModel
    {
        public const int MaximumPacket=1024, MaximumChars=240, MaximumBytes=480, MaximumRows=60;
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        [Serializable] public sealed class Peer {public string id,label,name;public int player;}
        [Serializable] public sealed class Roster {public string type,self;public Peer[] players;public string[] blocked;}
        [Serializable] public sealed class Row {public string type,id,channel,sender,label,target,text;[NonSerialized] public string displayNick;}
        [Serializable] public sealed class Receipt {public string type,nonce,status;}
        readonly List<Row> rows=new List<Row>();
        readonly HashSet<string> blocked=new HashSet<string>();
        Peer[] peers=Array.Empty<Peer>();
        string lastSelf="",nonce="";
        public string Self{get;private set;}="";
        public bool Ready=>Self.Length!=0;
        public IReadOnlyList<Peer> Peers=>peers;
        public IReadOnlyList<Row> Rows=>rows;
        public IEnumerable<string> Blocked=>blocked;
        public bool Muted{get;private set;}
        public bool Pending{get;private set;}
        public bool Personal{get;private set;}
        public string Target{get;private set;}="";
        public string Draft{get;private set;}="";
        public string Nonce=>nonce;
        public string Status{get;private set;}="";
        public static bool Id(string s)=>s!=null&&Regex.IsMatch(s,@"\A[0-9a-f]{32}\z");
        public static string Label(string id)=>Id(id)?"Игрок "+id.Substring(0,8).ToUpperInvariant():"Игрок";
        public static bool ValidText(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length>MaximumChars)return false;
            foreach(char c in text)if(c<32||c>=127&&c<=159||c==0x2028||c==0x2029||c>=0x202a&&c<=0x202e||c>=0x2066&&c<=0x2069)return false;
            try{return Utf8.GetByteCount(text)<=MaximumBytes;}catch(EncoderFallbackException){return false;}
        }
        static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
        public static string SendPacket(string nonce,string channel,string target,string text)
        {
            if(!Id(nonce)||!ValidText(text)||!(channel=="common"&&target==""||channel=="direct"&&Id(target)))throw new ArgumentException("Invalid world chat.");
            string data="{\"type\":\"chat_send\",\"nonce\":"+Quote(nonce)+",\"channel\":"+Quote(channel)+",\"target\":"+Quote(target)+",\"text\":"+Quote(text)+"}";
            if(Utf8.GetByteCount(data)>MaximumPacket)throw new ArgumentException("World chat too large.");
            return data;
        }
        public static string BlockPacket(string target,bool value)
        {
            if(!Id(target))throw new ArgumentException("Invalid target.");
            return "{\"type\":\"chat_block\",\"target\":"+Quote(target)+",\"blocked\":"+(value?"true":"false")+"}";
        }
        public static string ReportPacket(string id,string reason,string version)
        {
            if(!Id(id)||!RealmFeedbackDraft.ValidVersion(version)||!(reason=="abuse"||reason=="spam"||reason=="personal_info"))throw new ArgumentException("Invalid report.");
            return "{\"type\":\"chat_report\",\"id\":"+Quote(id)+",\"reason\":"+Quote(reason)+",\"app_version\":"+Quote(version)+"}";
        }
        public bool ApplyRoster(Roster roster)
        {
            if(roster==null||!Id(roster.self)||roster.players==null||roster.players.Length<1||roster.players.Length>4||roster.blocked==null||roster.blocked.Length>32)return false;
            var ids=new HashSet<string>();var players=new HashSet<int>();
            foreach(var p in roster.players)if(p==null||!Id(p.id)||p.label!=Label(p.id)||p.player<1||!ids.Add(p.id)||!players.Add(p.player)||p.name==null||p.name.Length>48)return false;
            foreach(var p in roster.players)p.name=RealmCoopPresence.SafeName(p.name);
            if(!ids.Contains(roster.self))return false;
            var block=new HashSet<string>();foreach(var id in roster.blocked)if(!Id(id)||id==roster.self||!block.Add(id))return false;
            if(lastSelf.Length!=0&&lastSelf!=roster.self){rows.Clear();Draft="";nonce="";Target="";Personal=false;Pending=false;Muted=false;}
            lastSelf=Self=roster.self;peers=roster.players;blocked.Clear();foreach(var id in block)blocked.Add(id);
            rows.RemoveAll(r=>blocked.Contains(r.sender)||r.channel=="direct"&&blocked.Contains(r.target));
            return true;
        }
        public bool ApplyMessage(Row row)
        {
            if(!Ready||row==null||!Id(row.id)||!Id(row.sender)||row.label!=Label(row.sender)||!ValidText(row.text)||!peers.Any(p=>p.id==row.sender)||rows.Any(r=>r.id==row.id))return false;
            if(!(row.channel=="common"&&row.target==""||row.channel=="direct"&&Id(row.target)&&row.target!=row.sender&&(row.target==Self||row.sender==Self)))return false;
            if(blocked.Contains(row.sender)||blocked.Contains(row.target)||Muted&&row.sender!=Self)return false;
            // Use the authenticated roster's character nickname for display;
            // sender IDs and server labels remain authoritative for actions.
            var peer=peers.First(p=>p.id==row.sender);
            row.displayNick=peers.Count(p=>string.Equals(p.name,peer.name,StringComparison.OrdinalIgnoreCase))>1?peer.name+" · "+peer.label:peer.name;
            rows.Add(row);if(rows.Count>MaximumRows)rows.RemoveAt(0);return true;
        }
        public IEnumerable<Row> Visible()=>rows.Where(r=>Personal?r.channel=="direct"&&(r.sender==Target||r.target==Target):r.channel=="common");
        public static string DisplayNick(Row row)=>row==null?"Игрок":string.IsNullOrEmpty(row.displayNick)?Label(row.sender):row.displayNick;
        public bool IsBlocked(string id)=>blocked.Contains(id);
        public string PeerName(string id){var p=peers.FirstOrDefault(x=>x.id==id);return p==null?Label(id):p.name+" · "+p.label;}
        public bool Select(bool personal,string target="")
        {
            if(Pending||personal&&(!Id(target)||target==Self))return false;
            if(Personal==personal&&Target==target)return true;
            Personal=personal;Target=personal?target:"";Draft="";nonce="";Status="";return true;
        }
        public void ToggleMute(){Muted=!Muted;Status=Muted?"Входящие сообщения скрыты.":"Входящие сообщения включены.";}
        public void Edit(string text){if(Pending||text==Draft)return;Draft=text??"";nonce="";Status="";}
        public bool CanSend=>Ready&&!Pending&&ValidText(Draft)&&(!Personal||peers.Any(p=>p.id==Target)&&!blocked.Contains(Target));
        public bool Begin()
        {
            if(!CanSend)return false;
            if(nonce.Length==0)nonce=Guid.NewGuid().ToString("N");Pending=true;Status="Отправка…";return true;
        }
        public void Interrupted(){if(Pending){Pending=false;Status="Ответ не получен. Можно повторить.";}}
        public bool Ack(Receipt r)
        {
            if(r==null||nonce.Length==0||r.nonce!=nonce)return false;
            Pending=false;
            if(r.status=="accepted"){Draft="";nonce="";Status="Сообщение принято сервером.";return true;}
            Status=r.status=="rate_limited"?"Слишком часто. Подождите.":r.status=="unavailable"?"Игрок недоступен.":r.status=="conflict"?"Измените текст перед повтором.":"Сообщение не принято.";
            return true;
        }
        public void Control(string status){Status=status=="blocked"?"Игрок заблокирован.":status=="unblocked"?"Блокировка снята.":status=="rate_limited"?"Подождите немного.":"Действие недоступно.";}
        public void ReportResult(string status){Status=status=="queued"||status=="sending"||status=="smtp_accepted"?"Жалоба поставлена в очередь, доставка не подтверждена.":status=="uncertain"?"Жалоба принята, результат отправки не подтверждён.":"Жалоба не подтверждена. Используйте блокировку или обратную связь.";}
        public void Disconnect(){Interrupted();Self="";peers=Array.Empty<Peer>();rows.Clear();blocked.Clear();Status="Чат офлайн. История не сохраняется.";}
    }
}
