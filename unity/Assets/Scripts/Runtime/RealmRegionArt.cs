using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Five visually distinct, connected-world field scenes. Gameplay is owned
    // by the caller: no portals, enemies, harvest nodes or dialogue here.
    public static class RealmRegionArt
    {
        public const int Crossroads=0,AshSteppe=1,SkyFragments=2,CoralCathedrals=3,RootMines=4;
        public const float Width=48f,Depth=46f;
        public static readonly Vector3 Spawn=new Vector3(0,.12f,-13);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        public static void Build(Transform root,DemoPalette p,int region)
        {
            if(region<Crossroads||region>RootMines)throw new ArgumentOutOfRangeException(nameof(region));
            Material ground=region==SkyFragments?p.plaster:region==CoralCathedrals?p.rockScan:region==RootMines?p.slate:region==AshSteppe?p.trail:p.forest;
            Material road=region==SkyFragments?p.ivory:region==CoralCathedrals?p.windowBlue:region==RootMines?p.wall:p.cobble;
            // Flat combat floor and collision mesh; everything taller than .1m is
            // outside the required clear central strip x[-3,3].
            Geometry.MeshObject("Field walkable terrain",root,Vector3.zero,
                Geometry.Terrain(Width,Depth,25,25,(x,z)=>0f,.45f),ground,true);
            Geometry.MeshObject("Continuous field avenue",root,V(0,.025f,0),
                Geometry.Terrain(7f,Depth-.5f,6,25,(x,z)=>0f,.65f),road);
            Geometry.MeshObject("Side routes",root,V(0,.029f,0),
                Geometry.Terrain(Width-.6f,4.6f,25,6,(x,z)=>0f,.64f),road);
            foreach(int sign in new[]{-1,1})
            {
                Boundary(root,V(sign*Width/2,12,0),V(.7f,30,Depth));
                Boundary(root,V(0,12,sign*Depth/2),V(Width,30,.7f));
            }
            var sunlight=Geometry.Group("Field directional sun",root,Vector3.zero);
            sunlight.transform.rotation=Quaternion.Euler(region==RootMines?68:54,-32,0);
            var light=sunlight.AddComponent<Light>();light.type=LightType.Directional;
            light.color=region==AshSteppe?new Color(1,.74f,.52f):region==SkyFragments?new Color(.84f,.92f,1):region==CoralCathedrals?new Color(.42f,.77f,1):region==RootMines?new Color(1,.61f,.39f):new Color(1,.9f,.8f);
            light.intensity=region==RootMines?.85f:region==CoralCathedrals?1.18f:1.55f;light.shadows=LightShadows.Hard;
            switch(region)
            {
                case Crossroads: BuildCrossroads(root,p);break;
                case AshSteppe: BuildAsh(root,p);break;
                case SkyFragments: BuildSky(root,p);break;
                case CoralCathedrals: BuildCoral(root,p);break;
                case RootMines: BuildRoots(root,p);break;
            }
            RealmEnvironmentArt.Decorate(root,p,Mathf.Max(0,region-1),Width,Depth,1100+region,false);
        }

        static void Boundary(Transform parent,Vector3 center,Vector3 size)
        { var b=Geometry.Group("Field boundary collider",parent,center).AddComponent<BoxCollider>();b.size=size; }
        static GameObject Profile(string name,Transform parent,Vector3 at,Material material,int sides,params Vector2[] rows)
            =>Geometry.MeshObject(name,parent,at,Geometry.Lathe(name,rows,sides),material);

        static void Column(Transform parent,Vector3 at,float h,float r,Material body,Material rings)
        {
            Profile("Turned field column",parent,at,body,16,
                new Vector2(r*1.35f,0),new Vector2(r*1.35f,.12f),new Vector2(r,.25f),new Vector2(r*.85f,h*.65f),new Vector2(r*1.2f,h-.14f),new Vector2(r*1.3f,h));
            Geometry.Cylinder("Decorative column base",parent,at+V(0,.12f,0),r*1.4f,.09f,rings);
            Geometry.Cylinder("Decorative column crown",parent,at+V(0,h-.065f,0),r*1.4f,.13f,rings);
        }

        static void Dome(Transform parent,Vector3 at,float r,float h,Material roof,Material trim)
        {
            Profile("Rising curved cupola",parent,at,roof,32,
                new Vector2(r*.78f,0),new Vector2(r*.97f,h*.12f),new Vector2(r,h*.29f),
                new Vector2(r*.86f,h*.49f),new Vector2(r*.59f,h*.67f),new Vector2(r*.30f,h*.83f),new Vector2(r*.1f,h*.97f),new Vector2(.015f,h));
            Geometry.Ball("Finial bead",parent,at+V(0,h+.07f,0),V(.23f,.27f,.23f),trim);
            Profile("Gilded finial",parent,at+V(0,h+.13f,0),trim,10,new Vector2(.11f,0),new Vector2(.11f,.12f),new Vector2(.009f,.50f));
        }

        // Two-sided canopy slopes (visible from under tents), optional sealed
        // gable ends for masonry buildings rather than open invisible roofs.
        static Mesh Roof(float width,float depth,float rise,bool ends)
        {
            float x=width*.5f,z=depth*.5f;
            Vector3 a=V(-x,0,-z),b=V(-x,0,z),c=V(0,rise,z),d=V(0,rise,-z),e=V(x,0,z),f=V(x,0,-z);
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            Geometry.Quad(v,u,t,a,b,c,d,Vector2.one);Geometry.Quad(v,u,t,d,c,b,a,Vector2.one);
            Geometry.Quad(v,u,t,d,c,e,f,Vector2.one);Geometry.Quad(v,u,t,f,e,c,d,Vector2.one);
            if(ends)
            {
                int i=v.Count;v.Add(a);v.Add(d);v.Add(f);v.Add(b);v.Add(e);v.Add(c);
                for(int j=0;j<2;j++){u.Add(Vector2.zero);u.Add(Vector2.up);u.Add(Vector2.right);}
                t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i+3);t.Add(i+4);t.Add(i+5);
            }
            return Geometry.Make("Field roof",v,u,t);
        }

        static void Banner(Transform parent,Vector3 at,Material fabric,DemoPalette p)
        {
            var n=Geometry.Group("Recruiter's insignia",parent,at).transform;
            Geometry.Cylinder("Flagstaff",n,V(0,1.35f,0),.052f,2.7f,p.oak);
            Geometry.Cylinder("Brass crossbar",n,V(0,2.28f,0),.034f,1.05f,p.imperialGold).transform.localRotation=Quaternion.Euler(0,0,90);
            Geometry.Ball("Flag finial",n,V(0,2.78f,0),V(.18f,.18f,.18f),p.imperialGold);
            // Creased, tapered cloth with visible faces on either side.
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<6;i++)
            {
                float a=i/6f,b=(i+1)/6f;
                Vector3 P(float s,float y)=>V((s-.5f)*.9f,y,Mathf.Sin(s*Mathf.PI*3)*.035f);
                Vector3 A=P(a,2.26f),B=P(a,1.00f-.21f*(1-Mathf.Abs(2*a-1))),C=P(b,1.00f-.21f*(1-Mathf.Abs(2*b-1))),D=P(b,2.26f);
                Geometry.Quad(v,u,t,A,B,C,D,Vector2.one);Geometry.Quad(v,u,t,D,C,B,A,Vector2.one);
            }
            Geometry.MeshObject("Pleated heraldic cloth",n,Vector3.zero,Geometry.Make("Woven flag",v,u,t),fabric);
            Geometry.Ball("Embroidered insignia",n,V(0,1.70f,-.062f),V(.19f,.23f,.025f),p.imperialGold);
        }

        static void Tent(Transform parent,Vector3 at,Material fabric,DemoPalette p,float scale=1)
        {
            var n=Geometry.Group("Canvas field shelter",parent,at).transform;n.localScale=Vector3.one*scale;
            Geometry.MeshObject("Weathered sloping canvas",n,V(0,1.0f,0),Roof(3.6f,4.25f,1.58f,false),fabric);
            Geometry.Box("Back canvas",n,V(0,.54f,1.88f),V(3.3f,1.05f,.09f),fabric,true);
            Geometry.Box("Side canvas",n,V(-1.65f,.53f,0),V(.09f,1.05f,3.8f),fabric,true);
            Geometry.Box("Side canvas",n,V(1.65f,.53f,0),V(.09f,1.05f,3.8f),fabric,true);
            foreach(int s in new[]{-1,1})
            {
                Geometry.Cylinder("Tent corner post",n,V(s*1.72f,.55f,-1.92f),.055f,1.1f,p.oak);
                Geometry.Box("Tent flap",n,V(s*1.12f,.62f,-2.0f),V(1.1f,1.24f,.08f),fabric);
            }
            Geometry.Cylinder("Carved ridge support",n,V(0,1.3f,1.85f),.057f,2.6f,p.oak);
            Geometry.Box("Travel chest",n,V(-.67f,.27f,.54f),V(.68f,.54f,.56f),p.oak,true);
            Geometry.Box("Rolled bedding",n,V(.51f,.18f,.6f),V(.90f,.32f,1.3f),p.cloth);
        }

        static void Supplies(Transform parent,Vector3 at,DemoPalette p)
        {
            Geometry.Box("Supply crate",parent,at+V(0,.30f,0),V(.90f,.60f,.70f),p.oak,true);
            Geometry.Box("Crate strapping",parent,at+V(0,.61f,0),V(.93f,.055f,.75f),p.brass);
            Profile("Travel barrel",parent,at+V(1.1f,0,.20f),p.oak,16,
                new Vector2(.29f,0),new Vector2(.36f,.25f),new Vector2(.36f,.50f),new Vector2(.29f,.70f));
            Geometry.Cylinder("Barrel lid",parent,at+V(1.1f,.70f,.20f),.29f,.05f,p.oak);
        }

        static void Fire(Transform parent,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Ember hearth",parent,at).transform;
            Profile("Low carved stone fire ring",n,Vector3.zero,p.wall,20,
                new Vector2(.64f,0),new Vector2(.64f,.18f),new Vector2(.50f,.24f),new Vector2(.43f,.09f));
            Geometry.Cylinder("Coal bed",n,V(0,.105f,0),.41f,.045f,p.dark);
            foreach(int i in new[]{0,1,2})Geometry.Cylinder("Firewood",n,V(0,.15f+i*.045f,0),.065f,.68f,p.bark).transform.localRotation=Quaternion.Euler(83,60*i,0);
            Geometry.Ball("Ember glow",n,V(0,.29f,0),V(.25f,.30f,.25f),p.glow);
        }

        static void BuildCrossroads(Transform r,DemoPalette p)
        {
            var colors=new[]{p.imperialTeal,p.ivory,p.uniformBlue,p.imperialRed};
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;
                float z=i<2?-8:8;
                var booth=Geometry.Group("Neutral recruitment camp",r,V(side*10,0,z)).transform;
                booth.localRotation=Quaternion.Euler(0,side==-1?-90:90,0);
                Tent(booth,Vector3.zero,colors[i],p,1.13f);
                Banner(booth,V(-2.6f,0,-1.9f),colors[i],p);
                Supplies(booth,V(2.4f,0,1.35f),p);
            }
            Fire(r,V(-6.0f,0,14.7f),p);Fire(r,V(6.0f,0,14.7f),p);
            ImperialArt.Mansion(r,V(-17,0,-16),false,p);
            ImperialArt.Belfry(r,V(17,0,15),p);
            foreach(int side in new[]{-1,1})
            {
                foreach(float z in new[]{-18f,2f,19f})ImperialArt.LanternPost(r,V(side*4.65f,0,z),p);
                for(int j=0;j<3;j++)
                {
                    Geometry.Ball("Green wayside stone",r,V(side*(18+j*1.7f),.54f,-1.5f+j*.52f),V(1.6f,1.06f,1.5f),p.rockScan);
                }
            }
        }

        static void Station(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Ash frontier railway station",root,at).transform;
            Geometry.Box("Raised station platform",n,V(0,.16f,0),V(6.9f,.32f,11.0f),p.wall,true);
            Geometry.Box("Railway depot masonry",n,V(-.85f,1.85f,0),V(4.0f,3.1f,8.2f),p.imperialRose,true);
            Geometry.MeshObject("Depot pitched slate roof",n,V(-.85f,3.43f,0),Roof(4.6f,8.9f,1.22f,true),p.slate);
            Geometry.MeshObject("Platform awning",n,V(2.0f,2.57f,0),Roof(2.8f,9.1f,.49f,false),p.roofRed);
            for(int i=0;i<4;i++)
            {
                float z=-3.6f+i*2.35f;Column(n,V(3.2f,.32f,z),2.27f,.093f,p.oak,p.brass);
                Geometry.Box("Depot inset window",n,V(1.18f,1.95f,z),V(.08f,1.17f,.83f),p.windowBlue);
                Geometry.Box("Window sill",n,V(1.25f,1.32f,z),V(.2f,.14f,1.03f),p.ivory);
            }
            Geometry.Box("Station name plaque",n,V(-.85f,2.9f,-4.15f),V(2.5f,.39f,.17f),p.dark);
            Geometry.Box("Timber platform bench",n,V(2.3f,.62f,-1.3f),V(.65f,.14f,2.1f),p.oak,true);
            Geometry.Box("Bench support",n,V(2.3f,.48f,-1.3f),V(.43f,.20f,.22f),p.dark);
        }

        static void Barrow(Transform r,Vector3 at,DemoPalette p,float size)
        {
            var n=Geometry.Group("Ancient steppe barrow",r,at).transform;n.localScale=Vector3.one*size;
            var rows=new[]{new Vector2(2.1f,0),new Vector2(1.94f,.32f),new Vector2(1.60f,.75f),new Vector2(1.08f,1.02f),new Vector2(.52f,1.13f),new Vector2(.025f,1.15f)};
            Geometry.MeshObject("Rounded burial mound",n,Vector3.zero,Geometry.Lathe("Barrow",rows,28),p.trail);
            Geometry.MeshObject("Carved stone burial arch",n,V(0,.32f,-1.85f),ImperialArt.ArchTrim(.65f,.17f,.30f,20),p.wall);
            Geometry.Box("Sealed ancient entry",n,V(0,.36f,-1.92f),V(.79f,.70f,.12f),p.dark);
            Boundary(n,V(0,.34f,0),V(3.15f,.68f,3.15f));
        }

        static void BuildAsh(Transform r,DemoPalette p)
        {
            Station(r,V(-14,0,-9),p);
            var rail=Geometry.Group("Abandoned imperial railway",r,V(-8.1f,0,0)).transform;
            for(int i=0;i<19;i++)Geometry.Box("Rail sleeper",rail,V(0,.045f,-20+i*2.15f),V(2.4f,.09f,.35f),p.oak);
            foreach(int sign in new[]{-1,1})Geometry.Box("Steel rail",rail,V(sign*.72f,.13f,0),V(.095f,.12f,41.4f),p.steel);
            for(int i=0;i<3;i++){Tent(r,V(10+i*4.4f,0,-12),i==1?p.pale:p.cloth,p,.84f);Supplies(r,V(10+i*4.4f,0,-8.6f),p);}
            Fire(r,V(14,0,-6),p);
            var pillar=Geometry.Group("Ancient pillar of ash",r,V(11,0,11)).transform;
            Profile("Weathered ash obelisk",pillar,Vector3.zero,p.dark,8,
                new Vector2(1.5f,0),new Vector2(1.5f,.3f),new Vector2(.91f,.65f),new Vector2(.70f,3.8f),new Vector2(.48f,5.9f),new Vector2(.10f,6.6f));
            Profile("Burnished runic ring",pillar,V(0,3.65f,0),p.brass,8,new Vector2(.74f,0),new Vector2(.75f,.15f));
            Geometry.Ball("Ember heart",pillar,V(0,5.98f,-.39f),V(.35f,.48f,.10f),p.glow);
            Boundary(pillar,V(0,2.6f,0),V(1.85f,5.2f,1.85f));
            Barrow(r,V(-15.0f,0,10),p,1.34f);Barrow(r,V(-20,0,17),p,.9f);Barrow(r,V(19.2f,0,17.4f),p,1.0f);
            for(int i=0;i<7;i++)
            {
                float x=(i%2==0?-1:1)*(18+(i%3)*1.5f),z=-19+(i%5)*8;
                Geometry.Ball("Ash-covered boulder",r,V(x,.47f,z),V(1.5f,.94f,1.05f),p.rockScan);
            }
        }

        static void RockIsland(Transform root,Vector3 at,float radius,float height,DemoPalette p)
        {
            var n=Geometry.Group("Floating quartz island",root,at).transform;
            Profile("Sculpted tapered floating rock",n,Vector3.zero,p.rockScan,14,
                new Vector2(.04f,-height),new Vector2(radius*.37f,-height*.76f),new Vector2(radius*.68f,-height*.44f),new Vector2(radius*.92f,-height*.18f),new Vector2(radius,0),new Vector2(radius*.85f,.17f),new Vector2(.025f,.17f));
            Profile("Island garden shell",n,V(0,.18f,0),p.forest,20,new Vector2(radius*.85f,0),new Vector2(radius*.84f,.13f),new Vector2(.02f,.13f));
        }

        static void Garden(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Hanging garden of the heights",root,at).transform;
            Profile("Ivory garden planter",n,Vector3.zero,p.ivory,28,
                new Vector2(2.15f,0),new Vector2(2.18f,.19f),new Vector2(2.04f,.33f),new Vector2(1.96f,.27f));
            Geometry.Cylinder("Planted earth",n,V(0,.28f,0),1.96f,.045f,p.forest);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5;
                Geometry.Ball("Shaped flowering canopy",n,V(Mathf.Cos(a)*1.35f,.73f,Mathf.Sin(a)*1.35f),V(.78f,1.15f,.82f),i%2==0?p.leaf:p.imperialRose);
            }
            Geometry.Ball("Central garden cypress",n,V(0,1.0f,0),V(1.02f,1.62f,1.02f),p.pine);
            Column(n,V(0,.28f,0),1.65f,.12f,p.ivory,p.imperialGold);
            Boundary(n,V(0,.30f,0),V(3.15f,.60f,3.15f));
        }

        static void Nest(Transform r,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Sky creature nesting cradle",r,at).transform;
            var basket=new TubeBatch();
            for(int i=0;i<5;i++)
            {
                var ring=new List<Vector3>();var width=new List<float>();
                for(int j=0;j<=32;j++)
                {
                    float a=j*Mathf.PI*2/32f;float radius=.35f+.16f*i+.08f*Mathf.Sin(3*a+i);
                    ring.Add(V(Mathf.Sin(a)*radius,.20f+.15f*i+.05f*Mathf.Sin(a*4+i),Mathf.Cos(a)*radius));width.Add(.065f);
                }
                basket.Path(ring.ToArray(),width.ToArray(),6);
            }
            Geometry.MeshObject("Interwoven curved nest branches",n,Vector3.zero,basket.Bake("Nest twigs"),p.bark);
            Geometry.Ball("Nest pale egg",n,V(-.20f,.49f,-.16f),V(.29f,.42f,.29f),p.ivory);
            Geometry.Ball("Nest blue egg",n,V(.23f,.49f,.07f),V(.28f,.41f,.28f),p.windowBlue);
            Boundary(n,V(0,.38f,0),V(1.34f,.76f,1.34f));
        }

        static void Sanctuary(Transform r,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Wind monastery",r,at).transform;
            Geometry.Box("Ivory monastery platform",n,V(0,.24f,0),V(10,.48f,6.9f),p.ivory,true);
            Geometry.Box("Enclosed monastery sanctuary",n,V(0,2.56f,.6f),V(5.5f,4.2f,4.8f),p.plaster,true);
            Geometry.MeshObject("Monastery roof",n,V(0,4.67f,.6f),Roof(6.2f,5.5f,1.28f,true),p.roofTeal);
            Dome(n,V(0,5.51f,.6f),1.31f,2.30f,p.roofTeal,p.imperialGold);
            foreach(int s in new[]{-1,1})
            {
                Column(n,V(s*2.35f,.48f,-2.4f),3.35f,.24f,p.ivory,p.imperialGold);
                Column(n,V(s*4.0f,.48f,-1.6f),3.95f,.29f,p.ivory,p.imperialGold);
                Dome(n,V(s*4.0f,4.42f,-1.6f),.64f,1.30f,p.imperialGold,p.ivory);
            }
            Geometry.MeshObject("Monastery entrance arch",n,V(0,2.54f,-1.86f),ImperialArt.ArchTrim(1.18f,.16f,.2f,24),p.ivory);
            Geometry.Box("Monastery closed entrance",n,V(0,1.49f,-1.84f),V(1.4f,2.0f,.13f),p.windowBlue);
        }

        static void BuildSky(Transform r,DemoPalette p)
        {
            Sanctuary(r,V(-12,0,13),p);Garden(r,V(10.2f,0,-10),p);Garden(r,V(-10.2f,0,-10),p);Garden(r,V(13,0,13),p);
            Nest(r,V(18,0,5.8f),p);Nest(r,V(-17,0,-2.8f),p);Nest(r,V(18,0,-18),p);
            for(int i=0;i<6;i++)
            {
                int sign=i%2==0?-1:1;float z=-20+(i/2)*19.5f;
                RockIsland(r,V(sign*(29+i%3),2.0f+(i%3)*2.1f,z),2.05f+(i%3)*.48f,4.1f+(i%3)*.68f,p);
                RockIsland(r,V(sign*33f,-2.4f,z+7),1.45f,3.2f,p);
            }
            foreach(int sign in new[]{-1,1})foreach(float z in new[]{-19f,4f,20f})
            {
                Column(r,V(sign*4.7f,0,z),2.28f,.17f,p.ivory,p.imperialGold);
                Geometry.Ball("Highland wayfinding pearl",r,V(sign*4.7f,2.48f,z),V(.30f,.36f,.30f),p.windowBlue);
            }
        }

        static void Coral(Transform parent,Vector3 at,DemoPalette p,float scale,Material material,int variant)
        {
            var n=Geometry.Group("Sculpted coral thicket",parent,at).transform;n.localScale=Vector3.one*scale;
            var branches=new TubeBatch();
            branches.Path(new[]{V(0,0,0),V(.08f,.48f,0),V(.11f,.92f,.12f),V(.05f,1.52f,.14f)},new[]{.17f,.16f,.12f,.035f},8);
            for(int i=0;i<5;i++)
            {
                float a=i*2.399963f+variant*.84f,h=.45f+i*.13f,w=.51f+(i%2)*.14f;
                var outward=V(Mathf.Sin(a)*w,0,Mathf.Cos(a)*w);
                var start=V(.07f,h,.04f);
                branches.Path(new[]{start,start+outward*.48f+V(0,.25f,0),start+outward+V(0,.54f,0),start+outward*1.09f+V(0,.91f,0)},new[]{.10f,.075f,.05f,.012f},7);
                var side=Quaternion.Euler(0,55,0)*outward;
                branches.Path(new[]{start+outward*.53f+V(0,.30f,0),start+outward*.64f+side*.35f+V(0,.55f,0),start+outward*.64f+side*.50f+V(0,.75f,0)},new[]{.060f,.04f,.008f},6);
            }
            Geometry.MeshObject("Fused organic coral branches",n,Vector3.zero,branches.Bake("Branching coral"),material);
            Profile("Coral rock footing",n,Vector3.zero,p.rockScan,12,new Vector2(.58f,0),new Vector2(.55f,.13f),new Vector2(.27f,.23f),new Vector2(.02f,.24f));
        }

        static void ShellGrotto(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Pearlescent shell grotto",root,at).transform;
            // Scallop ribs arch over a closed rocky alcove. No roof crosses the
            // actual navigable regional avenue.
            var shell=new TubeBatch();
            for(int i=0;i<11;i++)
            {
                float a=-Mathf.PI*.46f+i*Mathf.PI*.92f/10f;
                shell.Path(new[]{V(0,.38f,1.65f),V(Mathf.Sin(a)*1.50f,1.20f,1.08f),V(Mathf.Sin(a)*2.43f,2.67f,.34f),V(Mathf.Sin(a)*2.85f,2.9f,-1.45f)},new[]{.23f,.31f,.29f,.12f},8);
            }
            Geometry.MeshObject("Overlapping rounded pearlescent shell ribs",n,Vector3.zero,shell.Bake("Grotto ribs"),p.pale);
            Geometry.Ball("Grotto moon pearl",n,V(0,.85f,-.45f),V(.62f,.70f,.62f),p.ivory);
            Profile("Pearl pedestal",n,V(0,0,-.45f),p.roofTeal,24,new Vector2(.91f,0),new Vector2(.89f,.17f),new Vector2(.55f,.33f),new Vector2(.12f,.40f));
        }

        static void DrownedCathedral(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Drowned coral cathedral",root,at).transform;
            Geometry.Box("Reef cathedral raised stone base",n,V(0,.22f,0),V(9,.44f,9),p.wall,true);
            Geometry.Box("Submerged apse",n,V(0,2.6f,1.3f),V(6.0f,4.76f,5.1f),p.imperialTeal,true);
            Dome(n,V(0,4.97f,1.3f),2.1f,3.16f,p.roofTeal,p.imperialGold);
            for(int i=0;i<3;i++)foreach(int sign in new[]{-1,1})
            {
                var pos=V(sign*3.1f,.44f,-2.95f+i*1.7f);
                Column(n,pos,3.68f,.29f,p.ivory,p.imperialGold);
                if(i==0&&sign==1)
                {
                    Geometry.MeshObject("Coral pointed entry moulding",n,V(0,2.6f,-3.04f),ImperialArt.ArchTrim(1.71f,.22f,.28f,32),p.ivory);
                    Geometry.Box("Deep cathedral recess",n,V(0,1.71f,-2.91f),V(2.31f,2.62f,.12f),p.windowBlue);
                }
            }
            Geometry.Ball("Cathedral luminous pearl crest",n,V(0,3.1f,-3.15f),V(.43f,.43f,.12f),p.glow);
        }

        static void BuildCoral(Transform r,DemoPalette p)
        {
            DrownedCathedral(r,V(-13,0,13),p);ShellGrotto(r,V(13,0,13),p);
            for(int i=0;i<8;i++)
            {
                int side=i%2==0?-1:1;float z=-18+(i/2)*9.1f;
                Coral(r,V(side*(8.1f+(i%3)*1.65f),0,z),p,.85f+(i%3)*.18f,i%2==0?p.imperialRose:p.roofTeal,i);
            }
            foreach(int sign in new[]{-1,1})
            {
                // Tilted remains of drowned imperial stonework are safely out
                // of the middle of the scene and leave side-route clearance.
                var ruins=Geometry.Group("Drowned colonnade remains",r,V(sign*17,0,-11)).transform;
                for(int i=0;i<3;i++)
                {
                    var c=Geometry.Group("Tilted column",ruins,V(0,0,i*2.4f)).transform;
                    c.localRotation=Quaternion.Euler((i==2?-18:0),0,sign*i*13);
                    Column(c,Vector3.zero,1.2f+i*.67f,.25f,p.wall,p.roofTeal);
                }
                Geometry.Ball("Reef stone",r,V(sign*20.8f,.8f,6.2f),V(3.1f,1.6f,2.2f),p.rockScan);
                Coral(r,V(sign*20,0,17),p,1.6f,p.imperialRed,sign);
            }
        }

        static void RootClump(Transform parent,Vector3 at,DemoPalette p,int side)
        {
            var n=Geometry.Group("Ancestral roots gripping stone",parent,at).transform;
            var roots=new TubeBatch();
            roots.Path(new[]{V(0,0,0),V(side*.36f,1.5f,.21f),V(side*.72f,3.1f,-.30f),V(side*1.15f,5.8f,-.68f),V(side*1.42f,7.6f,-.4f)},new[]{.54f,.49f,.42f,.35f,.18f},9);
            for(int i=0;i<5;i++)
            {
                float t=.75f+i*.70f;float z=(i%2==0?-1:1)*(.72f+i*.30f);
                roots.Path(new[]{V(side*.50f,t,.04f),V(side*.17f,t*.63f,z*.48f),V(-side*.65f,t*.21f,z),V(-side*(1.55f+i*.26f),.08f,z*1.1f)},new[]{.29f,.21f,.13f,.019f},7);
            }
            Geometry.MeshObject("Entwined tapered root channels",n,Vector3.zero,roots.Bake("Old roots"),p.bark);
            Boundary(n,V(0,1.25f,0),V(.83f,2.5f,.95f));
        }

        static void MineShaft(Transform parent,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Old root mine shaft gate",parent,at).transform;
            Geometry.Box("Stone shaft wall",n,V(0,2.45f,0),V(6.3f,4.9f,1.2f),p.wall,true);
            Geometry.Box("Pitch-black shaft recess",n,V(0,1.70f,-.63f),V(3.4f,3.40f,.10f),p.dark);
            foreach(int s in new[]{-1,1})
            {
                Geometry.Box("Oak mine support",n,V(s*1.98f,1.85f,-.82f),V(.38f,3.7f,.44f),p.oak);
                Geometry.Box("Iron side brace",n,V(s*1.9f,2.96f,-1.1f),V(.16f,1.24f,.17f),p.steel).transform.localRotation=Quaternion.Euler(0,0,s*35);
            }
            Geometry.Box("Heavy lintel",n,V(0,3.73f,-.82f),V(4.35f,.38f,.46f),p.oak);
            Geometry.MeshObject("Shaft masonry crown",n,V(0,3.25f,-.61f),ImperialArt.ArchTrim(1.82f,.24f,.3f,20),p.wall);
            Geometry.Ball("Miner's lantern",n,V(-2.0f,2.4f,-1.07f),V(.26f,.37f,.26f),p.glow);
        }

        static void Foundry(Transform r,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Ancient mineral foundry",r,at).transform;
            Geometry.Box("Foundry stone dais",n,V(0,.23f,0),V(8.4f,.46f,7.1f),p.wall,true);
            Profile("Stone smelting furnace",n,V(0,.46f,1.2f),p.wall,28,
                new Vector2(1.77f,0),new Vector2(1.77f,.25f),new Vector2(1.54f,.58f),new Vector2(1.50f,2.25f),
                new Vector2(1.28f,2.86f),new Vector2(.64f,3.15f),new Vector2(.64f,4.21f),new Vector2(.72f,4.27f));
            Geometry.MeshObject("Smelting mouth arch",n,V(0,1.44f,-.31f),ImperialArt.ArchTrim(.85f,.16f,.26f,22),p.steel);
            Geometry.Box("Hot furnace chamber",n,V(0,.98f,-.33f),V(1.15f,1.02f,.13f),p.glow);
            Geometry.Box("Quenching trough",n,V(-2.43f,.7f,-1.25f),V(1.0f,.48f,1.55f),p.steel,true);
            Geometry.Box("Forge anvil block",n,V(2.37f,.75f,-1.30f),V(.82f,.48f,.65f),p.rockScan,true);
            Geometry.Box("Forge anvil face",n,V(2.37f,1.02f,-1.3f),V(1.30f,.15f,.69f),p.steel);
            Boundary(n,V(0,1.68f,1.2f),V(2.72f,2.72f,2.72f));
            var lamp=Geometry.Group("Furnace amber light",n,V(0,1.23f,-.95f)).AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1,.49f,.20f);lamp.intensity=1.6f;lamp.range=5;
        }

        static void BuildRoots(Transform r,DemoPalette p)
        {
            MineShaft(r,V(-13,0,-14),p);MineShaft(r,V(13,0,14),p);Foundry(r,V(-13,0,13),p);
            for(int i=0;i<6;i++)
            {
                int side=i%2==0?-1:1;
                RootClump(r,V(side*(18.0f+i%3),0,-20+(i/2)*17.1f),p,side);
            }
            for(int i=0;i<5;i++)
            {
                int side=i%2==0?-1:1;
                float z=-18+i*7.7f;
                var n=Geometry.Group("Mineral outcrop",r,V(side*8.15f,0,z)).transform;
                Geometry.Ball("Rounded ore boulder",n,V(0,.53f,0),V(2.0f,1.06f,1.55f),p.rockScan);
                for(int c=0;c<3;c++)
                {
                    float a=c*2.399963f;
                    var crystal=Profile("Angled gemstone",n,V(Mathf.Sin(a)*.5f,.7f,Mathf.Cos(a)*.45f),c==1?p.glow:p.brass,6,
                        new Vector2(.16f,0),new Vector2(.21f,.24f),new Vector2(.17f,.67f),new Vector2(.015f,.94f));
                    crystal.transform.localRotation=Quaternion.Euler(Mathf.Sin(a)*18,0,Mathf.Cos(a)*25);
                }
                Boundary(n,V(0,.36f,0),V(1.42f,.72f,1.12f));
            }
        }

        // Fuses curved variable-radius tubular paths into one material mesh.
        // Each section is closed, properly wound and uses smooth mesh normals.
        sealed class TubeBatch
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> t=new List<int>();
            public void Path(Vector3[] points,float[] widths,int sides)
            {
                if(points.Length<2||points.Length!=widths.Length||sides<5)return;
                int start=v.Count;int rings=points.Length;
                for(int i=0;i<rings;i++)
                {
                    Vector3 tangent=points[Math.Min(i+1,rings-1)]-points[Math.Max(0,i-1)];
                    if(tangent.sqrMagnitude<.000001f)tangent=Vector3.up;
                    tangent.Normalize();
                    Vector3 guide=Mathf.Abs(Vector3.Dot(tangent,Vector3.forward))>.94f?Vector3.up:Vector3.forward;
                    Vector3 left=Vector3.Cross(tangent,guide).normalized;Vector3 normal=Vector3.Cross(tangent,left).normalized;
                    for(int j=0;j<sides;j++)
                    {
                        float a=j*Mathf.PI*2/sides;
                        v.Add(points[i]+(left*Mathf.Cos(a)+normal*Mathf.Sin(a))*Mathf.Max(.005f,widths[i]));
                        uv.Add(new Vector2(j/(float)sides,i/(float)(rings-1)));
                    }
                }
                for(int row=0;row<rings-1;row++)for(int j=0;j<sides;j++)
                {
                    int a=start+row*sides+j,b=start+(row+1)*sides+j,c=start+row*sides+(j+1)%sides,d=start+(row+1)*sides+(j+1)%sides;
                    t.Add(a);t.Add(c);t.Add(b);t.Add(c);t.Add(d);t.Add(b);
                }
                int baseCenter=v.Count;v.Add(points[0]);uv.Add(Vector2.zero);
                int tipCenter=v.Count;v.Add(points[rings-1]);uv.Add(Vector2.one);
                for(int j=0;j<sides;j++)
                {
                    int next=(j+1)%sides,last=start+(rings-1)*sides;
                    t.Add(baseCenter);t.Add(start+next);t.Add(start+j);
                    t.Add(tipCenter);t.Add(last+j);t.Add(last+next);
                }
            }
            public Mesh Bake(string name)=>Geometry.Make(name,v,uv,t);
        }
    }
}
