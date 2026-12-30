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
            actor.avatar=RealmVisualAvatar.Build(rig,p,npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith,RealmVisualAvatar.MarketStyle(npc.Name,npc.Profession==RealmProfession.Healer||npc.Profession==RealmProfession.Alchemist?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Artisan),RealmAuthoredHuman.MarketPilot(npc.Id));
            actor.tool=actor.avatar.RightHand;
            if(place==Kingdom.Sky)RealmWings.Create(rig,p,false);
            bool smith=npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith;
            if(smith){
                RealmForgeArt.Build("anvil",station,new Vector3(.70f,0,.2f),p);
                var grip=actor.avatar.EnableSmithHammerGrip();
                if(grip)RealmForgeArt.Build("hammer",grip,Vector3.zero,p,.48f);
                else RealmForgeArt.Build("hammer",actor.tool,Vector3.zero,p,.48f,Quaternion.Euler(90,0,0));
            }else if(npc.Profession==RealmProfession.Healer||npc.Profession==RealmProfession.Alchemist){
                var jar=Geometry.MeshObject("Apothecary flask",actor.tool,new Vector3(0,0,.08f),Geometry.Lathe("Curved flask",new[]{new Vector2(.07f,0),new Vector2(.13f,.06f),new Vector2(.14f,.19f),new Vector2(.06f,.30f),new Vector2(.07f,.36f)},24),p.glow);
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
            RealmTownActor.Bind(n,game,actor.avatar,rig,npc.Id,true,false,fixedStall?0:1.35f,npc.Profession);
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
