using UnityEngine;
using System;
using System.Collections.Generic;

namespace SealUnity.Editor
{
    // Native editor build verifies the exact runtime geometry and nonmutating
    // quest offer predicates, not a separately reimplemented layout.
    public static class RealmDialogueSmoke
    {
        static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("Dialogue: "+message);}
        static bool Inside(Rect outer,Rect p)=>p.width>0&&p.height>0&&p.xMin>=outer.xMin-.01f&&p.yMin>=outer.yMin-.01f&&p.xMax<=outer.xMax+.01f&&p.yMax<=outer.yMax+.01f;
        public static void Verify(float width,float height,float scale)
        {
            var l=new RealmDialogueLayout(width/scale,height/scale,scale);
            Rect safe=new Rect(0,0,width/scale,height/scale);
            var all=new[]{l.Speaker,l.Subtitle,l.Reply,l.Back,l.Close,l.Air};
            for(int i=0;i<all.Length;i++){
                Check(Inside(safe,all[i]),"outside safe area "+width+"×"+height+" "+i);
                for(int j=0;j<i;j++)Check(!all[i].Overlaps(all[j]),"overlap "+width+"×"+height+" "+i+"/"+j);
            }
            foreach(var r in new[]{l.Reply,l.Back,l.Close})Check(r.width*scale>=43.99f&&r.height*scale>=43.99f,"tap below 44 px");
            foreach(var r in new[]{l.Speaker,l.Subtitle,l.Reply,l.Back})Check(Inside(l.Footer,r),"footer child clipped");
            Check(l.BodyFont*scale>=14.99f&&l.HeadingFont*scale>=17.99f&&l.ButtonFont*scale>=14.99f,"undersized physical text");
            Check(l.Hit(l.Reply.center,false)==HudAction.DialogueNext&&l.Hit(l.Close.center,false)==HudAction.DialogueClose&&l.Hit(l.Back.center,true)==HudAction.DialogueBack&&l.Hit(l.Back.center,false)==HudAction.Blocked&&l.Hit(l.Subtitle.center,true)==HudAction.Blocked,"paint/hit mismatch or world input leakage");
            if(width==2048)Check(l.Footer.height*scale<=height*.33f&&l.Subtitle.width*scale>=width*.56f,"wide world composition");
        }
        public static void VerifyAll()
        {
            foreach(var d in new[]{new Vector2(2048,942),new Vector2(844,390),new Vector2(568,320),new Vector2(320,568),new Vector2(360,640),new Vector2(344,786),new Vector2(760,352),new Vector2(400,400),new Vector2(600,280),new Vector2(1920,1080)})
                Verify(d.x,d.y,DemoHud.LayoutScale(d.x,d.y,true));
            Check(RealmDialogueHud.Safe(false,false,false,false,true,false,0),"peaceful grounded");
            Check(!RealmDialogueHud.Safe(true,false,false,false,true,false,100),"combat");
            Check(!RealmDialogueHud.Safe(false,true,false,false,true,false,100),"defeat");
            Check(!RealmDialogueHud.Safe(false,false,true,false,true,false,100),"flight");
            Check(!RealmDialogueHud.Safe(false,false,false,true,true,true,100),"swimming");
            Check(!RealmDialogueHud.Safe(false,false,false,false,false,false,100),"falling");
            Check(!RealmDialogueHud.Safe(false,false,false,false,true,true,5),"low air");
            Check(RealmDialogueHud.Safe(false,false,false,false,true,true,5.1f),"breathing continues");
            Check(!RealmDialogueHud.Handles(DemoInteraction.Craftsman)&&!RealmDialogueHud.Handles(DemoInteraction.AuctionHouse)&&!RealmDialogueHud.Handles(DemoInteraction.Temple)&&!RealmDialogueHud.Handles(DemoInteraction.Resource),"existing non-conversations preserved");
            var obj=new GameObject("Synthetic dialogue target");
            try{
                var item=obj.AddComponent<DemoInteractable>();var p=new DemoProgress();var campaign=new RealmCampaign();var errands=new TownErrands();
                Check(p.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"synthetic hero");
                item.action=DemoInteraction.Guide;
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.Town,item,out var who,out var offer,out var reply);
                Check(who=="Арина"&&offer.Contains("печать")&&reply=="Принять поручение"&&!p.Accepted,"preview did not accept");
                p.Accept();p.OpenChest();int gold=p.Gold;
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.Town,item,out who,out offer,out reply);
                Check(reply=="Передать печать"&&!p.Completed&&p.Gold==gold,"preview did not claim");
                p.Complete();
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.Town,item,out who,out offer,out reply);
                Check(reply=="Продолжить","no fake branch after completion");
                item.action=DemoInteraction.Recruit;item.targetRealm=Kingdom.Sky;
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.Crossroads,item,out who,out offer,out reply);
                Check(reply=="Принять присягу"&&!p.Enlisted,"oath requires reply");
                p.Enlist(Kingdom.Sky);
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.SkyCapital,item,out who,out offer,out reply);
                Check(who==RealmLore.Recruiter(Kingdom.Sky)&&reply=="Принять приказ"&&offer==RealmLore.Briefing(Kingdom.Sky)&&!campaign.Briefed(Kingdom.Sky),"briefing preview does not accept");
                item.action=DemoInteraction.TownErrand;item.townIndex=0;item.npcIndex=0;
                var resident=RealmTowns.Resident(0,0);
                p.Inventory[resident.Material]=resident.Amount;
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.SaltFord,item,out who,out offer,out reply);
                Check(reply=="Принять поручение"&&errands.Status(0,0)==0&&p.Inventory[resident.Material]==resident.Amount,"no automatic errand accept");
                errands.Talk(0,0,p.Inventory);
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.SaltFord,item,out who,out offer,out reply);
                Check(reply=="Передать материалы"&&errands.Status(0,0)==1&&p.Inventory[resident.Material]==resident.Amount,"no automatic item hand-in");
                item.action=DemoInteraction.SenateChoice;item.senateParty=SenateParty.ReturnEmperor;
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.EarthCapital,item,out who,out offer,out reply);
                Check(reply=="Продолжить"&&campaign.Party==SenateParty.None,"locked faction");
                for(int i=0;i<4;i++){campaign.Accept((Kingdom)i,true);campaign.Recover((Kingdom)i,true);}
                RealmDialogueHud.Describe(p,campaign,errands,DemoArea.EarthCapital,item,out who,out offer,out reply);
                Check(reply=="Поддержать сторону"&&campaign.Party==SenateParty.None,"explicit irreversible faction");
                var message=RealmLore.Briefing(Kingdom.Underground)+new string('а',300);
                var pages=RealmDialogueJournal.Pages(message,x=>x.Length<=75);
                Check(pages.Count>1&&string.Concat(pages)==message,"no clipped text");
            }finally{UnityEngine.Object.DestroyImmediate(obj);}
            Debug.Log("Native dialogue smoke: 10 safe-area profiles, physical touch controls, air/ground/combat gates, nonmutating NPC offers, preserved long subtitles.");
        }
    }
}
