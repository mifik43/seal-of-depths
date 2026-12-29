using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Four original capital dungeons, authored for a low-overhead tactical view.
    // The game owns encounters, traversal, relics and breath/flight mechanics.
    public static class RealmDungeonArt
    {
        public const float Width=24f, Depth=36f;
        public static readonly Vector3 Spawn=new Vector3(0,.12f,-13);
        public static readonly Vector3 Boss=new Vector3(0,0,10);
        public static readonly Vector3 Relic=new Vector3(0,0,15);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        public static void Build(Transform root,DemoPalette p,Kingdom realm)
        {
            Material floor,wall,trim;
            switch(realm){
                case Kingdom.Earth: floor=p.cobble;wall=p.wall;trim=p.imperialRose;break;
                case Kingdom.Sky: floor=p.plaster;wall=p.ivory;trim=p.roofTeal;break;
                case Kingdom.Water: floor=p.slate;wall=p.imperialTeal;trim=p.windowBlue;break;
                case Kingdom.Underground: floor=p.slate;wall=p.rockScan;trim=p.steel;break;
                default:throw new ArgumentOutOfRangeException(nameof(realm));
            }
            Geometry.MeshObject("Walkable dungeon slab",root,Vector3.zero,
                Geometry.Terrain(Width,Depth,25,37,(x,z)=>0,.70f),floor,true);
            Geometry.MeshObject("Processional path",root,V(0,.025f,0),
                Geometry.Terrain(6,Depth-.8f,7,37,(x,z)=>0,.56f),realm==Kingdom.Sky?p.ivory:p.cobble);
            // A physical, low parapet prevents leaving the authored dungeon.
            // No overhead roof or opaque ceiling can obstruct the tactical camera.
            foreach(int s in new[]{-1,1}){
                Geometry.Box("Perimeter masonry",root,V(s*11.72f,.89f,0),V(.56f,1.78f,35.9f),wall,true);
                Geometry.Box("End wall",root,V(0,.89f,s*17.73f),V(23.95f,1.78f,.54f),wall,true);
                Geometry.Box("Parapet moulding",root,V(s*11.72f,1.76f,0),V(.79f,.18f,35.65f),trim);
            }
            foreach(float z in new[]{-6f,3f}) Partition(root,z,p,wall,trim);
            // All floor ornamentation is a render-only, thin raised mosaic.
            // It never changes the collision surface or consumes traversal space.
            ArenaSeal(root,V(0,.039f,10f),p,trim);
            switch(realm){
                case Kingdom.Earth: BuildKingSink(root,p);break;
                case Kingdom.Sky: BuildSkyForge(root,p);break;
                case Kingdom.Water: BuildSenate(root,p);break;
                case Kingdom.Underground: BuildFoundry(root,p);break;
            }
            RealmEnvironmentArt.Dungeon(root,p,(int)realm);
        }

        static GameObject Profile(string name,Transform root,Vector3 pos,Material mat,int sides,params Vector2[] rows)
            =>Geometry.MeshObject(name,root,pos,Geometry.Lathe(name,rows,sides),mat);

        static void ColliderBox(Transform root,Vector3 center,Vector3 size)
        {
            var c=Geometry.Group("Solid scenery collider",root,center).AddComponent<BoxCollider>();c.size=size;
        }

        static void Pillar(Transform root,Vector3 at,float h,float radius,Material stone,Material trim)
        {
            Profile("Turned ornamental pier",root,at,stone,18,
                new Vector2(radius*1.35f,0),new Vector2(radius*1.35f,.13f),
                new Vector2(radius,.25f),new Vector2(radius*.80f,h-.28f),
                new Vector2(radius*1.26f,h-.13f),new Vector2(radius*1.32f,h));
            Geometry.Cylinder("Pier crown",root,at+V(0,h,0),radius*1.38f,.12f,trim);
            Geometry.Cylinder("Pier plinth",root,at+V(0,.10f,0),radius*1.40f,.09f,trim);
            ColliderBox(root,at+V(0,h*.5f,0),V(radius*2.35f,h,radius*2.35f));
        }

        static void Partition(Transform root,float z,DemoPalette p,Material wall,Material trim)
        {
            // Centre opening from x=-3.48 to +3.48. Even the widest ornament
            // remains outside x±3 and does not interfere with enemy wayfinding.
            foreach(int s in new[]{-1,1}){
                Geometry.Box("Dividing chamber wing",root,V(s*7.7f,.77f,z),V(7.98f,1.54f,.66f),wall,true);
                Geometry.Box("Partition cornice",root,V(s*7.7f,1.53f,z),V(8.13f,.19f,.86f),trim);
                Pillar(root,V(s*4.04f,0,z),2.65f,.38f,wall,p.imperialGold);
                Geometry.Ball("Gate finial",root,V(s*4.04f,2.88f,z),V(.38f,.40f,.38f),p.imperialGold);
            }
        }

        static Mesh RibbonRing(float radius,float width,int segments,int pieces=1)
        {
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            float inner=radius-width;
            for(int i=0;i<segments;i++){
                if(pieces>1&&(i/(segments/pieces))%2!=0)continue;
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                Vector3 P(float r,float angle)=>V(r*Mathf.Cos(angle),0,r*Mathf.Sin(angle));
                Geometry.Quad(v,u,t,P(inner,a),P(inner,b),P(radius,b),P(radius,a),Vector2.one);
            }
            return Geometry.Make("Circular horizontal mosaic",v,u,t);
        }

        static void ArenaSeal(Transform root,Vector3 at,DemoPalette p,Material color)
        {
            Geometry.MeshObject("Outer boss mosaic",root,at,RibbonRing(4.0f,.16f,52),p.imperialGold);
            Geometry.MeshObject("Segmented heraldic mosaic",root,at+V(0,.002f,0),RibbonRing(3.64f,.35f,48,8),color);
            Geometry.MeshObject("Inner ring",root,at+V(0,.004f,0),RibbonRing(1.40f,.11f,36),p.imperialGold);
            var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4,b=a+.08f,c=a-.08f;
                Vector3 P(float r,float angle)=>V(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r);
                Geometry.Quad(v,uv,tr,P(.30f,c),P(1.20f,c),P(1.20f,b),P(.30f,b),Vector2.one);
            }
            Geometry.MeshObject("Eight ray heraldic inlay",root,at+V(0,.007f,0),Geometry.Make("Heraldic inlay",v,uv,tr),p.imperialGold);
        }

        static void Lantern(Transform root,Vector3 at,DemoPalette p,Material support)
        {
            Profile("Carved brazier stand",root,at,support,16,
                new Vector2(.42f,0),new Vector2(.38f,.16f),new Vector2(.14f,.38f),
                new Vector2(.16f,.98f),new Vector2(.44f,1.13f),new Vector2(.49f,1.29f),new Vector2(.34f,1.37f));
            Geometry.Ball("Glowing lantern heart",root,at+V(0,1.43f,0),V(.48f,.49f,.48f),p.glow);
            Profile("Finial lantern cap",root,at+V(0,1.68f,0),p.imperialGold,12,
                new Vector2(.31f,0),new Vector2(.22f,.13f),new Vector2(.02f,.25f));
        }

        static void BuildKingSink(Transform r,DemoPalette p)
        {
            // Collapsed royal gallery: tapered marble columns and broken
            // vault ribs frame the path without closing the dungeon overhead.
            foreach(int s in new[]{-1,1}){
                for(int i=0;i<3;i++){
                    float z=-13+i*5.1f;
                    Pillar(r,V(s*8.7f,0,z),2.1f+i*.29f,.42f,p.wall,p.imperialGold);
                    Lantern(r,V(s*5.7f,0,z+1.25f),p,p.ivory);
                }
                var ruin=Geometry.Group("Ruin of the royal arcade",r,V(s*9.15f,0,10.6f)).transform;
                Pillar(ruin,V(-1.5f,0,0),3.05f,.39f,p.ivory,p.imperialGold);
                Pillar(ruin,V(1.5f,0,0),3.05f,.39f,p.ivory,p.imperialGold);
                Geometry.MeshObject("Fallen royal arcade crown",ruin,V(0,3.0f,0),
                    ImperialArt.ArchTrim(1.84f,.30f,.39f),p.ivory);
                Geometry.Scan("Weathered royal palace rubble",p.rockPrefab,r,V(s*8.4f,0,-1.62f),1.25f,p.rockScan,true);
                var fall=Profile("Fallen fluted column segment",r,V(s*9.1f,.4f,5.75f),p.ivory,16,
                    new Vector2(.45f,0),new Vector2(.40f,.18f),new Vector2(.35f,1.65f),
                    new Vector2(.42f,1.80f));
                fall.transform.localRotation=Quaternion.Euler(0,0,s*78);
                fall.AddComponent<MeshCollider>().sharedMesh=fall.GetComponent<MeshFilter>().sharedMesh;
                // Gold/rose imperial tomb plaques on the rear corners.
                Geometry.Box("Broken memorial stele",r,V(s*7.9f,1.1f,16.75f),V(2.0f,2.2f,.43f),p.imperialRose,true);
                Geometry.Box("Gilded memorial inset",r,V(s*7.9f,1.3f,16.50f),V(1.55f,1.5f,.07f),p.imperialGold);
            }
            // Royal crest backdrop stands behind, never in front of relic spot.
            Geometry.Box("Sealed throne-wall niche",r,V(0,1.30f,17.42f),V(4.65f,2.60f,.18f),p.imperialRose);
            Geometry.MeshObject("Regent's broken gilded arch",r,V(0,1.65f,17.28f),
                ImperialArt.ArchTrim(2.05f,.28f,.24f),p.imperialGold);
        }

        // Curving Chinese-inspired tiled pavilion roofs. Adjacent grid strips
        // form one actual 3D mesh with raised corners and a small gold eave.
        static Mesh PagodaRoof(float radius,float rise,bool eaves)
        {
            var v=new List<Vector3>();var u=new List<Vector2>();var tri=new List<int>();
            int rows=eaves?2:8,cols=10;
            for(int side=0;side<4;side++){
                int start=v.Count;float a=side*Mathf.PI*.5f;
                for(int j=0;j<=rows;j++){
                    float t=eaves?Mathf.Lerp(.91f,1,j/(float)rows):j/(float)rows;
                    float r=Mathf.Lerp(radius*.05f,radius,t);
                    for(int i=0;i<=cols;i++){
                        float q=2f*i/cols-1;
                        float x=q*r,z=r;
                        float y=rise*Mathf.Pow(1-t,1.55f)+.10f+
                            .35f*Mathf.Pow(t,5)*Mathf.Pow(Mathf.Abs(q),3)+(eaves?.018f:0);
                        v.Add(V(x*Mathf.Cos(a)+z*Mathf.Sin(a),y,-x*Mathf.Sin(a)+z*Mathf.Cos(a)));
                        u.Add(new Vector2(i/(float)cols,t));
                    }
                }
                for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
                    int k=start+j*(cols+1)+i,l=k+cols+1;
                    tri.Add(k);tri.Add(l);tri.Add(k+1);
                    tri.Add(k+1);tri.Add(l);tri.Add(l+1);
                }
            }
            return Geometry.Make("Upturned curved pagoda tiles",v,u,tri);
        }

        static void SkyPavilion(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Open sky forge pavilion",root,at).transform;
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                Pillar(n,V(x*1.3f,0,z*1.3f),2.55f,.18f,p.ivory,p.imperialGold);
            Geometry.MeshObject("Upturned jade tiled eaves",n,V(0,2.62f,0),PagodaRoof(1.9f,1.0f,false),p.roofTeal);
            Geometry.MeshObject("Gilded roof-edge strip",n,V(0,2.62f,0),PagodaRoof(1.9f,1.0f,true),p.imperialGold);
            Geometry.Ball("Pavilion apex jewel",n,V(0,3.88f,0),V(.35f,.35f,.35f),p.imperialGold);
            var bell=Profile("Curved cast bronze ceremonial bell",n,V(0,.86f,0),p.imperialGold,22,
                new Vector2(.70f,0),new Vector2(.72f,.10f),new Vector2(.53f,.22f),
                new Vector2(.36f,.56f),new Vector2(.30f,1.12f),new Vector2(.19f,1.28f));
            Geometry.Ball("Bell clapper",bell.transform,V(0,-.02f,0),V(.20f,.30f,.20f),p.steel);
            Geometry.Box("Suspension beam",n,V(0,2.21f,0),V(.25f,.40f,2.7f),p.oak);
            // Keep the decorative bell from becoming a walk-through obstacle.
            ColliderBox(n,V(0,1.36f,0),V(1.42f,1.28f,1.42f));
        }

        static void BuildSkyForge(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                SkyPavilion(r,V(s*8.3f,0,-10.65f),p);
                SkyPavilion(r,V(s*8.8f,0,12.1f),p);
                foreach(float z in new[]{-2.7f,6.35f}){
                    var n=Geometry.Group("Flight beacon brazier",r,V(s*6.8f,0,z)).transform;
                    Lantern(n,Vector3.zero,p,p.ivory);
                    Geometry.MeshObject("Luminous aerial sigil",n,V(0,.04f,0),RibbonRing(.72f,.11f,28),p.imperialGold);
                }
                // Outside the colliding parapet, suspended rocks silhouette
                // the open air without risking navigation.
                foreach(float z in new[]{-14f,1f,14f})
                    Profile("Suspended floating shard",r,V(s*13.8f,-3.0f,z),p.rockScan,12,
                        new Vector2(.03f,0),new Vector2(.78f,1.3f),new Vector2(1.4f,2.6f),
                        new Vector2(1.22f,3.35f),new Vector2(.10f,3.7f));
            }
        }

        static void Coral(Transform root,Vector3 at,DemoPalette p,bool pink)
        {
            var n=Geometry.Group("Sunken coral cluster",root,at).transform;
            for(int i=0;i<5;i++){
                float angle=i*2.399963f,len=.54f+(i%3)*.22f;
                var b=Profile("Tapered sea coral branch",n,V(Mathf.Cos(angle)*.17f,0,Mathf.Sin(angle)*.17f),
                    pink?p.imperialRose:p.roofTeal,8,
                    new Vector2(.11f,0),new Vector2(.10f,len*.3f),new Vector2(.056f,len*.70f),new Vector2(.016f,len));
                b.transform.localRotation=Quaternion.Euler(23+i*4,angle*Mathf.Rad2Deg,-17);
            }
        }

        static void SenateBench(Transform root,Vector3 at,float yaw,DemoPalette p)
        {
            var n=Geometry.Group("Marble senator bench",root,at).transform;
            n.localRotation=Quaternion.Euler(0,yaw,0);
            Geometry.Box("Curved gallery seat",n,V(0,.50f,0),V(2.4f,.22f,.62f),p.ivory,true);
            Geometry.Box("Senate seat pedestal",n,V(0,.23f,0),V(1.75f,.45f,.46f),p.wall,true);
            Geometry.Box("Blue lacquered backrest",n,V(0,.84f,.26f),V(2.3f,.50f,.20f),p.windowBlue,true);
            Geometry.Box("Seat gilded crown",n,V(0,1.10f,.26f),V(2.38f,.10f,.24f),p.imperialGold);
        }

        static void BuildSenate(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                for(int i=0;i<4;i++){
                    var at=V(s*8.5f,0,-13+i*8.8f);
                    Pillar(r,at,2.55f,.45f,p.imperialTeal,p.imperialGold);
                    Coral(r,at+V(s*1.15f,0,.9f),p,(i%2)==0);
                }
                for(int i=0;i<4;i++) SenateBench(r,V(s*(6.40f+(i%2)*2.5f),0,6.4f+(i/2)*3.3f),s*(30+i*10),p);
                var n=Geometry.Group("Collapsed domed senate shrine",r,V(s*8.9f,0,15.2f)).transform;
                Profile("Circular antique foundation",n,Vector3.zero,p.wall,24,
                    new Vector2(1.26f,0),new Vector2(1.26f,.18f),new Vector2(.96f,.32f),new Vector2(.94f,1.35f));
                Profile("Blue curved ceremonial dome",n,V(0,1.35f,0),p.windowBlue,28,
                    new Vector2(1.01f,0),new Vector2(1.23f,.25f),new Vector2(1.15f,.56f),
                    new Vector2(.75f,.95f),new Vector2(.25f,1.18f),new Vector2(.025f,1.44f));
                Geometry.Ball("Pearlescent seal finial",n,V(0,2.95f,0),V(.35f,.35f,.35f),p.glow);
                ColliderBox(n,V(0,.85f,0),V(1.85f,1.7f,1.85f));
            }
        }

        static void Furnace(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Monumental imperial blast furnace",root,at).transform;
            Profile("Rounded basalt furnace shell",n,Vector3.zero,p.slate,26,
                new Vector2(1.45f,0),new Vector2(1.44f,.24f),new Vector2(1.32f,.48f),
                new Vector2(1.23f,2.08f),new Vector2(.88f,2.53f),new Vector2(.72f,3.16f),
                new Vector2(.76f,3.35f),new Vector2(.65f,3.45f));
            Geometry.Box("Molten iron aperture",n,V(0,.94f,-1.26f),V(1.34f,1.35f,.15f),p.glow);
            Geometry.MeshObject("Reinforced bronze furnace arch",n,V(0,1.28f,-1.39f),
                ImperialArt.ArchTrim(.86f,.20f,.22f),p.imperialGold);
            Profile("Metal furnace belt",n,V(0,2.08f,0),p.steel,24,
                new Vector2(1.26f,0),new Vector2(1.26f,.14f));
            ColliderBox(n,V(0,1.50f,0),V(2.48f,3.0f,2.48f));
        }

        static void BuildFoundry(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                Furnace(r,V(s*8.75f,0,-11.25f),p);
                Furnace(r,V(s*8.50f,0,12.65f),p);
                // Side trenches are visual ember channels, not a navigation
                // trap; actual harmful mechanics belong to the encounter code.
                foreach(float z in new[]{-2.3f,6.3f}){
                    Geometry.Box("Ember channel",r,V(s*10.15f,.04f,z),V(1.15f,.045f,4.0f),p.glow);
                    foreach(float x in new[]{-.68f,.68f})
                        Geometry.Box("Iron channel curb",r,V(s*10.15f+x,.13f,z),V(.15f,.24f,4.12f),p.steel);
                    var n=Geometry.Group("Heavy smithing station",r,V(s*7.0f,0,z)).transform;
                    Profile("Granite anvil footing",n,Vector3.zero,p.wall,16,
                        new Vector2(.78f,0),new Vector2(.78f,.18f),new Vector2(.57f,.34f),new Vector2(.52f,.83f));
                    Geometry.Box("Forged steel anvil block",n,V(0,.98f,0),V(1.35f,.33f,.71f),p.steel,true);
                    Geometry.Box("Anvil horn",n,V(.76f,1.02f,0),V(.40f,.22f,.41f),p.steel,false,V(0,0,17));
                    ColliderBox(n,V(0,.46f,0),V(1.25f,.92f,1.25f));
                }
                Geometry.Box("Inlaid foundry rail",r,V(s*2.95f,.045f,-9.6f),V(.10f,.04f,9.3f),p.steel);
                Geometry.Box("Terminating rail",r,V(s*2.95f,.045f,-1.45f),V(.10f,.04f,5.45f),p.steel);
            }
        }
    }
}
