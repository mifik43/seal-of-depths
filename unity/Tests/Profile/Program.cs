using System;
using System.Collections.Generic;
using SealUnity;

static class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception("Profile: "+message);}
    static void Inside(ProfileRect outer,ProfileRect r,string n)=>Check(outer.Contains(r),n+" inside "+r.X+","+r.Y+","+r.W+","+r.H);
    static void Disjoint(ProfileRect a,ProfileRect b,string n)=>Check(!a.Overlaps(b),n+" overlap");
    static void Geometry(float width,float height,bool touch)
    {
        float scale=Math.Max(.2f,Math.Min(width/(touch?620f:940f),height/(touch?360f:580f)));
        var l=new RealmProfileLayout(width/scale,height/scale,scale);
        string name=width+"×"+height+" "+touch;
        foreach(var r in new[]{l.Header,l.HeaderTitle,l.HeaderSubtitle,l.Close,l.Tabs,l.Body,l.Portrait,l.PortraitTitle,l.PortraitArt,l.PortraitGear,
            l.RotateLeft,l.RotateRight,l.Stats,l.StatsBars,l.Attributes,l.Combat,l.JourneyGrid})Inside(l.Screen,r,name);
        Disjoint(l.Header,l.Close,name);Disjoint(l.Header,l.Tabs,name);Disjoint(l.Close,l.Tabs,name);Disjoint(l.Tabs,l.Body,name);
        Disjoint(l.Portrait,l.Stats,name);Disjoint(l.PortraitArt,l.PortraitTitle,name);Disjoint(l.PortraitArt,l.PortraitGear,name);
        Disjoint(l.PortraitArt,l.RotateLeft,name);Disjoint(l.PortraitArt,l.RotateRight,name);Disjoint(l.RotateLeft,l.RotateRight,name);
        Disjoint(l.PortraitGear,l.RotateLeft,name);Disjoint(l.PortraitGear,l.RotateRight,name);Disjoint(l.StatsBars,l.Attributes,name);Disjoint(l.Attributes,l.Combat,name);
        foreach(var r in new[]{l.Close,l.Tab(0),l.Tab(1),l.Tab(2),l.RotateLeft,l.RotateRight}){
            Check(r.W*scale>=43.99f&&r.H*scale>=43.99f,name+" >=44px target");
        }
        Check(l.Hit(HeroProfilePage.Overview,l.Close.CenterX,l.Close.CenterY)==HeroProfileHit.Close,name+" close hit");
        Check(l.Hit(HeroProfilePage.Overview,l.RotateLeft.CenterX,l.RotateLeft.CenterY)==HeroProfileHit.RotateLeft,name+" rotate hit");
        Check(l.Hit(HeroProfilePage.Overview,l.RotateRight.CenterX,l.RotateRight.CenterY)==HeroProfileHit.RotateRight,name+" rotate hit");
        for(int i=0;i<3;i++){
            Inside(l.Tabs,l.Tab(i),name);Inside(l.StatsBars,l.Bar(i),name);Inside(l.PortraitGear,l.GearLine(i),name);
            Check(l.Hit(HeroProfilePage.Journey,l.Tab(i).CenterX,l.Tab(i).CenterY)==(HeroProfileHit)((int)HeroProfileHit.Overview+i),name+" tab hit");
            for(int j=0;j<i;j++){Disjoint(l.Tab(i),l.Tab(j),name);Disjoint(l.Bar(i),l.Bar(j),name);Disjoint(l.GearLine(i),l.GearLine(j),name);}
        }
        for(int i=0;i<4;i++){
            Inside(l.Attributes,l.Attribute(i),name);Inside(l.Combat,l.CombatStat(i),name);
            Check(l.Attribute(i).H*scale>=11&&l.CombatStat(i).H*scale>=11,name+" legible stat height");
            for(int j=0;j<i;j++){Disjoint(l.Attribute(i),l.Attribute(j),name);Disjoint(l.CombatStat(i),l.CombatStat(j),name);}
        }
        for(int i=0;i<8;i++){
            var r=l.Milestone(i);Inside(l.JourneyGrid,r,name);
            Check(r.H*scale>=35,name+" milestone readable");
            Check(l.Hit(HeroProfilePage.Journey,r.CenterX,r.CenterY)==HeroProfileHit.Blocked,name+" no accidental gameplay action");
            for(int j=0;j<i;j++)Disjoint(r,l.Milestone(j),name);
        }
    }
    static void Main()
    {
        foreach(var (w,h) in new (float,float)[]{(640,360),(844,390),(780,360),(568,320),(390,844),(344,786),(320,568),(360,640),(400,400),(2048,942),(1920,1080),(924,372),(312,556),(616,320)})Geometry(w,h,true);
        foreach(var (w,h) in new (float,float)[]{(800,600),(1280,720),(1920,1080)})Geometry(w,h,false);
        var hero=new DemoProgress();var campaign=new RealmCampaign();
        Check(RealmProfileSnapshot.Read(hero,campaign,"New")==null,"no uncreated character");
        Check(hero.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"choose real hero");
        var start=RealmProfileSnapshot.Read(hero,campaign,"Test hero");
        Check(start.Name=="Test hero"&&start.ClassName=="Лучник"&&start.KingdomName=="Небесное царство"&&start.Wings=="Лёгкие","real identity");
        Check(start.Gold==hero.Gold&&start.Level==hero.Level&&start.MaxHp==hero.MaxHp&&start.MaxMana==hero.MaxMana,"real numeric state");
        Check(start.Weapon=="Не надето"&&start.Armor=="Не надето","no fabricated outfit");
        foreach(var m in start.Journey)Check(m.Current==0&&!m.Complete,"no invented progress "+m.Title);
        Check(hero.Enlist(Kingdom.Sky)&&campaign.Accept(Kingdom.Sky,true)&&campaign.Recover(Kingdom.Sky,true)&&campaign.Discover(Kingdom.Sky,true),"actual storyline");
        hero.Reward(250,300);Check(hero.LearnTalent(0),"actual talent");
        Check(hero.GrantMaterials(new Dictionary<string,int>{{"steel_sword",1},{"iron_armor",1}})&&hero.ApplyItem("steel_sword")&&hero.ApplyItem("iron_armor"),"real equipped gear");
        hero.Hurt(17);hero.SpendMana(12);Check(hero.AcceptHunt(0)&&hero.RecordHuntKill(),"real hunt");
        Check(hero.LearnCraft(RealmProfession.Smith,new RealmEconomy(),"gurt",Kingdom.Earth),"actual learned profession");
        var saveBefore=hero.ExportState();var storyBefore=campaign.ExportState();
        for(int i=0;i<20;i++){
            var profile=RealmProfileSnapshot.Read(hero,campaign,"Test hero");
            Check(profile.Hp==hero.Hp&&profile.Mana==hero.Mana&&profile.Xp==hero.Xp&&profile.XpGoal==hero.XpGoal,"real bars");
            Check(profile.Strength==hero.Character.Strength+hero.Strength&&profile.Agility==hero.Character.Agility&&profile.Awareness==hero.Character.Awareness&&profile.Intellect==hero.Character.Intellect,"actual attributes");
            Check(profile.EquipmentAttack==hero.EquipmentAttack&&profile.Defense==hero.EquipmentDefense+hero.TalentDefense,"actual equipment bonuses");
            Check(profile.Weapon==RealmEconomy.Catalog[hero.EquippedWeapon].Name&&profile.Armor==RealmEconomy.Catalog[hero.EquippedArmor].Name,"actual gear labels");
            Check(profile.Journey[0].Complete&&profile.Journey[1].Current==1&&profile.Journey[2].Current==1&&profile.Journey[5].Current==1&&profile.Journey[6].Current==1&&profile.Journey[7].Current==1,"actual milestone flags and counts");
        }
        var saveAfter=hero.ExportState();var storyAfter=campaign.ExportState();
        Check(saveBefore.Gold==saveAfter.Gold&&saveBefore.Xp==saveAfter.Xp&&saveBefore.SkillPoints==saveAfter.SkillPoints&&saveBefore.HuntKills==saveAfter.HuntKills&&storyBefore.Fragments[1]==storyAfter.Fragments[1],"read-only profile");
        var restored=DemoProgress.RestoreState(saveAfter);var restoredStory=RealmCampaign.RestoreState(storyAfter);
        var after=RealmProfileSnapshot.Read(restored,restoredStory,"Restored");
        Check(after!=null&&after.Journey[1].Current==1&&after.Journey[7].Current==1&&after.Weapon==RealmEconomy.Catalog[hero.EquippedWeapon].Name,"old-schema save re-read without migrations");
        Check(hero.Accept()&&hero.OpenChest()&&hero.Complete(),"real Earth story");
        hero.FrontierKill();hero.FrontierKill();Check(hero.RecoverAmber()&&hero.DeliverAmber(),"real amber story");
        foreach(Kingdom realm in new[]{Kingdom.Earth,Kingdom.Water,Kingdom.Underground})Check(campaign.Accept(realm,true)&&campaign.Recover(realm,true)&&campaign.Discover(realm,true),"real fragment/evidence "+realm);
        Check(campaign.ChooseParty(SenateParty.ReturnEmperor),"real Senate choice");
        Check(hero.RecordHuntKill()&&hero.RecordHuntKill()&&hero.ClaimHunt(0),"real hunt claim");
        var complete=RealmProfileSnapshot.Read(hero,campaign,"Complete");
        Check(complete.Journey[1].Complete&&complete.Journey[2].Complete&&complete.Journey[3].Complete&&complete.Journey[4].Complete&&complete.Journey[7].Complete&&complete.Journey[7].Detail=="Награда получена","completed real flags only");
        Check(hero.AcceptHunt(1440)&&RealmProfileSnapshot.Read(hero,campaign,"New day").Journey[7].Current==0,"current daily hunt not fictional lifetime score");
        Console.WriteLine("Profile: "+checks+" checks passed");
    }
}
