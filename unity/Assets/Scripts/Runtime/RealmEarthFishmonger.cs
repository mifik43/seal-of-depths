using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // One named civilian at the approved fish row. Her stall and conversation
    // are local art/atmosphere; the economy still has no fish commodity or
    // new merchant save record. Do not impersonate Savely or open his shop.
    public static class RealmEarthFishmonger
    {
        public const string Id="earth_fishmonger_aksinya";
        public const string Name="Аксинья";
        public const string Greeting="Первый улов уже на прилавке. У Златицы с самого утра людно; жду следующую лодку.";
        public const string StallRoot="L2 · Рыбный ряд Аксиньи";
        public static RealmEarthCapitalLayout.Point Home {
            get {var q=RealmEarthCapitalLayout.Get("Л2");return new RealmEarthCapitalLayout.Point(q.X+1.15f,q.Z-.85f);}
        }
        // Original small closed fish sculpture, no pickup, inventory item,
        // catch simulation or imported protected assets. Local metre geometry.
        static Mesh FishBody(){
            const int sides=12;
            float[] x={-.17f,-.135f,-.07f,.015f,.085f,.145f,.17f};
            float[] h={.008f,.018f,.040f,.049f,.043f,.025f,.009f};
            float[] w={.006f,.012f,.026f,.034f,.028f,.018f,.007f};
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<x.Length;i++)for(int j=0;j<sides;j++){
                double a=2*Math.PI*j/sides;v.Add(new Vector3(x[i],h[i]*(float)Math.Cos(a),w[i]*(float)Math.Sin(a)));
                uv.Add(new Vector2((float)i/(x.Length-1),(float)j/sides));
            }
            for(int i=0;i<x.Length-1;i++)for(int j=0;j<sides;j++){
                int k=(j+1)%sides,a=i*sides+j,b=i*sides+k,c=(i+1)*sides+k,d=(i+1)*sides+j;
                t.AddRange(new[]{a,b,c,a,c,d});
            }
            int left=v.Count;v.Add(new Vector3(x[0],0,0));uv.Add(new Vector2(0,0));
            int right=v.Count;v.Add(new Vector3(x[x.Length-1],0,0));uv.Add(new Vector2(1,1));
            for(int j=0;j<sides;j++){int k=(j+1)%sides;t.AddRange(new[]{left,k,j,right,(x.Length-1)*sides+j,(x.Length-1)*sides+k});}
            return Geometry.Make("Original fish body",v,uv,t);
        }
        // Thin biconvex triangular fins: closed four-sided solid, not
        // billboard or dangling detached body parts.
        static Mesh FishFin(string name,Vector3 a,Vector3 b,Vector3 c){
            var n=Vector3.Cross(b-a,c-a).normalized*.0022f;var mid=(a+b+c)/3f;
            var v=new List<Vector3>{a,b,c,mid+n,mid-n};
            var u=new List<Vector2>{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(.5f,.5f),new Vector2(.5f,.5f)};
            var t=new List<int>{0,1,3,1,2,3,2,0,3,1,0,4,2,1,4,0,2,4};
            return Geometry.Make(name,v,u,t);
        }
        static void DisplayFish(Transform tray,DemoPalette p,Mesh body,Mesh tailA,Mesh tailB,Mesh dorsal,Vector3 pos,float scale,float yaw){
            var g=Geometry.Group("Market fish display (decoration)",tray,pos).transform;
            g.localScale=Vector3.one*scale;g.localRotation=Quaternion.Euler(90,yaw,0);
            Geometry.MeshObject("Silver fish body",g,Vector3.zero,body,p.steel);
            Geometry.MeshObject("Upper fork of tail",g,Vector3.zero,tailA,p.roofTeal);
            Geometry.MeshObject("Lower fork of tail",g,Vector3.zero,tailB,p.roofTeal);
            Geometry.MeshObject("Dorsal fin",g,Vector3.zero,dorsal,p.roofTeal);
            foreach(float side in new[]{-1f,1f}){
                Geometry.Ball("Small fish eye",g,new Vector3(.135f,.008f,side*.018f),new Vector3(.012f,.012f,.012f),p.dark);
            }
        }
        public static void Build(DemoBootstrap game,DemoPalette palette,Transform capital)
        {
            if(!RealmEarthCapitalArt.IsExpanded(capital)||capital.Find(StallRoot))return;
            // Do not spawn a generic clone in place of the specific approved
            // character when an imported resource is unavailable.
            if(!RealmAuthoredHuman.TryGet(RealmAuthoredHuman.Variant.Fisherwoman,palette,out _))return;
            var plot=RealmEarthCapitalLayout.Get("Л2");
            var stall=Geometry.Group(StallRoot,capital,RealmEarthCapitalArt.At(plot.Center)).transform;
            // Human-scale timber stand, with the seller and clear conversation
            // route on its east side. Displayed fish are decorative; no actual inventory changes.
            foreach(float x in new[]{-2.4f,2.4f})foreach(float z in new[]{-1.6f,1.6f}){
                Geometry.Box("Oak canopy upright",stall,new Vector3(x,1.2f,z),new Vector3(.13f,2.4f,.13f),palette.oak,true);
                Geometry.Box("Stone upright footing",stall,new Vector3(x,.08f,z),new Vector3(.25f,.16f,.25f),palette.wall,true);
            }
            foreach(float z in new[]{-1.6f,1.6f})
                Geometry.Box("Oak cross beam",stall,new Vector3(0,2.35f,z),new Vector3(5.05f,.14f,.13f),palette.oak);
            // A peaked two-panel canopy and an honest low counter, not a
            // full invisible blocking volume across the visitor's aisle.
            foreach(float side in new[]{-1f,1f}){
                Geometry.Box("Sloped indigo linen awning",stall,new Vector3(0,2.66f,side*.9f),new Vector3(5.24f,.065f,1.98f),palette.roofTeal,true,new Vector3(side*19f,0,0));
                Geometry.Box("Woven awning valance",stall,new Vector3(0,2.20f,side*1.83f),new Vector3(5.24f,.24f,.055f),palette.cloth);
                for(int stripe=-2;stripe<=2;stripe++)
                    Geometry.Box("Linen awning stripe",stall,new Vector3(stripe*.96f,2.703f,side*.9f),new Vector3(.16f,.018f,1.98f),palette.ivory,false,new Vector3(side*19f,0,0));
                for(int scallop=-6;scallop<=6;scallop++)
                    Geometry.Ball("Soft rounded valance hem",stall,new Vector3(scallop*.386f,2.085f,side*1.83f),new Vector3(.40f,.13f,.06f),palette.cloth);

            }
            Geometry.Box("Fish counter wood board",stall,new Vector3(-1.25f,.88f,.28f),new Vector3(2.0f,.12f,.85f),palette.oak,true);
            foreach(float x in new[]{-2.10f,-.40f})foreach(float z in new[]{-.04f,.60f})
                Geometry.Box("Counter leg",stall,new Vector3(x,.43f,z),new Vector3(.12f,.86f,.12f),palette.oak,true);
            Geometry.Box("Clean linen tray",stall,new Vector3(-1.25f,.963f,.25f),new Vector3(1.50f,.035f,.64f),palette.ivory);
            // The first catch is a still-life on a shallow lined tray.
            Geometry.Box("Tray front lip",stall,new Vector3(-1.25f,1.005f,.585f),new Vector3(1.55f,.08f,.055f),palette.oak);
            Geometry.Box("Tray back lip",stall,new Vector3(-1.25f,1.005f,-.085f),new Vector3(1.55f,.08f,.055f),palette.oak);
            foreach(float x in new[]{-2.0f,-.50f})Geometry.Box("Tray side lip",stall,new Vector3(x,1.005f,.25f),new Vector3(.055f,.08f,.70f),palette.oak);
            var bodyMesh=FishBody();
            var tailA=FishFin("Fish upper tail",new Vector3(-.155f,0,0),new Vector3(-.248f,.052f,0),new Vector3(-.218f,0,0));
            var tailB=FishFin("Fish lower tail",new Vector3(-.155f,0,0),new Vector3(-.218f,0,0),new Vector3(-.248f,-.052f,0));
            var dorsal=FishFin("Fish dorsal fin",new Vector3(-.042f,.037f,0),new Vector3(.008f,.095f,0),new Vector3(.065f,.037f,0));
            for(int i=0;i<6;i++)DisplayFish(stall,palette,bodyMesh,tailA,tailB,dorsal,new Vector3(-1.70f+.43f*(i%3),1.012f,.10f+.28f*(i/3)),.78f+.06f*(i%3),i%2==0?7f:-8f);
            Geometry.Scan("Covered fish barrel",palette.barrelPrefab,stall,new Vector3(-1.75f,0,-1.05f),.61f,palette.barrelScan);
            Geometry.Box("Front counter wooden sign",stall,new Vector3(-1.25f,.53f,.72f),new Vector3(1.28f,.33f,.08f),palette.oak);
            Geometry.Box("Brass sign border",stall,new Vector3(-1.25f,.53f,.771f),new Vector3(1.16f,.25f,.025f),palette.imperialGold);
            Geometry.Box("Indigo sign inset",stall,new Vector3(-1.25f,.53f,.787f),new Vector3(1.05f,.19f,.018f),palette.imperialTeal);

            var n=Geometry.Group(Name+" · рыбная торговка",stall,new Vector3(1.15f,0,-.85f));
            var rig=Geometry.Group("Original R16 fishmonger rig",n.transform,Vector3.zero).transform;
            var avatar=RealmVisualAvatar.Build(rig,palette,false,RealmVisualAvatar.Style.Artisan,RealmAuthoredHuman.Variant.Fisherwoman);
            var talk=DemoInteractable.Bind(n,DemoInteraction.CitizenTalk,Name+" · рыбная торговка",Vector3.up,new Vector3(1.0f,2.1f,1.1f));talk.npcId=Id;
            var body=n.AddComponent<CapsuleCollider>();body.center=new Vector3(0,.84f,0);body.radius=.29f;body.height=1.68f;
            RealmTownActor.Bind(n,game,avatar,rig,Id,true,false,.55f,RealmProfession.Trader);
        }
    }
}
