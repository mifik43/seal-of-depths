using UnityEngine;
namespace SealUnity
{
    // One world actor per shop/workshop; caravans visibly disappear while traveling.
    public sealed class RealmMarketActor:MonoBehaviour
    {
        DemoBootstrap game;Kingdom place;string id;GameObject visual;Transform tool;
        float refresh;
        public static void Build(DemoBootstrap game,DemoPalette p,Transform capital,Kingdom place,RealmEconomyNpc npc,Vector3 position)
        {
            var holder=Geometry.Group("Market actor "+npc.Id,capital,position);
            var actor=holder.AddComponent<RealmMarketActor>();actor.game=game;actor.place=place;actor.id=npc.Id;
            var n=Geometry.Group(npc.Name,holder.transform,Vector3.zero);actor.visual=n;
            var rig=Geometry.Group("Craftsperson rig",n.transform,Vector3.zero).transform;
            ImperialArt.Coat(rig,p,npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith);
            ImperialArt.UniformDetails(rig,p,false);Geometry.Scan("Detailed face",p.headPrefab,rig,new Vector3(0,1.51f,0),.37f,p.skin);
            Geometry.Ball("Hair",rig,new Vector3(0,1.82f,.04f),new Vector3(.28f,.22f,.28f),p.dark);
            if(place==Kingdom.Sky)RealmWings.Create(rig,p,false);
            foreach(int side in new[]{-1,1}){
                Geometry.Ball("Tapered artisan trousers",rig,new Vector3(side*.15f,.45f,0),new Vector3(.20f,.75f,.24f),p.uniformBlue);
                Geometry.Ball("Boot",rig,new Vector3(side*.15f,.11f,-.05f),new Vector3(.22f,.22f,.35f),p.leather);
                var arm=Geometry.Group("Artisan shoulder",rig,new Vector3(side*.33f,1.39f,0)).transform;
                ImperialArt.Sleeve(arm,p,false);Geometry.Ball("Hand",arm,new Vector3(0,-.58f,0),new Vector3(.14f,.19f,.15f),p.skin);
                if(side>0)actor.tool=arm;
            }
            bool smith=npc.Profession==RealmProfession.Smith||npc.Profession==RealmProfession.Weaponsmith;
            if(smith){
                Geometry.MeshObject("Rounded anvil stand",n.transform,new Vector3(.70f,0,.2f),Geometry.Lathe("Forged support",new[]{new Vector2(.31f,0),new Vector2(.24f,.15f),new Vector2(.15f,.62f),new Vector2(.31f,.77f)},24),p.steel);
                Geometry.Ball("Anvil horn",n.transform,new Vector3(.71f,.82f,.2f),new Vector3(.83f,.21f,.31f),p.steel);
                Geometry.Cylinder("Hammer handle",actor.tool,new Vector3(0,-.50f,.14f),.035f,.43f,p.oak,new Vector3(90,0,0));
                Geometry.Ball("Forged hammer head",actor.tool,new Vector3(0,-.50f,.35f),new Vector3(.28f,.14f,.18f),p.steel);
            }else if(npc.Profession==RealmProfession.Healer||npc.Profession==RealmProfession.Alchemist){
                var jar=Geometry.MeshObject("Apothecary flask",actor.tool,new Vector3(0,-.56f,.08f),Geometry.Lathe("Curved flask",new[]{new Vector2(.07f,0),new Vector2(.13f,.06f),new Vector2(.14f,.19f),new Vector2(.06f,.30f),new Vector2(.07f,.36f)},24),p.glow);
            }else if(npc.Profession==RealmProfession.Caravan||npc.Profession==RealmProfession.Trader){
                Geometry.Scan("Trading cask",p.barrelPrefab,n.transform,new Vector3(.70f,0,0),.70f,p.barrelScan);
                Geometry.Scan("Caravan crate",p.cratePrefab,n.transform,new Vector3(-.70f,0,0),.55f,p.crateScan);
            }else{
                Geometry.Box("Handcrafted work table",n.transform,new Vector3(.75f,.50f,0),new Vector3(.85f,.85f,.45f),p.oak);
                Geometry.Ball("Workpiece",n.transform,new Vector3(.75f,.99f,0),new Vector3(.35f,.17f,.26f),p.imperialGold);
            }
            var item=DemoInteractable.Bind(n,DemoInteraction.Craftsman,npc.Name+" · ремесло и торговля",new Vector3(0,1,0),new Vector3(1.0f,2.1f,1.1f));item.npcId=npc.Id;
            var col=n.AddComponent<CapsuleCollider>();col.radius=.30f;col.center=new Vector3(0,.9f,0);col.height=1.8f;
            actor.Refresh();
        }
        void Refresh(){var npc=game.Economy.GetNpc(id);visual.SetActive(npc!=null&&!npc.Travelling&&npc.Location==place);}
        void Update()
        {
            refresh+=Time.deltaTime;if(refresh>2){refresh=0;Refresh();}
            if(visual.activeSelf&&tool)tool.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*1.6f)*18-10,0,-12);
        }
    }
}
