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
        readonly struct Triangle
        {
            public readonly Vector3 A,B,C,Min,Max;
            public Triangle(Vector3 a,Vector3 b,Vector3 c){A=a;B=b;C=c;
                Min=new Vector3(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),Mathf.Min(a.y,Mathf.Min(b.y,c.y)),Mathf.Min(a.z,Mathf.Min(b.z,c.z)));
                Max=new Vector3(Mathf.Max(a.x,Mathf.Max(b.x,c.x)),Mathf.Max(a.y,Mathf.Max(b.y,c.y)),Mathf.Max(a.z,Mathf.Max(b.z,c.z)));}
        }
        static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        // Interior segment/triangle crossing, with a small tolerance for
        // merely touching seams. No game colliders or physics scene needed.
        static bool Crosses(Vector3 from,Vector3 to,Triangle t){
            Vector3 d=to-from,e1=t.B-t.A,e2=t.C-t.A,h=Vector3.Cross(d,e2);
            float det=Dot(e1,h);if(Mathf.Abs(det)<1e-10f)return false;
            float inv=1/det;Vector3 q=from-t.A;float u=Dot(q,h)*inv;
            if(u<=.00001f||u>=.99999f)return false;
            Vector3 r=Vector3.Cross(q,e1);float v=Dot(d,r)*inv;
            if(v<=.00001f||u+v>=.99999f)return false;
            float s=Dot(e2,r)*inv;return s>.00001f&&s<.99999f;
        }
        static bool Overlap(Triangle a,Triangle b){
            if(a.Max.x<b.Min.x||a.Min.x>b.Max.x||a.Max.y<b.Min.y||a.Min.y>b.Max.y||a.Max.z<b.Min.z||a.Min.z>b.Max.z)return false;
            return Crosses(a.A,a.B,b)||Crosses(a.B,a.C,b)||Crosses(a.C,a.A,b)||Crosses(b.A,b.B,a)||Crosses(b.B,b.C,a)||Crosses(b.C,b.A,a);
        }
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
            bool campaign=skin.sharedMaterials[0].name=="Imperial campaign embroidery";
            bool workshop=skin.sharedMaterials[0].name=="Workshop stitched leather";
            var clothTriangles=new List<int>();var legTriangles=new List<int>();
            var bibTriangles=new List<int>();var beltTriangles=new List<int>();
            if(campaign||workshop){
                // Selected authored civilian outfits retain the nine slots,
                // same skeleton, and one compact artwork atlas each.
                Check(actor.BodyTriangleCount<=(campaign?4398:4530),"authored art stays within original civilian triangle budget");
                var atlas=Resources.Load<Texture2D>(campaign?"Textures/imperial_campaign_embroidery":"Textures/imperial_workshop_leather");
                Check(atlas&&atlas.width==512&&atlas.height==512,"actual imported authored costume atlas");
                for(int i=0;i<skin.sharedMaterials.Length;i++){
                    bool bound=skin.sharedMaterials[i].GetTexture("_BaseMap")==atlas;
                    Check(bound==(i==0),"atlas reserved for outer coat/apron surfaces");
                }
                if(campaign)Check(skin.sharedMaterials[1].name=="Woven campaign breeches"&&skin.sharedMaterials[5].name=="Woven ivory waistcoat","woven cream textiles rather than plaster");
                else Check(skin.sharedMaterials[1].name=="Workshop dark woven trousers"&&skin.sharedMaterials[5].name=="Workshop woven linen","real workshop linen rather than ceremonial wool");
                var panelRoots=new HashSet<int>();foreach(var panel in panels)panelRoots.Add(Find(parent,panel[0]));
                var legs=new HashSet<int>();var bibRoots=new HashSet<int>();var beltRoots=new HashSet<int>();foreach(var pair in components){
                    if(panelRoots.Contains(pair.Key))continue;
                    float low=float.PositiveInfinity,high=float.NegativeInfinity;foreach(int i in pair.Value){low=Mathf.Min(low,v[i].y);high=Mathf.Max(high,v[i].y);}
                    if(low<.45f&&high<=.871f)legs.Add(pair.Key);
                    // The Artisan's separate curved bib and layered pocket
                    // are actual Coat triangles above the apron panels.
                    if(workshop&&masks.TryGetValue(pair.Key,out int mask)){
                        if(mask==(1<<0)&&low>.89f&&high<1.35f)bibRoots.Add(pair.Key);
                        if(mask==(1<<2)&&low>.90f&&high<1.01f)beltRoots.Add(pair.Key);
                    }
                }
                if(workshop)Check(bibRoots.Count==2&&beltRoots.Count==1,"actual leather bib, pocket and apron tie layers");
                foreach(var t in tris)for(int j=0;j<t.Length;j+=3){
                    int root=Find(parent,t[j]);var destination=panelRoots.Contains(root)||bibRoots.Contains(root)?clothTriangles:legs.Contains(root)?legTriangles:null;
                    if(destination!=null){destination.Add(t[j]);destination.Add(t[j+1]);destination.Add(t[j+2]);}
                    if(bibRoots.Contains(root)){bibTriangles.Add(t[j]);bibTriangles.Add(t[j+1]);bibTriangles.Add(t[j+2]);}
                    if(beltRoots.Contains(root)){beltTriangles.Add(t[j]);beltTriangles.Add(t[j+1]);beltTriangles.Add(t[j+2]);}
                }
                Check(clothTriangles.Count==(workshop?832:664)*3&&legTriangles.Count>=800*3,"actual garment and leg/boot triangles for crossing test");
                if(workshop)Check(bibTriangles.Count==168*3&&beltTriangles.Count==96*3,"actual bib and tie triangles for crossing test");
            }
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
            void CrossingCheck(){
                if(!campaign&&!workshop)return;
                var verts=baked.vertices;var cloth=new Triangle[clothTriangles.Count/3];var legs=new Triangle[legTriangles.Count/3];
                for(int i=0;i<cloth.Length;i++)cloth[i]=new Triangle(verts[clothTriangles[i*3]],verts[clothTriangles[i*3+1]],verts[clothTriangles[i*3+2]]);
                for(int i=0;i<legs.Length;i++)legs[i]=new Triangle(verts[legTriangles[i*3]],verts[legTriangles[i*3+1]],verts[legTriangles[i*3+2]]);
                foreach(var a in cloth)foreach(var b in legs)Check(!Overlap(a,b),"tailored outer garment intersects actual animated leg/boot");
                if(workshop){
                    var bib=new Triangle[bibTriangles.Count/3];var belt=new Triangle[beltTriangles.Count/3];
                    for(int i=0;i<bib.Length;i++)bib[i]=new Triangle(verts[bibTriangles[i*3]],verts[bibTriangles[i*3+1]],verts[bibTriangles[i*3+2]]);
                    for(int i=0;i<belt.Length;i++)belt[i]=new Triangle(verts[beltTriangles[i*3]],verts[beltTriangles[i*3+1]],verts[beltTriangles[i*3+2]]);
                    foreach(var a in bib)foreach(var b in belt)Check(!Overlap(a,b),"apron tie intersects actual leather bib/pocket");
                }
            }
            try{
                for(int i=0;i<8;i++){
                    float phase=i*Mathf.PI/4;actor.PoseLocomotion(i*.13f,phase,1,true,0,false,false,5.5f);PoseCheck();
                }
                actor.Pose(0,0,false,true);PoseCheck();
                actor.Pose(28,.4f,true,false);PoseCheck();
                actor.PoseLocomotion(1,2.4f,.8f,false,0,false,false,1.5f);actor.PoseClassAttack(RealmClass.Warrior,.48f,false,false);PoseCheck();
                if(campaign||workshop){
                    actor.Pose(0,0,false,false);PoseCheck();CrossingCheck();
                    foreach(float speed in new[]{1.5f,3.3f,6f})foreach(float direction in new[]{-1f,1f})for(int i=0;i<16;i++){
                        actor.PoseLocomotion(i*.13f,i*Mathf.PI/8,1,speed>4,0,false,false,speed,0,direction);PoseCheck();CrossingCheck();
                    }
                    actor.Pose(0,0,false,true);PoseCheck();CrossingCheck();
                    actor.Pose(28,.4f,true,false);PoseCheck();CrossingCheck();
                    foreach(RealmClass cls in Enum.GetValues(typeof(RealmClass))){
                        actor.PoseLocomotion(1,2.4f,.8f,false,0,false,false,1.5f);actor.PoseClassAttack(cls,.48f,false,false);PoseCheck();CrossingCheck();
                    }
                    if(workshop)for(int pose=0;pose<8;pose++){
                        actor.PoseResident(pose*.35f,87,0,0,RealmMotion.Activity.Forge,1);PoseCheck();CrossingCheck();
                    }
                }
            }finally{
                UnityEngine.Object.DestroyImmediate(baked);actor.Pose(0,0,false,false);
            }
        }
    }
}
