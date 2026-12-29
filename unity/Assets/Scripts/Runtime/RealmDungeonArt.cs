using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Four original capital dungeons, authored for a low-overhead tactical view.
    // The game owns encounters, traversal, relics and breath/flight mechanics.
    public static class RealmDungeonArt
    {
        public const float Width=RealmDungeonLayout.Width, Depth=RealmDungeonLayout.Depth;
        public static readonly Vector3 Spawn=RealmDungeonLayout.Spawn;
        public static readonly Vector3 Boss=RealmDungeonLayout.Boss;
        public static readonly Vector3 Relic=RealmDungeonLayout.Relic;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        // Returns the final seal barrier so gameplay may open it only after
        // all 16 labyrinth guardians have been defeated. Decorative walls stay.
        public static GameObject Build(Transform root,DemoPalette p,Kingdom realm)
        {
            var layout=new RealmDungeonLayout(realm);
            Material floor,wall,trim;
            switch(realm){
                case Kingdom.Earth: floor=p.cobble;wall=p.wall;trim=p.imperialRose;break;
                case Kingdom.Sky: floor=p.plaster;wall=p.ivory;trim=p.roofTeal;break;
                case Kingdom.Water: floor=p.slate;wall=p.imperialTeal;trim=p.windowBlue;break;
                case Kingdom.Underground: floor=p.slate;wall=p.rockScan;trim=p.steel;break;
                default:throw new ArgumentOutOfRangeException(nameof(realm));
            }
            Geometry.MeshObject("Deep walkable dungeon foundation",root,Vector3.zero,
                Geometry.Terrain(Width,Depth,31,61,(x,z)=>0,.70f),floor,true);
            foreach(int side in new[]{-1,1}){
                MazeWall(root,V(side*19.72f,0,0),.56f,79.8f,wall,trim,realm,true);
                MazeWall(root,V(0,0,side*39.73f),39.95f,.54f,wall,trim,realm,true);
            }
            for(int y=0;y<RealmDungeonLayout.Rows;y++)for(int x=0;x<RealmDungeonLayout.Columns;x++){
                var cell=new Vector2Int(x,y);var c=RealmDungeonLayout.Center(cell);
                // Closed east/north links are the actual room dividers.
                // Open links have a full-width clear interior for combat.
                if(x<RealmDungeonLayout.Columns-1&&!layout.IsOpen(cell,cell+Vector2Int.right))
                    MazeWall(root,c+V(4,0,0),.54f,8.05f,wall,trim,realm,false);
                if(y<RealmDungeonLayout.Rows-1&&!layout.IsOpen(cell,cell+Vector2Int.up))
                    MazeWall(root,c+V(0,0,4),8.05f,.54f,wall,trim,realm,false);
            }
            // Northern boss hall is inaccessible until the guardians are
            // defeated. The side wings span the entire width to prevent bypass.
            foreach(int side in new[]{-1,1})
                MazeWall(root,V(side*11.57f,0,RealmDungeonLayout.EndOfMaze),16.85f,.74f,wall,trim,realm,true);
            ImperialArchitecture.Portal(root,V(0,0,RealmDungeonLayout.EndOfMaze),p,7.7f,realm==Kingdom.Water?6.6f:4.4f,wall,trim);
            var barrier=Geometry.Group("Final seal barrier",root,V(0,0,RealmDungeonLayout.EndOfMaze));
            float panelHeight=realm==Kingdom.Water?5.55f:2.96f;
            Geometry.Box("Sealed monumental gate",barrier.transform,V(0,panelHeight/2,0),V(6.32f,panelHeight,.46f),wall);
            for(int i=0;i<9;i++)
                Geometry.Box("Forged seal-gate rib",barrier.transform,V(-2.87f+i*.72f,panelHeight/2,-.27f),V(.11f,panelHeight-.14f,.12f),p.imperialGold);
            Geometry.Box("Gold horizontal lock plate",barrier.transform,V(0,1.28f,-.33f),V(6.15f,.30f,.16f),p.imperialGold);
            Geometry.Ball("Crown fragment lock",barrier.transform,V(0,1.28f,-.46f),V(.70f,.70f,.24f),p.glow);
            // Underwater characters can swim above a low decorative wall.
            // A tall invisible collision layer prevents skipping maze links.
            float gateHeight=realm==Kingdom.Water?5.7f:3.2f;
            ColliderBox(barrier.transform,V(0,gateHeight/2,0),V(6.4f,gateHeight,.72f));
            ArenaSeal(root,V(0,.039f,RealmDungeonLayout.Boss.z),p,trim);
            MakeRoomArt(root,p,realm,layout);
            switch(realm){
                case Kingdom.Earth: BuildKingSink(root,p);break;
                case Kingdom.Sky: BuildSkyForge(root,p);break;
                case Kingdom.Water: BuildSenate(root,p);break;
                case Kingdom.Underground: BuildFoundry(root,p);break;
            }
            DepthLighting(root,p,realm);
            return barrier;
        }

        static void MazeWall(Transform root,Vector3 at,float width,float depth,Material wall,Material trim,Kingdom realm,bool perimeter)
        {
            float h=realm==Kingdom.Water?5.55f:perimeter?2.45f:2.16f;float collisionH=h;
            var n=Geometry.Group(perimeter?"Grounded cavern parapet":"Solid labyrinth partition",root,at).transform;
            Geometry.Box("Weathered wall face",n,V(0,h*.5f,0),V(width,h,depth),wall);
            Geometry.Box("Chiseled wall coping",n,V(0,h-.06f,0),V(width+.14f,.22f,depth+.14f),trim);
            // The collision footprint matches the rendered partition; its
            // vertical extension exists solely to respect underwater traversal.
            ColliderBox(n,V(0,collisionH*.5f,0),V(width,collisionH,depth));
        }

        static void MakeRoomArt(Transform root,DemoPalette p,Kingdom realm,RealmDungeonLayout layout)
        {
            // Reserve centre and two diagonal corners for combat, rest and
            // breathing stations. Motifs at the other corners are walkable.
            for(int i=0;i<layout.MainPath.Count;i++){
                var c=RealmDungeonLayout.Center(layout.MainPath[i]);
                if(i%3==0){
                    Material badge=realm==Kingdom.Earth?p.imperialRose:realm==Kingdom.Sky?p.roofTeal:realm==Kingdom.Water?p.windowBlue:p.steel;
                    Geometry.MeshObject("Worn ceremonial route mosaic",root,c+V(0,.034f,0),
                        RibbonRing(1.02f,.13f,24,4),badge);
                }
                if(i%2!=0)continue;
                DecorateCorner(root,c+V(2.72f,0,-2.72f),p,realm,i);
            }
            for(int i=0;i<layout.BranchCells.Count;i++){
                var c=RealmDungeonLayout.Center(layout.BranchCells[i]);
                if(i%2==0)DecorateCorner(root,c+V(-2.72f,0,2.72f),p,realm,i);
            }
        }

        static void DecorateCorner(Transform r,Vector3 at,DemoPalette p,Kingdom realm,int motif)
        {
            if(realm==Kingdom.Earth){
                if(motif%3==0)Pillar(r,at,1.9f,.23f,p.ivory,p.imperialGold);
                else Lantern(r,at,p,p.wall);
            }else if(realm==Kingdom.Sky){
                Profile("Jade bell pedestal",r,at,p.ivory,16,
                    new Vector2(.42f,0),new Vector2(.30f,.18f),new Vector2(.16f,.66f),new Vector2(.35f,.86f));
                Geometry.Ball("Aerial route pearl",r,at+V(0,1.08f,0),V(.39f,.39f,.39f),p.glow);
                RealmLanternSource.Place(r,at+V(0,1.08f,0),RealmLanternKind.SkyPearl);
            }else if(realm==Kingdom.Water)Coral(r,at,p,motif%3==0);
            else{
                Profile("Faceted ember mineral",r,at,p.imperialGold,7,
                    new Vector2(.31f,0),new Vector2(.39f,.28f),new Vector2(.25f,.76f),new Vector2(.02f,1.16f));
                Geometry.Ball("Warm forge jewel",r,at+V(.34f,.15f,.31f),V(.24f,.27f,.24f),p.glow);
                RealmLanternSource.Place(r,at+V(.34f,.15f,.31f),RealmLanternKind.Ember);
            }
        }

        static void DepthLighting(Transform r,DemoPalette p,Kingdom realm)
        {
            var n=Geometry.Group("Soft directional dungeon illumination",r,Vector3.zero);
            n.transform.localRotation=Quaternion.Euler(55,-38,0);
            var light=n.AddComponent<Light>();light.type=LightType.Directional;
            light.color=realm==Kingdom.Water?new Color(.39f,.72f,.91f):realm==Kingdom.Sky?new Color(.83f,.92f,1):new Color(1,.83f,.67f);
            light.intensity=realm==Kingdom.Underground?.92f:1.04f;light.shadows=LightShadows.Hard;
            // Keep realtime light count bounded independently of maze size.
            foreach(int side in new[]{-1,1})RealmLanternSource.Place(r,V(side*8f,2.6f,RealmDungeonLayout.Boss.z),realm==Kingdom.Water?RealmLanternKind.HallWater:RealmLanternKind.HallWarm);
            if(realm==Kingdom.Water&&p.causticOverlay){
                var overlay=Geometry.MeshObject("Moving seabed light across the full labyrinth",r,V(0,.047f,0),
                    Geometry.Terrain(Width-.25f,Depth-.25f,3,3,(x,z)=>0,.5f),p.causticOverlay);
                overlay.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if(realm!=Kingdom.Sky&&p.cliffPrefab)
                foreach(int side in new[]{-1,1})for(int i=0;i<5;i++){
                    var cliff=Geometry.Scan("Distant natural cavern profile",p.cliffPrefab,r,V(side*26.0f,-.35f,-32+i*16),7.3f,p.cliffScan);
                    cliff.transform.localRotation=Quaternion.Euler(0,side*90+i*7,0);
                    foreach(var renderer in cliff.GetComponentsInChildren<Renderer>(true)){
                        var detail=renderer.gameObject.AddComponent<RealmDetailDensity>();detail.Target=renderer;
                        renderer.enabled=RealmEnvironmentArt.Quality==2;
                    }
                }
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
            RealmLanternSource.Place(root,at+V(0,1.43f,0),RealmLanternKind.Brazier);
            Profile("Finial lantern cap",root,at+V(0,1.68f,0),p.imperialGold,12,
                new Vector2(.31f,0),new Vector2(.22f,.13f),new Vector2(.02f,.25f));
        }

        static void BuildKingSink(Transform r,DemoPalette p)
        {
            // Ruined royal throne crypt on both flanks of the boss arena.
            foreach(int side in new[]{-1,1}){
                var n=Geometry.Group("Ruined royal gallery",r,V(side*10.1f,0,31)).transform;
                Pillar(n,V(-1.6f,0,0),3.12f,.41f,p.ivory,p.imperialGold);
                Pillar(n,V(1.6f,0,0),3.12f,.41f,p.ivory,p.imperialGold);
                ImperialArchitecture.Portal(n,V(0,0,0),p,4.10f,4.20f,p.wall,p.imperialGold);
                Lantern(r,V(side*7.2f,0,27.8f),p,p.ivory);
                Geometry.Scan("Weathered throne gallery rubble",p.rockPrefab,r,V(side*14.5f,0,34.4f),1.25f,p.rockScan,true);
                Geometry.Box("Broken memorial stele",r,V(side*7.9f,1.1f,39.12f),V(2.0f,2.2f,.43f),p.imperialRose,true);
                Geometry.Box("Gilded memorial inset",r,V(side*7.9f,1.3f,38.85f),V(1.55f,1.5f,.07f),p.imperialGold);
            }
            Geometry.Box("Lost regent throne-wall niche",r,V(0,1.30f,39.34f),V(4.65f,2.60f,.18f),p.imperialRose);
            Geometry.MeshObject("Regent's broken gilded arch",r,V(0,1.65f,39.2f),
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
            foreach(int side in new[]{-1,1}){
                SkyPavilion(r,V(side*9.5f,0,29.4f),p);
                SkyPavilion(r,V(side*14.0f,0,36.1f),p);
                Lantern(r,V(side*6.4f,0,34.9f),p,p.ivory);
                foreach(float z in new[]{-31f,-13f,5f,23f,37f})
                    Profile("Suspended floating shard",r,V(side*23.3f,-3.0f,z),p.rockScan,12,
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
            foreach(int side in new[]{-1,1}){
                for(int i=0;i<3;i++){
                    var at=V(side*(9f+i*3.2f),0,26.8f+i*4.2f);
                    Pillar(r,at,2.55f,.45f,p.imperialTeal,p.imperialGold);
                    Coral(r,at+V(side*1.15f,0,.9f),p,(i%2)==0);
                }
                for(int i=0;i<4;i++)SenateBench(r,V(side*(7.1f+(i%2)*2.5f),0,29.4f+(i/2)*3.3f),side*(30+i*10),p);
                var n=Geometry.Group("Collapsed domed senate shrine",r,V(side*9.2f,0,37.4f)).transform;
                Profile("Circular antique foundation",n,Vector3.zero,p.wall,24,
                    new Vector2(1.26f,0),new Vector2(1.26f,.18f),new Vector2(.96f,.32f),new Vector2(.94f,1.35f));
                Profile("Blue curved ceremonial dome",n,V(0,1.35f,0),p.windowBlue,28,
                    new Vector2(1.01f,0),new Vector2(1.23f,.25f),new Vector2(1.15f,.56f),
                    new Vector2(.75f,.95f),new Vector2(.25f,1.18f),new Vector2(.025f,1.44f));
                Geometry.Ball("Pearlescent seal finial",n,V(0,2.95f,0),V(.35f,.35f,.35f),p.glow);
                RealmLanternSource.Place(n,V(0,2.95f,0),RealmLanternKind.WaterPearl);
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
            RealmLanternSource.Place(n,V(0,.94f,-1.43f),RealmLanternKind.Ember);
            Geometry.MeshObject("Reinforced bronze furnace arch",n,V(0,1.28f,-1.39f),
                ImperialArt.ArchTrim(.86f,.20f,.22f),p.imperialGold);
            Profile("Metal furnace belt",n,V(0,2.08f,0),p.steel,24,
                new Vector2(1.26f,0),new Vector2(1.26f,.14f));
            ColliderBox(n,V(0,1.50f,0),V(2.48f,3.0f,2.48f));
        }

        static void BuildFoundry(Transform r,DemoPalette p)
        {
            foreach(int side in new[]{-1,1}){
                Furnace(r,V(side*9.3f,0,28.6f),p);
                Furnace(r,V(side*13.8f,0,36.2f),p);
                foreach(float z in new[]{28.2f,34.3f}){
                    Geometry.Box("Luminous side ember channel",r,V(side*17.1f,.04f,z),V(1.15f,.045f,4.0f),p.glow);
                    foreach(float x in new[]{-.68f,.68f})
                        Geometry.Box("Iron channel curb",r,V(side*17.1f+x,.13f,z),V(.15f,.24f,4.12f),p.steel);
                    var n=Geometry.Group("Heavy smithing station",r,V(side*6.9f,0,z)).transform;
                    Profile("Granite anvil footing",n,Vector3.zero,p.wall,16,
                        new Vector2(.78f,0),new Vector2(.78f,.18f),new Vector2(.57f,.34f),new Vector2(.52f,.83f));
                    Geometry.Box("Forged steel anvil block",n,V(0,.98f,0),V(1.35f,.33f,.71f),p.steel,true);
                    Geometry.Box("Anvil horn",n,V(.76f,1.02f,0),V(.40f,.22f,.41f),p.steel,false,V(0,0,17));
                    ColliderBox(n,V(0,.46f,0),V(1.25f,.92f,1.25f));
                }
            }
        }
    }
}
