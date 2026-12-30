using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity.Editor
{
    // Native verification of actual generated body mesh and all weighted
    // poses. Does not introduce a runtime mesh, renderer or gameplay state.
    public static class RealmClothSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Lined coat: "+message);}
        static int Find(int[] parent,int n){while(parent[n]!=n){parent[n]=parent[parent[n]];n=parent[n];}return n;}
        static void Join(int[] parent,int a,int b){int x=Find(parent,a),y=Find(parent,b);if(x!=y)parent[y]=x;}
        static bool Tail(BoneWeight w)=>(w.boneIndex0>=16&&w.weight0>.001f)||(w.boneIndex1>=16&&w.weight1>.001f);
        static bool EqualWeight(BoneWeight a,BoneWeight b)=>
            a.boneIndex0==b.boneIndex0&&a.boneIndex1==b.boneIndex1&&a.boneIndex2==b.boneIndex2&&a.boneIndex3==b.boneIndex3&&
            Mathf.Abs(a.weight0-b.weight0)<.00001f&&Mathf.Abs(a.weight1-b.weight1)<.00001f&&Mathf.Abs(a.weight2-b.weight2)<.00001f&&Mathf.Abs(a.weight3-b.weight3)<.00001f;
        public static void Verify(RealmVisualAvatar actor)
        {
            var skin=actor.BodyRenderer;var m=skin.sharedMesh;var v=m.vertices;var w=m.boneWeights;
            Check(m.subMeshCount==9&&skin.bones.Length==18&&actor.BodyTriangleCount<4900,"existing material/skeleton/triangle budget");
            var parent=new int[v.Length];for(int i=0;i<parent.Length;i++)parent[i]=i;
            var tris=new int[m.subMeshCount][];
            for(int sub=0;sub<tris.Length;sub++){
                var t=tris[sub]=m.GetTriangles(sub);
                for(int i=0;i<t.Length;i+=3){Join(parent,t[i],t[i+1]);Join(parent,t[i],t[i+2]);}
            }
            var components=new Dictionary<int,List<int>>();var masks=new Dictionary<int,int>();
            for(int i=0;i<v.Length;i++){
                int k=Find(parent,i);if(!components.TryGetValue(k,out var list)){list=new List<int>();components.Add(k,list);}list.Add(i);
            }
            for(int sub=0;sub<tris.Length;sub++)for(int i=0;i<tris[sub].Length;i+=3){
                int k=Find(parent,tris[sub][i]);masks.TryGetValue(k,out int mask);masks[k]=mask|(1<<sub);
            }
            var panels=new List<List<int>>();
            foreach(var pair in components){
                if(!masks.TryGetValue(pair.Key,out int mask)||(mask&((1<<0)|(1<<3)|(1<<7)))!=((1<<0)|(1<<3)|(1<<7)))continue;
                bool tail=false;foreach(int i in pair.Value)if(Tail(w[i])){tail=true;break;}
                if(!tail)continue;
                var panel=pair.Value;Check(panel.Count==168,"one closed 7×12 outer/inner pane");
                var edges=new Dictionary<ulong,(int count,int orientation)>();
                void Edge(int a,int b){
                    int lo=Mathf.Min(a,b),hi=Mathf.Max(a,b);ulong key=((ulong)(uint)lo<<32)|(uint)hi;
                    edges.TryGetValue(key,out var e);edges[key]=(e.count+1,e.orientation+(a<b?1:-1));
                }
                foreach(var t in tris)for(int j=0;j<t.Length;j+=3)if(Find(parent,t[j])==pair.Key){
                    Check(Vector3.Cross(v[t[j+1]]-v[t[j]],v[t[j+2]]-v[t[j]]).sqrMagnitude>1e-14f,"nondegenerate panel face");
                    Edge(t[j],t[j+1]);Edge(t[j+1],t[j+2]);Edge(t[j+2],t[j]);
                }
                foreach(var e in edges.Values)Check(e.count==2&&e.orientation==0,"sewn manifold edge and consistent winding");
                int half=panel.Count/2;for(int j=0;j<half;j++){
                    int a=panel[j],b=panel[j+half];float thickness=Vector3.Distance(v[a],v[b]);
                    Check(EqualWeight(w[a],w[b])&&thickness>.004f&&thickness<.014f,"paired lining weight and rest thickness");
                }
                panels.Add(panel);
            }
            Check(panels.Count==2,"exact two lined split coattails");
            var baked=new Mesh();
            void PoseCheck(){
                skin.BakeMesh(baked);var p=baked.vertices;Check(p.Length==v.Length,"baked skin topology");
                foreach(var panel in panels){
                    int half=panel.Count/2;for(int j=0;j<half;j++){
                        int a=panel[j],b=panel[j+half];float rest=Vector3.Distance(v[a],v[b]),actual=Vector3.Distance(p[a],p[b]);
                        Check(actual>rest*.75f&&actual<rest*1.12f,"deforming lining stays attached through pose");
                    }
                }
            }
            try{
                for(int i=0;i<8;i++){
                    float phase=i*Mathf.PI/4;actor.PoseLocomotion(i*.13f,phase,1,true,0,false,false,5.5f);PoseCheck();
                }
                actor.Pose(0,0,false,true);PoseCheck();
                actor.Pose(28,.4f,true,false);PoseCheck();
                actor.PoseLocomotion(1,2.4f,.8f,false,0,false,false,1.5f);actor.PoseClassAttack(RealmClass.Warrior,.48f,false,false);PoseCheck();
            }finally{
                UnityEngine.Object.DestroyImmediate(baked);actor.Pose(0,0,false,false);
            }
        }
    }
}
