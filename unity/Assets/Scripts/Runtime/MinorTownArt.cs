using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Eight original small imperial settlements; the campaign owns travel,
    // vendors, inhabitants and quests. No unrelated runtime state is created.
    public static class MinorTownArt
    {
        public const float Width=38f, Depth=42f;
        public static readonly Vector3 Spawn=new Vector3(0,.12f,-16);
        public static readonly Vector3 NorthGate=new Vector3(0,0,16);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        public static void Build(Transform root,DemoPalette p,int town)
        {
            if(town<0||town>=8)throw new ArgumentOutOfRangeException(nameof(town));
            int realm=town/2;bool dense=(town&1)==1;
            Material ground=realm==0?p.forest:realm==1?p.plaster:realm==2?p.rockScan:p.slate;
            Material road=realm==1?p.ivory:realm==2?p.windowBlue:p.cobble;
            Geometry.MeshObject("Walkable settlement terrain",root,Vector3.zero,
                Geometry.Terrain(Width,Depth,23,25,(x,z)=>0,.48f),ground,true);
            if(RealmEarthMinorTownLayout.AppliesToTown(town))
                Geometry.MeshObject("Approved eastern settlement terrain",root,V(RealmEarthMinorTownLayout.ExtensionCenter,0,0),
                    Geometry.Terrain(RealmEarthMinorTownLayout.ExtensionWidth,Depth,12,25,(x,z)=>0,.48f),ground,true);
            Geometry.MeshObject("Clear north-south avenue",root,V(0,.022f,0),
                Geometry.Terrain(6.4f,Depth-1,8,27,(x,z)=>0,.62f),road);
            Geometry.MeshObject("Cross promenade",root,V(0,.026f,1),
                Geometry.Terrain(Width-1,4,23,6,(x,z)=>0,.62f),road);
            foreach(int s in new[]{-1,1}){
                if(realm!=0){
                    Boundary(root,V(s*19,12,0),V(.60f,28,42));
                    Boundary(root,V(0,12,s*21),V(38,28,.60f));
                }
                ImperialArt.LanternPost(root,V(s*4.15f,0,-13),p);
                ImperialArt.LanternPost(root,V(s*4.15f,0,13),p);
            }

            // Buildings remain beyond the avenue and are rotated to face it.
            // Every hamlet has inns and stalls; the larger settlements add
            // an extra cluster of occupied-looking houses, an extra stall,
            // more lanterns and more elaborate local landmarks.
            House(root,V(-9.0f,0,-10.2f),realm,true,true,p);
            House(root,V(9.0f,0,-9.6f),realm,false,false,p);
            House(root,V(9.0f,0,10.6f),realm,false,false,p);
            Market(root,V(-7.3f,0,2.1f),realm,p);
            if(dense){
                House(root,V(-10.2f,0,12.7f),realm,true,false,p);
                House(root,V(-13.7f,0,-1.7f),realm,false,false,p);
                House(root,V(13.9f,0,1.1f),realm,true,false,p);
                Market(root,V(6.7f,0,0.9f),realm,p);
                foreach(int s in new[]{-1,1}) ImperialArt.LanternPost(root,V(s*4.1f,0,4.7f),p);
            }
            switch(town){
                case 0: SaltFord(root,p);break;
                case 1: HoneyPost(root,p);break;
                case 2: WindHarbor(root,p);break;
                case 3: CloudGardens(root,p);break;
                case 4: PearlBorough(root,p);break;
                case 5: SaltDomes(root,p);break;
                case 6: OreBorough(root,p);break;
                case 7: HammerGarrison(root,p);break;
            }
            // Authored houses on the previously vacant earth town lots; main avenue and NPCs unchanged.
            if(town==0&&RealmEarthNewCivicsArt.TryBuildSaltBalcony(root,p,out var saltHome)){
                var e=RealmEarthNewCivicsArt.SaltBalconyApproach(root,saltHome);const float edge=-3.2f;
                if(e.x<edge)Geometry.MeshObject("Salt Ford home pedestrian path",root,V((e.x+edge)*.5f,.027f,e.z),Geometry.Terrain(edge-e.x,1.0f,2,2,(x,z)=>0,.62f),road);
            }
            if(town==1&&RealmEarthNewCivicsArt.TryBuildHoneyBlue(root,p,out var honeyHome)){
                var e=RealmEarthNewCivicsArt.HoneyBlueApproach(root,honeyHome);const float edge=3.2f;
                if(e.x>edge)Geometry.MeshObject("Honey Outpost home pedestrian path",root,V((e.x+edge)*.5f,.027f,e.z),Geometry.Terrain(e.x-edge,1.0f,2,2,(x,z)=>0,.62f),road);
            }
            void Link(bool built,RealmRussianArchitecture.Building home,Func<Transform,RealmRussianArchitecture.Building,Vector3> approach,float edge,string route){
                if(!built)return;var e=approach(root,home);var length=Mathf.Abs(e.x-edge);
                if(length>.05f)Geometry.MeshObject(route,root,V((e.x+edge)*.5f,.027f,e.z),Geometry.Terrain(length,1.0f,2,2,(x,z)=>0,.62f),road);
            }
            if(town==0){
                Link(RealmEarthNewCivicsArt.TryBuildGoldIzba(root,p,out var golden),golden,RealmEarthNewCivicsArt.GoldIzbaApproach,3.2f,"Golden izba side entry");
                Link(RealmEarthNewCivicsArt.TryBuildSteepGable(root,p,out var gabled),gabled,RealmEarthNewCivicsArt.SteepGableApproach,-3.2f,"Gabled dwelling side entry");
                Link(RealmEarthNewCivicsArt.TryBuildPorchCottage(root,p,out var cottage),cottage,RealmEarthNewCivicsArt.PorchCottageApproach,3.2f,"Porch cottage entry");
            }
            if(town==1)Link(RealmEarthNewCivicsArt.TryBuildGlazedVeranda(root,p,out var glazed),glazed,RealmEarthNewCivicsArt.GlazedVerandaApproach,-3.2f,"Glazed veranda entry");
            if(RealmEarthMinorTownLayout.AppliesToTown(town)){
                float lane=RealmEarthMinorTownLayout.LaneCenter,z=RealmEarthMinorTownLayout.LinkZ(town);
                Geometry.MeshObject("Approved eastern service street",root,V(lane,.022f,0),
                    Geometry.Terrain(RealmEarthMinorTownLayout.LaneWidth,RealmEarthMinorTownLayout.LaneHalfLength*2,4,24,(x,y)=>0,.62f),road);
                // Salt uses its existing cross promenade. Honey has a separate
                // connector above the occupied east house. No old road is moved.
                float start=town==0?18.5f:3.2f;
                Geometry.MeshObject("Approved eastern cross link",root,V((lane+start)*.5f,.027f,z),
                    Geometry.Terrain(lane-start,RealmEarthMinorTownLayout.LinkWidth,15,3,(x,y)=>0,.62f),road);
                foreach(var plot in RealmEarthMinorTownAssets.Plots)
                    if(plot.Town==town&&RealmEarthMinorTownAssets.TryBuild(root,plot,p,out var b)){
                        var e=RealmEarthMinorTownAssets.Approach(root,plot,b);float edge=RealmEarthMinorTownLayout.LaneEdge;
                        if(e.x>edge)Geometry.MeshObject("Eastern pedestrian approach "+plot.Kind,root,V((e.x+edge)*.5f,.027f,e.z),
                            Geometry.Terrain(e.x-edge,1.3f,5,3,(x,y)=>0,.62f),road);
                    }
                if(town==1){
                    Geometry.MeshObject("Honey rest courtyard",root,V(29,.021f,5.3f),Geometry.Terrain(8,6.4f,8,7,(x,y)=>0,.58f),p.trail);
                    RealmEarthMinorTownAssets.BuildCourtyard(root,p);
                    RealmEnvironmentArt.GardenTree(root,p,V(32,0,5.3f),1721,2.8f);
                }
            }
            RealmEnvironmentArt.Decorate(root,p,realm,Width,Depth,1200+town,false,realm==0,
                RealmEarthMinorTownLayout.AppliesToTown(town)?(Func<float,float,bool>)((x,z)=>RealmEarthMinorTownLayout.ReserveGround(town,x,z)):null);
        }

        static void Boundary(Transform r,Vector3 at,Vector3 size)
        {
            var c=Geometry.Group("Scenery collider",r,at).AddComponent<BoxCollider>();c.size=size;
        }

        static GameObject Profile(string name,Transform r,Vector3 at,Material m,int sides,params Vector2[] rows)
            =>Geometry.MeshObject(name,r,at,Geometry.Lathe(name,rows,sides),m);

        static void House(Transform root,Vector3 at,int realm,bool tall,bool inn,DemoPalette p)
        {
            var n=Geometry.Group(inn?"Roadside inn":"Small settlement residence",root,at).transform;
            // Each facade points to the main street. Existing mansion facade
            // and bespoke eastern/underwater/deep houses face local -Z.
            n.localRotation=Quaternion.Euler(0,at.x<0?-90:90,0);
            switch(realm){
                case 0:ImperialArt.Mansion(n,Vector3.zero,tall,p);break;
                case 1:CloudHouse(n,tall,p);break;
                case 2:MarineHouse(n,tall,p);break;
                default:DeepHouse(n,tall,p);break;
            }
            if(inn)InnSign(n,p);
        }

        static void Window(Transform root,Vector3 at,float w,float h,Material frame,Material pane)
        {
            var n=Geometry.Group("Carved arched window",root,at).transform;
            Geometry.Box("Deep colored inset",n,V(0,h*.43f,0),V(w*.84f,h*.86f,.08f),pane);
            Geometry.MeshObject("Arched carved crown",n,V(0,h*.84f,-.08f),
                ImperialArt.ArchTrim(w*.53f,w*.1f,.14f,12),frame);
            foreach(int s in new[]{-1,1})
                Geometry.Box("Window jamb",n,V(s*w*.47f,h*.42f,-.07f),V(w*.12f,h*.90f,.14f),frame);
            Geometry.Box("Carved sill",n,V(0,.03f,-.14f),V(w*1.14f,.13f,.29f),frame);
            Geometry.Box("Mullion",n,V(0,h*.42f,-.07f),V(.07f,h*.83f,.11f),frame);
        }

        // Real curved upturned roof, with raised corners rather than a flat
        // billboard. One roof mesh and one narrow decorative eave per house.
        static Mesh EasternRoof(float half,float rise,bool rim)
        {
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            int rows=rim?1:7,cols=8;
            for(int side=0;side<4;side++){
                int start=v.Count;float a=side*Mathf.PI/2;
                for(int j=0;j<=rows;j++){
                    float q=rim?Mathf.Lerp(.91f,1,j/(float)rows):j/(float)rows;
                    float r=Mathf.Lerp(half*.045f,half,q);
                    for(int i=0;i<=cols;i++){
                        float b=2f*i/cols-1;
                        float x=b*r,z=r,y=rise*Mathf.Pow(1-q,1.48f)+.10f+
                            .31f*Mathf.Pow(q,5)*Mathf.Pow(Mathf.Abs(b),3)+(rim?.019f:0);
                        v.Add(V(x*Mathf.Cos(a)+z*Mathf.Sin(a),y,-x*Mathf.Sin(a)+z*Mathf.Cos(a)));
                        u.Add(new Vector2(i/(float)cols,q));
                    }
                }
                for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
                    int k=start+j*(cols+1)+i,l=k+cols+1;
                    t.Add(k);t.Add(l);t.Add(k+1);t.Add(k+1);t.Add(l);t.Add(l+1);
                }
            }
            return Geometry.Make("Curved tiled pavilion roof",v,u,t);
        }

        static void CloudHouse(Transform n,bool tall,DemoPalette p)
        {
            ImperialArchitecture.Residence(n,Vector3.zero,tall,1,p);
        }

        static void MarineHouse(Transform n,bool tall,DemoPalette p)
        {
            ImperialArchitecture.Residence(n,Vector3.zero,tall,3,p);
        }

        static void DeepHouse(Transform n,bool tall,DemoPalette p)
        {
            ImperialArchitecture.Residence(n,Vector3.zero,tall,2,p);
        }

        static void InnSign(Transform n,DemoPalette p)
        {
            var s=Geometry.Group("Inn's gilded hanging cup sign",n,V(1.91f,2.27f,-3.22f)).transform;
            Geometry.Box("Inn sign bracket",s,V(0,.57f,0),V(.11f,.13f,.95f),p.oak);
            Geometry.Cylinder("Sign hanger",s,V(0,.27f,-.34f),.025f,.51f,p.steel);
            Geometry.Part("Round inn plaque",PrimitiveType.Cylinder,s,V(0,0,-.34f),V(.81f,.045f,.81f),p.oak,false,V(90,0,0));
            Profile("Gilded cup carving",s,V(0,-.21f,-.41f),p.imperialGold,16,
                new Vector2(.12f,0),new Vector2(.20f,.30f),new Vector2(.27f,.42f));
        }

        static void Market(Transform root,Vector3 at,int realm,DemoPalette p)
        {
            var n=Geometry.Group("Covered roadside market stall",root,at).transform;
            n.localRotation=Quaternion.Euler(0,at.x<0?-90:90,0);
            Material canopy=realm==0?p.roofRed:realm==1?p.roofTeal:realm==2?p.windowBlue:p.steel;
            Material frame=realm==3?p.steel:p.oak;
            Geometry.Box("Vendor counter",n,V(0,.55f,.13f),V(2.85f,1.1f,.85f),frame,true);
            Geometry.Box("Counter edge",n,V(0,1.14f,.13f),V(3.0f,.18f,1.03f),p.ivory);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                Geometry.Box("Tapered canopy post",n,V(x*1.35f,1.38f,z*.65f),V(.11f,2.76f,.11f),frame);
            Geometry.MeshObject("Shaded tiled market canopy",n,V(0,2.70f,0),Geometry.Gable(3.18f,2.25f,.53f),canopy);
            for(int i=0;i<3;i++){
                Material jar=realm==2?p.windowBlue:(i%2==0?p.imperialRose:p.imperialTeal);
                Profile("Trade vessel",n,V(-.83f+i*.83f,1.25f,.12f),jar,14,
                    new Vector2(.16f,0),new Vector2(.25f,.14f),new Vector2(.22f,.28f),
                    new Vector2(.13f,.36f),new Vector2(.16f,.42f));
            }
            Geometry.Box("Solid supply crate",n,V(1.65f,.30f,.31f),V(.61f,.60f,.70f),p.oak,true);
            Geometry.Box("Crate strap",n,V(1.65f,.32f,-.06f),V(.08f,.63f,.08f),p.steel);
        }

        static void SaltHeap(Transform r,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Salt dry-house and crystal sacks",r,at).transform;
            Geometry.Box("Salt drying tray",n,V(0,.14f,0),V(2.38f,.28f,2.45f),p.oak,true);
            Profile("Crystalline white salt heap",n,V(0,.26f,0),p.ivory,9,
                new Vector2(1.0f,0),new Vector2(.96f,.15f),new Vector2(.53f,.59f),new Vector2(.03f,.91f));
        }

        static void SaltFord(Transform r,DemoPalette p)
        {
            foreach(float z in new[]{-15f,5f,14f})SaltHeap(r,V(-14.6f,0,z),p);
            foreach(float z in new[]{-14f,15f})SaltHeap(r,V(15.1f,0,z),p);
            Geometry.Box("Salt marsh reflection beside road",r,V(-17.55f,.032f,0),V(1.76f,.045f,37.5f),p.windowBlue);
        }

        static void HoneyHive(Transform r,Vector3 at,DemoPalette p)
        {
            Profile("Turned woven honey hive",r,at,p.imperialGold,18,
                new Vector2(.48f,0),new Vector2(.50f,.15f),new Vector2(.42f,.37f),
                new Vector2(.30f,.57f),new Vector2(.04f,.79f));
            Geometry.Box("Hive opening",r,at+V(0,.17f,-.43f),V(.19f,.17f,.08f),p.dark);
        }

        static void HoneyPost(Transform r,DemoPalette p)
        {
            var n=Geometry.Group("Fenced imperial apiary",r,V(-14.7f,0,17.1f)).transform;
            Geometry.Box("Apiary earth bed",n,V(0,.055f,0),V(4.0f,.11f,2.4f),p.trail);
            for(int i=0;i<3;i++)HoneyHive(n,V(-1.25f+i*1.25f,.11f,0),p);
            foreach(int s in new[]{-1,1}){
                Geometry.Box("Wooden apiary fence",n,V(0,.41f,s*1.18f),V(3.9f,.70f,.12f),p.oak,true);
                HoneyHive(r,V(15.2f,0,s*16.1f),p);
            }
        }

        static void Mooring(Transform r,Vector3 at,DemoPalette p)
        {
            Profile("Ivory sky mooring bollard",r,at,p.ivory,16,
                new Vector2(.41f,0),new Vector2(.38f,.14f),new Vector2(.21f,.31f),
                new Vector2(.19f,1.1f),new Vector2(.36f,1.17f),new Vector2(.29f,1.32f));
            Geometry.Ball("Aerial route pearl",r,at+V(0,1.55f,0),V(.39f,.48f,.39f),p.glow);
        }

        static void FloatingShard(Transform r,Vector3 at,DemoPalette p,float scale)
        {
            Profile("Hanging stone cloud shard",r,at,p.rockScan,12,
                new Vector2(.03f,0),new Vector2(1.0f*scale,1.0f*scale),
                new Vector2(1.85f*scale,2.5f*scale),new Vector2(1.35f*scale,3.0f*scale),
                new Vector2(.27f,3.1f*scale));
        }

        static void WindHarbor(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                var pos=V(s*15.3f,0,14.4f);
                Geometry.Box("Aerial dock marble plinth",r,pos+V(0,.10f,0),V(4.5f,.20f,4.0f),p.ivory,true);
                Mooring(r,pos+V(s*1.47f,.20f,-1.25f),p);
                Mooring(r,pos+V(s*1.47f,.20f,1.25f),p);
                FloatingShard(r,V(s*20.8f,-3.1f,13.2f),p,1.30f);
                FloatingShard(r,V(s*23.4f,-4.5f,-11.7f),p,.9f);
            }
        }

        static void Planter(Transform r,Vector3 at,DemoPalette p)
        {
            Profile("Gilded cloud-garden planter",r,at,p.ivory,20,
                new Vector2(.61f,0),new Vector2(.76f,.26f),new Vector2(.55f,.44f));
            Profile("Orb of sculpted foliage",r,at+V(0,.43f,0),p.forest,18,
                new Vector2(.22f,0),new Vector2(.68f,.44f),new Vector2(.65f,.80f),new Vector2(.02f,1.12f));
            Boundary(r,at+V(0,.26f,0),V(1.2f,.52f,1.2f));
        }

        static void CloudGardens(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                for(int i=0;i<3;i++)Planter(r,V(s*17.1f,0,-17.1f+i*17.1f),p);
                Mooring(r,V(s*16.8f,0,9.3f),p);
                FloatingShard(r,V(s*20.9f,-3.4f,-10.4f),p,1.1f);
            }
        }

        static void Coral(Transform r,Vector3 at,DemoPalette p,bool rose)
        {
            var n=Geometry.Group("Branched reef coral",r,at).transform;
            for(int i=0;i<6;i++){
                float a=i*2.399963f,len=.53f+(i%3)*.26f;
                var b=Profile("Tapered coral branch",n,V(Mathf.Cos(a)*.14f,.08f,Mathf.Sin(a)*.14f),
                    rose?p.imperialRose:p.roofTeal,8,
                    new Vector2(.13f,0),new Vector2(.10f,len*.33f),
                    new Vector2(.067f,len*.68f),new Vector2(.016f,len));
                b.transform.localRotation=Quaternion.Euler(22+i*6,a*Mathf.Rad2Deg,-19);
            }
        }

        static void PearlBorough(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1})for(int i=0;i<3;i++){
                var at=V(s*15.0f,0,-15+i*15);
                Coral(r,at,p,(i%2)==0);
                Profile("Rounded shell pedestal",r,at+V(s*1.5f,0,1.0f),p.ivory,18,
                    new Vector2(.42f,0),new Vector2(.63f,.20f),new Vector2(.45f,.34f));
                Geometry.Ball("Luminous cultured pearl",r,at+V(s*1.5f,.58f,1.0f),V(.53f,.53f,.53f),p.glow);
            }
        }

        static void SaltDomes(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                var at=V(s*15.7f,0,15.9f);
                Profile("Rounded salt refining dome",r,at,p.ivory,24,
                    new Vector2(1.35f,0),new Vector2(1.30f,.31f),new Vector2(1.15f,1.15f),
                    new Vector2(.78f,1.63f),new Vector2(.21f,1.85f),new Vector2(.025f,1.96f));
                Boundary(r,at+V(0,.51f,0),V(2.34f,1.02f,2.34f));
                Geometry.Ball("Saltern jewel",r,at+V(0,2.10f,0),V(.30f,.30f,.30f),p.imperialGold);
                Coral(r,V(s*16.1f,0,-17.2f),p,true);
                Coral(r,V(s*17.1f,0,4.6f),p,false);
            }
        }

        static void OreBorough(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1})for(int i=0;i<2;i++){
                var at=V(s*15.2f,0,-16f+i*31f);
                Geometry.Scan("Weathered quarry stone",p.rockPrefab,r,at,1.3f,p.rockScan,true);
                Profile("Faceted exposed ore",r,at+V(s*1.24f,0,.70f),p.imperialGold,6,
                    new Vector2(.25f,0),new Vector2(.36f,.30f),new Vector2(.24f,.78f),new Vector2(.025f,1.13f));
            }
            foreach(int s in new[]{-1,1})
                Geometry.Box("Covered mine railway inlay",r,V(s*13.9f,.038f,0),V(.11f,.04f,14.0f),p.steel);
        }

        static void Anvil(Transform r,Vector3 at,DemoPalette p)
        {
            Profile("Forged anvil stone stand",r,at,p.wall,16,
                new Vector2(.59f,0),new Vector2(.46f,.19f),new Vector2(.39f,.75f));
            Geometry.Box("Dark steel anvil block",r,at+V(0,.87f,0),V(1.12f,.29f,.63f),p.steel,true);
            Geometry.Box("Anvil horn",r,at+V(.67f,.90f,0),V(.32f,.17f,.33f),p.steel,false,V(0,0,-14));
            Boundary(r,at+V(0,.40f,0),V(.94f,.80f,.94f));
        }

        static void HammerGarrison(Transform r,DemoPalette p)
        {
            foreach(int s in new[]{-1,1}){
                var at=V(s*15.9f,0,16.3f);
                Profile("Garrison armored cylindrical tower",r,at,p.rockScan,20,
                    new Vector2(1.16f,0),new Vector2(1.22f,.22f),new Vector2(.99f,.41f),
                    new Vector2(.89f,3.23f),new Vector2(1.16f,3.49f),new Vector2(1.16f,3.68f));
                Boundary(r,at+V(0,1.7f,0),V(1.85f,3.4f,1.85f));
                for(int i=0;i<5;i++){
                    float a=i*Mathf.PI*.4f;
                    Geometry.Box("Iron watchtower merlon",r,at+V(Mathf.Cos(a)*1.00f,3.86f,Mathf.Sin(a)*1.00f),
                        V(.37f,.46f,.40f),p.steel);
                }
                Anvil(r,V(s*15.6f,0,-16.3f),p);
            }
        }
    }
}
