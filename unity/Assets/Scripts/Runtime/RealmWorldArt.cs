using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Original imperial-fantasy capitals. Each prefab-free district is placed
    // around a flat, unobstructed central avenue; the root owns travel and quests.
    public static class RealmWorldArt
    {
        public const int Earth = 0, Sky = 1, Water = 2, Underground = 3;
        public const float Width = 66f, Depth = 62f;
        public static readonly Vector3 Spawn = new Vector3(0, .12f, -10);
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        public static void Build(Transform root, DemoPalette p, int realm)
        {
            if (realm < Earth || realm > Underground)
                throw new ArgumentOutOfRangeException(nameof(realm));
            var terrain = realm == Earth ? p.forest :
                realm == Sky ? p.plaster : realm == Water ? p.rockScan : p.slate;
            var pavement = realm == Sky ? p.ivory : realm == Water ? p.windowBlue : p.cobble;
            Geometry.MeshObject("Walkable capital terrain", root, Vector3.zero,
                Geometry.Terrain(Width, Depth, 35, 33, (x,z)=>0, .42f), terrain, true);
            Geometry.MeshObject("Grand processional avenue", root, V(0,.022f,0),
                Geometry.Terrain(9, Depth-2, 10, 36, (x,z)=>0, .57f), pavement);
            Geometry.MeshObject("East-west promenade", root, V(0,.027f,0),
                Geometry.Terrain(Width-2, 7, 37, 8, (x,z)=>0, .57f), pavement);
            // Real colliders preserve the authored traversable footprint and
            // allow the flight mechanic to operate above ground without falling
            // into the unrendered exterior. These are deliberately invisible.
            if(realm!=Earth)foreach (int side in new []{-1,1})
            {
                Boundary(root,V(side*Width/2,12,0),V(.7f,30,Depth));
                Boundary(root,V(0,12,side*Depth/2),V(Width,30,.7f));
            }
            var lighting=Geometry.Group("Capital directional light",root,Vector3.zero);
            lighting.transform.rotation=Quaternion.Euler(realm==Underground?60:50,-35,0);
            var sun=lighting.AddComponent<Light>();sun.type=LightType.Directional;
            sun.color=realm==Water?new Color(.43f,.78f,1):realm==Underground?new Color(1,.69f,.42f):realm==Sky?new Color(.86f,.93f,1):new Color(1,.91f,.80f);
            sun.intensity=realm==Water?1.1f:realm==Underground?.8f:1.55f;sun.shadows=LightShadows.Hard;
            switch (realm)
            {
                case Earth: BuildEarth(root,p); break;
                case Sky: BuildSky(root,p); break;
                case Water: BuildWater(root,p); break;
                case Underground: BuildUnderground(root,p); break;
            }
            RealmEnvironmentArt.Decorate(root,p,realm,Width,Depth,1000+realm,true,realm==Earth);
        }

        static void Boundary(Transform parent, Vector3 center, Vector3 size)
        {
            var c=Geometry.Group("District boundary collider",parent,center).AddComponent<BoxCollider>();
            c.size=size;
        }

        static GameObject Profile(string name,Transform parent,Vector3 pos,Material mat,int sides,params Vector2[] rows)
            =>Geometry.MeshObject(name,parent,pos,Geometry.Lathe(name,rows,sides),mat);

        static void Column(Transform parent,Vector3 pos,float h,float r,Material body,Material rings)
        {
            Profile("Turned imperial column", parent,pos,body,20,
                new Vector2(r*1.35f,0),new Vector2(r*1.35f,.13f),
                new Vector2(r,.26f),new Vector2(r*.89f,h*.43f),
                new Vector2(r*.74f,h-.28f),new Vector2(r*1.15f,h-.14f),
                new Vector2(r*1.35f,h));
            Geometry.Cylinder("Gilded column base",parent,pos+V(0,.12f,0),r*1.39f,.08f,rings);
            Geometry.Cylinder("Gilded column crown",parent,pos+V(0,h-.06f,0),r*1.40f,.11f,rings);
        }

        static void Dome(Transform parent,Vector3 at,float radius,float height,Material roof,Material ribs,Material gold)
        {
            // Profile curves create a readable, sculpted cupola silhouette
            // rather than a scaled sphere. Six decorative meridians share a mesh.
            var rows=new[]{
                new Vector2(radius*.76f,0),new Vector2(radius*.97f,height*.12f),
                new Vector2(radius,height*.29f),new Vector2(radius*.86f,height*.49f),
                new Vector2(radius*.59f,height*.67f),new Vector2(radius*.30f,height*.83f),
                new Vector2(radius*.10f,height*.96f),new Vector2(.025f,height)};
            Profile("Curving imperial dome",parent,at,roof,36,rows);
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int rib=0;rib<8;rib++)
            {
                float a=rib*Mathf.PI/4f;
                for(int i=0;i<rows.Length-1;i++)
                {
                    Vector3 P(Vector2 row,float angle)=>V((row.x+.018f)*Mathf.Cos(angle),row.y,(row.x+.018f)*Mathf.Sin(angle));
                    Geometry.Quad(vertices,uv,tri,P(rows[i],a-.017f),P(rows[i+1],a-.017f),P(rows[i+1],a+.017f),P(rows[i],a+.017f),Vector2.one);
                }
            }
            Geometry.MeshObject("Gilded cupola meridians",parent,at,Geometry.Make("Cupola ribs",vertices,uv,tri),ribs);
            Geometry.Ball("Finial orb",parent,at+V(0,height+.11f,0),V(radius*.18f,radius*.18f,radius*.18f),gold);
            Profile("Tapered finial",parent,at+V(0,height+.19f,0),gold,12,
                new Vector2(radius*.07f,0),new Vector2(radius*.11f,.13f),new Vector2(.012f,.63f));
        }

        static void Window(Transform root,Vector3 at,float width,float height,Material pane,Material trim)
        {
            var n=Geometry.Group("Recessed arched window",root,at).transform;
            Geometry.Box("Deep inset pane",n,V(0,height*.44f,0),V(width*.80f,height*.88f,.08f),pane);
            Geometry.MeshObject("Moulded arched crown",n,V(0,height*.87f,-.08f),
                ImperialArt.ArchTrim(width*.53f,width*.10f,.16f),trim);
            foreach(int side in new[]{-1,1})
                Geometry.Box("Carved jamb",n,V(side*width*.47f,height*.47f,-.08f),V(width*.12f,height*.94f,.18f),trim);
            Geometry.Box("Carved sill",n,V(0,.07f,-.14f),V(width*1.16f,.18f,.33f),trim);
            Geometry.Box("Vertical mullion",n,V(0,height*.45f,-.08f),V(.075f,height*.83f,.11f),trim);
        }

        static void Palace(Transform parent,Vector3 at,DemoPalette p,Material walls,Material roof)
        {
            ImperialArchitecture.Palace(parent,at,p,walls,roof);
        }

        static void BuildEarth(Transform r,DemoPalette p)
        {
            Palace(r,V(0,0,24),p,p.imperialTeal,p.roofTeal);
            bool russian=RealmRussianArchitecture.TryBuildCapital(r,p,out _);
            if(!russian){
                ImperialArt.Mansion(r,V(-12,0,-8),true,p);
                ImperialArt.Mansion(r,V(12,0,-8),false,p);
                ImperialArt.Mansion(r,V(-12,0,11),false,p);
            }
            if(!RealmRussianArchitecture.TryBuildMansion(r,p,out _))ImperialArt.Mansion(r,V(12,0,11),true,p);
            RealmRussianArchitecture.TryBuildHotel(r,p,out _); // independent new north-east building; no existing structure replaced
            ImperialArt.Belfry(r,V(-20,0,22),p);
            foreach(int side in new[]{-1,1})
            {
                foreach(float z in new[]{-17f,-5f,6f,19f})
                    ImperialArt.LanternPost(r,V(side*5.1f,0,z),p);
                for(int i=0;i<3;i++)
                {
                    if(russian&&side<0&&i==2)continue; // the new covered trading court occupies this former planter
                    var n=Geometry.Group("Formal garden of the court",r,V(side*22,0,-17+i*13)).transform;
                    Geometry.Box("Ivory planter",n,V(0,.22f,0),V(3.5f,.44f,4.4f),p.ivory,true);
                    for(int j=0;j<3;j++)
                        RealmEnvironmentArt.GardenTree(n,p,V(0,.44f,-1.3f+j*1.3f),i*31+j*7+side+40,1.75f+j*.14f);
                }
            }
            // Basin ornaments are off the avenue, preserving all arrival paths.
            Fountain(r,V(-7.3f,0,17),p,p.wall,p.roofTeal);
            Fountain(r,V(7.3f,0,17),p,p.wall,p.roofTeal);
        }

        internal static void Fountain(Transform parent,Vector3 at,DemoPalette p,Material stone,Material basin)
        {
            var n=Geometry.Group("Carved fountain",parent,at).transform;
            Profile("Round sculpted basin",n,Vector3.zero,stone,36,
                new Vector2(1.15f,0),new Vector2(1.38f,.14f),new Vector2(1.42f,.29f),
                new Vector2(1.26f,.37f),new Vector2(1.14f,.22f));
            Geometry.Part("Inset water disc",PrimitiveType.Cylinder,n,V(0,.24f,0),V(2.24f,.025f,2.24f),p.waterSurface?p.waterSurface:basin);
            RealmEnvironmentArt.FountainFlow(n,p);
            Profile("Central carved stem",n,Vector3.zero,p.ivory,24,
                new Vector2(.51f,.22f),new Vector2(.42f,.34f),new Vector2(.18f,.50f),
                new Vector2(.18f,1.15f),new Vector2(.56f,1.25f),
                new Vector2(.63f,1.36f),new Vector2(.50f,1.43f));
            Geometry.Ball("Fountain jewel",n,V(0,1.60f,0),V(.38f,.44f,.38f),p.imperialGold);
            Boundary(n,V(0,.37f,0),V(2.42f,.74f,2.42f));
        }

        static void Pavilion(Transform parent,Vector3 at,float radius,DemoPalette p,Material roof,Material baseMat)
        {
            ImperialArchitecture.Pavilion(parent,at,p,radius,roof,baseMat);
        }

        static void SkyIsland(Transform parent,Vector3 pos,float r,DemoPalette p,bool tower)
        {
            var n=Geometry.Group("Suspended stone island",parent,pos).transform;
            Profile("Inverted terraced rock silhouette",n,V(0,-5,0),p.rockScan,18,
                new Vector2(.12f,0),new Vector2(r*.25f,1.1f),new Vector2(r*.56f,2.8f),
                new Vector2(r*.90f,4.3f),new Vector2(r,4.83f),new Vector2(r*.90f,5f));
            Geometry.Part("Pale floating garden terrace",PrimitiveType.Cylinder,n,V(0,0,0),V(r*2,.16f,r*2),p.plaster);
            if(tower)Pavilion(n,V(0,.16f,0),r*.63f,p,p.roofTeal,p.ivory);
        }

        static void BuildSky(Transform r,DemoPalette p)
        {
            // Discrete cloud islands are silhouettes beyond the solid boundary.
            // The capital's broad marble terrace remains completely walkable.
            SkyIsland(r,V(-37,-3,-9),5.4f,p,true);
            SkyIsland(r,V(38,-6,9),6.2f,p,true);
            SkyIsland(r,V(-41,1,24),4.6f,p,false);
            SkyIsland(r,V(36,-1,-25),3.7f,p,false);
            Palace(r,V(0,0,24),p,p.ivory,p.roofTeal);
            Pavilion(r,V(-12,0,-8),3.4f,p,p.roofTeal,p.ivory);
            Pavilion(r,V(12,0,-8),3.4f,p,p.roofTeal,p.ivory);
            Pavilion(r,V(-12,0,12),2.8f,p,p.roofTeal,p.ivory);
            Pavilion(r,V(12,0,12),2.8f,p,p.roofTeal,p.ivory);
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<4;i++)
                {
                    var pos=V(side*30.4f,0,-22+i*14);
                    Profile("Air mooring plinth",r,pos,p.ivory,20,
                        new Vector2(.48f,0),new Vector2(.64f,.18f),new Vector2(.40f,.38f),
                        new Vector2(.27f,.73f),new Vector2(.46f,.95f));
                    Geometry.Ball("Glowing sky beacon",r,pos+V(0,1.18f,0),V(.47f,.62f,.47f),p.glow);
                }
                WingedCitizen(r,V(side*6.2f,0,-4),p,side==1,side==1?7:5);
                WingedCitizen(r,V(side*7.1f,0,12.7f),p,false,side==1?8:6);
            }
        }

        static void WingedCitizen(Transform r,Vector3 at,DemoPalette p,bool noble,int residentSlot)
        {
            var human=RealmSkyNpcRoster.TownVariant(-1,residentSlot);
            var name=RealmSkyNpcRoster.Find(human,out var entry)?entry.Name:"Winged inhabitant of the celestial capital";
            var rig=Geometry.Group(name,r,at).transform;
            rig.localRotation=Quaternion.Euler(0,at.x>0?-90:90,0);
            var avatar=RealmVisualAvatar.Build(rig,p,noble,noble?RealmVisualAvatar.Style.Veteran:RealmVisualAvatar.Style.Scholar,human);
            var idle=rig.gameObject.AddComponent<GuideIdle>();idle.avatar=avatar;
            RealmWings.Create(rig,p,noble);
            var c=rig.gameObject.AddComponent<CapsuleCollider>();c.center=V(0,.91f,0);c.radius=.32f;c.height=1.82f;
        }

        static void Coral(Transform parent,Vector3 at,float scale,DemoPalette p,bool rose)
        {
            // One branching mesh per coral colony; the branch radii follow a
            // tapered profile, with no plane sprites or heavy particle systems.
            var n=Geometry.Group("Branching coral colony",parent,at).transform;
            Material mat=rose?p.imperialRose:p.roofTeal;
            for(int i=0;i<6;i++)
            {
                float az=i*2.399963f,len=scale*(.48f+((i*3)%5)*.11f);
                var part=Profile("Curving coral stem",n,V(Mathf.Cos(az)*scale*.17f,.12f,Mathf.Sin(az)*scale*.17f),mat,9,
                    new Vector2(scale*.13f,0),new Vector2(scale*.11f,len*.33f),
                    new Vector2(scale*.075f,len*.68f),new Vector2(.025f,len));
                part.transform.localRotation=Quaternion.Euler(25+i*5,az*Mathf.Rad2Deg,-21);
            }
        }

        static void WaterTower(Transform parent,Vector3 at,DemoPalette p,float scale)
        {
            ImperialArchitecture.MarineTower(parent,at,p,scale);
        }

        static void BuildWater(Transform r,DemoPalette p)
        {
            Palace(r,V(0,0,24),p,p.imperialTeal,p.windowBlue);
            foreach(int side in new[]{-1,1})
            {
                WaterTower(r,V(side*11,0,-8),p,1.0f);
                WaterTower(r,V(side*12.7f,0,12.5f),p,1.17f);
                WaterTower(r,V(side*23,0,20),p,.9f);
                for(int i=0;i<5;i++)
                {
                    var at=V(side*(16.5f+(i%2)*4.0f),0,-20+i*9.5f);
                    Coral(r,at,1.4f,p,(i%2)==0);
                    Coral(r,at+V(side*1.6f,0,1.45f),.92f,p,(i%2)!=0);
                }
                Fountain(r,V(side*7.4f,0,18),p,p.ivory,p.windowBlue);
            }
        }

        static void FortressTower(Transform r,Vector3 at,DemoPalette p,float radius,float height)
        {
            ImperialArchitecture.FortressTower(r,at,p,radius,height);
        }

        static void BuildUnderground(Transform r,DemoPalette p)
        {
            // No overhead ceiling slab: the tactical camera remains clear.
            // Scenic rock spurs suggest the chamber walls without blocking
            // player travel or casting vast full-screen foreground silhouettes.
            ImperialArchitecture.Citadel(r,V(0,0,24),p);
            foreach(int side in new[]{-1,1})
            {
                FortressTower(r,V(side*9.8f,0,23),p,2.25f,7.1f);
                FortressTower(r,V(side*13.8f,0,-9),p,1.8f,5.1f);
                for(int i=0;i<4;i++)
                {
                    var at=V(side*(18+i%2*4),0,-19+i*12);
                    Geometry.Scan("Weathered cavern boulder",p.rockPrefab,r,at,2.1f+i*.32f,p.rockScan,true);
                    Profile("Faceted amber mineral needle",r,at+V(side*2.0f,0,1.5f),p.imperialGold,7,
                        new Vector2(.34f,0),new Vector2(.49f,.31f),new Vector2(.29f,1.45f),new Vector2(.02f,2.1f+i*.2f));
                }
            }

        }
    }
}
