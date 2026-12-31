using System;
using UnityEngine;
namespace SealUnity
{
    // B1 uses the original approved 120 x 80m palace, split into five
    // authored solid exterior sections and one open 12-triangle court.
    public static class RealmEarthPalaceArt
    {
        public const string Name="Zlatovenets original sectioned Imperial Palace";
        public const float RootHeight=-.188f; // 0.20m source terrace top at +.012, actual old terrain remains ground
        public static readonly string[] Kinds={"palacecentral","palacewestconnector","palaceeastconnector","palacewestwing","palaceeastwing","palacecourt"};
        public static readonly Vector2[] Pivots={new Vector2(0,23.6f),new Vector2(-37,25.25f),new Vector2(37,25.25f),new Vector2(-47.5f,-13.75f),new Vector2(47.5f,-13.75f),Vector2.zero};
        static readonly float[] BodyWidths={30,44,44,23,23};
        static readonly float[] BodyDepths={30.8f,27.5f,27.5f,50.5f,50.5f};
        static void BuildCollision(RealmRussianArchitecture.Building b,int section){
            if(section==5)return; // open court uses existing true dry terrain, not a blocking pavilion
            b.Solid("Palace closed authored stone body",0,0,9.645f,BodyWidths[section],BodyDepths[section],19.29f);
            // The body itself exceeds the existing Earth 16m flight ceiling.
            // Non-accessible high roofs/spires do not introduce new collision gameplay.
            if(section!=0)return;
            for(int i=0;i<8;i++){
                float h=.153f*(i+1),y=6.05f+i*.25f-Pivots[0].y;
                b.Solid("Palace actual exterior stair "+(i+1),0,y,h*.5f,19.2f,4f-i*.5f,h);
            }
            foreach(float sign in new[]{-1f,1f})
                b.Solid("Palace visible stone stair parapet",sign*10,6f-Pivots[0].y,.62f,.7f,4.2f,1.24f);
        }
        public static bool TryBuild(Transform capital,Vector3 position,DemoPalette palette){
            GameObject palace=null;
            try{
                // Measure the metre markers at a neutral local origin, not
                // under the large world offset. It stays invisible/non-solid
                // until all six mounts and exact placements are validated.
                palace=new GameObject(Name);palace.SetActive(false);
                var parts=new RealmRussianArchitecture.Building[Kinds.Length];
                for(int i=0;i<Kinds.Length;i++){
                    int part=i;
                    if(!RealmRussianArchitecture.TryBuildUrbanAsset(palace.transform,"Original palace section "+Kinds[i],Kinds[i],Vector3.zero,0,palette,b=>BuildCollision(b,part),out parts[i],true))
                        throw new InvalidOperationException("Incomplete native palace section "+Kinds[i]);
                }
                // Read the same native FBX orientation markers from every
                // section before moving its original pivot. All share one
                // physical east/west frame, whichever handedness the actual
                // native Blender/FBX import uses; do NOT center each mesh.
                var first=parts[0];var origin=first.SourcePoint(0,0,0);
                var east=first.SourcePoint(1,0,0)-origin;var back=first.SourcePoint(0,1,0)-origin;var up=first.SourcePoint(0,0,1)-origin;
                float handedness=east.x<0?-1f:1f;
                if(Vector3.Distance(east.normalized,new Vector3(handedness,0,0))>.005f||
                   Vector3.Distance(back.normalized,Vector3.forward)>.005f||Vector3.Distance(up.normalized,Vector3.up)>.005f)
                    throw new InvalidOperationException("Palace source axes are not canonical metres");
                var placements=new Vector3[parts.Length];
                for(int i=0;i<parts.Length;i++){
                    var b=parts[i];var o=b.SourcePoint(0,0,0);
                    if(Vector3.Distance(b.SourcePoint(1,0,0)-o,east)>.02f||Vector3.Distance(b.SourcePoint(0,1,0)-o,back)>.02f||
                       Vector3.Distance(b.SourcePoint(0,0,1)-o,up)>.02f||Vector3.Distance(o,origin)>.02f)
                        throw new InvalidOperationException("Palace common source frame mismatch "+b.Kind);
                    // Canonical axes are known after normalization. Use their
                    // measured X sign, but exact original pivot distances:
                    // multiplying slightly rounded marker deltas across 50m
                    // produced centimetre-wide seams in the host probe.
                    placements[i]=new Vector3(handedness*Pivots[i].x,0,Pivots[i].y);
                }
                for(int i=0;i<parts.Length;i++)parts[i].Root.transform.parent.localPosition=placements[i];
                palace.AddComponent<RealmPalaceSectionLod>().Bind(parts);
                palace.transform.SetParent(capital,false);palace.transform.localPosition=position+new Vector3(0,RootHeight,0);
                palace.SetActive(true);return true;
            }catch(Exception e){
                if(palace){palace.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(palace);else UnityEngine.Object.DestroyImmediate(palace);}
                Debug.LogWarning("Original full palace unavailable; previous palace remains. "+e.Message);return false;
            }
        }
    }

    // Fixed-size section selection, no allocations or renderer hiding.
    // 0 = near, 1 = middle, 2 = far. Court always far (identical 12 tris).
    public static class RealmPalaceBudget
    {
        public const int Corps=5,Sections=6,MaxTriangles=77128;
        static readonly int[,] Triangles={{27364,8684,3616},{40548,13440,3420},{40548,13440,3420},{42632,14008,3732},{42632,14008,3732},{12,12,12}};
        public static int TriangleCount(int[] tiers){int total=0;for(int i=0;i<Sections;i++)total+=Triangles[i,tiers[i]];return total;}
        public static void Choose(float[] distances,int[] previous,int[] desired){
            for(int i=0;i<Sections;i++)desired[i]=2;
            int near=-1;float best=float.PositiveInfinity;
            for(int i=0;i<Corps;i++){
                float d=distances[i];if(float.IsNaN(d)||float.IsInfinity(d)||d<0||d>(previous[i]==0?22f:18f))continue;
                float score=d-(previous[i]==0?4f:0);if(score<best){best=score;near=i;}
            }
            if(near>=0)desired[near]=0;
            for(int slot=0;slot<2;slot++){
                int medium=-1;best=float.PositiveInfinity;
                for(int i=0;i<Corps;i++){
                    float d=distances[i];if(desired[i]!=2||float.IsNaN(d)||float.IsInfinity(d)||d<0||d>(previous[i]<=1?49f:45f))continue;
                    float score=d-(previous[i]<=1?4f:0);if(score<best){best=score;medium=i;}
                }
                if(medium>=0)desired[medium]=1;
            }
        }
    }

}
