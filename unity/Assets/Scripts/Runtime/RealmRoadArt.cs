using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // Art only. The normal URP path requires no overlay at all.
    public static class RealmRoadArt
    {
        public static bool IntegratedRoad(Material ground)=>ground&&ground.shader&&ground.shader.name=="Seal of Depths/Province Ground";
        public const float FallbackLift=.006f;
        // Unsupported shader only: clip the existing terrain triangles to the
        // road strip. Unlike resampling height, these triangles are coplanar
        // to the walkable mesh with a small anti-z-fighting offset.
        public static Mesh FallbackRoad(Mesh ground,float centerX,float centerZ)
        {
            float lo=-RealmOpenWorldLayout.RoadHalf-centerZ,hi=RealmOpenWorldLayout.RoadHalf-centerZ;
            var vertices=ground.vertices;var indices=ground.triangles;
            var result=new List<Vector3>(256);var uv=new List<Vector2>(256);var tris=new List<int>(384);
            var a=new List<Vector3>(5);var b=new List<Vector3>(5);
            void Clip(List<Vector3> input,List<Vector3> output,float edge,bool above){
                output.Clear();if(input.Count==0)return;Vector3 previous=input[input.Count-1];bool was=above?previous.z>=edge:previous.z<=edge;
                foreach(var current in input){bool inside=above?current.z>=edge:current.z<=edge;
                    if(inside!=was){float t=(edge-previous.z)/(current.z-previous.z);var p=Vector3.Lerp(previous,current,t);p.z=edge;output.Add(p);}
                    if(inside)output.Add(current);previous=current;was=inside;
                }
            }
            void Add(Vector3 p){tris.Add(result.Count);result.Add(p+Vector3.up*FallbackLift);uv.Add(new Vector2((centerX+p.x)*.36f,(centerZ+p.z)*.36f));}
            for(int i=0;i<indices.Length;i+=3){
                a.Clear();a.Add(vertices[indices[i]]);a.Add(vertices[indices[i+1]]);a.Add(vertices[indices[i+2]]);
                Clip(a,b,lo,true);Clip(b,a,hi,false);if(a.Count<3)continue;
                for(int j=1;j<a.Count-1;j++){
                    if(Vector3.Cross(a[j]-a[0],a[j+1]-a[0]).sqrMagnitude<1e-10f)continue;
                    Add(a[0]);Add(a[j]);Add(a[j+1]);
                }
            }
            return Geometry.Make("Draped fallback road",result,uv,tris);
        }
    }
}
