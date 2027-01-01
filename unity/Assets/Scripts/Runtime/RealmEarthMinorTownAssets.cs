using System;
using UnityEngine;
namespace SealUnity
{
    // Approved east-side service streets. Native original metre geometry, actual
    // doors and steps, no duplicate gameplay services, actors or quest IDs.
    public static class RealmEarthMinorTownAssets
    {
        public readonly struct Plot
        {
            public readonly int Town;public readonly string Kind,Name;public readonly Vector3 Position;
            public readonly float Yaw,EntryX,EntryY;
            public Plot(int town,string kind,string name,float x,float z,float yaw,float entryX,float entryY)
            {Town=town;Kind=kind;Name=name;Position=new Vector3(x,0,z);Yaw=yaw;EntryX=entryX;EntryY=entryY;}
        }
        public static readonly Plot[] Plots={
            new Plot(0,"saltshed","Salt Ford original covered salt warehouse",29.1f,-13.5f,90,-.82f,-4.0f),
            new Plot(0,"villagepottery","Salt Ford original village pottery",29.1f,-4.5f,90,-1.22f,-3.5f),
            new Plot(0,"gildedoffice","Salt Ford original carved township office",29.1f,5.5f,90,0,-4.6f),
            new Plot(0,"raisedgranary","Salt Ford original elevated granary",29.1f,14.4f,90,0,-4.35f),
            new Plot(1,"honeyhouse","Honey Outpost original beekeeper workhouse",29.1f,-13.5f,90,-1.35f,-3.55f),
            new Plot(1,"villagebakery","Honey Outpost original village bakery",29.1f,-2.5f,90,1.4f,-3.55f),
            new Plot(1,"postmill","Honey Outpost original raised timber postmill",29.8f,13.3f,-90,0,5.32f)
        };
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        public static Vector3 Approach(Transform root,Plot plot,RealmRussianArchitecture.Building b)
            =>root.InverseTransformPoint(b.SourcePoint(plot.EntryX,plot.EntryY,0));
        public static bool TryBuild(Transform parent,Plot plot,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,plot.Name,plot.Kind,plot.Position,plot.Yaw,palette,model=>Colliders(plot.Kind,model),out b,true);
        static void Colliders(string kind,RealmRussianArchitecture.Building b){
            switch(kind){
                case "saltshed":
                    Box(b,"Closed salt warehouse",-2.55f,-2,0,2.55f,2,2.85f);
                    Box(b,"Visible loading deck",-2.395f,-3.17f,0,2.395f,-2.13f,.29f);
                    Box(b,"Visible freight step",-1.86f,-3.56f,0,.24f,-3.14f,.20f);
                    foreach(float x in new[]{-2.25f,2.25f})b.Solid("Visible canopy post",x,-3.09f,1.47f,.19f,.19f,2.45f);
                    foreach(float x in new[]{1.1f,1.99f})b.Solid("Visible crate",x,-2.57f,.59f,.78f,.68f,.60f);
                    break;
                case "villagepottery":
                    Box(b,"Closed potter workhouse",-2.2f,-2.25f,0,2.2f,2.25f,2.94f);
                    Box(b,"Real entry tread",-1.83f,-2.935f,0,-.61f,-2.385f,.30f);
                    Box(b,"Real display shelf",.18f,-3.065f,0,1.72f,-2.475f,.75f);
                    b.Solid("Fired clay kiln body",3.5f,.85f,.88f,1.35f,1.35f,1.75f);
                    break;
                case "gildedoffice":
                    Box(b,"Closed carved timber volume",-3.1f,-2.3f,0,3.1f,2.3f,3.45f);
                    Box(b,"Closed raised center bay",-1.025f,-2.83f,0,1.025f,-1.33f,4.45f);
                    Box(b,"Visible landing",-.84f,-3.68f,0,.84f,-2.9f,.30f);
                    foreach(float x in new[]{-.74f,.74f})b.Solid("Actual canopy post",x,-3.61f,1.50f,.16f,.20f,2.36f);
                    break;
                case "raisedgranary":
                    Box(b,"Raised closed log granary",-2.2f,-1.9f,.72f,2.2f,1.9f,3.7f);
                    foreach(float x in new[]{-1.88f,1.88f})foreach(float y in new[]{-1.58f,1.58f})
                        b.Solid("Actual masonry staddle",x,y,.29f,.64f,.64f,.58f);
                    Box(b,"Loading deck",-1.075f,-2.785f,.66f,1.075f,-1.935f,.82f);
                    for(int i=0;i<4;i++){float y=-3.78f+(i+.5f)*.24f,z=.8f*(i+1)/4;b.Solid("Visible timber tread",0,y,z*.5f,1.66f,.27f,z);}
                    break;
                case "honeyhouse":
                    Box(b,"Closed beekeeper timber dwelling",-2.45f,-2.225f,0,2.45f,2.225f,3);
                    Box(b,"Real doorstep",-2.005f,-2.915f,0,-.695f,-2.385f,.27f);
                    Box(b,"Visible work table",-.06f,-3.235f,0,1.78f,-2.465f,.95f);
                    break;
                case "villagebakery":
                    Box(b,"Closed limewashed bakery",-2.4f,-2.125f,0,2.4f,2.125f,3.07f);
                    Box(b,"Lower entry step",.72f,-2.955f,0,2.08f,-2.245f,.15f);
                    Box(b,"Upper entry step",.72f,-2.83f,.15f,2.08f,-2.15f,.28f);
                    Box(b,"Visible bread counter",-1.805f,-3.055f,0,.325f,-2.285f,.98f);
                    foreach(float x in new[]{-1.96f,.48f})b.Solid("Actual bakery canopy post",x,-3.04f,1.63f,.13f,.13f,2.55f);
                    break;
                case "postmill":
                    Box(b,"Actual stone ground pad",-1.375f,-1.325f,0,1.375f,1.325f,.15f);
                    Box(b,"Visible timber crib",-1.45f,-1.45f,.15f,1.45f,1.45f,1.43f);
                    Box(b,"Raised closed mill volume",-1.675f,-1.65f,1.75f,1.675f,1.65f,4.90f);
                    for(int i=0;i<12;i++){
                        float z=(i+1)*1.99f/12,y=2.1f+(11-i)*.23f;
                        b.Solid("Visible mill stair",0,y,z-.06f,1.12f,.27f,.12f);
                    }
                    // Blades and hub have their own original material meshes,
                    // parented at the source pivot across all three LODs.
                    var pivot=Geometry.Group("Honey mill independent sail pivot",b.Root.transform,
                        b.Root.transform.InverseTransformPoint(b.SourcePoint(0,-2.15f,4.63f)));
                    foreach(var l in b.Lod.GetLODs()){
                        int count=0;
                        foreach(var r in l.renderers){
                            var materials=r.sharedMaterials;
                            if(materials.Length!=1||!materials[0].name.StartsWith("Russian architecture postmill_rotor",StringComparison.Ordinal))continue;
                            r.transform.SetParent(pivot.transform,true);count++;
                        }
                        if(count!=4)throw new InvalidOperationException("Honey mill missing independent rotor groups");
                    }
                    pivot.AddComponent<RealmWindmillRotorMotion>();b.Lod.RecalculateBounds();break;
                default:throw new InvalidOperationException("Unknown approved minor town plot "+kind);
            }
        }
        public static void BuildCourtyard(Transform root,DemoPalette palette){
            // The approved little Honey courtyard uses two previously approved
            // oak benches and one cast-iron lantern, not new generic services.
            foreach(float z in new[]{3.7f,7.0f})
                RealmRussianArchitecture.TryBuildUrbanAsset(root,"Honey courtyard oak bench "+z,"bench",new Vector3(30.6f,0,z),90,palette,b=>{
                    Box(b,"Oak bench seat and legs",-.90f,-.40f,0,.90f,.37f,.51f);
                    Box(b,"Oak bench visible back",-.90f,.30f,.49f,.90f,.45f,1.12f);
                },out _);
            RealmRussianArchitecture.TryBuildUrbanAsset(root,"Honey courtyard cast iron lamp","lamp",new Vector3(25.1f,0,5.3f),0,palette,b=>{
                Box(b,"Cast iron lamp foot",-.19f,-.19f,0,.19f,.19f,.30f);
                Box(b,"Cast iron lamp shaft",-.065f,-.065f,.30f,.065f,.065f,2.62f);
            },out _);
        }
    }
}
