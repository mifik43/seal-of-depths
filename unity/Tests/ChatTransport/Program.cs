using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SealUnity;

static class Program
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static async Task<JsonElement> Receive(RealmCoopTransport t,string kind,CancellationToken cancel)
    {
        while(true){string raw=await t.ReceiveAsync(cancel);if(raw==null)throw new Exception("socket closed");
            using var doc=JsonDocument.Parse(raw);if(doc.RootElement.GetProperty("type").GetString()==kind)return doc.RootElement.Clone();}
    }
    static async Task Enter(RealmCoopTransport t,string endpoint,string key,CancellationToken cancel)
    {
        await t.ConnectAsync(endpoint,false,cancel,true);await t.LoginAsync(key,cancel);await Receive(t,"profile",cancel);
        await t.JoinRoamAsync("Синтетический герой",0,0,new RealmCoopPresence.State(4,4000,.12f,0,0,0,false,false,false),cancel);
    }
    static void Pure()
    {
        string a=new string('a',32),b=new string('b',32),c=new string('c',32);
        var chat=new RealmChatModel();
        var roster=new RealmChatModel.Roster{self=a,players=new[]{new RealmChatModel.Peer{id=a,label=RealmChatModel.Label(a),player=1,name="Я"},new RealmChatModel.Peer{id=b,label=RealmChatModel.Label(b),player=2,name="Герой Б"},new RealmChatModel.Peer{id=c,label=RealmChatModel.Label(c),player=3,name="Герой В"}},blocked=Array.Empty<string>()};
        Check(chat.ApplyRoster(roster)&&chat.Ready,"valid roster");
        roster.players[0].label="spoof";Check(!chat.ApplyRoster(roster),"spoof roster denied");roster.players[0].label=RealmChatModel.Label(a);
        chat.Edit("<b>Тест</b> \"кавычки\" \\");Check(chat.Begin(),"send begin");string nonce=chat.Nonce;
        using(var doc=JsonDocument.Parse(RealmChatModel.SendPacket(nonce,"common","",chat.Draft))){
            Check(doc.RootElement.EnumerateObject().Select(x=>x.Name).OrderBy(x=>x).SequenceEqual(new[]{"channel","nonce","target","text","type"}),"only allowed client fields");
            Check(doc.RootElement.GetProperty("text").GetString()==chat.Draft,"literal text escaping");
        }
        Check(!chat.Select(true,b),"pending cannot reroute");
        chat.Interrupted();Check(chat.Begin()&&chat.Nonce==nonce,"retry identical nonce");
        Check(!chat.Ack(new RealmChatModel.Receipt{nonce=b,status="accepted"}),"foreign ack");
        Check(chat.Ack(new RealmChatModel.Receipt{nonce=nonce,status="accepted"})&&chat.Draft=="","server accepted clear");
        RealmChatModel.Row row(string id,string sender,string target="",string channel="common")=>new RealmChatModel.Row{id=id,sender=sender,label=RealmChatModel.Label(sender),target=target,channel=channel,text="<i>literal</i>"};
        Check(!chat.ApplyMessage(row(c,b,c,"direct")),"foreign DM denied");
        var forged=row(c,b);forged.label="spoof";Check(!chat.ApplyMessage(forged),"spoof label denied");
        Check(chat.ApplyMessage(row(c,b)),"plain common accepted");
        Check(!chat.ApplyMessage(row(c,b)),"duplicate row denied");
        chat.ToggleMute();Check(!chat.ApplyMessage(row(a,b)),"mute prevents incoming");
        chat.ToggleMute();roster.blocked=new[]{b};Check(chat.ApplyRoster(roster)&&chat.Rows.Count==0,"block clears prior");
        Check(!chat.ApplyMessage(row(c,b)),"blocked message ignored");
        roster.blocked=Array.Empty<string>();Check(chat.ApplyRoster(roster)&&chat.Select(true,b),"unblock direct selection");
        Check(chat.ApplyMessage(row(c,b,a,"direct"))&&chat.Visible().Count()==1,"own private message");
        for(int i=1;i<=100;i++)Check(chat.ApplyMessage(row(i.ToString("x32"),a,b,"direct")),"bounded accepted row");
        Check(chat.Rows.Count==RealmChatModel.MaximumRows,"client memory cap");
        chat.Disconnect();Check(!chat.Ready&&chat.Rows.Count==0,"disconnect no transcript");
        chat.Edit("draft");roster.self=b;Check(chat.ApplyRoster(roster)&&chat.Draft==""&&!chat.Muted,"different account clears draft");
        Check(!RealmChatModel.ValidText("abc\u202e")&&!RealmChatModel.ValidText("a\n")&&!RealmChatModel.ValidText(new string('Я',241)),"text bounds");
    }
    static async Task Main(string[] args)
    {
        Pure();
        if(args.Length==3){
            string[] keys=File.ReadAllLines(args[1]);bool modern=args[2]=="new";
            using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(15));var cancel=cts.Token;
            using var a=new RealmCoopTransport();using var b=new RealmCoopTransport();
            await Enter(a,args[0],keys[0],cancel);var aw=await Receive(a,"roam_welcome",cancel);
            bool capability=aw.TryGetProperty("chat_version",out var field)&&field.GetInt32()==1;Check(capability==modern,"negotiated actual server version");
            await Enter(b,args[0],keys[1],cancel);await Receive(b,"roam_welcome",cancel);
            if(modern){
                await a.ChatHelloAsync(cancel);string aid=(await Receive(a,"chat_roster",cancel)).GetProperty("self").GetString();
                await b.ChatHelloAsync(cancel);string bid=(await Receive(b,"chat_roster",cancel)).GetProperty("self").GetString();
                await Receive(a,"chat_roster",cancel);
                string id=Guid.NewGuid().ToString("N");await a.ChatAsync(id,"direct",bid,"Синтетическая личная строка",cancel);
                var echo=await Receive(a,"chat_message",cancel);Check((await Receive(a,"chat_ack",cancel)).GetProperty("status").GetString()=="accepted","actual sender ack");
                var dm=await Receive(b,"chat_message",cancel);Check(dm.GetProperty("sender").GetString()==aid&&dm.GetProperty("target").GetString()==bid&&dm.GetProperty("id").GetString()==echo.GetProperty("id").GetString(),"actual private routing");
                await Task.Delay(600,cancel);await b.ChatBlockAsync(aid,true,cancel);
                Check((await Receive(b,"chat_control",cancel)).GetProperty("status").GetString()=="blocked","actual block control");
                await Receive(b,"chat_roster",cancel);await Task.Delay(800,cancel);
                await a.ChatAsync(Guid.NewGuid().ToString("N"),"direct",bid,"Заблокировано",cancel);
                Check((await Receive(a,"chat_ack",cancel)).GetProperty("status").GetString()=="unavailable","actual blocked direct");
            }
            // In both old and new builds, actual presence transport remains active.
            await a.PresenceAsync(new RealmCoopPresence.State(4,4001,.12f,0,0,0,false,false,false),cancel);
            var snapshot=await Receive(b,"roam_snapshot",cancel);
            Check(snapshot.GetProperty("players").GetArrayLength()==2,"current presence still active");
        }
        Console.WriteLine("C# chat model and actual transport: "+checks+" checks passed");
    }
}
