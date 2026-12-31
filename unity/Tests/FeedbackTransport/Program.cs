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
    static async Task Main(string[] args)
    {
        var draft=new RealmFeedbackDraft();
        draft.Edit("Тест \"цитата\"\nстрока\tтабуляция\\");
        Check(draft.Begin("0.59.3"),"valid begin");
        string id=draft.Id,text=draft.Text;
        string packet=RealmFeedbackDraft.Packet(id,draft.Version,text);
        using(var doc=JsonDocument.Parse(packet)){
            var root=doc.RootElement;
            Check(root.EnumerateObject().Select(p=>p.Name).OrderBy(n=>n).SequenceEqual(new[]{"app_version","id","message","type"}),"minimal packet fields only");
            Check(root.GetProperty("message").GetString()==text,"unicode and escaping");
        }
        Check(!draft.Begin("0.59.3"),"double tap blocked");
        Check(!draft.Receive("other","queued"),"foreign receipt ignored");
        draft.Interrupted();Check(draft.Begin("0.59.3")&&draft.Id==id,"same id on retry");
        Check(draft.Receive(id,"queued")&&draft.Completed&&draft.Status.Contains("не подтверждена"),"accept queue not delivery");
        Check(!draft.Begin("0.59.3"),"confirmed cannot resend");
        draft.NewMessage();Check(draft.Id==""&&draft.Text=="","new explicit draft");
        foreach(string bad in new[]{"","   ","\r\n","bad\0text","\ud800",new string('a',1001),new string('€',667)})Check(!RealmFeedbackDraft.ValidText(bad),"invalid text");
        Check(!RealmFeedbackDraft.ValidVersion("0.59.3\n")&&!RealmFeedbackDraft.ValidId("wrong"),"bounded identifiers");
        if(args.Length==2){
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var transport=new RealmCoopTransport();
            string key=File.ReadAllText(args[1]).Trim();
            await transport.ConnectAsync(args[0],false,timeout.Token,true);
            await transport.LoginAsync(key,timeout.Token);
            Check(JsonDocument.Parse(await transport.ReceiveAsync(timeout.Token)).RootElement.GetProperty("type").GetString()=="profile","actual login");
            draft.Edit(new string('Я',700));Check(draft.Begin("0.59.3"),"long body");
            await transport.FeedbackAsync(draft.Id,draft.Version,draft.Text,timeout.Token);
            var receipt=JsonDocument.Parse(await transport.ReceiveAsync(timeout.Token)).RootElement;
            Check(receipt.GetProperty("type").GetString()=="developer_feedback_receipt"&&receipt.GetProperty("status").GetString()=="queued","actual queue receipt");
            Check(receipt.GetProperty("id").GetString()==draft.Id,"actual request id matches");
            string same=draft.Id;await Task.Delay(600,timeout.Token);
            await transport.FeedbackAsync(same,draft.Version,draft.Text,timeout.Token);
            Check(JsonDocument.Parse(await transport.ReceiveAsync(timeout.Token)).RootElement.GetProperty("status").GetString()=="queued","actual duplicate idempotent");
        }
        Console.WriteLine("C# feedback draft/transport: "+checks+" checks passed");
    }
}
