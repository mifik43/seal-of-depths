using System;
using System.Text;
using System.Text.RegularExpressions;

namespace SealUnity
{
    // One explicit text submission. No player name, save, invite, location,
    // recipient or device metadata is serialized.
    public sealed class RealmFeedbackDraft
    {
        public const int MaximumPacket=4096, MaximumBytes=2000, MaximumChars=1000;
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        public string Text{get;private set;}="";
        public string Id{get;private set;}="";
        public string Version{get;private set;}="";
        public string Status{get;private set;}="";
        public bool Pending{get;private set;}
        public bool Completed{get;private set;}

        public static bool ValidId(string id)=>id!=null&&Regex.IsMatch(id,@"\A[0-9a-f]{32}\z");
        public static bool ValidVersion(string version)=>version!=null&&version.Length<=24&&Regex.IsMatch(version,@"\A[0-9]{1,6}(\.[0-9]{1,6}){1,3}\z");
        public static bool ValidText(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length>MaximumChars)return false;
            foreach(char c in text)if(c<' '&&c!='\n'&&c!='\t'||c>=127&&c<=159)return false;
            try{return Utf8.GetByteCount(text)<=MaximumBytes;}catch(EncoderFallbackException){return false;}
        }
        static string Quote(string text)=>"\""+text.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\t","\\t")+"\"";
        public static string Packet(string id,string version,string body)
        {
            if(!ValidId(id)||!ValidVersion(version)||!ValidText(body))throw new ArgumentException("Invalid feedback text.");
            string packet="{\"type\":\"developer_feedback\",\"id\":"+Quote(id)+",\"app_version\":"+Quote(version)+",\"message\":"+Quote(body)+"}";
            if(Utf8.GetByteCount(packet)>MaximumPacket)throw new ArgumentException("Oversized feedback.");
            return packet;
        }
        public void Edit(string text)
        {
            if(Pending||Completed||text==Text)return;
            Text=text??"";Id="";Version="";Status="";
        }
        public bool Begin(string version)
        {
            if(Pending||Completed||!ValidText(Text)||!ValidVersion(version))return false;
            if(string.IsNullOrEmpty(Id)){Id=Guid.NewGuid().ToString("N");Version=version;}
            Pending=true;Status="Отправка на сервер…";return true;
        }
        public void Interrupted()
        {
            if(!Pending)return;
            Pending=false;Status="Ответ не получен. Повторите отправку этого сообщения после входа.";
        }
        public bool Receive(string id,string status)
        {
            if(Completed||string.IsNullOrEmpty(Id)||id!=Id)return false;
            Pending=false;
            switch(status){
                case "queued":case "sending":case "smtp_accepted":
                    Completed=true;Status="Письмо поставлено в очередь. Доставка на почту не подтверждена.";break;
                case "uncertain":Completed=true;Status="Сервер принял сообщение, но отправка письма не подтверждена. Не дублируйте его.";break;
                case "failed":Completed=true;Status="Сервер принял сообщение, но не смог отправить письмо. Повторная доставка не обещана.";break;
                case "rate_limited":Status="Лимит сообщений исчерпан. Повторите позже.";break;
                case "busy":Status="Сервер занят. Повторите немного позже.";break;
                case "disabled":Status="Разработчик ещё не настроил получение писем.";break;
                case "full":case "unavailable":Status="Очередь недоступна. Сообщение не принято; попробуйте позже.";break;
                case "auth_required":Status="Повторите вход по приглашению.";break;
                case "invalid":case "conflict":Status="Сообщение отклонено. Проверьте текст.";break;
                default:Status="Сервер не подтвердил приём. Повторите позже.";break;
            }
            return true;
        }
        public void NewMessage(){if(Pending)return;Text="";Id="";Version="";Status="";Completed=false;}
    }
}
