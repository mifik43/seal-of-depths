using UnityEngine;
namespace SealUnity
{
    // One world actor per shop/workshop; caravans visibly disappear while traveling.
    public sealed class RealmMarketActor:MonoBehaviour
    {
        DemoBootstrap game;Kingdom place;string id;GameObject visual,workplace,leaveNotice;DemoInteractable leaveMarker;Transform tool;RealmVisualAvatar avatar;
        float refresh;
        public static void Build(DemoBootstrap game,DemoPalette p,Transform capital,Kingdom place,RealmEconomyNpc npc,Vector3 position,Quaternion? facing=null,bool fixedStall=false)
        {
            var holder=Geometry.Group("Market actor "+npc.Id,capital,position);
            if(facing.HasValue)holder.transform.localRotation=facing.Value;
            var actor=holder.AddComponent<RealmMarketActor>();actor.game=game;actor.place=place;actor.id=npc.Id;
            var n=Geometry.Group(npc.Name,holder.transform,Vector3.zero);actor.visual=n;
            actor.workplace=Geometry.Group("Stationary workplace",holder.transform,Vector3.zero);var station=actor.workplace.transform;
            var rig=Geometry.Group("Craftsperson rig",n.transform,Vector3.zero).transform;
            var human=RealmAuthoredHuman.MarketPilot(npc.Id);
            if(place==Kingdom.Sky&&human==RealmAuthoredHuman.Variant.Legacy)human=RealmSkyNpcRoster.MarketVariant(npc.Id);
            actor.avatar=RealmVisualAvatar.Build(rig,p,npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith,RealmVisualAvatar.MarketStyle(npc.LegacyName,npc.Profession==RealmProfession.Healer||npc.Profession==RealmProfession.Alchemist?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Artisan),human);
            actor.tool=actor.avatar.RightHand;
            if(place==Kingdom.Sky)RealmWings.Create(rig,p,false);
            bool smith=npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith;
            if(npc.Id=="ivor"){
                // Wood specialist: never attach Gurt's hammer or forge anvil.
                // The table is clear of the capsule and its short routine.
                Geometry.Box("Ivor woodworking bench",station,new Vector3(.94f,.48f,0),new Vector3(.80f,.82f,.48f),p.oak);
                Geometry.Box("Ivor wooden blank",station,new Vector3(.94f,.93f,0),new Vector3(.55f,.08f,.28f),p.oak);
            }else if(npc.Id=="yaromir"){
                // Dedicated open carpenter stall: real stock and working
                // surface, with a clear 1.4m through-corridor for residents.
                Geometry.Box("Yaromir carpenter bench top",station,new Vector3(1.30f,.91f,.18f),new Vector3(1.20f,.10f,.60f),p.oak,true);
                foreach(float x in new[]{.78f,1.82f})foreach(float z in new[]{-.04f,.40f})
                    Geometry.Box("Yaromir bench leg",station,new Vector3(x,.43f,z),new Vector3(.10f,.86f,.10f),p.oak,true);
                Geometry.Box("Yaromir bench lower shelf",station,new Vector3(1.30f,.30f,.18f),new Vector3(1.04f,.08f,.48f),p.oak);
                Geometry.Box("Yaromir planed plank",station,new Vector3(1.30f,.98f,.15f),new Vector3(1.03f,.05f,.24f),p.oak);
                Geometry.Box("Yaromir stock rack foot",station,new Vector3(-1.40f,.10f,.70f),new Vector3(.80f,.20f,.62f),p.oak,true);
                for(int board=0;board<4;board++)
                    Geometry.Box("Yaromir timber stock",station,new Vector3(-1.40f,.23f+board*.075f,.70f),new Vector3(.74f,.065f,.49f),p.oak,true);
            }else if(npc.Id=="ruta"){
                // Dedicated open leather workshop; both work surfaces and
                // stock retain a clear central 1.4m artisan walking lane.
                Geometry.Box("Ruta leatherworker bench top",station,new Vector3(1.22f,.90f,.12f),new Vector3(1.08f,.12f,.65f),p.oak,true);
                foreach(float x in new[]{.77f,1.67f})foreach(float z in new[]{-.10f,.34f})
                    Geometry.Box("Ruta bench leg",station,new Vector3(x,.43f,z),new Vector3(.12f,.86f,.12f),p.oak,true);
                Geometry.Box("Ruta folded leather",station,new Vector3(1.21f,.99f,.12f),new Vector3(.74f,.07f,.45f),p.leather);
                Geometry.Box("Ruta folded light leather",station,new Vector3(1.13f,1.045f,.04f),new Vector3(.48f,.05f,.32f),p.leather);
                Geometry.Box("Ruta stock rack foot",station,new Vector3(-1.42f,.09f,.66f),new Vector3(.82f,.18f,.62f),p.oak,true);
                for(int hide=0;hide<3;hide++)
                    Geometry.Box("Ruta leather stock",station,new Vector3(-1.42f,.22f+hide*.095f,.66f),new Vector3(.73f,.08f,.48f),p.leather,true);
            }else if(npc.Id=="marta"){
                // Dedicated open bakery stand. Food and basket are on the
                // table, not tied to an anatomically unverified hand grip.
                Geometry.Box("Marta bakery bench top",station,new Vector3(1.25f,.90f,.14f),new Vector3(1.12f,.12f,.66f),p.oak,true);
                foreach(float x in new[]{.78f,1.72f})foreach(float z in new[]{-.10f,.38f})
                    Geometry.Box("Marta bench leg",station,new Vector3(x,.43f,z),new Vector3(.12f,.86f,.12f),p.oak,true);
                Geometry.MeshObject("Marta bakery basket",station,new Vector3(1.25f,.96f,.19f),Geometry.Lathe("Rounded bread basket",new[]{new Vector2(.21f,0),new Vector2(.25f,.06f),new Vector2(.29f,.19f),new Vector2(.30f,.21f),new Vector2(.27f,.21f),new Vector2(.23f,.06f),new Vector2(.20f,0)},24),p.oak);
                Geometry.Ball("Marta fresh loaf",station,new Vector3(1.10f,1.17f,.18f),new Vector3(.28f,.14f,.22f),p.leather);
                Geometry.Ball("Marta fresh loaf",station,new Vector3(1.36f,1.17f,.18f),new Vector3(.26f,.13f,.20f),p.leather);
                Geometry.Box("Marta flour tray",station,new Vector3(1.25f,1.0f,-.13f),new Vector3(.48f,.05f,.24f),p.ivory);
                Geometry.Box("Marta bread stock rack",station,new Vector3(-1.42f,.09f,.66f),new Vector3(.82f,.18f,.62f),p.oak,true);
                for(int crate=0;crate<3;crate++)
                    Geometry.Box("Marta bakery stock crate",station,new Vector3(-1.42f,.24f+crate*.13f,.66f),new Vector3(.73f,.12f,.48f),p.oak,true);
            }else if(smith){
                RealmForgeArt.Build("anvil",station,new Vector3(.70f,0,.2f),p);
                var grip=actor.avatar.EnableSmithHammerGrip();
                if(grip)RealmForgeArt.Build("hammer",grip,Vector3.zero,p,.48f);
                else RealmForgeArt.Build("hammer",actor.tool,Vector3.zero,p,.48f,Quaternion.Euler(90,0,0));
            }else if(npc.Profession==RealmProfession.Healer||npc.Profession==RealmProfession.Alchemist){
                // The flask is stock on the counter, not a glowing hand prop.
                // Keep the central resident/visitor lane clear.
                Geometry.Box("Apothecary counter",station,new Vector3(.94f,.91f,0),new Vector3(.72f,.12f,.54f),p.oak,true);
                foreach(float x in new[]{.68f,1.20f})foreach(float z in new[]{-.18f,.18f})
                    Geometry.Box("Apothecary counter leg",station,new Vector3(x,.43f,z),new Vector3(.09f,.86f,.09f),p.oak,true);
                Geometry.MeshObject("Apothecary flask",station,new Vector3(.94f,.97f,0),Geometry.Lathe("Curved flask",new[]{new Vector2(.035f,0),new Vector2(.068f,.035f),new Vector2(.070f,.095f),new Vector2(.030f,.15f),new Vector2(.035f,.18f)},24),p.windowBlue);
                Geometry.Cylinder("Apothecary cork",station,new Vector3(.94f,1.16f,0),.026f,.04f,p.oak);
            }else if(npc.Profession==RealmProfession.Caravan||npc.Profession==RealmProfession.Trader){
                // This stall already has physical goods/counter/awning. Do
                // not add duplicate containers into its narrow circulation.
                if(!fixedStall){
                    Geometry.Scan("Trading cask",p.barrelPrefab,station,new Vector3(.70f,0,0),.70f,p.barrelScan);
                    Geometry.Scan("Caravan crate",p.cratePrefab,station,new Vector3(-.70f,0,0),.55f,p.crateScan);
                }
            }else{
                Geometry.Box("Handcrafted work table",station,new Vector3(.75f,.50f,0),new Vector3(.85f,.85f,.45f),p.oak);
                Geometry.Ball("Workpiece",station,new Vector3(.75f,.99f,0),new Vector3(.35f,.17f,.26f),p.imperialGold);
            }
            var item=DemoInteractable.Bind(n,DemoInteraction.Craftsman,npc.Name+" · ремесло и торговля",new Vector3(0,1,0),new Vector3(1.0f,2.1f,1.1f));item.npcId=npc.Id;
            var col=n.AddComponent<CapsuleCollider>();col.radius=.30f;col.center=new Vector3(0,.9f,0);col.height=1.8f;
            // Vendors remain facing the customer side of the stall. Craftspeople
            // keep their approved short errands and return to the service heading.
            bool stationaryVendor=fixedStall||npc.Profession==RealmProfession.Trader||npc.Profession==RealmProfession.Caravan;
            RealmTownActor.Bind(n,game,actor.avatar,rig,npc.Id,true,false,stationaryVendor?0:npc.Id=="yaromir"?2.4f:npc.Id=="ruta"?2.0f:npc.Id=="marta"?1.8f:1.35f,npc.Profession,true);
            // The empty workstation remains visible and its notice is
            // independently interactable while an apprentice-less master
            // is away. It cannot authorize purchases.
            actor.leaveNotice=Geometry.Group("Supply notice",holder.transform,new Vector3(0,0,-.8f));
            Geometry.Box("Workshop notice board",actor.leaveNotice.transform,new Vector3(0,1.0f,0),new Vector3(.74f,.50f,.12f),p.oak);
            Geometry.Box("Notice post",actor.leaveNotice.transform,new Vector3(0,.40f,0),new Vector3(.09f,.85f,.10f),p.oak);
            actor.leaveMarker=DemoInteractable.Bind(actor.leaveNotice,DemoInteraction.Craftsman,npc.Name+" · в отлучке",new Vector3(0,.80f,0),new Vector3(1.0f,1.6f,.9f));actor.leaveMarker.npcId=npc.Id;
            actor.Refresh();
        }
        void Refresh(){
            var npc=game.Economy.GetNpc(id);bool local=npc!=null&&!npc.Travelling&&npc.Location==place;
            bool absent=local&&npc.Absent;
            visual.SetActive(local&&!absent);workplace.SetActive(local);leaveNotice.SetActive(absent);
            if(absent)leaveMarker.caption=npc.Name+" · "+npc.SupplyStatus;
        }
        void Update()
        {
            refresh+=Time.deltaTime;if(refresh>2){refresh=0;Refresh();}

        }
    }
}
