using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SealUnity
{
    public sealed class DemoBootstrap : MonoBehaviour
    {
        [SerializeField] DemoPalette palette;
        public DemoProgress Progress {get;private set;}=new DemoProgress();
        public RealmCampaign Campaign {get;private set;}=new RealmCampaign();
        public TownErrands Errands {get;private set;}=new TownErrands();
        public RealmCraftHud CraftHud {get;private set;}
        public RealmMainMenu MainMenu {get;private set;}
        public int ActiveSlot {get;private set;}=-1;
        public string ActiveName {get;private set;}
        static int pendingSlot=-1;static bool pendingNew;
        bool loadingSlot, switchingAccount;string capturedAccount;
        RealmCharacterSlotSave deferredSkyCheckpoint;
#if SEAL_SKY_0596_CLOSED_QA
        bool closedQaResumeAttempted;
        Vector3 closedQaFallbackAt;
#endif
        float characterSaveElapsed;
        public bool IdentityScopeValid=>!switchingAccount&&RealmAccountScope.Owns(capturedAccount);
        public bool PrepareAccountSwitch(){
            if(!IdentityScopeValid||!Hero)return false;
            if(Progress.Character!=null&&!SaveCharacter())return false;
            if(Progress.Character==null&&RealmAccountSession.Ready&&!TrySaveEconomy())return false;
            switchingAccount=true;loadingSlot=true;Hero.ClearInput();
            RealmCoopMode.StopForAccountSwitch();
            pendingSlot=-1;pendingNew=false;return true;
        }
        public void CancelAccountSwitch(){switchingAccount=false;loadingSlot=false;}
        public void ReloadAccount(){
            if(!switchingAccount)throw new InvalidOperationException("account not frozen");
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        RealmCreationHud creator;
        readonly Dictionary<string,int> savedEnemyHealth=new Dictionary<string,int>();
        readonly Dictionary<string,long> wildRespawn=new Dictionary<string,long>(StringComparer.Ordinal);
        readonly HashSet<DemoEnemy> restoredActors=new HashSet<DemoEnemy>();
        readonly List<RealmCorpseSlot> pendingCorpses=new List<RealmCorpseSlot>();
        readonly Dictionary<DemoInteractable,DemoArea> corpseAreas=new Dictionary<DemoInteractable,DemoArea>();
        public bool ArchiveSlot(int slot)
        {
            if(!RealmAccountSession.Ready||!IdentityScopeValid||slot==ActiveSlot&&Progress.Character!=null)return false;
            if(!RealmCharacterSlots.Archive(slot))return false;
            if(PlayerPrefs.GetInt(RealmAccountScope.LastSlotPref,-1)==slot)PlayerPrefs.DeleteKey(RealmAccountScope.LastSlotPref);
            return true;
        }
        public bool RequestSlot(int slot,bool create)
        {
            if(!RealmAccountSession.Ready||!IdentityScopeValid||!RealmCharacterSlots.ValidSlot(slot))return false;
            if(create&&RealmCharacterSlots.Exists(slot))return false;
            if(!create&&!RealmCharacterSlots.Exists(slot))return false;
            if(Progress.Character!=null&&slot==ActiveSlot&&!create){MainMenu.Continue();return true;}
            if(Progress.Character!=null&&!SaveCharacter())return false;
            if(create&&Progress.Character==null){BeginNewSlot(slot);return true;}
            pendingSlot=slot;pendingNew=create;Time.timeScale=1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            return true;
        }
        void BeginNewSlot(int slot)
        {
            bool any=false;for(int i=0;i<RealmCharacterSlots.Count;i++)if(RealmCharacterSlots.Exists(i)){any=true;break;}
            if(any){Economy=new RealmEconomy();offlineRemainder=0;economyElapsed=0;}
            ActiveSlot=slot;ActiveName=RealmCharacterSlots.CleanName(null,slot);creator.ResetDraft();MainMenu.Continue();
        }
        public RealmEconomy Economy {get;private set;}
        public RealmTradeHud TradeHud {get;private set;}
        public RealmMarketClient MarketClient {get;private set;}
        [Serializable] sealed class PreviewSave {public long utc;public int offlineRemainder;public RealmEconomySave world;}
        float economyElapsed,saveElapsed;long suspendedUtc;int offlineRemainder;
        void AdvanceIdle(long seconds){long scaled=Math.Min(86400000L,Math.Max(0,seconds))+offlineRemainder;Economy.AdvanceOffline(scaled/1000);offlineRemainder=(int)(scaled%1000);}
        string EconomyFile=>Path.Combine(RealmAccountScope.SaveRoot(Application.persistentDataPath,capturedAccount),"economy-preview.json");
        void LoadEconomy()
        {
            Economy=new RealmEconomy();
            try{
                if(!File.Exists(EconomyFile)||new FileInfo(EconomyFile).Length>2_000_000)return;
                var save=JsonUtility.FromJson<PreviewSave>(File.ReadAllText(EconomyFile));
                if(save?.world==null)return;var restored=RealmEconomy.RestoreState(save.world);
                if(restored!=null){Economy=restored;offlineRemainder=Mathf.Clamp(save.offlineRemainder,0,999);AdvanceIdle(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-save.utc);}
            }catch(Exception){Debug.LogWarning("Local preview economy could not be restored.");}
        }
        void SaveEconomy(){if(RealmAccountSession.Ready)TrySaveEconomy();}
        bool TrySaveEconomy()
        {
            if(Economy==null||!IdentityScopeValid)return false;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(EconomyFile));
                var temp=EconomyFile+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(new PreviewSave{utc=DateTimeOffset.UtcNow.ToUnixTimeSeconds(),world=Economy.ExportState(),offlineRemainder=offlineRemainder}));
                if(File.Exists(EconomyFile))File.Replace(temp,EconomyFile,null);else File.Move(temp,EconomyFile);
                return true;
            }catch(Exception){Debug.LogWarning("Local preview economy save failed; prior copy retained.");return false;}
        }
        void Update()
        {
            if(Economy==null||!IdentityScopeValid||!RealmAccountSession.Ready)return;
#if SEAL_SKY_0596_CLOSED_QA
            TryResumeClosedQaCheckpoint();
#endif
            TickSkyTravel();
#if SEAL_SKY_0596_CLOSED_QA
            RealmSkyClosedQaTrace.Tick(this);
#endif
            economyElapsed+=Time.unscaledDeltaTime;saveElapsed+=Time.unscaledDeltaTime;characterSaveElapsed+=Time.unscaledDeltaTime;
            if(economyElapsed>=1){int minutes=Math.Min(60,(int)economyElapsed);economyElapsed-=minutes;Economy.Advance(minutes);}
            if(saveElapsed>=60){saveElapsed=0;if(ActiveSlot<0||Progress.Character==null)SaveEconomy();}
            if(characterSaveElapsed>=10){characterSaveElapsed=0;if(Progress.Character!=null)SaveCharacter();}
        }
        void SaveAll(){if(Progress.Character!=null)SaveCharacter();else SaveEconomy();}
        void OnApplicationQuit()=>SaveAll();
        void OnApplicationFocus(bool focused){if(!focused&&Progress.Character!=null)SaveCharacter();}
        void OnApplicationPause(bool paused)
        {
            if(Economy==null||!IdentityScopeValid)return;
            if(paused){suspendedUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds();SaveAll();}
            else if(suspendedUtc>0){AdvanceIdle(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-suspendedUtc);suspendedUtc=0;SaveAll();}
        }
        void SpawnMarkets(Kingdom k)
        {
            var root=SceneWorld.Capitals[(int)k].transform;int i=0;
            foreach(var npc in Economy.Npcs){
                if(npc.Home!=k&&npc.Profession!=RealmProfession.Caravan)continue;
                int side=i%2==0?-1:1;float z=-14+(i/2)*5.5f;i++;
                if(k==Kingdom.Earth&&npc.Id=="earth_market"&&RealmRussianArchitecture.TryMarketMerchantStall(root,out var stall,out var face))
                    RealmMarketActor.Build(this,palette,root,k,npc,stall,face,true);
                else if(k==Kingdom.Earth&&RealmEarthCapitalArt.IsExpanded(root)){
                    var home=RealmEarthCapitalLayout.MerchantHome(npc.Id,new RealmEarthCapitalLayout.Point(side*4.30f,z));
                    RealmMarketActor.Build(this,palette,root,k,npc,RealmEarthCapitalArt.At(home));
                }else RealmMarketActor.Build(this,palette,root,k,npc,new Vector3(side*4.30f,0,z));
            }
            if(k==Kingdom.Earth&&RealmEarthCapitalArt.IsExpanded(root)){RealmEarthFishmonger.Build(this,palette,root);RealmEarthNewResidents.Build(this,palette,root);}
            var n=Geometry.Group("Auction house",root,k==Kingdom.Earth&&RealmEarthCapitalArt.IsExpanded(root)?RealmEarthCapitalArt.At(RealmEarthCapitalLayout.Auction):new Vector3(0,0,-19.2f));
            Geometry.MeshObject("Heraldic auction lectern",n.transform,Vector3.zero,Geometry.Lathe("Auction podium",new[]{new Vector2(.68f,0),new Vector2(.45f,.2f),new Vector2(.30f,.9f),new Vector2(.65f,1.14f)},28),palette.imperialGold);
            ImperialFrontier.Crystal(n.transform,new Vector3(0,1.14f,0),.52f,palette);
            DemoInteractable.Bind(n,DemoInteraction.AuctionHouse,RealmMarketClient.HouseNames[(int)k],new Vector3(0,1,0),new Vector3(1.8f,2.1f,1.8f));
        }
        static Dictionary<string,int> RealmReward(Kingdom k)
        {
            if(k==Kingdom.Sky)return new Dictionary<string,int>{{"feathers",4},{"web",2}};
            if(k==Kingdom.Water)return new Dictionary<string,int>{{"scales",4},{"pearl",2}};
            if(k==Kingdom.Underground)return new Dictionary<string,int>{{"iron_ore",5},{"charcoal",2}};
            return new Dictionary<string,int>{{"ash",3},{"leather",2}};
        }
        readonly DemoEnemy[] realmGuardians=new DemoEnemy[4];
        readonly List<DemoEnemy>[] realmDungeonGuards={new List<DemoEnemy>(),new List<DemoEnemy>(),new List<DemoEnemy>(),new List<DemoEnemy>()};
        readonly RealmDungeonLayout[] dungeonLayouts=new RealmDungeonLayout[4];
        public FirstPersonHero Hero {get;private set;}
        public DemoWorld SceneWorld {get;private set;}
        public RealmLivingAtmosphere Atmosphere{get;private set;}
        public DemoHud Hud {get;private set;}
        readonly List<DemoEnemy> enemies=new List<DemoEnemy>();
        DemoEnemy guardian,amberGuardian;
        readonly HashSet<DemoEnemy> frontierEnemies=new HashSet<DemoEnemy>();
        float blessingReady;
        public DemoArea Area {get;private set;}
        public RealmSeamlessWorld Stream{get;private set;}
        public RealmSkyTravelRuntime SkyTravel{get;private set;}
        public bool SkyTravelActive=>SkyTravel&&SkyTravel.Active;
        // External versioned online/native-verified assembler must supply
        // complete gameplay roots, with all persistent interaction identities.
        // No caller exists and SEAL_SKY_0596_STAGED is absent in signed builds.
        public bool TryRegisterSkyTravel(Transform[] roots,Transform routes,RealmSkyTravelLayout layout,bool nativeVerified,bool versionedOnlineWorldMatched)
        {
#if SEAL_SKY_0596_CLOSED_QA
            if(!RealmSkyClosedQaPermit.SessionReady)return false;
#endif
            if(!RealmSkyTravelRuntime.StageCompileEnabled||!IdentityScopeValid||!RealmAccountSession.Ready||loadingSlot||switchingAccount||SkyTravel||SceneWorld==null||RealmSkyTravelLayout.Applies((int)Area)||
                !nativeVerified||!versionedOnlineWorldMatched||!RealmCoopMode.SkyCapabilityReady(this)||!ValidateSkyGameplayRoots(roots))return false;
            var old=new[]{SceneWorld.Capitals[1],SceneWorld.MinorTowns[2],SceneWorld.MinorTowns[3]};
            foreach(var root in old)if(root&&root.activeInHierarchy)return false;
            // Do not discard instantiated legacy corpses; wait until recovered or
            // safely serialized and reloaded before replacing those legacy roots.
            foreach(var pair in corpseAreas)if(pair.Key&&RealmSkyTravelLayout.Applies((int)pair.Value))return false;
            var stage=gameObject.AddComponent<RealmSkyTravelRuntime>();
            if(!stage.TryPrepare(roots,routes,layout,nativeVerified,versionedOnlineWorldMatched)){Destroy(stage);return false;}
            SceneWorld.Capitals[1]=roots[0].gameObject;SceneWorld.MinorTowns[2]=roots[1].gameObject;SceneWorld.MinorTowns[3]=roots[2].gameObject;
            SkyTravel=stage;foreach(var root in old)if(root)Destroy(root);return true;
        }
