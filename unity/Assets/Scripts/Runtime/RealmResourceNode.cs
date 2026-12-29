using UnityEngine;
namespace SealUnity
{
    // One finite regenerating source, not a repeatedly mintable interaction.
    public sealed class RealmResourceNode:MonoBehaviour
    {
        DemoBootstrap game;string id,material;GameObject art;DemoInteractable interaction;
        public static void Build(DemoBootstrap game,DemoPalette p,Transform root,Vector3 position,string id,string material)
        {
            if(!game.Progress.Crafting.RegisterNode(id,material))return;
            var holder=Geometry.Group("Harvest "+id,root,position);var actor=holder.AddComponent<RealmResourceNode>();
            actor.game=game;actor.id=id;actor.material=material;
            actor.art=Geometry.Group("Resource geometry",holder.transform,Vector3.zero);var n=actor.art.transform;
            if(material=="wood"||material=="resin"){
                Geometry.Scan("Fallen wood",p.stumpPrefab,n,Vector3.zero,.73f,p.stumpScan);
                Geometry.Cylinder("Loose branch",n,new Vector3(.35f,.13f,.20f),.085f,.75f,p.bark,new Vector3(80,0,45));
            }else if(material=="iron_ore"||material=="crystal"||material=="stone"||material=="charcoal"||material=="ash"){
                Geometry.Scan("Weathered mineral boulder",p.rockPrefab,n,Vector3.zero,.68f,p.rockScan);
                if(material!="stone")ImperialFrontier.Crystal(n,new Vector3(.04f,.46f,.10f),.48f,p);
            }else if(material=="pearl"||material=="scales"||material=="salt"||material=="sand"){
                Geometry.Ball("Rounded mineral bed",n,new Vector3(0,.15f,0),new Vector3(.73f,.32f,.62f),p.wall);
                for(int i=0;i<5;i++){float a=i*2.399f;Geometry.Ball("Natural luminous grains",n,new Vector3(Mathf.Cos(a)*.24f,.27f,Mathf.Sin(a)*.24f),new Vector3(.19f,.14f,.22f),material=="pearl"?p.ivory:p.imperialGold);}
            }else{
                for(int i=0;i<5;i++){
                    float a=i*2.399f;var at=new Vector3(Mathf.Cos(a)*.19f,.18f,Mathf.Sin(a)*.19f);
                    Geometry.Cylinder("Herbal stem",n,at,.018f,.36f,p.roofTeal,new Vector3(0,0,i*6-12));
                    Geometry.Ball("Botanical leaf or feather",n,at+new Vector3(.10f,.07f,.03f),new Vector3(.25f,.08f,.12f),material=="feathers"?p.ivory:p.pine);
                    Geometry.Ball("Bud",n,at+Vector3.up*.21f,new Vector3(.11f,.10f,.11f),material=="grain"?p.imperialGold:p.imperialRose);
                }
            }
            actor.interaction=DemoInteractable.Bind(holder,DemoInteraction.Resource,RealmEconomy.Catalog[material].Name,new Vector3(0,.55f,0),new Vector3(1.05f,1.10f,1.05f));
            actor.interaction.resourceId=id;actor.interaction.materialId=material;
        }
        void Update()
        {
            var node=game.Progress.Crafting.GetNode(id);if(node==null)return;
            long left=System.Math.Max(0,node.ReadyAt-game.Economy.GameMinutes);
            if(art.activeSelf!=(left==0))art.SetActive(left==0);
            interaction.caption=RealmEconomy.Catalog[material].Name+(left>0?" · восстановление "+left+" мин":" · собрать");
        }
    }
}
