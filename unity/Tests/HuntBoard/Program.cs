using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SealUnity;

static class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static readonly (float w,float h)[] Profiles={(844,390),(780,360),(640,360),(568,320),(390,844),(344,786),(320,568),(360,640),(400,400),(2048,942),(1920,1080),(924,372),(312,556)};
    static RealmHuntBoardLayout Layout(float w,float h){float scale=RealmHuntBoardLayout.MobileScale(w,h);return new RealmHuntBoardLayout(w/scale,h/scale,scale);}
    static DemoProgress New(bool enlisted=true){
        var p=new DemoProgress();Check(p.Choose(new RealmCharacter(Kingdom.Earth,RealmClass.Warrior,new[]{10,0,0,0})),"hero");
        if(enlisted)Check(p.Enlist(Kingdom.Earth),"enlist");return p;
    }
    static void Geometry(){
        foreach(var dims in Profiles){
            var l=Layout(dims.w,dims.h);
            var parts=new[]{l.Header,l.Close,l.Art,l.Card,l.HeaderTitle,l.HeaderSubtitle,l.ArtLabel,l.Title,l.Status,l.Objective,l.ProgressLabel,l.ProgressTrack,l.RewardXp,l.RewardGold,l.Note,l.Action};
            foreach(var r in parts)Check(l.Screen.Contains(r),"physical safe rect "+dims);
            foreach(var r in new[]{l.Title,l.Status,l.Objective,l.ProgressLabel,l.ProgressTrack,l.RewardXp,l.RewardGold,l.Note,l.Action})Check(l.Card.Contains(r),"card inner "+dims);
            var independent=new[]{l.Header,l.Close,l.Art,l.Card};
            for(int i=0;i<independent.Length;i++)for(int j=0;j<i;j++)Check(!independent[i].Overlaps(independent[j]),"separate card "+dims);
            var controls=new[]{l.Title,l.Status,l.Objective,l.ProgressLabel,l.ProgressTrack,l.RewardXp,l.RewardGold,l.Note,l.Action};
            for(int i=0;i<controls.Length;i++)for(int j=0;j<i;j++)Check(!controls[i].Overlaps(controls[j]),"separate field "+dims);
            Check(l.Close.W*l.Scale>=43.99&&l.Close.H*l.Scale>=43.99&&l.Action.W*l.Scale>=43.99&&l.Action.H*l.Scale>=43.99,"44 px touch "+dims);
            Check(l.Title.H>=l.TitleFont&&l.Objective.H>=l.BodyFont*2&&l.Note.H>=l.SmallFont&&l.ProgressLabel.H>=l.BodyFont,"text height "+dims);
            var segments=Enumerable.Range(0,DemoProgress.HuntGoal).Select(i=>l.Segment(i,DemoProgress.HuntGoal)).ToArray();
            foreach(var seg in segments)Check(l.ProgressTrack.Contains(seg),"progress segment");
            Check(!segments[0].Overlaps(segments[1])&&!segments[1].Overlaps(segments[2]),"separate progress segments");
        }
    }
    static void State(){
        var p=New();
        Check(RealmHuntBoardRules.Read(null,0,true).Phase==HuntBoardPhase.Locked,"missing hero");
        Check(RealmHuntBoardRules.Read(New(false),0,true).Phase==HuntBoardPhase.Locked,"no oath");
        Check(RealmHuntBoardRules.Read(p,0,false).Phase==HuntBoardPhase.Locked,"not board");
        Check(RealmHuntBoardRules.Read(p,-1,true).Phase==HuntBoardPhase.Locked,"invalid clock");
        var before=p.ExportState();var state=RealmHuntBoardRules.Read(p,1439,true);
        Check(state.Phase==HuntBoardPhase.Available&&state.Action==HuntBoardAction.Accept&&state.Kills==0,"available");
        Check(!p.HuntActive&&p.Gold==before.Gold&&p.Xp==before.Xp,"open read-only");
        Check(!RealmHuntBoardRules.Apply(p,1439,true,HuntBoardAction.Claim)&&!RealmHuntBoardRules.Apply(p,1439,false,HuntBoardAction.Accept),"wrong action/location");
        Check(RealmHuntBoardRules.Apply(p,1439,true,HuntBoardAction.Accept),"accept");
        Check(!RealmHuntBoardRules.Apply(p,1439,true,HuntBoardAction.Accept),"duplicate");
        Check(RealmHuntBoardRules.Read(p,1440,true).Phase==HuntBoardPhase.Hunting,"no expiry at midnight");
        for(int i=1;i<=DemoProgress.HuntGoal;i++){Check(p.RecordHuntKill(),"real kill");Check(RealmHuntBoardRules.Read(p,1440,true).Kills==i,"progress");}
        Check(!p.RecordHuntKill(),"bounded progress");
        state=RealmHuntBoardRules.Read(p,1440,true);Check(state.Phase==HuntBoardPhase.Ready&&state.Action==HuntBoardAction.Claim,"ready");
        Check(RealmHuntBoardRules.Read(p,1440,false).Kills==DemoProgress.HuntGoal,"locked status does not invent zero progress");
        var saved=p.ExportState();Check(saved.Version==1,"save version unchanged");
        // Existing saves (including the pre-card old workflow) remain valid.
        p=DemoProgress.RestoreState(saved);Check(p!=null&&RealmHuntBoardRules.Read(p,1440,true).Action==HuntBoardAction.Claim,"old active save");
        int gold=p.Gold;var reference=DemoProgress.RestoreState(p.ExportState());reference.Reward(140,90);
        Check(RealmHuntBoardRules.Apply(p,1440,true,HuntBoardAction.Claim),"claim");
        Check(p.Gold==gold+90&&p.Xp==reference.Xp&&p.Level==reference.Level&&p.SkillPoints==reference.SkillPoints,"actual unchanged rewards");
        Check(!RealmHuntBoardRules.Apply(p,1440,true,HuntBoardAction.Claim)&&p.Gold==gold+90,"no duplicate reward");
        state=RealmHuntBoardRules.Read(p,1440,true);Check(state.Phase==HuntBoardPhase.Claimed&&state.ResetMinutes==1440&&state.Action==HuntBoardAction.None,"claimed day");
        Check(RealmHuntBoardRules.Read(p,2879,true).ResetMinutes==1,"true game countdown");
        Check(RealmHuntBoardRules.Read(p,2880,true).Phase==HuntBoardPhase.Available&&RealmHuntBoardRules.Read(p,2880,true).Kills==0,"next day no old progress");
        p=DemoProgress.RestoreState(p.ExportState());Check(p!=null&&!RealmHuntBoardRules.Apply(p,2879,true,HuntBoardAction.Claim),"saved claimed state");
        Check(RealmHuntBoardRules.Apply(p,2880,true,HuntBoardAction.Accept)&&p.HuntKills==0,"next accepted");
        Check(!RealmHuntBoardRules.Apply(p,2880,true,HuntBoardAction.Claim),"unearned reward");
    }
    static void Preview(bool all){
        var p=New();var available=RealmHuntBoardRules.Read(p,700,true);
        RealmHuntBoardRules.Apply(p,700,true,HuntBoardAction.Accept);p.RecordHuntKill();p.RecordHuntKill();var hunting=RealmHuntBoardRules.Read(p,720,true);
        p.RecordHuntKill();var ready=RealmHuntBoardRules.Read(p,720,true);
        RealmHuntBoardRules.Apply(p,720,true,HuntBoardAction.Claim);var claimed=RealmHuntBoardRules.Read(p,721,true);var locked=RealmHuntBoardRules.Read(p,721,false);
        IEnumerable<(float w,float h,RealmHuntBoardState state)> profiles=all?
            Profiles.SelectMany(d=>new[]{available,hunting,ready,claimed,locked}.Select(state=>(d.w,d.h,state))):
            new[]{(w:844f,h:390f,state:ready),(w:390f,h:844f,state:hunting),(w:568f,h:320f,state:available)};
        var rows=profiles.Select(d=>new {d.w,d.h,layout=Layout(d.w,d.h),d.state,segments=Enumerable.Range(0,d.state.Goal).Select(i=>Layout(d.w,d.h).Segment(i,d.state.Goal)).ToArray()});
        Console.WriteLine(JsonSerializer.Serialize(rows,new JsonSerializerOptions{IncludeFields=true}));
    }
    static void Main(string[] args){if(args.Contains("--preview")||args.Contains("--all-preview")){Preview(args.Contains("--all-preview"));return;}Geometry();State();Console.WriteLine("Daily hunt board: "+checks+" checks passed");}
}