#if SEAL_SKY_0596_CLOSED_QA
        // Resume only after real synthetic session capability, from an exact
        // revision2 checkpoint loaded into safe legacy fallback. One attempt per
        // slot load; failure leaves the old world and deferred save unchanged.
        void TryResumeClosedQaCheckpoint(){
            if(closedQaResumeAttempted||deferredSkyCheckpoint==null||loadingSlot||switchingAccount||SkyTravel||!Hero||!Hero.Body||
                Hero.Flying||!Hero.Body.isGrounded||Vector3.Distance(Hero.transform.position,closedQaFallbackAt)>.25f||
                !IdentityScopeValid||!RealmSkyClosedQaPermit.SessionReady||!RealmCoopMode.SkyCapabilityReady(this))return;
            var saved=deferredSkyCheckpoint;
            if(!RealmSkyClosedQaPolicy.ExactCheckpoint(ActiveSlot,(int)Area,saved.slot,saved.area,saved.skyLayout,RealmSkyTravelSave.QaVersion,
                RealmSkyTravelSave.Valid(saved.area,saved.skyLayout,saved.skyX,saved.skyY,saved.skyZ),0))return;
            closedQaResumeAttempted=true;
            bool resumed=RealmSkyGameplayAssembler.TryRegister(this,palette,true);
            RealmSkyClosedQaTrace.Event("post-auth-resume-attempt",this,resumed);
            if(!resumed)Message="Закрытый QA: контрольная точка сохранена; новая сцена не активирована.";
        }
        internal bool TryRegisterClosedQaResume(Transform[] roots,Transform routes,RealmSkyTravelLayout layout){
            var saved=deferredSkyCheckpoint;
            if(saved==null||loadingSlot||switchingAccount||SkyTravel||!SceneWorldReadyForQa()||!Hero||!Hero.Body||Hero.Flying||!Hero.Body.isGrounded||
                !IdentityScopeValid||!RealmSkyClosedQaPermit.SessionReady||!RealmCoopMode.SkyCapabilityReady(this)||layout==null||!ValidateSkyGameplayRoots(roots)||
                !RealmSkyClosedQaPolicy.ExactCheckpoint(ActiveSlot,(int)Area,saved.slot,saved.area,saved.skyLayout,RealmSkyTravelSave.Version(layout),
                  RealmSkyTravelSave.Valid(saved.area,saved.skyLayout,saved.skyX,saved.skyY,saved.skyZ),0))return false;
            // Do not migrate corpses in the QA resume transaction. No removal or
            // conversion of existing objects or persisted records is authorized.
            foreach(var pair in corpseAreas)if(pair.Key&&RealmSkyTravelLayout.Applies((int)pair.Value))return false;
            foreach(var bag in pendingCorpses)if(RealmSkyTravelLayout.Applies(bag.area))return false;
            var old=new[]{SceneWorld.Capitals[1],SceneWorld.MinorTowns[2],SceneWorld.MinorTowns[3]};
            if(old[0]==null||old[1]==null||old[2]==null)return false;
            var states=new[]{old[0].activeSelf,old[1].activeSelf,old[2].activeSelf};
            Vector3 oldPosition=Hero.transform.position;float oldYaw=Hero.transform.eulerAngles.y,oldFar=Hero.Eyes.farClipPlane,oldFog=RenderSettings.fogDensity;
            var wanted=new Vector3(saved.skyX,saved.skyY,saved.skyZ);
            var activeStage=gameObject.AddComponent<RealmSkyTravelRuntime>();bool swapped=false,committed=false;
            try{
                if(!activeStage.TryPrepare(roots,routes,layout,RealmSkyClosedQaPermit.Ready,RealmCoopMode.SkyCapabilityReady(this))||!activeStage.Begin((int)Area))return false;
                Physics.SyncTransforms();
                if(!activeStage.TryRestore(Hero.Body,saved.skyLayout,new RealmSkyTravelLayout.Point(saved.skyX,saved.skyY,saved.skyZ),out var safe)||
                    !RealmSkyClosedQaPolicy.ExactCheckpoint(ActiveSlot,(int)Area,saved.slot,saved.area,saved.skyLayout,RealmSkyTravelSave.Version(layout),true,Vector3.Distance(safe,wanted)))return false;
                // Exact native-safe checkpoint verified before replacing any old root.
                // Do not accept TryRestore's arrival fallback as a successful resume.
                swapped=true;foreach(var root in old)root.SetActive(false);
                SceneWorld.Capitals[1]=roots[0].gameObject;SceneWorld.MinorTowns[2]=roots[1].gameObject;SceneWorld.MinorTowns[3]=roots[2].gameObject;
                SkyTravel=activeStage;Hero.Teleport(safe,saved.yaw);
                var actual=ActiveRoot();if(!actual)throw new InvalidOperationException("closed QA active root missing");
                RealmTownActor.BindGuides(actual.transform,this,false);RestoreAreaObjects();
                Hero.Eyes.farClipPlane=360;RenderSettings.fogDensity=.0045f;RefreshSceneLights();
                SceneWorld.SetTactical(Hero.Tactical);
                Atmosphere.Exit();Atmosphere.Enter(this,palette,actual.transform,true,false);
                Physics.SyncTransforms();committed=true;
            }catch(Exception e){Debug.LogWarning("Closed QA exact resume rejected: "+e.GetType().Name);}
            finally{
                if(!committed){
                    if(swapped){
                        SceneWorld.Capitals[1]=old[0];SceneWorld.MinorTowns[2]=old[1];SceneWorld.MinorTowns[3]=old[2];SkyTravel=null;
                        for(int i=0;i<old.Length;i++)old[i].SetActive(states[i]);
                        Hero.Teleport(oldPosition,oldYaw);Hero.Eyes.farClipPlane=oldFar;RenderSettings.fogDensity=oldFog;
                        try{Atmosphere.Exit();var previous=ActiveRoot();if(previous)Atmosphere.Enter(this,palette,previous.transform,true,false);RefreshSceneLights();SceneWorld.SetTactical(Hero.Tactical);}catch{}
                    }
                    activeStage.End();Destroy(activeStage);
                }
            }
            if(!committed)return false;
            foreach(var root in old)Destroy(root);
            RealmSkyClosedQaTrace.Event("post-auth-exact-checkpoint",this,true,wanted);
            bool persisted=SaveCharacter();if(persisted)deferredSkyCheckpoint=null;
            RealmSkyClosedQaTrace.Event("post-auth-resume-save",this,persisted,wanted);
            Message=persisted?"Закрытый QA: точная контрольная точка восстановлена.":"Закрытый QA: сцена восстановлена; предыдущий файл сохранения сохранён.";
            return true;
        }
        bool SceneWorldReadyForQa()=>SceneWorld!=null&&Economy!=null&&palette&&Atmosphere;
