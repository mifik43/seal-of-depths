using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SealUnity
{
    [Serializable] public sealed class RealmEnemySlot {public string id;public int hp;public long readyAt;}
    [Serializable] public sealed class RealmCorpseSlot {public int area,earthLayout,skyLayout;public float x,z,skyX,skyY,skyZ;public string[] keys;public int[] counts;}
    [Serializable] public sealed class RealmCharacterSlotSave
    {
        public int schema=1,slot,area,realm,heroClass,level,offlineRemainder,earthLayout,skyLayout;
        [NonSerialized] public bool recovered;
        public string name;
        public long utc;
        public float x,z,yaw,skyX,skyY,skyZ;
        public DemoProgressSave progress;
        public RealmCampaignSave campaign;
        public TownErrandsSave errands;
        public RealmEconomySave economy;
        public RealmEnemySlot[] enemies;
        public RealmCorpseSlot[] corpses;
    }
    public sealed class RealmSlotSummary
    {
        public int Slot;public bool Occupied,Readable;public string Name;public int Class,Realm,Level,Area;public long Utc;
        public string Caption=>!Occupied?"Свободная ячейка "+(Slot+1):!Readable?"Ячейка "+(Slot+1)+" · повреждена":Name+" · ур. "+Level+"\n"+RealmRules.ClassName((RealmClass)Class)+" · "+RealmRules.Name((Kingdom)Realm);
    }
    // Local offline campaign slots; never stores account credentials or
    // writes to the older Godot/HTML versions. Primary + last-good backup.
    public static class RealmCharacterSlots
    {
        public const int Count=4;
        const int MaxBytes=4_000_000;
        static string Folder=>Path.Combine(RealmAccountScope.SaveRoot(Application.persistentDataPath,RealmAccountScope.Active),"character-slots-v1");
        static string PathFor(int slot,string folder=null)=>Path.Combine(folder??Folder,"slot-"+slot+".json");
        public static bool ValidSlot(int slot)=>slot>=0&&slot<Count;
        public static bool Exists(int slot)=>ValidSlot(slot)&&(File.Exists(PathFor(slot))||File.Exists(PathFor(slot)+".bak")||File.Exists(PathFor(slot)+".tmp"));
        public static string CleanName(string value,int slot)
        {
            var b=new StringBuilder();foreach(char c in (value??"").Trim())if(!char.IsControl(c)&&b.Length<24)b.Append(c);
            string s=b.ToString().Trim();return string.IsNullOrWhiteSpace(s)?"Герой "+(slot+1):s;
        }
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static bool Valid(RealmCharacterSlotSave s,int slot)
        {
            if(s==null||s.schema!=1||s.slot!=slot||s.progress==null||s.campaign==null||s.errands==null||s.economy==null)return false;
            if(!RealmSkyTravelSave.Valid(s.area,s.skyLayout,s.skyX,s.skyY,s.skyZ))return false;
            if(!Enum.IsDefined(typeof(DemoArea),s.area)||!Enum.IsDefined(typeof(Kingdom),s.realm)||!Enum.IsDefined(typeof(RealmClass),s.heroClass)||s.level<1||s.level>10000)return false;
            if(!(s.utc>0&&Finite(s.x)&&Finite(s.z)&&Finite(s.yaw)&&(s.area==(int)DemoArea.EarthCapital?RealmEarthCapitalLayout.PositionValid(s.earthLayout,s.x,s.z):
                s.earthLayout==0&&(s.area==(int)DemoArea.EarthWildlands?RealmOpenWorldLayout.SavePosition(s.x,s.z):Mathf.Abs(s.x)<=45&&Mathf.Abs(s.z)<=45))&&s.enemies!=null&&s.enemies.Length<=512&&s.corpses!=null&&s.corpses.Length<=256))return false;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var e in s.enemies)if(e==null||string.IsNullOrEmpty(e.id)||e.id.Length>48||e.hp<0||e.hp>5000||e.readyAt<0||e.readyAt>1000000120L||e.hp>0&&e.readyAt!=0||!ids.Add(e.id))return false;
            foreach(var bag in s.corpses)if(!ValidCorpse(bag))return false;
            var progress=DemoProgress.RestoreState(s.progress);
            if(progress==null||s.level!=progress.Level||s.realm!=(int)progress.Character.Origin||s.heroClass!=(int)progress.Character.Class)return false;
            var world=RealmEconomy.RestoreState(s.economy);
            if(world!=null)foreach(var e in s.enemies)if(e.readyAt>world.GameMinutes+120)return false;
            return world!=null&&progress.Crafting.LastMinute<=world.GameMinutes&&progress.HuntDay<=world.GameMinutes/1440&&
                RealmCampaign.RestoreState(s.campaign,progress.Enlisted)!=null&&TownErrands.RestoreState(s.errands)!=null;
        }
        public static bool ValidCorpse(RealmCorpseSlot bag)
        {
            if(bag==null||!RealmSkyTravelSave.Valid(bag.area,bag.skyLayout,bag.skyX,bag.skyY,bag.skyZ)||!Enum.IsDefined(typeof(DemoArea),bag.area)||!Finite(bag.x)||!Finite(bag.z)||(bag.area==(int)DemoArea.EarthCapital?(bag.earthLayout==0?(Mathf.Abs(bag.x)>44||Mathf.Abs(bag.z)>44):!RealmEarthCapitalLayout.PositionValid(bag.earthLayout,bag.x,bag.z)):
                bag.earthLayout!=0||(bag.area==(int)DemoArea.EarthWildlands?!RealmOpenWorldLayout.SavePosition(bag.x,bag.z):Mathf.Abs(bag.x)>44||Mathf.Abs(bag.z)>44))||
                bag.keys==null||bag.counts==null||bag.keys.Length==0||bag.keys.Length!=bag.counts.Length||bag.keys.Length>RealmEconomy.Catalog.Count)return false;
            var distinct=new HashSet<string>();
            for(int i=0;i<bag.keys.Length;i++){
                string key=bag.keys[i];
                if(string.IsNullOrEmpty(key)||!distinct.Add(key)||!RealmEconomy.Catalog.TryGetValue(key,out var item)||!item.Tradable||item.Attack>0||item.Defense>0||
                    bag.counts[i]<1||bag.counts[i]>RealmEconomy.MaxHeroPerItem)return false;
            }
            return true;
        }
        static RealmCharacterSlotSave Read(string path,int slot)
        {
            try{
                if(!File.Exists(path)||new FileInfo(path).Length>MaxBytes)return null;
                var state=JsonUtility.FromJson<RealmCharacterSlotSave>(File.ReadAllText(path,Encoding.UTF8));
                if(!Valid(state,slot))return null;state.name=CleanName(state.name,slot);return state;
            }catch(Exception){return null;}
        }
        public static IEnumerable<RealmCharacterSlotSave> Candidates(int slot)=>CandidatesIn(slot,Folder);
        static IEnumerable<RealmCharacterSlotSave> CandidatesIn(int slot,string folder)
        {
            if(!ValidSlot(slot))yield break;
            string path=PathFor(slot,folder);
            var main=Read(path,slot);if(main!=null)yield return main;
            var backup=Read(path+".bak",slot);if(backup!=null){backup.recovered=true;yield return backup;}
            if(main==null&&backup==null){
                var temp=Read(path+".tmp",slot);if(temp!=null){temp.recovered=true;yield return temp;}
            }
        }
        public static RealmSlotSummary Summary(int slot)
        {
            var result=new RealmSlotSummary{Slot=slot,Occupied=Exists(slot)};
            foreach(var state in Candidates(slot)){
                result.Readable=true;result.Name=state.name;result.Level=state.level;result.Class=state.heroClass;result.Realm=state.realm;result.Area=state.area;result.Utc=state.utc;break;
            }
            return result;
        }
        public static bool Write(RealmCharacterSlotSave save)=>WriteIn(save,Folder);
        static bool WriteIn(RealmCharacterSlotSave save,string folder)
        {
            if(save==null||!ValidSlot(save.slot))return false;
            string path=PathFor(save.slot,folder),temp=path+".tmp",backup=path+".bak";
            try{
                if(!Valid(save,save.slot))return false;Directory.CreateDirectory(folder);save.name=CleanName(save.name,save.slot);
                byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(save));
                if(bytes.Length>MaxBytes)return false;
                using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
                // Verify the exact bytes/DTO before replacing any old state.
                if(Read(temp,save.slot)==null)return false;
                if(!File.Exists(path)){File.Move(temp,path);return true;}
                bool priorValid=Read(path,save.slot)!=null;
                try {File.Replace(temp,path,priorValid?backup:path+".bad");return true;}
                catch(PlatformNotSupportedException){}
                catch(IOException){}
                // Android runtime fallback. Old primary (or existing backup)
                // is durable before remove/move; recoverable after interruption.
                if(!File.Exists(temp))return Read(path,save.slot)!=null;
                if(priorValid){string safety=backup+".next";File.Copy(path,safety,true);
                    using(var s=new FileStream(safety,FileMode.Open,FileAccess.ReadWrite,FileShare.None))s.Flush(true);
                    if(File.Exists(backup))File.Delete(backup);File.Move(safety,backup);}
                if(File.Exists(path))File.Delete(path);File.Move(temp,path);return true;
            }catch(Exception ex){Debug.LogWarning("Character slot save failed: "+ex.GetType().Name);return false;}
        }
        // A temporary-directory test, never touches any player slot.
        public static void VerifyFileRoundTrip()
        {
            string folder=Path.Combine(Path.GetTempPath(),"seal-slot-ci-"+Guid.NewGuid().ToString("N"));
            try{
                RealmCharacterSlotSave Make(int slot,RealmClass c,int bonus){
                    var progress=new DemoProgress();progress.Choose(new RealmCharacter(Kingdom.Earth,c,new[]{bonus,0,0,0}));progress.Enlist(Kingdom.Earth);
                    var campaign=new RealmCampaign();campaign.Accept(Kingdom.Earth,true);
                    return new RealmCharacterSlotSave{slot=slot,name="Тест "+slot,area=(int)DemoArea.EarthCapital,realm=(int)Kingdom.Earth,heroClass=(int)c,level=1,
                        utc=DateTimeOffset.UtcNow.ToUnixTimeSeconds(),progress=progress.ExportState(),campaign=campaign.ExportState(),errands=new TownErrands().ExportState(),
                        economy=new RealmEconomy().ExportState(),enemies=new[]{new RealmEnemySlot{id="400:0:1",hp=0}},corpses=new RealmCorpseSlot[0]};
                }
                for(int slot=0;slot<Count;slot++){
                    var hero=Make(slot,(RealmClass)slot,RealmRules.Bonus(Kingdom.Earth,(RealmClass)slot));
                    if(!WriteIn(hero,folder))throw new InvalidOperationException("Character slot file write failed.");
                    // Write a second version then corrupt the primary to verify
                    // last-good backup recovery, without any real player files.
                    hero.name="Обновлённый "+slot;
                    if(!WriteIn(hero,folder))throw new InvalidOperationException("Character slot replacement failed.");
                    File.WriteAllText(PathFor(slot,folder),"invalid character save");
                    bool found=false;foreach(var loaded in CandidatesIn(slot,folder)){
                        if(loaded.name!="Тест "+slot||loaded.enemies[0].hp!=0||loaded.heroClass!=slot)
                            throw new InvalidOperationException("Wrong character or duplicate enemy state restored.");
                        found=true;break;
                    }
                    if(!found)throw new InvalidOperationException("Character backup recovery failed.");
                }
                var traveller=Make(0,RealmClass.Warrior,RealmRules.Bonus(Kingdom.Earth,RealmClass.Warrior));
                traveller.area=(int)DemoArea.EarthWildlands;traveller.x=725;traveller.z=-148;traveller.enemies[0].readyAt=120;
                if(!WriteIn(traveller,folder))throw new InvalidOperationException("Wilderness coordinates rejected.");
                var route=Read(PathFor(0,folder),0);
                if(route==null||route.x!=725||route.z!=-148||route.area!=(int)DemoArea.EarthWildlands||route.enemies[0].readyAt!=120)throw new InvalidOperationException("Wilderness coordinates did not persist.");
                var expanded=Make(1,RealmClass.Warrior,RealmRules.Bonus(Kingdom.Earth,RealmClass.Warrior));
                expanded.x=190;expanded.z=145;expanded.earthLayout=RealmEarthCapitalLayout.Version;
                if(!WriteIn(expanded,folder))throw new InvalidOperationException("Expanded Earth local position rejected.");
                var expandedRead=Read(PathFor(1,folder),1);
                if(expandedRead==null||expandedRead.earthLayout!=RealmEarthCapitalLayout.Version||expandedRead.x!=190||expandedRead.z!=145)
                    throw new InvalidOperationException("Expanded Earth position/version round trip failed.");
                expanded.x=320;expanded.z=210;expanded.earthLayout=1;
                expanded.corpses=new[]{new RealmCorpseSlot{area=(int)DemoArea.EarthCapital,earthLayout=1,x=-320,z=0,keys=new[]{"wood"},counts=new[]{3}}};

                if(!WriteIn(expanded,folder))throw new InvalidOperationException("Previous expanded v1 must remain readable.");
                var prior=Read(PathFor(1,folder),1);
                if(prior==null||prior.earthLayout!=1||prior.x!=320||prior.z!=210)throw new InvalidOperationException("Previous layout coordinates lost.");
                var moved=RealmEarthCapitalLayout.UpgradeV1(prior.x,prior.z);
                if(!RealmEarthCapitalLayout.SavePosition(moved.X,moved.Z))throw new InvalidOperationException("Previous layout coordinate did not migrate.");
                if(prior.corpses.Length!=1||prior.corpses[0].earthLayout!=1||prior.corpses[0].x!=-320||prior.corpses[0].counts[0]!=3||prior.corpses[0].keys[0]!="wood")
                    throw new InvalidOperationException("Previous corpse save lost its inventory.");
                var bag=prior.corpses[0];var bagMoved=RealmEarthCapitalLayout.UpgradeV1(bag.x,bag.z);
                bag.x=bagMoved.X;bag.z=bagMoved.Z;bag.earthLayout=RealmEarthCapitalLayout.Version;
                prior.x=moved.X;prior.z=moved.Z;prior.earthLayout=RealmEarthCapitalLayout.Version;
                if(!WriteIn(prior,folder))throw new InvalidOperationException("Migrated corpse save rejected.");
                var migrated=Read(PathFor(1,folder),1);
                if(migrated==null||migrated.corpses.Length!=1||migrated.corpses[0].earthLayout!=RealmEarthCapitalLayout.Version||
                    migrated.corpses[0].x!=RealmEarthCapitalLayout.Bridges[0].X||migrated.corpses[0].z!=0||
                    migrated.corpses[0].keys[0]!="wood"||migrated.corpses[0].counts[0]!=3)
                    throw new InvalidOperationException("Migrated bridge corpse did not retain inventory.");
                expanded.corpses=new RealmCorpseSlot[0];
                expanded.earthLayout=0;if(WriteIn(expanded,folder))throw new InvalidOperationException("Legacy layout must not accept large coordinates.");
                expanded.x=12;expanded.z=17;if(!WriteIn(expanded,folder))throw new InvalidOperationException("Legacy small capital snapshot must remain readable.");
                var legacy=Read(PathFor(1,folder),1);
                if(legacy==null||legacy.earthLayout!=0||RealmEarthCapitalLayout.RestorePoint(legacy.earthLayout,legacy.x,legacy.z).X!=RealmEarthCapitalLayout.Spawn.X)
                    throw new InvalidOperationException("Legacy capital migration failed.");
                expanded.earthLayout=RealmEarthCapitalLayout.Version;expanded.area=(int)DemoArea.SkyCapital;
                if(WriteIn(expanded,folder))throw new InvalidOperationException("Earth layout version accepted in other realm.");
                expanded.earthLayout=0;expanded.x=320;if(WriteIn(expanded,folder))throw new InvalidOperationException("Other realm bounds changed.");
                traveller.enemies[0].hp=1;
                if(WriteIn(traveller,folder))throw new InvalidOperationException("Living creature has invalid respawn deadline.");
                traveller.enemies[0].hp=0;traveller.z=900;
                if(WriteIn(traveller,folder))throw new InvalidOperationException("Invalid outside-province position accepted.");

            }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
        }

        public static bool Archive(int slot)
        {
            if(!ValidSlot(slot))return false;
            try{
                // Explicit user confirmation in menu, archive rather than erase.
                string dest=Path.Combine(Folder,"archive",slot+"-"+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dest);string src=PathFor(slot);
                foreach(string suffix in new[]{"",".bak",".tmp",".bad",".bak.next"})if(File.Exists(src+suffix))File.Move(src+suffix,Path.Combine(dest,Path.GetFileName(src+suffix)));
                return true;
            }catch(Exception ex){Debug.LogWarning("Character archive failed: "+ex.GetType().Name);return false;}
        }
    }
}
