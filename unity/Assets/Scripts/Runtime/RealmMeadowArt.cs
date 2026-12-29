using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // Original, one-batch meadow art. Dense wind-shaped grass is concentrated
    // along the visually important roadside, not wasted on distant hills.
    public static class RealmMeadowArt
    {
        public const int MaxVertices=8200,MaxTriangles=6800;
        public const int LowVertices=1600,MediumVertices=4000;
        public const float RootSink=.016f;
        // Sample the *actual* 21x21 terrain triangle at the plant's location.
        // It is not the analytic smooth surface between mesh vertices.
        public static float SurfaceHeight(int ix,int iz,float x,float z)=>SurfaceHeight(ix,iz,x,z,null);
        static float SurfaceHeight(int ix,int iz,float x,float z,float[] sampled)
        {
            float originX=ix*RealmOpenWorldLayout.Cell,originZ=iz*RealmOpenWorldLayout.Cell;
            const float step=RealmOpenWorldLayout.Cell/20f;
            float fx=(x-originX)/step,fz=(z-originZ)/step;
            int u=Mathf.Clamp(Mathf.FloorToInt(fx),0,19),v=Mathf.Clamp(Mathf.FloorToInt(fz),0,19);
            float a=Mathf.Clamp01(fx-u),b=Mathf.Clamp01(fz-v);
            float X(int n)=>originX+RealmOpenWorldLayout.Cell*n/20f;
            float Z(int n)=>originZ+RealmOpenWorldLayout.Cell*n/20f;
            float H(int i,int j)=>sampled==null?RealmOpenWorldLayout.Height(X(i),Z(j)):sampled[j*21+i];
            float p=H(u,v),q=H(u+1,v),r=H(u,v+1),s=H(u+1,v+1);
            return a+b<=1?p+(q-p)*a+(r-p)*b:s+(r-s)*(1-a)+(q-s)*(1-b);
        }
        static int Seed(int ix,int iz,int site)=>unchecked(ix*7321943^iz*1939417^771^site*83492791);
        static float R(System.Random rng,float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        sealed class Draft
        {
            public readonly List<Vector3> v;public readonly List<Vector2> uv;public readonly List<Color> colors;public readonly List<int> tris;
            readonly int ix,iz;readonly float cx,cz;readonly float[] sampled=new float[441];
            public Draft(int ix,int iz,int cap){
                this.ix=ix;this.iz=iz;cx=(ix+.5f)*RealmOpenWorldLayout.Cell;cz=(iz+.5f)*RealmOpenWorldLayout.Cell;v=new List<Vector3>(cap);uv=new List<Vector2>(cap);colors=new List<Color>(cap);tris=new List<int>(cap*3);
                // Reuse the same 441 height samples across every blade root;
                // no trigonometric terrain resampling per blade on mobile.
                for(int j=0;j<21;j++)for(int i=0;i<21;i++)sampled[j*21+i]=RealmOpenWorldLayout.Height(ix*RealmOpenWorldLayout.Cell+RealmOpenWorldLayout.Cell*i/20f,iz*RealmOpenWorldLayout.Cell+RealmOpenWorldLayout.Cell*j/20f);
            }
            void Point(Vector3 pos,Color color,float across,float wind){v.Add(pos);uv.Add(new Vector2(across,wind));colors.Add(color);}
            void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
            Vector3 Root(float x,float z)=>new Vector3(x-cx,SurfaceHeight(ix,iz,x,z,sampled)-RootSink,z-cz);
            // Seven shared vertices form a true curved V-fold (two surfaces at
            // each height) rather than three independent flat triangles.
            // The roots follow individual surface samples; the tip bends in
            // the wind and the ridge catches light from different directions.
            public void Blade(float x,float z,float angle,float h,float halfWidth,float lean,Color dark,Color mid,Color light)
            {
                var dir=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));var side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var p=Root(x,z);var m=p+Vector3.up*(h*.52f)+dir*(lean*.29f);var tip=p+Vector3.up*h+dir*lean;
                var edge=side*halfWidth;var ridge=dir*halfWidth*.30f;int k=v.Count;
                Point(Root(x-edge.x,z-edge.z),dark,0,0);
                Point(Root(x+ridge.x*.35f,z+ridge.z*.35f),Color.Lerp(dark,mid,.10f),.5f,0);
                Point(Root(x+edge.x,z+edge.z),dark,1,0);
                Point(m-edge*.62f,mid,0,.52f);Point(m+ridge,Color.Lerp(mid,light,.12f),.5f,.52f);Point(m+edge*.62f,mid,1,.52f);
                Point(tip,light,.5f,1);
                Tri(k,k+1,k+4);Tri(k,k+4,k+3);Tri(k+1,k+2,k+5);Tri(k+1,k+5,k+4);Tri(k+3,k+4,k+6);Tri(k+4,k+5,k+6);
            }
            // One slender reed and the three dimensional grain head share the
            // same material, moved by the existing root-weighted wind shader.
            public void SeedHead(float x,float z,float angle,float h,Color baseColor,Color gold){
                Blade(x,z,angle,h,.018f,.095f,baseColor,gold,gold);
                var dir=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));var p=Root(x,z)+Vector3.up*(h*.84f)+dir*.065f;
                for(int i=0;i<3;i++){
                    float a=angle+i*Mathf.PI*2/3;var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.043f;int k=v.Count;
                    Point(p-side*.32f,gold,0,.84f);Point(p+side*.32f,gold,1,.84f);
                    Point(p-side+Vector3.up*.085f,Color.Lerp(gold,Color.white,.14f),0,.92f);Point(p+side+Vector3.up*.085f,gold,1,.92f);
                    Point(p+Vector3.up*.15f+dir*.018f,gold,.5f,1);Tri(k,k+1,k+3);Tri(k,k+3,k+2);Tri(k+2,k+3,k+4);
                }
            }
            public Mesh Finish(){
                var mesh=new Mesh{name="Layered imperial golden meadow"};mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(.32f);mesh.bounds=bounds;return mesh;
            }
        }
        public static Mesh Build(int ix,int iz,int quality)
        {
            quality=Mathf.Clamp(quality,0,2);bool roadside=iz==0||iz==-1;int cap=quality==0?LowVertices:quality==1?MediumVertices:MaxVertices;
            var draft=new Draft(ix,iz,cap);float cx=(ix+.5f)*RealmOpenWorldLayout.Cell,cz=(iz+.5f)*RealmOpenWorldLayout.Cell;
            int near=roadside?(quality==0?32:quality==1?72:128):0;
            int far=roadside?(quality==0?12:quality==1?20:32):(quality==0?16:quality==1?36:64);
            void Tuft(float x,float z,int site,bool shoulder){
                if(Mathf.Abs(z)<6.45f||RealmOpenWorldLayout.NearSite(x,z,3.0f))return;
                if(roadside&&Mathf.Abs(x-(cx+7))<3.65f&&Mathf.Abs(Mathf.Abs(z)-10)<3.65f)return;
                var rng=new System.Random(Seed(ix,iz,site));
                float warm=R(rng,0,1),height=R(rng,.80f,1.18f);float wave=.5f+.5f*Mathf.Sin(x*.16f+z*.32f);bool broad=warm<.21f&&!shoulder||warm<.12f;
                var root=Color.Lerp(new Color(.12f,.20f,.075f),new Color(.25f,.19f,.065f),warm);
                var mid=Color.Lerp(new Color(.38f,.46f,.16f),new Color(.75f,.49f,.12f),warm);
                var tip=Color.Lerp(new Color(.64f,.69f,.28f),new Color(.99f,.82f,.40f),warm);
                if(broad){root=new Color(.095f,.19f,.064f);mid=new Color(.31f,.50f,.15f);tip=new Color(.61f,.72f,.28f);}
                int blades=quality==0?4:quality==1?5:6;
                float baseAngle=R(rng,0,Mathf.PI*2);
                for(int j=0;j<blades;j++){
                    float a=baseAngle+j*2.399963f+R(rng,-.38f,.38f),radius=R(rng,.045f,.38f),gx=x+Mathf.Sin(a)*radius,gz=z+Mathf.Cos(a)*radius;
                    float h=height*(broad?R(rng,.16f,.34f):R(rng,.43f,.76f))*(.91f+.19f*wave);
                    float w=broad?R(rng,.045f,.080f):R(rng,.032f,.063f);float lean=broad?R(rng,.28f,.42f):h*R(rng,.32f,.58f);
                    draft.Blade(gx,gz,a,h,w,lean,root,mid,tip);
                }
                // Quality tiers keep positions/prefix blades; only higher tiers
                // add economical grain heads. Independent seed prevents jumps.
                if(quality>0&&!broad&&site%5==0){var seed=new System.Random(Seed(ix,iz,site^0x514));float h=R(seed,.60f,.84f);draft.SeedHead(x,z,R(seed,0,Mathf.PI*2),h,root,tip);}
            }
            // Stratified jittered placement has no regular visible grid and
            // no sparse random holes. Prefix traversal is stable across LODs.
            for(int i=0;i<near;i++){
                int cell=i*53%128,col=cell%32,row=cell/32;var r=new System.Random(Seed(ix,iz,cell+1000));
                float x=cx-31+(col+.5f)*62/32+R(r,-.69f,.69f),z=6.7f+(row+.5f)*7.5f/4+R(r,-.61f,.61f);
                Tuft(x,iz==0?z:-z,cell,true);
            }
            for(int i=0;i<far;i++){
                int cells=roadside?64:128,cell=i*37%cells,col=cell%16,row=cell/16;var r=new System.Random(Seed(ix,iz,cell+3000));
                float x=cx-30+(col+.5f)*60/16+R(r,-1.15f,1.15f);
                float z=roadside?15.0f+(row+.5f)*15.8f/4+R(r,-.90f,.90f):cz-30+(row+.5f)*60/8+R(r,-1.5f,1.5f);
                if(roadside&&iz<0)z=-z;
                Tuft(x,z,cell+2000,false);
            }
            return draft.Finish();
        }
    }
}