#endif
        bool ValidateSkyGameplayRoots(Transform[] roots)
        {
            if(roots==null||roots.Length!=3||Economy==null)return false;
            foreach(var root in roots)if(!root)return false;
            var capital=roots[0].GetComponentsInChildren<DemoInteractable>(true);
            bool Any(Func<DemoInteractable,bool> test){foreach(var item in capital)if(item&&test(item))return true;return false;}
            if(!Any(i=>i.action==DemoInteraction.Recruit&&i.targetRealm==Kingdom.Sky)||!Any(i=>i.action==DemoInteraction.Temple)||
                !Any(i=>i.action==DemoInteraction.ToRealmDungeon&&i.targetRealm==Kingdom.Sky)||!Any(i=>i.action==DemoInteraction.ToRegion&&i.regionIndex==2)||
                !Any(i=>i.action==DemoInteraction.ToRegion&&i.regionIndex==0)||!Any(i=>i.action==DemoInteraction.ToTown)||!Any(i=>i.action==DemoInteraction.AuctionHouse))return false;
            for(int w=1;w<=3;w++){int q=w;if(!Any(i=>i.action==DemoInteraction.WingMerchant&&(int)i.offeredWing==q))return false;}
            foreach(var npc in Economy.Npcs)if(npc.Home==Kingdom.Sky||npc.Profession==RealmProfession.Caravan)
                if(!Any(i=>i.action==DemoInteraction.Craftsman&&i.npcId==npc.Id))return false;
            for(int n=0;n<3;n++)if(n!=1){int q=n;if(!Any(i=>i.action==DemoInteraction.ToCapital&&(int)i.targetRealm==q))return false;}
            if(!Any(i=>i.action==DemoInteraction.ToCapital&&i.targetRealm==Kingdom.Underground))return false;
            for(int town=2;town<=3;town++){
                int townId=town;var list=roots[town-1].GetComponentsInChildren<DemoInteractable>(true);
                bool TownAny(Func<DemoInteractable,bool> test){foreach(var item in list)if(item&&test(item))return true;return false;}
                for(int n=0;n<RealmTowns.Population(town);n++){int q=n;int count=0;foreach(var item in list)if(item&&item.action==DemoInteraction.TownErrand&&item.townIndex==townId&&item.npcIndex==q)count++;if(count!=1)return false;}
                int cityArea=(int)DemoArea.SaltFord+town;string[] resources={"feathers","herbs","web","wood","crystal","grain"};
                for(int r=0;r<resources.Length;r++){string id=cityArea+"-"+r+"-"+resources[r];if(PlayerCrafting.Gathering.ContainsKey(resources[r])&&RealmEconomy.Catalog.ContainsKey(resources[r])&&!TownAny(i=>i.action==DemoInteraction.Resource&&i.resourceId==id))return false;}
                if(!TownAny(i=>i.action==DemoInteraction.ToRegion&&i.regionIndex==2)||!TownAny(i=>i.action==DemoInteraction.ToMinorTown&&i.townIndex==(townId^1))||
                    !TownAny(i=>i.action==DemoInteraction.ToCapital&&i.targetRealm==Kingdom.Sky))return false;
                if(!Any(i=>i.action==DemoInteraction.ToMinorTown&&i.townIndex==townId))return false;
            }
            return true;
        }
        void TickSkyTravel()
        {
            if(!IdentityScopeValid||loadingSlot||switchingAccount||!SkyTravelActive||!Hero)return;
            int next=SkyTravel.Tick(Hero.Body,Hero.transform.position);if(next==(int)Area)return;
            Area=(DemoArea)next; // No Enter, transform reset or teleport across bridge.
            var root=ActiveRoot();if(root)RealmTownActor.BindGuides(root.transform,this,false);
            RestoreAreaObjects();RestoreCorpses();Message="Мост семи небес · "+AreaName;SaveCharacter();
        }
        public void RecoverSkyFall()
        {
            if(!IdentityScopeValid||loadingSlot||switchingAccount)return;
            if(!SkyTravelActive){ResetLocation();return;}
            if(SkyTravel.TryRecovery(Hero.Body,out var safe)){
                Message="Падение: страховочный ветер вернул к безопасной площадке.";Hero.Teleport(safe,Hero.transform.eulerAngles.y);
#if SEAL_SKY_0596_CLOSED_QA
                RealmSkyClosedQaTrace.Event("actual-fall-recovery",this,true,safe);
#endif
            }else {
                Message="Нет свободной безопасной площадки. Обновление не прошло проверку.";
#if SEAL_SKY_0596_CLOSED_QA
                RealmSkyClosedQaTrace.Event("actual-fall-recovery",this,false);
#endif
            }
        }
        public bool IsEarthWildland=>Area==DemoArea.EarthWildlands;
        public bool InRuins=>Area==DemoArea.Ruins;
        public bool InCombatZone=>Area==DemoArea.Ruins||Area==DemoArea.Forest||Area==DemoArea.Vault||IsRealmDungeon||IsOuter||IsEarthWildland;
        public bool IsCapital=>(int)Area>=(int)DemoArea.EarthCapital&&(int)Area<=(int)DemoArea.UndergroundCapital;
        public bool IsRegion=>(int)Area>=(int)DemoArea.Crossroads&&(int)Area<=(int)DemoArea.RootMines;
        public bool IsOuter=>IsRegion&&Area!=DemoArea.Crossroads;
        public bool IsRealmDungeon=>(int)Area>=(int)DemoArea.EarthDungeon&&(int)Area<=(int)DemoArea.UndergroundDungeon;
        public bool IsMinorTown=>(int)Area>=(int)DemoArea.SaltFord&&(int)Area<=(int)DemoArea.HammerGarrison;
        public int CurrentTown=>IsMinorTown?(int)Area-(int)DemoArea.SaltFord:-1;
        public Kingdom LocalRealm=>IsEarthWildland?Kingdom.Earth:IsMinorTown?RealmTowns.Realm(CurrentTown):IsCapital?(Kingdom)((int)Area-(int)DemoArea.EarthCapital):IsRealmDungeon?(Kingdom)((int)Area-(int)DemoArea.EarthDungeon):IsOuter?(Kingdom)((int)Area-(int)DemoArea.AshSteppe):(Progress.Character?.Origin??Kingdom.Earth);
        public float ZoneOffset=>SkyTravel&&SkyTravel.Prepared&&RealmSkyTravelLayout.Applies((int)Area)?SkyTravel.Layout.OriginX((int)Area):Area==DemoArea.EarthCapital?RealmEarthCapitalLayout.WorldOriginX:IsEarthWildland?RealmOpenWorldLayout.OriginX:IsMinorTown?1700+CurrentTown*100:IsCapital?400+(int)LocalRealm*100:IsRegion?800+((int)Area-(int)DemoArea.Crossroads)*100:IsRealmDungeon?1300+(int)LocalRealm*100:Area==DemoArea.Ruins?100:Area==DemoArea.Forest?200:Area==DemoArea.Vault?300:0;
        public bool InWater=>Area==DemoArea.WaterCapital||Area==DemoArea.CoralCathedrals||Area==DemoArea.WaterDungeon||(IsMinorTown&&LocalRealm==Kingdom.Water);
        public bool CanFlyHere=>IsEarthWildland||Area==DemoArea.Town||Area==DemoArea.Forest||Area==DemoArea.EarthCapital||Area==DemoArea.SkyCapital||Area==DemoArea.SkyFragments||Area==DemoArea.Crossroads||Area==DemoArea.AshSteppe||(IsMinorTown&&(LocalRealm==Kingdom.Earth||LocalRealm==Kingdom.Sky));
        public bool CreationOpen=>Progress.Character==null;
        public void CreateCharacter(RealmCharacter c,string name=null)
        {
            if(!RealmAccountSession.Ready||!IdentityScopeValid||!RealmCharacterSlots.ValidSlot(ActiveSlot)||RealmCharacterSlots.Exists(ActiveSlot)||!Progress.Choose(c))return;ActiveName=RealmCharacterSlots.CleanName(name,ActiveSlot);Progress.Enlist(c.Origin);Hero.ApplyCharacter(c);
            Enter(CapitalArea(c.Origin));Message="Добро пожаловать в "+RealmRules.Capital(c.Origin)+". Получи тайный приказ у "+RealmLore.Recruiter(c.Origin)+".";
            if(!SaveCharacter())Message="Герой создан, но запись не удалась. Не закрывай игру; сохранение будет повторено.";
        }
        static DemoArea CapitalArea(Kingdom k)=>(DemoArea)((int)DemoArea.EarthCapital+(int)k);
        static DemoArea RegionArea(int i)=>(DemoArea)((int)DemoArea.Crossroads+i);
        static DemoArea DungeonArea(Kingdom k)=>(DemoArea)((int)DemoArea.EarthDungeon+(int)k);
        static DemoArea MinorArea(int i)=>(DemoArea)((int)DemoArea.SaltFord+i);
        void SpawnResources(Transform root,int zone,Kingdom kingdom)
        {
            string[][] materials={
                new[]{"wood","herbs","grain","stone","leather","ash"},
                new[]{"feathers","herbs","web","wood","crystal","grain"},
                new[]{"pearl","scales","salt","sand","herbs","wood"},
                new[]{"iron_ore","stone","charcoal","crystal","resin","ash"}
            };
            var list=materials[(int)kingdom];
            for(int i=0;i<list.Length;i++){
                string mat=list[i];if(!PlayerCrafting.Gathering.ContainsKey(mat)||!RealmEconomy.Catalog.ContainsKey(mat))continue;
                RealmResourceNode.Build(this,palette,root,new Vector3(i%2==0?-4.1f:4.1f,0,-12+(i/2)*10),zone+"-"+i+"-"+mat,mat);
            }
        }
        GameObject ActiveRoot()
        {
            if(IsEarthWildland)return Stream?.Root;
            if(IsMinorTown)return SceneWorld.MinorTowns[CurrentTown];
            if(IsCapital)return SceneWorld.Capitals[(int)LocalRealm];
            if(IsRegion)return SceneWorld.Regions[(int)Area-(int)DemoArea.Crossroads];
            if(IsRealmDungeon)return SceneWorld.RealmDungeons[(int)LocalRealm];
            return Area==DemoArea.Ruins?SceneWorld.Ruins:Area==DemoArea.Vault?SceneWorld.Vault:Area==DemoArea.Forest?SceneWorld.Forest:SceneWorld.Town;
        }
        readonly Dictionary<DemoInteractable,Dictionary<string,int>> corpses=new Dictionary<DemoInteractable,Dictionary<string,int>>();
        void HandleDeath()
        {
            int lost=Progress.ApplyDeath();
            var root=ActiveRoot();var bag=Progress.DropCorpse();
            if(root&&bag.Count>0){
                var pos=Hero.transform.position;pos.y=.12f;
                if(SkyTravelActive){if(!SkyTravel.TryRecovery(Hero.Body,out pos)){var q=SkyTravel.Layout.Arrival((int)Area);pos=new Vector3(q.X,q.Y,q.Z);}}
                if(Area==DemoArea.Forest)pos.y=ImperialFrontier.Height(pos.x-200,pos.z)+.12f;
                if(IsEarthWildland)pos.y=Stream.FloorAt(pos.x,pos.z)+.12f;
                if(Area==DemoArea.EarthCapital)pos.y=RealmEarthCapitalLayout.Floor(pos.x-ZoneOffset,pos.z)+.12f;
                var corpse=Geometry.Group("Satchel of the fallen hero",root.transform,root.transform.InverseTransformPoint(pos));
                Geometry.Ball("Fallen adventurer's satchel",corpse.transform,new Vector3(0,.15f,0),new Vector3(.65f,.30f,.44f),palette.leather);
                var marker=DemoInteractable.Bind(corpse,DemoInteraction.Corpse,"Вернуть снаряжение с места гибели",new Vector3(0,.45f,0),new Vector3(1.6f,1.3f,1.6f));corpses[marker]=bag;corpseAreas[marker]=Area;
            }
            Progress.Restore();Enter(Progress.Enlisted?CapitalArea(Progress.Character.Origin):DemoArea.Crossroads);
            if(Area==DemoArea.EarthCapital){var q=RealmEarthCapitalLayout.Revive;Hero.Teleport(new Vector3(ZoneOffset+q.X,.12f,q.Z),0);}
            else if(IsCapital&&!SkyTravelActive)Hero.Teleport(new Vector3(ZoneOffset,.12f,-22.3f),0);
            Message="Возрождение в храме · потеряно опыта "+lost+". Вернись за вещами.";SaveCharacter();
        }
        void PrepareArea(DemoArea area)
        {
            if((int)area>=(int)DemoArea.SaltFord&&(int)area<=(int)DemoArea.HammerGarrison){
                int town=(int)area-(int)DemoArea.SaltFord;bool first=!SceneWorld.MinorTowns[town];
                SceneWorld.EnsureMinorTown(town);if(first){SpawnResources(SceneWorld.MinorTowns[town].transform,(int)area,RealmTowns.Realm(town));RealmEarthNewResidents.BuildMinor(this,palette,SceneWorld.MinorTowns[town].transform,town);}return;
            }
            if((int)area>=(int)DemoArea.EarthCapital&&(int)area<=(int)DemoArea.UndergroundCapital){
                var realm=(Kingdom)((int)area-(int)DemoArea.EarthCapital);bool first=!SceneWorld.Capitals[(int)realm];
                SceneWorld.EnsureCapital(realm);if(first)SpawnMarkets(realm);return;
            }
            if((int)area>=(int)DemoArea.Crossroads&&(int)area<=(int)DemoArea.RootMines){
                int i=(int)area-(int)DemoArea.Crossroads;
                bool first=!SceneWorld.Regions[i];SceneWorld.EnsureRegion(i);
                if(first&&i>0){
                    var realm=(Kingdom)(i-1);var root=SceneWorld.Regions[i].transform;SpawnResources(root,(int)area,realm);
                    RealmTownActor.AddRoadWorkers(root,this,palette,realm);
                    enemies.Add(DemoEnemy.Create(this,palette,root,new Vector3(-2,0,-1),false,species:realm==Kingdom.Earth?"wolf":realm==Kingdom.Sky?"dragon":null));
                    enemies.Add(DemoEnemy.Create(this,palette,root,new Vector3(2,0,9),false,species:realm==Kingdom.Earth?"ram":null));
                }
            }
            if((int)area>=(int)DemoArea.EarthDungeon&&(int)area<=(int)DemoArea.UndergroundDungeon){
                int i=(int)area-(int)DemoArea.EarthDungeon;var realm=(Kingdom)i;SceneWorld.EnsureRealmDungeon(realm);
                if(!realmGuardians[i]){
                    var root=SceneWorld.RealmDungeons[i].transform;
                    var layout=dungeonLayouts[i]=new RealmDungeonLayout(realm);
                    string model=realm==Kingdom.Earth?"sentinel":realm==Kingdom.Sky?"moon":realm==Kingdom.Water?"tide":"ember";
                    foreach(var plan in layout.Guards){
                        var e=DemoEnemy.Create(this,palette,root,plan.Position,false,species:model);
                        if(plan.LegacyIdPosition.HasValue)e.PreserveDungeonSavePosition(plan.LegacyIdPosition.Value);
                        e.ConfigureDungeonGuard(DungeonGuardTitle(realm,plan.Elite,plan.Ordinal),plan.Elite);
                        realmDungeonGuards[i].Add(e);enemies.Add(e);
                    }
                    realmGuardians[i]=DemoEnemy.Create(this,palette,root,RealmDungeonLayout.Boss,true,false,realm);
                    realmGuardians[i].PreserveDungeonSavePosition(RealmDungeonLayout.BossLegacyId);
                    enemies.Add(realmGuardians[i]);
                }
            }
        }
        // Streaming preloads nearby authored locations without changing hero,
        // campaign, position, clock, or the currently selected logical area.
        public GameObject StreamedSite(DemoArea area,bool enable){
            if(!RealmOpenWorldLayout.Supports(area)||area==DemoArea.EarthWildlands)return null;
            if(enable)PrepareArea(area);
            GameObject zone=area==DemoArea.AshSteppe?SceneWorld.Regions[1]:SceneWorld.MinorTowns[area==DemoArea.SaltFord?0:1];
            if(zone&&zone.activeSelf!=enable)zone.SetActive(enable);
            if(zone&&enable){if(area!=DemoArea.AshSteppe)RealmTownActor.BindGuides(zone.transform,this,false);RestoreEnemies();}
            return zone;
        }
        public void RegisterWildEnemy(DemoEnemy enemy){
            if(enemy&&!enemies.Contains(enemy)){enemies.Add(enemy);RestoreEnemies();}
        }
        public void CheckWildRespawn(DemoEnemy enemy){
            if(!enemy||!enemy.Dead||!Stream||!Stream.IsWildAnimal(enemy)||!wildRespawn.TryGetValue(enemy.SaveId,out long ready)||Economy.GameMinutes<ready)return;
            if(Vector3.Distance(Hero.transform.position,enemy.HomePosition)<28)return;
            wildRespawn.Remove(enemy.SaveId);enemy.RespawnAtHome();SaveCharacter();
        }
        public void StreamedVisit(DemoArea area){
            if(Stream==null||!Stream.Active||!Progress.Enlisted||!RealmOpenWorldLayout.Supports(area)||Area==area)return;
            Area=area;if(area!=DemoArea.EarthWildlands)StreamedSite(area,true);
            RestoreAreaObjects();RestoreCorpses();Message=AreaName;SaveCharacter();
        }
        static string DungeonGuardTitle(Kingdom k,bool elite,int ordinal)
        {
            if(k==Kingdom.Earth)return elite?"Гвардеец Регента":ordinal%2==0?"Проклятый часовой":"Страж забытой канцелярии";
            if(k==Kingdom.Sky)return elite?"Крылатый караульный":ordinal%2==0?"Небесный страж":"Слуга Звонаря";
            if(k==Kingdom.Water)return elite?"Сенатский глубинник":ordinal%2==0?"Утопленный часовой":"Страж жемчужной печати";
            return elite?"Тяжёлый страж Литейни":ordinal%2==0?"Проклятый литейщик":"Рудный караульный";
        }
        public Vector3 DungeonWaypoint(Vector3 from,Vector3 target){
            if(!IsRealmDungeon||dungeonLayouts[(int)LocalRealm]==null)return target;
            var offset=new Vector3(ZoneOffset,0,0);
            return dungeonLayouts[(int)LocalRealm].PursuitWaypoint(from-offset,target-offset)+offset;
        }
        public int DungeonGuardsRemaining(Kingdom k)
        {
            int remaining=0;foreach(var guard in realmDungeonGuards[(int)k])if(guard&&!guard.Dead)remaining++;
            return remaining;
        }
        bool DungeonGateReady(Kingdom k)=>RealmDungeonLayout.GateReady(realmGuardians[(int)k]!=null,DungeonGuardsRemaining(k));
        string DungeonObjective(Kingdom k)
        {
            if(Campaign.HasFragment(k))return "Фрагмент найден · вернись к выходу";
            int remaining=DungeonGuardsRemaining(k);
            if(remaining>0)return "Лабиринт · осталось стражей: "+remaining+" / "+realmDungeonGuards[(int)k].Count;
            return realmGuardians[(int)k]&&realmGuardians[(int)k].Dead?"Забери северный фрагмент":"Врата открыты · одолей "+RealmLore.Boss(k);
        }
        void SyncDungeonGate(Kingdom k)
        {
            int i=(int)k;bool open=DungeonGateReady(k);var gate=SceneWorld.RealmDungeonGates[i];
            if(gate&&gate.activeSelf==open){gate.SetActive(!open);if(Hud)Hud.InvalidateMap();}
            var boss=realmGuardians[i];if(boss&&boss.gameObject.activeSelf!=open)boss.gameObject.SetActive(open);
        }
        public string AreaName=>IsEarthWildland?"Земные просторы":IsMinorTown?RealmTowns.Names[CurrentTown]:IsCapital?RealmRules.Capital(LocalRealm):IsRegion?RealmLore.Region((int)Area-(int)DemoArea.Crossroads):IsRealmDungeon?RealmLore.Dungeon(LocalRealm):Area==DemoArea.Ruins?"Лунные руины":Area==DemoArea.Forest?"Берёзовая слобода":Area==DemoArea.Vault?"Янтарная обитель":"Речная Гавань";
        public string QuestText=>IsEarthWildland?RoadCaption():IsMinorTown?"Местные жители · репутация "+Errands.Reputation(CurrentTown):Area==DemoArea.Crossroads?"Присяга: "+RealmLore.Recruiter(Progress.Character?.Origin??Kingdom.Earth):
            IsRealmDungeon?DungeonObjective(LocalRealm):IsCapital?Campaign.Quest(LocalRealm):
            IsOuter?RealmLore.FieldMission(LocalRealm)+(Campaign.HasEvidence(LocalRealm)?" · выполнено":""):Progress.Completed?Progress.FrontierQuest:Progress.Quest;
        string RoadCaption(){
            if(!Hero)return "Имперские дороги";
            var p=Hero.transform.position;var site=RealmOpenWorldLayout.Nearest(p.x,p.z);
            return Progress.HuntActive?"Охота: "+Progress.HuntKills+"/"+DemoProgress.HuntGoal+" · "+site.Name:site.Name+" · "+Mathf.RoundToInt(site.Distance(p.x,p.z))+" м";
        }
        public string Message {get;private set;}="Добро пожаловать в Речную Гавань.";
        public string QualityName => quality==0?"Экономный":quality==1?"Сбалансированный":"Высокий";
        int quality=2;
        Volume volume;
        void Awake()
        {
            capturedAccount=RealmAccountScope.Active;
            if(!palette)palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            if(!palette){Debug.LogError("Seal of Depths: run Seal of Depths > Create demo in the Unity Editor.");enabled=false;return;}
            LoadEconomy();SceneWorld=new DemoWorld(palette);SceneWorld.Build(transform);
            Hero=FirstPersonHero.Create(this,palette);
            var vol=gameObject.AddComponent<Volume>();vol.isGlobal=true;vol.priority=1;
            vol.sharedProfile=Resources.Load<VolumeProfile>("Generated/DemoVolume");volume=vol;
            Hud=gameObject.AddComponent<DemoHud>();Hud.Game=this;MarketClient=gameObject.AddComponent<RealmMarketClient>();TradeHud=gameObject.AddComponent<RealmTradeHud>();TradeHud.Game=this;TradeHud.Client=MarketClient;CraftHud=gameObject.AddComponent<RealmCraftHud>();CraftHud.Game=this;creator=gameObject.AddComponent<RealmCreationHud>();creator.Game=this;
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(-2.6f,0,-1.7f),false));
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(3.0f,0,3.8f),false));
            guardian=DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(0,0,6.1f),true);enemies.Add(guardian);
            foreach(var pos in new[]{new Vector3(-2,0,1.8f),new Vector3(3,0,9.5f)}){
                var scout=DemoEnemy.Create(this,palette,SceneWorld.Forest.transform,pos,false,species:"wolf");frontierEnemies.Add(scout);enemies.Add(scout);
            }
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(-2,0,-10),false));
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(2,0,0),false));
            amberGuardian=DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(0,0,10.6f),true,true);enemies.Add(amberGuardian);
            Enter(DemoArea.Crossroads);
            ApplyQuality(PlayerPrefs.GetInt("seal_graphic_quality",2));MainMenu=gameObject.AddComponent<RealmMainMenu>();MainMenu.Game=this;MainMenu.Show();
            if(RealmCharacterSlots.ValidSlot(pendingSlot)){
                int slot=pendingSlot;bool create=pendingNew;pendingSlot=-1;pendingNew=false;
                if(create&&!RealmCharacterSlots.Exists(slot))BeginNewSlot(slot);
                else if(!create&&TryLoadSlot(slot))MainMenu.Continue();
                else MainMenu.ShowSlots("Сохранение не читается. Предыдущая копия не удалена.");
            }
        }
        public void Interact(DemoInteractable item)
        {
            if(CreationOpen||!item||!Hero||Vector3.Distance(Hero.AimOrigin,item.transform.position)>4.4f)return;
            switch(item.action)
            {
                case DemoInteraction.Guide:
                    if(Area!=DemoArea.Town)return;
                    if(Progress.DeliverAmber())Message="Арина: янтарная реликвия возвращена. Слава твоему подвигу!";
                    else if(Progress.Complete())Message="Арина: печать возвращена! Получено 30 монет.";
                    else if(Progress.Accept())Message="Арина: за мостом древние руины. Найди печать в реликварии.";
                    else Message=Progress.Completed?"Арина: исследуй Берёзовую слободу. За южной аркой новый путь.":"Арина: ищи реликварий в конце руин.";
                    break;
                case DemoInteraction.ToRuins:
                    if(Area!=DemoArea.Town)return;
                    if(!Progress.Accepted){Message="Поговори сначала с Ариной в гавани.";return;}
                    Enter(DemoArea.Ruins);Message="Руины Лунного камня. Ищи реликварий.";break;
                case DemoInteraction.Chest:
                    if(!InRuins)return;
                    if(guardian&&!guardian.Dead){Message="Печать защищена стражем. Победи его.";return;}
                    if(Progress.OpenChest()){item.OpenLid();Message="Найдена древняя печать и 25 монет.";}
                    else Message=Progress.SealFound?"Реликварий уже пуст.":"Сначала возьми поручение.";
                    break;
                case DemoInteraction.Corpse:
                    if(corpses.TryGetValue(item,out var bag)&&Progress.GrantMaterials(bag)){corpses.Remove(item);corpseAreas.Remove(item);Destroy(item.gameObject);Message="Вещи возвращены."; }else Message="Рюкзак переполнен.";
                    break;
                case DemoInteraction.HuntingBoard:
                    if(LocalRealm!=Kingdom.Earth||!IsCapital&&!IsMinorTown||!Progress.Enlisted)return;
                    // Opening the physical board is read-only. The player
                    // explicitly accepts or claims the current real order.
                    TradeHud.ShowHuntBoard(item);return;
                case DemoInteraction.Statue:
                    // Read-only: never award or heal, never save or change a
                    // gate. Keep a readable inscription in the dialogue journal.
                    if(SceneWorld==null||!item.gameObject.activeInHierarchy||!RealmStatueLore.InArea(item.statueKind,Area))return;
                    var statueRoot=Area==DemoArea.Town?SceneWorld.Town:SceneWorld.Ruins;
                    if(!statueRoot||!item.transform.IsChildOf(statueRoot.transform)||!ClearSight(Hero.AimOrigin,item.InteractionPoint,Hero.transform,item.transform))return;
                    var inscription=RealmStatueLore.Read(item.statueKind,Area,Progress.Accepted,Progress.SealFound,Progress.Completed,guardian&&guardian.Dead);
                    if(!string.IsNullOrEmpty(inscription)){Message=inscription;if(Hud)Hud.RecordDialogue(Message);}
                    return;
                case DemoInteraction.Temple:
                    Progress.Restore();Hero.RefillAir();Message="Храм восстановил силы.";break;
                case DemoInteraction.SenateChoice:
                    if(Area!=DemoArea.EarthCapital)return;
                    if(Campaign.ChooseParty(item.senateParty))Message="Ты принял сторону в деле Сената. Новый политический путь начат.";
                    else Message=Campaign.SealComplete?"Сторона уже выбрана.":"Сначала собери четыре законных фрагмента Печати.";
                    break;
                case DemoInteraction.Resource:
                    var node=Progress.Crafting.GetNode(item.resourceId);
                    if(Progress.Crafting.TryGather(item.resourceId,Economy.GameMinutes,Progress.Inventory,out int gathered)){Message="Добыто: "+RealmEconomy.Catalog[item.materialId].Name+" ×"+gathered;}
                    else Message=node!=null&&node.ReadyAt>Economy.GameMinutes?"Ресурс ещё восстанавливается.":node!=null&&node.Rule.Tool!=CraftTool.None?"Инструмент: "+RealmCraftHud.ToolName(node.Rule.Tool):"Нет свободного места.";
                    break;
                case DemoInteraction.ToMinorTown:
                    if(item.townIndex<0||item.townIndex>=8||!Progress.Enlisted||(!IsOuter&&!IsMinorTown&&!(SkyTravelActive&&IsCapital&&ActiveRoot()&&item.transform.IsChildOf(ActiveRoot().transform)))||RealmTowns.Realm(item.townIndex)!=LocalRealm)return;
                    Economy.Advance(RealmTowns.TravelMinutes(item.townIndex));Enter(MinorArea(item.townIndex));Message="Дорожный переход · "+AreaName+" · "+RealmTowns.TravelMinutes(item.townIndex)+" игровых мин.";break;
                case DemoInteraction.TownErrand:
                    if(!IsMinorTown||CurrentTown!=item.townIndex)return;
                    var resident=RealmTowns.Resident(item.townIndex,item.npcIndex);int state=Errands.Talk(item.townIndex,item.npcIndex,Progress.Inventory);
                    if(state==2){Progress.Reward(25,resident.Reward);Campaign.AdjustReputation(LocalRealm,2);if(item.npcIndex==0)Campaign.AdjustReputation((Kingdom)(((int)LocalRealm+2)%4),-1);Message=resident.Name+": благодарю. Награда "+resident.Reward+" марок.";}
                    else if(state==4)Message=resident.Name+": доброе дело не забудется.";
                    else Message=resident.Name+": "+resident.Story+" Принеси "+RealmEconomy.Catalog[resident.Material].Name+" ×"+resident.Amount+".";
                    break;
                case DemoInteraction.CitizenTalk:
                    if(SkyTravelActive&&ActiveRoot()&&item.transform.IsChildOf(ActiveRoot().transform)&&RealmSkyNpcR2.ById(item.npcId,out var skyResident)&&skyResident.City==0&&skyResident.Slot>=5){Message=skyResident.Japanese+": Добро пожаловать в Белогорье.";break;}
                    if(!RealmEarthNewResidents.KnownInArea(item.npcId,Area)||!RealmEarthNewResidents.Describe(item.npcId,out var citizenName,out var greeting))return;
                    Message=citizenName+": "+greeting;break;
                case DemoInteraction.Craftsman:
                    if(!IsCapital)return;
                    var npc=Economy.GetNpc(item.npcId);if(npc==null||npc.Travelling||npc.Location!=LocalRealm){Message="Торговец в пути.";return;}
                    Message=npc.Name+": "+(npc.SupplyMinutes>0?npc.SupplyStatus:"Добро пожаловать! "+(npc.Stock.Count==0?"Товары закончились, но могу рассказать о ремесле.":"Посмотри мои припасы и мастерскую."))+" "+npc.LastEvent;
                    TradeHud.ShowLocal(npc.Id);break;
                case DemoInteraction.AuctionHouse:
                    if(IsCapital){MarketClient.SelectHouse((int)LocalRealm);TradeHud.ShowOnline();}break;
                case DemoInteraction.Recruit:
                    if(!IsCapital&&Area!=DemoArea.Crossroads)return;
                    if(Area==DemoArea.Crossroads){
                        if(item.targetRealm!=Progress.Character.Origin){Message=RealmLore.Recruiter(item.targetRealm)+": ты уже выбрал другое царство. Ищи своего посланца.";return;}
                        if(Progress.Enlist(item.targetRealm))Message="Присяга принята. 15 монет на дорогу.";
                        Enter(CapitalArea(item.targetRealm));Message=RealmLore.Recruiter(item.targetRealm)+": это твоя столица. Получи первый приказ у управы.";break;
                    }
                    if(!Progress.Enlisted){Message="Сначала прими присягу на Перекрёстке.";return;}
                    if(Campaign.Accept(item.targetRealm,Progress.Enlisted)){
                        Progress.Reward(30,20);Message=RealmLore.Recruiter(item.targetRealm)+": "+RealmLore.Briefing(item.targetRealm);
                    }else Message=Campaign.HasFragment(item.targetRealm)?"Фрагмент у тебя. Печать "+Campaign.Parts+"/4.":RealmLore.Briefing(item.targetRealm);
                    break;
                case DemoInteraction.ToCapital:
                    bool capitalChild=Area==DemoArea.EarthCapital&&ActiveRoot()&&item.transform.IsChildOf(ActiveRoot().transform);
                    bool provinceChild=IsEarthWildland&&Stream&&Stream.Root&&item.transform.IsChildOf(Stream.Root.transform);
                    bool skyPortal=SkyTravelActive&&ActiveRoot()&&item.transform.IsChildOf(ActiveRoot().transform);
                    if(Area!=DemoArea.Town&&!IsRegion&&!IsRealmDungeon&&!skyPortal&&!RealmEarthCapitalLayout.CapitalPortalAllowed(Area,item.targetRealm==Kingdom.Earth,capitalChild,provinceChild))return;
                    if(!Progress.Enlisted){Message="Нельзя покинуть заставу без первого приказа.";return;}
                    Enter(CapitalArea(item.targetRealm));Message="Добро пожаловать в "+RealmRules.Capital(item.targetRealm);break;
                case DemoInteraction.ToEarthProvince:
                    if(!RealmEarthCapitalLayout.ProvinceExitAllowed(Area,Progress.Enlisted,Area==DemoArea.EarthCapital&&ActiveRoot()&&item.transform.IsChildOf(ActiveRoot().transform)))return;
                    Enter(DemoArea.EarthWildlands);
                    var arrival=RealmEarthCapitalLayout.ProvinceArrival;
                    var provinceAt=new Vector3(arrival.X,RealmOpenWorldLayout.Height(arrival.X,arrival.Z)+.16f,arrival.Z);
                    Stream.SyncAt(provinceAt,true);Hero.Teleport(provinceAt,0);Message=AreaName;break;
                case DemoInteraction.ToRegion:
                    if((!IsCapital&&!IsMinorTown)||!Progress.Enlisted||item.regionIndex<0||item.regionIndex>4)return;
                    Enter(RegionArea(item.regionIndex));Message=AreaName;break;
                case DemoInteraction.ToRealmDungeon:
                    if(!IsCapital||LocalRealm!=item.targetRealm)return;
                    if(!Campaign.Briefed(item.targetRealm)){Message="Сначала получи приказ у "+RealmLore.Recruiter(item.targetRealm);return;}
                    Enter(DungeonArea(item.targetRealm));Message=RealmLore.Dungeon(item.targetRealm)+" · "+DungeonObjective(item.targetRealm);break;
                case DemoInteraction.RealmRelic:
                    if(!IsRealmDungeon||LocalRealm!=item.targetRealm)return;
                    var boss=realmGuardians[(int)item.targetRealm];
                    if(!DungeonGateReady(item.targetRealm)){Message="Сначала одолей всех стражей лабиринта: "+DungeonGuardsRemaining(item.targetRealm);return;}
                    if(!Campaign.Recover(item.targetRealm,boss&&boss.Dead)){Message=boss&&boss.Dead?"Фрагмент уже взят.":"Печать охраняет "+RealmLore.Boss(item.targetRealm);return;}
                    if(item.loot)item.loot.SetActive(false);Progress.Reward(125,75);Progress.GrantMaterials(RealmReward(item.targetRealm));
                    Message=Campaign.SealComplete?"Дело №1: Печать собрана и подтверждает право на власть. Светомира предали; он обещал вернуться. След ведёт в Сенат.":"Часть Печати найдена: "+Campaign.Parts+"/4.";break;
                case DemoInteraction.Evidence:
                    if(!IsOuter||LocalRealm!=item.targetRealm)return;
                    if(Campaign.Discover(item.targetRealm,Progress.Enlisted)){Progress.Reward(45,22);Progress.GrantMaterials(RealmReward(item.targetRealm));Message=RealmLore.Evidence(item.targetRealm);}
                    else Message="Улика уже записана в дело №1.";break;
                case DemoInteraction.WingMerchant:
                    if(Area!=DemoArea.SkyCapital)return;
                    if(!RealmRules.CanFly(Progress.Character.Origin,item.offeredWing)){Message="Нужна большая подъёмная сила.";return;}
                    if(Progress.BuyWings(item.offeredWing)){Hero.ApplyCharacter(Progress.Character);Message="Экипированы "+RealmRules.WingName(item.offeredWing)+" крылья.";}
                    else Message="Недостаточно монет или крылья уже не лучше экипированных.";break;
                case DemoInteraction.AirPocket:
                    if(InWater){Hero.RefillAir();Message="Воздух восстановлен.";}break;
                case DemoInteraction.Heal:
                    if(Time.time<blessingReady){Message="Алтарь восстанавливает силу.";return;}
                    Progress.Restore();blessingReady=Time.time+70;Message="Благословение: здоровье и мана восстановлены.";break;
                case DemoInteraction.ToTown:
                    if(Area==DemoArea.Town)return;
                    Enter(DemoArea.Town);Message=Progress.AmberFound?"Верни янтарь Арине.":Progress.SealFound&&!Progress.Completed?"Верни печать Арине.":"Речная Гавань.";break;
                case DemoInteraction.ToForest:
                    if(Area!=DemoArea.Town&&Area!=DemoArea.Vault)return;
                    if(!Progress.Completed){Message="Печать должна вернуться к Арине, прежде чем южный путь откроется.";return;}
                    bool returning=Area==DemoArea.Vault;Enter(DemoArea.Forest);
                    if(returning)Hero.Teleport(new Vector3(200,.12f,15.4f),180);
                    Message="Берёзовая слобода · "+Progress.FrontierQuest;break;
                case DemoInteraction.ToVault:
                    if(Area!=DemoArea.Forest)return;
                    if(!Progress.VaultUnlocked){Message="Сначала одолей двух разведчиков в слободе.";return;}
                    Enter(DemoArea.Vault);Message="Янтарная обитель · пройди три зала.";break;
                case DemoInteraction.VaultChest:
                    if(Area!=DemoArea.Vault)return;
                    if(amberGuardian&&!amberGuardian.Dead){Message="Янтарь защищён стражем.";return;}
                    if(Progress.RecoverAmber()){item.OpenLid();Message="Янтарь добыт! Возвращайся к Арине.";}
                    else Message="Реликварий уже пуст.";break;
            }
            SaveCharacter();
        }
        public void Drown()
        {
            Progress.Hurt(8);
            if(Progress.Defeated)HandleDeath();
            else Message="Не хватает воздуха! Найди источник или всплыви.";
        }
        public void SetMessage(string text)=>Message=text;
        public void Drink(){Message=Progress.DrinkPotion()?"Зелье выпито: здоровье восстановлено.":"Зелье сейчас не нужно или закончилось.";SaveCharacter();}
        public void LearnTalent(int node){Message=Progress.LearnTalent(node)?DemoProgress.TalentNames[node]+" · "+DemoProgress.TalentEffects[node]:"Навык пока недоступен.";SaveCharacter();}
        public void Train(){Message=Progress.TrainStrength()?"Сила увеличена на 2.":"Нет свободных очков навыка.";SaveCharacter();}
        public void BuyPotion(){Message=InCombatZone?"Торговля доступна в городе.":Progress.BuyPotion()?"Куплено лечебное зелье.":"Не хватает 12 монет.";SaveCharacter();}
        readonly RealmSightQuery lineSight=new RealmSightQuery();
        public bool ClearSight(Vector3 from,Vector3 to,Transform source,Transform target)
            =>lineSight.Clear(from,to,source,target);
        public bool HasActiveCombat{
            get{
                if(!InCombatZone||!Hero||Progress.Defeated)return false;
                foreach(var e in enemies)
                    if(e&&!e.Dead&&e.Aggro&&e.gameObject.activeInHierarchy&&Vector3.Distance(Hero.transform.position,e.transform.position)<15f)return true;
                return false;
            }
        }
        bool ValidEnemy(DemoEnemy e)=>e&&!e.Dead&&e.gameObject.activeInHierarchy;
        public bool EnemyVisible(DemoEnemy e){
            if(!Hero||!ValidEnemy(e))return false;
            var at=Hero.AimOrigin;
            // Both rays terminate at the actual capsule; no shooting through
            // an occluding wall and no phantom aim at the top of a small animal.
            return ClearSight(at,e.CombatPoint(at),Hero.transform,e.transform)||
                   ClearSight(at,e.CombatCenter,Hero.transform,e.transform);
        }
        bool CanTargetEnemy(DemoEnemy e,float range,bool aiming,bool deliberate){
            if(!ValidEnemy(e)||e.CombatDistance(Hero.AimOrigin)>range||!EnemyVisible(e))return false;
            if(!aiming)return true;
            var dir=e.CombatPoint(Hero.AimOrigin)-Hero.AimOrigin;
            float dot=dir.sqrMagnitude<.001f?1:Vector3.Dot(Hero.Eyes.transform.forward,dir.normalized);
            return RealmCombatReach.Facing(dot,Hero.Tactical,Hero.TouchMode,deliberate);
        }
        public IEnumerable<DemoEnemy> VisibleEnemies()
        {
            if(!Hero)yield break;
            foreach(var e in enemies)
                if(ValidEnemy(e)&&e.CombatDistance(Hero.AimOrigin)<=RealmCombatReach.Acquire&&EnemyVisible(e))yield return e;
        }
        public DemoEnemy FindEnemy(float range,bool aiming)
        {
            if(!InCombatZone||!Hero)return null;
            var locked=Hero.LockedEnemy;
            if(aiming&&ValidEnemy(locked)){
                if(CanTargetEnemy(locked,range,true,true))return locked;
                return null; // an explicit target is not silently replaced
            }
            DemoEnemy nearest=null;float best=range;
            foreach(var e in enemies){
                if(!CanTargetEnemy(e,best,aiming,false))continue;
                best=e.CombatDistance(Hero.AimOrigin);nearest=e;
            }
            return nearest;
        }
        public string AttackFailure(float reach){
            if(!InCombatZone)return "Мирная зона.";
            if(!Hero)return "Нет цели.";
            var e=Hero.LockedEnemy;
            if(!ValidEnemy(e))e=FindEnemy(RealmCombatReach.Acquire,false);
            if(!ValidEnemy(e))return "Нет видимой цели.";
            if(!EnemyVisible(e))return "Между тобой и целью преграда.";
            float distance=e.CombatDistance(Hero.AimOrigin);
            return distance>reach?"Цель на "+distance.ToString("0.0")+" м · дальность "+reach.ToString("0.0")+" м.":"Повернись к цели или выбери её.";
        }
        public void Attack(bool magic,DemoEnemy preselected=null)
        {
            var ch=Progress.Character;if(ch==null||magic&&!RealmRules.CanCastMagic(ch.Class))return;
            bool ranged=magic||ch.Class==RealmClass.Archer;
            if(magic&&ch?.Class==RealmClass.Healer){Progress.Heal(25+ch.Intellect*3+Progress.MagicTalentDamage);if(Application.isPlaying&&isActiveAndEnabled)RealmCombatVisuals.For(transform).Heal(Hero.transform.position);Message="Исцеляющий свет.";return;}
            if(!InCombatZone){Message="Мирная зона.";return;}
            float range=RealmCombatReach.AttackRange(ch.Class,magic);
            var e=preselected&&CanTargetEnemy(preselected,range,true,Hero.LockedEnemy==preselected)?preselected:FindEnemy(range,true);
            if(!e){Message=AttackFailure(range);return;}
            if(Hero.Tactical||Hero.TouchMode&&Hero.LockedEnemy==e)Hero.Face(e.CombatPoint(Hero.AimOrigin));
            // One snapshot serves the cosmetic projectile and its impact.
            var visualStart=Hero.AimOrigin+Hero.transform.forward*.45f;
            var visualTarget=e.CombatPoint(ranged?visualStart:Hero.AimOrigin);
            var visualWeapon=RealmWeaponLook.Key(ch.Class,Progress.EquippedWeapon);
            int damage=(magic?31:24)+Progress.Strength+Progress.Level*2+Progress.EquipmentAttack;
            damage+=magic?Progress.MagicTalentDamage:Progress.PhysicalTalentDamage;
            if(ch!=null)damage+=magic?(ch.Intellect+(ch.Class==RealmClass.Mage?8:ch.Class==RealmClass.Shaman?4:0)):ch.Class==RealmClass.Archer?ch.Awareness+ch.Agility/2:ch.Class==RealmClass.Duelist?ch.Agility:ch.Strength;
            bool critical=UnityEngine.Random.value<Mathf.Min(.32f,.03f+(ch.Awareness-5)*.012f+Progress.TalentCritical);
            var rune=Progress.Crafting.RuneEffect(Progress.EquippedWeapon,Progress.Inventory,true,critical);
            var element=RealmCombatRules.DefaultDamage(ch.Class,magic);
            if(rune.Element==CraftElement.Fire)element=DamageKind.Fire;
            else if(rune.Element==CraftElement.Frost)element=DamageKind.Water;
            else if(rune.Element==CraftElement.Lightning)element=DamageKind.Wind;
            else if(rune.Element==CraftElement.Ward)element=DamageKind.Light;
            float modifier=IsOuter||IsRealmDungeon?RealmCombatRules.Vulnerability(e.RealmBoss??LocalRealm,element):1f;
            damage=Mathf.Max(1,Mathf.RoundToInt((damage+rune.BonusDamage)*modifier*(critical?1.5f:1f)));
            if(rune.Heal>0)Progress.Heal(rune.Heal);if(rune.SlowSeconds>0)e.SlowFor(rune.SlowSeconds);
            Progress.Crafting.WearGear(Progress.EquippedWeapon,Progress.Inventory);int dealt=e.Hit(damage);if(!e.Dead)Message=(critical?"Критический удар: ":magic?"Рунный удар: ":"Удар: ")+dealt+" урона."+(e.Armoured?" Броня поглотила часть.":"");
            if((ranged||dealt>0)&&Application.isPlaying&&isActiveAndEnabled)RealmCombatVisuals.For(transform).Strike(Hero.transform.position+Vector3.up*1.05f,visualStart,visualTarget,element,ranged,magic,critical,visualWeapon,dealt>0);
            Hud.ShowDamage(e.transform.position+Vector3.up*(e.Boss?2.45f:1.9f),dealt);
        }
        public void EnemyStrike(int damage)
        {
            if(Hero.Dodging){Message="Уворот!";return;}
            damage=Mathf.Max(1,damage-Progress.EquipmentDefense-Progress.TalentDefense);Progress.Crafting.WearGear(Progress.EquippedArmor,Progress.Inventory);
            if(Hero.Guarding)damage=Mathf.Max(1,damage/4);
            if(Progress.Character?.Class==RealmClass.Tank)damage=Mathf.Max(1,damage*3/4);
            Progress.Hurt(damage);Message="Получено "+damage+" урона"+(Hero.Guarding?" (блок).":".");
            if(Progress.Defeated)HandleDeath();
        }
        public void EnemyDefeated(DemoEnemy e)
        {
            int before=Progress.Level;
            Progress.Reward(e==amberGuardian?180:e.Boss?100:e.EliteGuard?70:45,e==amberGuardian?55:e.Boss?30:e.EliteGuard?24:14);
            if(frontierEnemies.Contains(e))Progress.FrontierKill();
            if(Stream&&Stream.IsWildAnimal(e)){
                wildRespawn[e.SaveId]=Math.Min(1000000120L,Economy.GameMinutes+120);
                if(e.WildPredator)Progress.RecordHuntKill();
            }
            Message=e.Title+" повержен. "+(Progress.Level>before?"НОВЫЙ УРОВЕНЬ! Открой «Навыки».":"Опыт и монеты получены.");
            if(IsRealmDungeon&&realmDungeonGuards[(int)LocalRealm].Contains(e)){SyncDungeonGate(LocalRealm);Message+=" · "+DungeonObjective(LocalRealm);if(DungeonGateReady(LocalRealm))Message+=" · "+RealmLore.BossMechanic(LocalRealm);}
            SaveCharacter();
        }
        public void ResetLocation()
        {
            if(SkyTravelActive){
                if(SkyTravel.TryArrival(Hero.Body,out var arrival)){
                    Hero.Teleport(arrival,0);
#if SEAL_SKY_0596_CLOSED_QA
                    RealmSkyClosedQaTrace.Event("actual-arrival",this,true,arrival);
#endif
                }else {
                    Message="Посадочная площадка недоступна.";
#if SEAL_SKY_0596_CLOSED_QA
                    RealmSkyClosedQaTrace.Event("actual-arrival",this,false);
#endif
                }
                return;
            }
            var q=RealmEarthCapitalLayout.Spawn;
            Vector3 at=Area==DemoArea.EarthCapital?new Vector3(ZoneOffset+q.X,.12f,q.Z):IsEarthWildland?new Vector3(450,RealmOpenWorldLayout.Height(450,0)+.16f,0):IsMinorTown?new Vector3(ZoneOffset,.12f,-14):IsCapital?new Vector3(ZoneOffset,.12f,-10):IsRealmDungeon?RealmDungeonLayout.Spawn+new Vector3(ZoneOffset,0,0):IsRegion?new Vector3(ZoneOffset,.12f,-13):
                Area==DemoArea.Vault?DemoWorld.VaultSpawn:Area==DemoArea.Forest?DemoWorld.ForestSpawn:Area==DemoArea.Ruins?DemoWorld.RuinSpawn:DemoWorld.TownSpawn;
            Hero.Teleport(at,0);
        }
        void Enter(DemoArea area)
        {
            if(!loadingSlot&&area!=Area)deferredSkyCheckpoint=null;
            // Only explicit transition from another area, not save-load,
            // account switch or a mid-frame replacement of the current Sky.
            if(!loadingSlot&&!switchingAccount&&!SkyTravel&&!RealmSkyTravelLayout.Applies((int)Area)&&RealmSkyTravelLayout.Applies((int)area))
                RealmSkyGameplayAssembler.TryRegister(this,palette);
            var combatVisuals=GetComponent<RealmCombatVisuals>();if(combatVisuals)combatVisuals.Clear();
            if(Atmosphere)Atmosphere.Exit();else Atmosphere=gameObject.AddComponent<RealmLivingAtmosphere>();
            if(Stream)Stream.End();
            if(SkyTravel)SkyTravel.End();
            bool seamless=RealmOpenWorldLayout.Supports(area)&&Progress.Enlisted;
            if(seamless&&!Stream){Stream=gameObject.AddComponent<RealmSeamlessWorld>();Stream.Initialize(this,palette);}
            Area=area;
            SceneWorld.Town.SetActive(area==DemoArea.Town);SceneWorld.Ruins.SetActive(area==DemoArea.Ruins);
            SceneWorld.Forest.SetActive(area==DemoArea.Forest);SceneWorld.Vault.SetActive(area==DemoArea.Vault);
            for(int i=0;i<4;i++){if(SceneWorld.Capitals[i])SceneWorld.Capitals[i].SetActive(false);if(SceneWorld.RealmDungeons[i])SceneWorld.RealmDungeons[i].SetActive(false);}
            for(int i=0;i<5;i++)if(SceneWorld.Regions[i])SceneWorld.Regions[i].SetActive(false);
            for(int i=0;i<8;i++)if(SceneWorld.MinorTowns[i])SceneWorld.MinorTowns[i].SetActive(false);
            PrepareArea(area);
            bool sky=SkyTravel&&SkyTravel.Prepared&&RealmSkyTravelLayout.Applies((int)area)&&SkyTravel.Begin((int)area);
            if(IsCapital&&!sky)SceneWorld.Capitals[(int)LocalRealm].SetActive(true);
            if(IsMinorTown&&!sky)SceneWorld.MinorTowns[CurrentTown].SetActive(true);
            if(IsRegion)SceneWorld.Regions[(int)area-(int)DemoArea.Crossroads].SetActive(true);
            if(IsRealmDungeon)SceneWorld.RealmDungeons[(int)LocalRealm].SetActive(true);
            if(IsCapital||IsMinorTown||area==DemoArea.Town||area==DemoArea.Crossroads)RealmTownActor.BindGuides(ActiveRoot().transform,this,area==DemoArea.Town);
            bool ruins=area==DemoArea.Ruins||area==DemoArea.Vault||IsRealmDungeon;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            if(ruins){
                Hero.Eyes.clearFlags=CameraClearFlags.SolidColor;Hero.Eyes.backgroundColor=new Color(.045f,.055f,.075f);
                RenderSettings.ambientSkyColor=new Color(.32f,.37f,.48f);
                RenderSettings.ambientEquatorColor=new Color(.18f,.20f,.24f);
                RenderSettings.ambientGroundColor=new Color(.12f,.10f,.085f);
                RenderSettings.ambientIntensity=.8f;RenderSettings.fog=true;
                RenderSettings.fogColor=new Color(.10f,.13f,.19f);RenderSettings.fogDensity=.029f;
            }else{
                RenderSettings.skybox=palette.sky;Hero.Eyes.clearFlags=CameraClearFlags.Skybox;
                RenderSettings.ambientSkyColor=new Color(.64f,.72f,.88f);
                RenderSettings.ambientEquatorColor=new Color(.38f,.43f,.43f);
                RenderSettings.ambientGroundColor=new Color(.22f,.20f,.15f);
                RenderSettings.ambientIntensity=1f;RenderSettings.fog=true;
                RenderSettings.fogColor=new Color(.60f,.70f,.80f);RenderSettings.fogDensity=.0075f;
            }
            if(InWater){
                Hero.Eyes.clearFlags=CameraClearFlags.SolidColor;Hero.Eyes.backgroundColor=new Color(.025f,.15f,.23f);
                RenderSettings.ambientSkyColor=new Color(.18f,.45f,.62f);RenderSettings.ambientEquatorColor=new Color(.15f,.34f,.45f);
                RenderSettings.fogColor=new Color(.05f,.25f,.36f);RenderSettings.fogDensity=.025f;
            }else if(area==DemoArea.UndergroundCapital||area==DemoArea.RootMines||area==DemoArea.UndergroundDungeon||(IsMinorTown&&LocalRealm==Kingdom.Underground)){
                Hero.Eyes.clearFlags=CameraClearFlags.SolidColor;Hero.Eyes.backgroundColor=new Color(.05f,.045f,.06f);
                RenderSettings.ambientSkyColor=new Color(.34f,.31f,.40f);RenderSettings.fogColor=new Color(.12f,.10f,.15f);RenderSettings.fogDensity=.018f;
            }
            Hero.Eyes.farClipPlane=sky?360:area==DemoArea.EarthCapital?220:150;
            if(sky)RenderSettings.fogDensity=.0045f;
            if(area==DemoArea.EarthCapital)RenderSettings.fogDensity=.005f;
            RefreshSceneLights();RenderSettings.fogMode=FogMode.ExponentialSquared;SceneWorld.SetTactical(Hero.Tactical);Physics.SyncTransforms();ResetLocation();
            if(seamless)Stream.Begin();
            RestoreEnemies();
            if(IsRealmDungeon){
                if(Campaign.HasFragment(LocalRealm))foreach(var guard in realmDungeonGuards[(int)LocalRealm])if(guard&&!guard.Dead)guard.RestoreHealth(0);
                SyncDungeonGate(LocalRealm);Physics.SyncTransforms();
            }
            RestoreAreaObjects();RestoreCorpses();
            bool openSky=!ruins&&!InWater&&area!=DemoArea.UndergroundCapital&&area!=DemoArea.RootMines&&!(IsMinorTown&&LocalRealm==Kingdom.Underground);
            Atmosphere.Enter(this,palette,seamless?Stream.Root.transform:ActiveRoot().transform,openSky,InWater&&!IsRealmDungeon);
        }
        void RefreshSceneLights()
        {
            if(Stream&&Stream.Active){Stream.RefreshLight(quality);return;}
            Light main=null;
            foreach(var l in GetComponentsInChildren<Light>(false))if(l.type==LightType.Directional){
                if(!main||l.intensity>main.intensity)main=l;
                l.shadows=quality==0?LightShadows.Hard:LightShadows.Soft;
                l.shadowStrength=.91f;l.shadowBias=.035f;l.shadowNormalBias=.21f;
            }
            if(main)RenderSettings.sun=main;
        }
        public bool SaveCharacter()
        {
            if(!IdentityScopeValid||loadingSlot||Progress.Character==null||!RealmCharacterSlots.ValidSlot(ActiveSlot)||!Hero||Economy==null)return false;
            try{
                var enemiesToSave=new Dictionary<string,int>(savedEnemyHealth,StringComparer.Ordinal);
                foreach(var e in enemies)if(e&&!string.IsNullOrEmpty(e.SaveId))enemiesToSave[e.SaveId]=e.Hp;
                var enemyRecords=new List<RealmEnemySlot>();
                foreach(var e in enemiesToSave)enemyRecords.Add(new RealmEnemySlot{id=e.Key,hp=e.Value,readyAt=e.Value==0&&wildRespawn.TryGetValue(e.Key,out long ready)?ready:0});
                var bags=new List<RealmCorpseSlot>(pendingCorpses);
                foreach(var entry in corpses){
                    var marker=entry.Key;if(!marker||!corpseAreas.TryGetValue(marker,out var area))continue;
                    var keys=new List<string>();var counts=new List<int>();
                    foreach(var material in entry.Value){keys.Add(material.Key);counts.Add(material.Value);}
                    var bagX=marker.transform.localPosition.x;var bagZ=marker.transform.localPosition.z;
                    int bagLayout=0;if(area==DemoArea.EarthCapital){
                        var safe=RealmEarthCapitalLayout.RestorePoint(RealmEarthCapitalLayout.Version,bagX,bagZ);
                        bagX=safe.X;bagZ=safe.Z;bagLayout=RealmEarthCapitalLayout.Version;
                    }
                    var record=new RealmCorpseSlot{area=(int)area,x=bagX,z=bagZ,earthLayout=bagLayout,keys=keys.ToArray(),counts=counts.ToArray()};
                    if(SkyTravel&&SkyTravel.Prepared&&RealmSkyTravelLayout.Applies((int)area)){
                        var world=marker.transform.position;var point=new RealmSkyTravelLayout.Point(world.x,world.y,world.z);
                        if(!SkyTravel.Layout.Checkpoint((int)area,point))point=SkyTravel.Layout.Arrival((int)area);
                        var fallback=RealmSkyTravelLayout.LegacyFallback((int)area);record.x=fallback.X;record.z=fallback.Z;
                        record.skyLayout=RealmSkyTravelSave.Version(SkyTravel.Layout);record.skyX=point.X;record.skyY=point.Y;record.skyZ=point.Z;
                    }
                    bags.Add(record);
                }
                var pos=Hero.transform.position;var character=Progress.Character;
                bool sky=SkyTravelActive;RealmSkyTravelLayout.Point skyPose=default,legacySky=default;
                if(sky){
                    if(!SkyTravel.TryPersistence(Hero.Body,pos,out skyPose))return false;
                    legacySky=RealmSkyTravelLayout.LegacyFallback((int)Area);
                }
                bool defer=!sky&&deferredSkyCheckpoint!=null&&deferredSkyCheckpoint.slot==ActiveSlot&&deferredSkyCheckpoint.area==(int)Area&&
                    RealmSkyTravelSave.Valid((int)Area,deferredSkyCheckpoint.skyLayout,deferredSkyCheckpoint.skyX,deferredSkyCheckpoint.skyY,deferredSkyCheckpoint.skyZ);
                bool expanded=Area==DemoArea.EarthCapital;var earthSafe=RealmEarthCapitalLayout.RestorePoint(RealmEarthCapitalLayout.Version,pos.x-ZoneOffset,pos.z);
                var data=new RealmCharacterSlotSave{slot=ActiveSlot,name=RealmCharacterSlots.CleanName(ActiveName,ActiveSlot),
                    area=(int)Area,realm=(int)character.Origin,heroClass=(int)character.Class,level=Progress.Level,
                    utc=DateTimeOffset.UtcNow.ToUnixTimeSeconds(),earthLayout=expanded?RealmEarthCapitalLayout.Version:0,
                    x=sky?legacySky.X:expanded?earthSafe.X:IsEarthWildland?pos.x-ZoneOffset:Mathf.Clamp(pos.x-ZoneOffset,-45,45),z=sky?legacySky.Z:expanded?earthSafe.Z:IsEarthWildland?pos.z:Mathf.Clamp(pos.z,-45,45),
                    skyLayout=sky?RealmSkyTravelSave.Version(SkyTravel.Layout):defer?deferredSkyCheckpoint.skyLayout:0,skyX=sky?skyPose.X:defer?deferredSkyCheckpoint.skyX:0,skyY=sky?skyPose.Y:defer?deferredSkyCheckpoint.skyY:0,skyZ=sky?skyPose.Z:defer?deferredSkyCheckpoint.skyZ:0,
                    yaw=Hero.transform.eulerAngles.y,offlineRemainder=offlineRemainder,
                    progress=Progress.ExportState(),campaign=Campaign.ExportState(),errands=Errands.ExportState(),economy=Economy.ExportState(),
                    enemies=enemyRecords.ToArray(),corpses=bags.ToArray()};
                if(!RealmCharacterSlots.Write(data))return false;
#if SEAL_SKY_0596_CLOSED_QA
                if(sky)RealmSkyClosedQaTrace.Event("actual-sky-save",this,true,new Vector3(skyPose.X,skyPose.Y,skyPose.Z));
                else if(defer)RealmSkyClosedQaTrace.Event("legacy-fallback-saved-deferred-checkpoint",this,true,new Vector3(deferredSkyCheckpoint.skyX,deferredSkyCheckpoint.skyY,deferredSkyCheckpoint.skyZ));
#endif
                PlayerPrefs.SetInt(RealmAccountScope.LastSlotPref,ActiveSlot);PlayerPrefs.Save();characterSaveElapsed=0;return true;
            }catch(Exception ex){Debug.LogWarning("Character snapshot failed: "+ex.GetType().Name);return false;}
        }
        bool TryLoadSlot(int slot)
        {
            foreach(var save in RealmCharacterSlots.Candidates(slot)){
                bool switched=false;
                try{
                    var progress=DemoProgress.RestoreState(save.progress);
                    var campaign=progress==null?null:RealmCampaign.RestoreState(save.campaign,progress.Enlisted);
                    var errands=TownErrands.RestoreState(save.errands);
                    var economy=RealmEconomy.RestoreState(save.economy);
                    if(progress==null||campaign==null||errands==null||economy==null||progress.Crafting.LastMinute>economy.GameMinutes||progress.HuntDay>economy.GameMinutes/1440||
                        save.level!=progress.Level||save.realm!=(int)progress.Character.Origin||save.heroClass!=(int)progress.Character.Class)continue;
                    var registry=new Dictionary<string,int>(StringComparer.Ordinal);var respawns=new Dictionary<string,long>(StringComparer.Ordinal);bool invalid=false;
                    foreach(var enemy in save.enemies){
                        if(enemy==null||string.IsNullOrEmpty(enemy.id)||enemy.id.Length>48||enemy.hp<0||enemy.hp>5000||enemy.readyAt<0||enemy.readyAt>economy.GameMinutes+120||enemy.hp>0&&enemy.readyAt!=0||registry.ContainsKey(enemy.id)){invalid=true;break;}
                        registry.Add(enemy.id,enemy.hp);if(enemy.readyAt>0)respawns.Add(enemy.id,enemy.readyAt);
                    }
                    if(invalid)continue;
                    var bagRecords=new List<RealmCorpseSlot>();
                    foreach(var bag in save.corpses){
                        if(!RealmCharacterSlots.ValidCorpse(bag)){invalid=true;break;}
                        if(bag.area==(int)DemoArea.EarthCapital&&bag.earthLayout!=RealmEarthCapitalLayout.Version){
                            var migrated=bag.earthLayout==0?RealmEarthCapitalLayout.LegacyCorpse(bagRecords.Count):RealmEarthCapitalLayout.UpgradeV1(bag.x,bag.z);
                            bag.x=migrated.X;bag.z=migrated.Z;bag.earthLayout=RealmEarthCapitalLayout.Version;
                        }
                        bagRecords.Add(bag);
                    }
                    if(invalid)continue;
                    deferredSkyCheckpoint=null;
                    loadingSlot=true;switched=true;Progress=progress;Campaign=campaign;Errands=errands;Economy=economy;
                    ActiveSlot=slot;ActiveName=RealmCharacterSlots.CleanName(save.name,slot);offlineRemainder=Mathf.Clamp(save.offlineRemainder,0,999);
                    AdvanceIdle(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-save.utc);
                    savedEnemyHealth.Clear();foreach(var enemy in registry)savedEnemyHealth.Add(enemy.Key,enemy.Value);
                    wildRespawn.Clear();foreach(var enemy in respawns)wildRespawn.Add(enemy.Key,enemy.Value);
                    restoredActors.Clear();pendingCorpses.Clear();pendingCorpses.AddRange(bagRecords);
                    Hero.ApplyCharacter(progress.Character);
                    var area=(DemoArea)save.area;
                    if(progress.Defeated){progress.Restore();area=CapitalArea(progress.Character.Origin);}
                    if(area==DemoArea.Forest&&!progress.Completed||area==DemoArea.Vault&&!progress.VaultUnlocked||area==DemoArea.EarthWildlands&&!progress.Enlisted)
                        area=CapitalArea(progress.Character.Origin);
                    Enter(area);
                    if((int)area==save.area){
                        if(SkyTravelActive){
                            if(SkyTravel.TryRestore(Hero.Body,save.skyLayout,new RealmSkyTravelLayout.Point(save.skyX,save.skyY,save.skyZ),out var safe)){
                                Hero.Teleport(safe,save.yaw);
#if SEAL_SKY_0596_CLOSED_QA
                                RealmSkyClosedQaTrace.Event("actual-prepared-stage-restore",this,Vector3.Distance(safe,new Vector3(save.skyX,save.skyY,save.skyZ))<=.001f,safe);
#endif
                            }
                        }else if(area==DemoArea.EarthCapital&&save.earthLayout==0){
                            // Old 66×62 positions cannot describe the new city;
                            // Enter has already moved to its known dry arrival.
                        }else if(area==DemoArea.EarthCapital&&save.earthLayout==1){
                            var migrated=RealmEarthCapitalLayout.UpgradeV1(save.x,save.z);
                            TryRestorePosition(migrated.X,migrated.Z,save.yaw);
                        }else TryRestorePosition(save.x,save.z,save.yaw);
                    }
                    if(!SkyTravelActive&&(int)area==save.area&&save.skyLayout>0&&RealmSkyTravelSave.Valid(save.area,save.skyLayout,save.skyX,save.skyY,save.skyZ)){
                        deferredSkyCheckpoint=save;
#if SEAL_SKY_0596_CLOSED_QA
                        closedQaResumeAttempted=false;closedQaFallbackAt=Hero.transform.position;
                        RealmSkyClosedQaTrace.Event("actual-deferred-checkpoint-loaded",this,true,new Vector3(save.skyX,save.skyY,save.skyZ));
#endif
                    }
                    loadingSlot=false;SaveCharacter();Message=ActiveName+(save.recovered?" · восстановлена резервная копия.":" · игра продолжена.");return true;
                }catch(Exception ex){
                    loadingSlot=false;Debug.LogWarning("Character load rejected: "+ex.GetType().Name);
                    if(switched){Progress=new DemoProgress();Campaign=new RealmCampaign();Errands=new TownErrands();ActiveSlot=-1;ActiveName=null;return false;}
                }
            }
            loadingSlot=false;return false;
        }
        float Ground(float x,float z)=>Area==DemoArea.EarthCapital?RealmEarthCapitalLayout.Floor(x,z):IsEarthWildland?Stream.FloorAt(RealmOpenWorldLayout.OriginX+x,z):Area==DemoArea.Town?DemoWorld.Height(x,z):Area==DemoArea.Forest?ImperialFrontier.Height(x,z):0;
        void TryRestorePosition(float x,float z,float yaw)
        {
            float halfX=IsCapital?32: IsMinorTown?18:IsRegion?23:IsRealmDungeon?19.2f:Area==DemoArea.Town?34:Area==DemoArea.Ruins?7:Area==DemoArea.Forest?18:11;
            float halfZ=IsCapital?30:IsMinorTown?20:IsRegion?22:IsRealmDungeon?39.2f:Area==DemoArea.Town?30:Area==DemoArea.Ruins?11:Area==DemoArea.Forest?18:17;
            if(IsEarthWildland){
                if(!RealmOpenWorldLayout.SavePosition(x,z))return;
                Stream.SyncAt(new Vector3(ZoneOffset+x,0,z),true);
            }else if(Area==DemoArea.EarthCapital){if(!RealmEarthCapitalLayout.SavePosition(x,z))return;}
            else if(RealmEarthMinorTownLayout.Applies(Area)){if(!RealmEarthMinorTownLayout.SavePosition(x,z))return;}
            else if(Mathf.Abs(x)>halfX||Mathf.Abs(z)>halfZ||IsRealmDungeon&&z>=RealmDungeonLayout.EndOfMaze&&!DungeonGateReady(LocalRealm))return;
            var at=new Vector3(ZoneOffset+x,Ground(x,z)+.12f,z);
            var controller=Hero.Body;controller.enabled=false;Physics.SyncTransforms();
            bool blocked=Physics.CheckCapsule(at+Vector3.up*.39f,at+Vector3.up*1.41f,.29f,~0,QueryTriggerInteraction.Ignore);
            controller.enabled=true;
            if(!blocked)Hero.Teleport(at,yaw);
            else if(IsEarthWildland)Stream.SyncAt(Hero.transform.position,true);
        }
        void RestoreEnemies()
        {
            foreach(var e in enemies)if(e&&restoredActors.Add(e)){
                if(savedEnemyHealth.TryGetValue(e.SaveId,out int hp))e.RestoreHealth(hp);
                // Claimed story relics imply their guardian is already defeated.
                if(e==guardian&&Progress.SealFound||e==amberGuardian&&Progress.AmberFound||
                    e.RealmBoss.HasValue&&Campaign.HasFragment(e.RealmBoss.Value))e.RestoreHealth(0);
            }
        }
        void RestoreAreaObjects()
        {
            var root=ActiveRoot();if(!root)return;
            foreach(var item in root.GetComponentsInChildren<DemoInteractable>(true)){
                if(item.action==DemoInteraction.Chest&&Progress.SealFound||item.action==DemoInteraction.VaultChest&&Progress.AmberFound||
                    item.action==DemoInteraction.RealmRelic&&Campaign.HasFragment(item.targetRealm))item.RestoreOpened();
            }
        }
        void RestoreCorpses()
        {
            var root=ActiveRoot();if(!root)return;
            for(int i=pendingCorpses.Count-1;i>=0;i--){
                var record=pendingCorpses[i];if(record.area!=(int)Area)continue;
                var bag=new Dictionary<string,int>();for(int j=0;j<record.keys.Length;j++)bag.Add(record.keys[j],record.counts[j]);
                var loc=new Vector3(record.x,Ground(record.x,record.z)+.12f,record.z);
                if(SkyTravelActive){
                    var point=SkyTravel.ResolveCorpse(Hero.Body,record.skyLayout,new RealmSkyTravelLayout.Point(record.skyX,record.skyY,record.skyZ),i);
                    loc=root.transform.InverseTransformPoint(new Vector3(point.X,point.Y,point.Z));
                }
                if(Area==DemoArea.EarthCapital){
                    Physics.SyncTransforms();var world=loc+new Vector3(ZoneOffset,0,0);
                    if(!RealmEarthCapitalLayout.SavePosition(record.x,record.z)||Physics.CheckCapsule(world+Vector3.up*.39f,world+Vector3.up*1.41f,.29f,~0,QueryTriggerInteraction.Ignore)){
                        var migrated=RealmEarthCapitalLayout.LegacyCorpse(i);loc=new Vector3(migrated.X,.12f,migrated.Z);
                    }
                }
                if(IsRealmDungeon){
                    Physics.SyncTransforms();var world=loc+new Vector3(ZoneOffset,0,0);
                    if(record.z>=RealmDungeonLayout.EndOfMaze&&!DungeonGateReady(LocalRealm)||Physics.CheckCapsule(world+Vector3.up*.39f,world+Vector3.up*1.41f,.29f,~0,QueryTriggerInteraction.Ignore))
                        loc=RealmDungeonLayout.SafeGround(record.x,record.z,DungeonGateReady(LocalRealm))+Vector3.up*.12f;
                }
                var n=Geometry.Group("Satchel of the fallen hero",root.transform,loc);
                Geometry.Ball("Fallen adventurer's satchel",n.transform,new Vector3(0,.15f,0),new Vector3(.65f,.30f,.44f),palette.leather);
                var marker=DemoInteractable.Bind(n,DemoInteraction.Corpse,"Вернуть снаряжение с места гибели",new Vector3(0,.45f,0),new Vector3(1.6f,1.3f,1.6f));
                corpses.Add(marker,bag);corpseAreas.Add(marker,Area);pendingCorpses.RemoveAt(i);
            }
        }

        public void CycleQuality()=>ApplyQuality((quality+1)%3);
        public void ApplyQuality(int level)
        {
            quality=Mathf.Clamp(level,0,2);PlayerPrefs.SetInt("seal_graphic_quality",quality);RealmEnvironmentArt.Quality=quality;
            foreach(var detail in GetComponentsInChildren<RealmDetailDensity>(true))detail.Refresh();
            // All profiles use the same portable URP Forward pipeline.
            var pu=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pu){
                pu.renderScale=quality==0?.72f:quality==1?.90f:1f;
                pu.msaaSampleCount=quality==0?1:quality==1?2:4;
                pu.shadowDistance=quality==0?25:quality==1?42:65;
            }
            RefreshSceneLights();
            if(volume)volume.enabled=quality!=0;
            if(Hero?.Eyes)Hero.Eyes.GetUniversalAdditionalCameraData().renderPostProcessing=quality!=0;
            Application.targetFrameRate=60;
        }
    }
}
