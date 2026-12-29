using UnityEngine;
using System.Collections.Generic;

namespace SealUnity
{
    // Original new explorable area and an open-roof tactical-friendly dungeon.
    public static class ImperialFrontier
    {
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Boundary(Transform root,Vector3 center,Vector3 size)
        { var b=Geometry.Group("Frontier boundary",root,center).AddComponent<BoxCollider>();b.size=size; }
        static void Gateway(Transform root,Vector3 at,DemoPalette p,DemoInteraction action,string caption)
        {
            var n=Geometry.Group(caption,root,at);
            foreach(int s in new[]{-1,1}){
                Geometry.MeshObject("Carved gate pillar",n.transform,V(s*1.6f,0,0),Geometry.Lathe("Rounded gate support",new[]{
                    new Vector2(.42f,0),new Vector2(.42f,.18f),new Vector2(.27f,.32f),new Vector2(.23f,2),new Vector2(.38f,2.18f)},24),p.wall);
                Geometry.Ball("Finial",n.transform,V(s*1.6f,2.48f,0),V(.5f,.5f,.5f),p.imperialGold);
            }
            Geometry.MeshObject("Round stone gateway",n.transform,V(0,2.1f,0),ImperialArt.ArchTrim(1.9f,.42f,.72f),p.ivory);
            Geometry.Ball("Gateway seal",n.transform,V(0,3.8f,-.41f),V(.32f,.32f,.13f),p.glow);
            DemoInteractable.Bind(n,action,caption,V(0,1.05f,0),V(2.8f,2.1f,1.3f));
        }
        static void Sun(Transform root,DemoPalette p,bool vault)
        {
            var n=Geometry.Group("Frontier lighting",root,Vector3.zero);n.transform.rotation=Quaternion.Euler(52,-32,0);
            var light=n.AddComponent<Light>();light.type=LightType.Directional;light.color=vault?new Color(.44f,.56f,1):new Color(1,.90f,.77f);
            light.intensity=vault?.65f:1.55f;light.shadows=LightShadows.Hard;
        }
        public static void TownExit(Transform root,DemoPalette p)
        {Gateway(root,V(0,0,-18.5f),p,DemoInteraction.ToForest,"Дорога в Берёзовую слободу");}
        public static void Forest(Transform root,DemoPalette p)
        {
            Sun(root,p,false);
            Geometry.MeshObject("Painted forest floor",root,Vector3.zero,Geometry.Terrain(42,44,55,55,(x,z)=>Height(x,z),.42f),p.forest,true);
            Geometry.MeshObject("Old stone path",root,V(0,.026f,0),Geometry.Terrain(3.4f,35,7,43,(x,z)=>Height(x,z),.65f),p.cobble);
            Boundary(root,V(-21,2.5f,0),V(.6f,5,44));Boundary(root,V(21,2.5f,0),V(.6f,5,44));
            Boundary(root,V(0,2.5f,-22),V(42,5,.6f));Boundary(root,V(0,2.5f,22),V(42,5,.6f));
            Gateway(root,V(0,0,-18.5f),p,DemoInteraction.ToTown,"Вернуться в Речную Гавань");
            Gateway(root,V(0,0,18.5f),p,DemoInteraction.ToVault,"Войти в Янтарную обитель");
            var random=new System.Random(905);
            for(int i=0;i<20;i++){
                float sx=i%2==0?-1:1;
                float x=sx*(5+(float)random.NextDouble()*14),z=-17+(float)random.NextDouble()*34;
                Birch(root,V(x,Height(x,z),z),4.3f+(float)random.NextDouble()*2.2f,p,random);
            }
            // Small manor watch station, rest altar and stylised crystalline boulders.
            ImperialArt.Mansion(root,V(-9,Height(-9,-7),-7),false,p);
            ImperialArt.LanternPost(root,V(2.6f,Height(2.6f,-13),-13),p);
            ImperialArt.LanternPost(root,V(-2.6f,Height(-2.6f,12),12),p);
            var shrine=Geometry.Group("Roadside amber shrine",root,V(4,Height(4,-9),-9));
            Geometry.MeshObject("Rounded stone pedestal",shrine.transform,Vector3.zero,Geometry.Lathe("Shrine",new[]{new Vector2(.65f,0),new Vector2(.48f,.17f),new Vector2(.34f,.36f),new Vector2(.37f,.91f),new Vector2(.57f,1.04f)},32),p.wall);
            Crystal(shrine.transform,V(0,1.06f,0),.7f,p);
            DemoInteractable.Bind(shrine,DemoInteraction.Heal,"Дорожный источник · восстановление",V(0,.8f,0),V(1.4f,1.6f,1.4f));
            foreach(var pos in new[]{V(5,0,7),V(-5,0,11),V(13,0,12),V(-11,0,16)}){
                var stone=V(pos.x,Height(pos.x,pos.z),pos.z);
                Geometry.Scan("Large weathered granite",p.rockPrefab,root,stone,1.2f,p.rockScan,true);
                Crystal(root,stone+V(.15f,.87f,.1f),.65f,p);
            }
        }
        public static float Height(float x,float z)
        {float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,12,Mathf.Abs(x)));return mask*(.35f+.35f*Mathf.Sin(x*.37f+z*.13f)+.22f*Mathf.Cos(z*.32f));}
        static void Birch(Transform root,Vector3 at,float h,DemoPalette p,System.Random rng)
        {
            var n=Geometry.Group("Birch silhouette",root,at).transform;
            Geometry.MeshObject("Pale curved trunk",n,Vector3.zero,Geometry.Lathe("Birch trunk",new[]{new Vector2(.23f,0),new Vector2(.19f,.6f),new Vector2(.13f,h*.65f),new Vector2(.03f,h)},20),p.ivory);
            // Real branching boughs and thick layered cutout foliage.
            for(int i=0;i<7;i++){
                float a=i*2.399f;var end=V(Mathf.Cos(a)*h*.26f,h*(.65f+(i%3)*.10f),Mathf.Sin(a)*h*.26f);
                var start=V(0,h*.45f,0);var branch=Geometry.Cylinder("Birch bough",n,(end+start)*.5f,.055f,(end-start).magnitude,p.ivory);
                branch.transform.localRotation=Quaternion.FromToRotation(Vector3.up,end-start);
            }
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<48;i++){
                float a=(float)rng.NextDouble()*Mathf.PI*2;
                float r=h*(.1f+(float)rng.NextDouble()*.24f);
                var center=V(Mathf.Cos(a)*r,h*(.62f+(float)rng.NextDouble()*.4f),Mathf.Sin(a)*r);
                Vector3 side=V(Mathf.Cos(a),0,Mathf.Sin(a))*h*.20f;
                Vector3 rise=V(0,h*.18f,0);
                Geometry.Quad(v,u,t,center-side-rise,center-side+rise,center+side+rise,center+side-rise,Vector2.one);
            }
            Geometry.MeshObject("Birch crown",n,Vector3.zero,Geometry.Make("Batched leaf clusters",v,u,t),p.leaf);
            var cap=n.gameObject.AddComponent<CapsuleCollider>();cap.radius=.23f;cap.center=V(0,h*.25f,0);cap.height=h*.5f;
        }
        public static GameObject Crystal(Transform root,Vector3 at,float height,DemoPalette p)
        {
            var group=Geometry.Group("Amber crystal cluster",root,at);
            for(int i=0;i<5;i++){
                float a=i*2.399f,h=height*(i==0?1:.52f+.07f*i);
                var crystal=Geometry.MeshObject("Faceted enchanted amber",group.transform,i==0?Vector3.zero:V(Mathf.Cos(a)*height*.2f,0,Mathf.Sin(a)*height*.2f),Geometry.Lathe("Faceted mineral",new[]{new Vector2(.08f*h,0),new Vector2(.24f*h,h*.25f),new Vector2(.17f*h,h*.75f),new Vector2(.002f,h)},6),i==0?p.glow:p.imperialGold);
                crystal.transform.localRotation=Quaternion.Euler(i==0?0:17,a*Mathf.Rad2Deg,i==0?0:25);
            }
            return group;
        }
        public static void Vault(Transform root,DemoPalette p)
        {
            Sun(root,p,true);
            Geometry.MeshObject("Amber sanctum floor",root,Vector3.zero,Geometry.Terrain(24,36,25,37,(x,z)=>0,.70f),p.cobble,true);
            foreach(int side in new[]{-1,1}){
                Geometry.Box("Thick ruin side wall",root,V(side*12,1.45f,0),V(.75f,2.9f,36),p.wall,true);
                Geometry.Box("End wall",root,V(0,1.45f,side*18),V(24,2.9f,.75f),p.wall,true);
            }
            // A sequence of three chambers with open arches and real barriers.
            foreach(float z in new[]{-6f,4f}){
                foreach(int side in new[]{-1,1}){
                    Geometry.Box("Chamber partition",root,V(side*7.7f,1.45f,z),V(8.5f,2.9f,.85f),p.wall,true);
                    Geometry.MeshObject("Carved partition pier",root,V(side*3.1f,0,z),Geometry.Lathe("Vault pier",new[]{new Vector2(.6f,0),new Vector2(.44f,.24f),new Vector2(.28f,.42f),new Vector2(.35f,2.6f),new Vector2(.62f,2.82f)},28),p.ivory);
                }
                var arch=Geometry.MeshObject("Curved ceremonial doorway",root,V(0,2.3f,z),ImperialArt.ArchTrim(1.9f,.21f,.54f),p.ivory);arch.transform.localScale=V(1.65f,.7f,1);
            }
            for(int i=0;i<8;i++){
                float z=-13+i*3.6f;float x=i%2==0?-9.2f:9.2f;
                var pedestal=Geometry.Group("Rune brazier",root,V(x,0,z));
                Geometry.MeshObject("Brazier bowl",pedestal.transform,Vector3.zero,Geometry.Lathe("Rounded altar bowl",new[]{new Vector2(.46f,0),new Vector2(.30f,.19f),new Vector2(.19f,.62f),new Vector2(.45f,.85f),new Vector2(.52f,1.05f)},24),p.wall);
                Crystal(pedestal.transform,V(0,1.05f,0),.65f,p);
                if(i%2==0){var light=pedestal.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.58f,.24f);light.range=7;light.intensity=2.2f;}
            }
            // Final arena, raised mosaic rim and large mineral centerpiece.
            Geometry.MeshObject("Circular sanctuary rim",root,V(0,.015f,11),Geometry.Lathe("Raised gold inlay",new[]{new Vector2(4.05f,0),new Vector2(4.05f,.06f),new Vector2(3.82f,.06f),new Vector2(3.82f,0)},48),p.imperialGold);
            Crystal(root,V(-5.4f,0,12),2.6f,p);Crystal(root,V(5.4f,0,12),2.3f,p);
            Gateway(root,V(0,0,-16.3f),p,DemoInteraction.ToForest,"Вернуться в Берёзовую слободу");
            var chest=Geometry.Group("Imperial amber reliquary",root,V(0,0,15.2f));
            Geometry.Box("Reliquary base",chest.transform,V(0,.22f,0),V(1.15f,.44f,.78f),p.oak,true);
            var lid=Geometry.Group("Rounded hinged lid",chest.transform,V(0,.44f,.39f));
            for(int j=0;j<12;j++){
                float a=Mathf.PI*j/11;
                Geometry.Box("Curved lid band",lid.transform,V(0,Mathf.Sin(a)*.25f,-.39f+Mathf.Cos(a)*.39f),V(1.19f,.085f,.13f),j%3==0?p.imperialGold:p.oak,false,V(a*Mathf.Rad2Deg-90,0,0));
            }
            var loot=Crystal(chest.transform,V(0,.46f,0),.28f,p);
            var inter=DemoInteractable.Bind(chest,DemoInteraction.VaultChest,"Янтарный реликварий",V(0,.62f,0),V(1.8f,1.4f,1.25f));inter.lid=lid.transform;inter.loot=loot;
        }
    }
}
