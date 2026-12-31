using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // Measured new high arch proposal, original four river crossings.
    // No boat controls, actor, quest, or change to outer world bounds.
    public static class RealmEarthRiverArt
    {
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Terrain(Transform root,string name,float x0,float x1,float z0,float z1,Func<float,float,float> height,Material mat,bool solid,float uv,float spacing){
            float cx=(x0+x1)*.5f,cz=(z0+z1)*.5f;
            int nx=Math.Max(2,(int)Math.Ceiling((x1-x0)/spacing)+1),nz=Math.Max(2,(int)Math.Ceiling((z1-z0)/spacing)+1);
            Geometry.MeshObject(name,root,V(cx,0,cz),Geometry.Terrain(x1-x0,z1-z0,nx,nz,(x,z)=>height(x+cx,z+cz),uv),mat,solid);
        }
        static void RiverStrip(Transform root,DemoPalette p,float x0,float x1,int nx){
            float cx=(x0+x1)*.5f;
            Geometry.MeshObject("Zlatitsa actual riverbed",root,V(cx,0,0),Geometry.Terrain(x1-x0,24,nx,49,(x,z)=>RealmEarthCapitalLayout.BedHeight(x+cx,z),.38f),p.rockScan,true);
        }
        sealed class Draft {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool deck=false,float originX=0){
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                Vector3 n=Vector3.Cross(b-a,c-a);bool alongX=Mathf.Abs(n.x)>Mathf.Abs(n.z);
                foreach(var q in new[]{a,b,c,d})uv.Add(deck?new Vector2((q.x+originX)*.45f,q.z*.45f):alongX?new Vector2(q.z*.45f,q.y*.45f):new Vector2((q.x+originX)*.45f,q.y*.45f));
                t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            public Mesh Mesh(string name)=>Geometry.Make(name,v,uv,t);
        }
        // Actual visible top and closed mesh collider share exact profile.
        static void SolidStrip(Transform holder,string name,float x0,float x1,float z0,float z1,Func<float,float> top,Func<float,float> bottom,Material stone,Material topMaterial,bool splitTop,float originX){
            var solid=new Draft();var sides=new Draft();var upper=new Draft();int n=(int)Math.Round((z1-z0)*2);
            void Side(Vector3 a,Vector3 b,Vector3 c,Vector3 d){solid.Quad(a,b,c,d,false,originX);sides.Quad(a,b,c,d,false,originX);}
            for(int i=0;i<n;i++){
                float a=z0+(z1-z0)*i/n,b=z0+(z1-z0)*(i+1)/n;
                var al=V(x0,top(a),a);var ar=V(x1,top(a),a);var bl=V(x0,top(b),b);var br=V(x1,top(b),b);
                var dl=V(x0,bottom(a),a);var dr=V(x1,bottom(a),a);var el=V(x0,bottom(b),b);var er=V(x1,bottom(b),b);
                solid.Quad(al,bl,br,ar,true,originX);upper.Quad(al,bl,br,ar,true,originX);
                Side(dl,dr,er,el);Side(dl,el,bl,al);Side(dr,ar,br,er);
                if(i==0)Side(dl,al,ar,dr);if(i==n-1)Side(el,er,br,bl);
            }
            if(splitTop){
                var body=Geometry.MeshObject(name+" masonry",holder,Vector3.zero,sides.Mesh(name+" masonry"),stone);
                body.AddComponent<MeshCollider>().sharedMesh=solid.Mesh(name+" exact closed collision");
                Geometry.MeshObject("Walkable bridge deck",holder,Vector3.zero,upper.Mesh("Original arch paving"),topMaterial);
            }else Geometry.MeshObject(name,holder,Vector3.zero,solid.Mesh(name),stone,true);
        }
        static void Bridge(Transform root,RealmEarthCapitalLayout.Bridge b,DemoPalette p,Material paving){
            var holder=Geometry.Group("High imperial stone arch bridge",root,V(b.X,0,0)).transform;
            float half=b.Width*.5f;
            SolidStrip(holder,"High arch load-bearing vault",-half,half,-22,22,RealmEarthCapitalLayout.DeckHeight,RealmEarthCapitalLayout.SoffitHeight,p.wall,paving?paving:p.cobble,true,b.X);
            foreach(int side in new[]{-1,1}){
                // Decorative pale voussoir band follows the actual vault
                // profile above the clear opening, never below its soffit.
                var band=new Draft();float face=side*(half+.014f);
                for(int i=0;i<48;i++){
                    float a=-12+i*.5f+.018f,z=a+.464f;
                    float lo=RealmEarthCapitalLayout.SoffitHeight(a)+.03f,hi=RealmEarthCapitalLayout.SoffitHeight(z)+.03f;
                    var A=V(face,lo,a);var B=V(face,hi,z);var C=V(face,hi+.27f,z);var D=V(face,lo+.27f,a);
                    if(side<0)band.Quad(A,B,C,D);else band.Quad(A,D,C,B);
                }
                Geometry.MeshObject("Handset imperial arch voussoir trim",holder,Vector3.zero,band.Mesh("Stone arch band"),p.ivory);
                float x=side*(half-.24f);
                SolidStrip(holder,"Actual stone parapet",x-.24f,x+.24f,-18,18,z=>RealmEarthCapitalLayout.DeckHeight(z)+.90f,RealmEarthCapitalLayout.DeckHeight,p.ivory,p.ivory,false,b.X);
                foreach(float z in new[]{-18f,-12f,-6f,0f,6f,12f,18f}){
                    float y=RealmEarthCapitalLayout.DeckHeight(z);
                    Geometry.Box("Imperial bridge stone pilaster",holder,V(x,y+.48f,z),V(.58f,.96f,.66f),p.wall,true);
                    Geometry.Box("Parapet moulded crown",holder,V(x,y+1.00f,z),V(.73f,.16f,.80f),p.ivory,true);
                }
                foreach(float z in new[]{-12f,12f})ImperialArt.LanternPost(holder,V(x,RealmEarthCapitalLayout.DeckHeight(z),z),p);
            }
        }
        public static void Build(Transform root,DemoPalette p,Material paving){
            const float edge=RealmEarthCapitalLayout.OuterHalfX,half=RealmEarthCapitalLayout.RiverHalf;
            float north=RealmEarthCapitalLayout.OuterNorth,south=RealmEarthCapitalLayout.OuterSouth;
            Terrain(root,"North bank west",-edge,200,half,north,(x,z)=>0,p.forest,true,.42f,50);
            Terrain(root,"North bank east",220,edge,half,north,(x,z)=>0,p.forest,true,.42f,50);
            Terrain(root,"North bank behind wet dock",200,220,18,north,(x,z)=>0,p.forest,true,.42f,50);
            Terrain(root,"South bank walkable terrain",-edge,edge,south,-half,(x,z)=>0,p.forest,true,.42f,50);
            RiverStrip(root,p,-edge,200,8);RiverStrip(root,p,200,220,41);RiverStrip(root,p,220,edge,4);
            Terrain(root,"Actual wet dock continuous basin",200,220,12,18,RealmEarthCapitalLayout.BedHeight,p.rockScan,true,.38f,.5f);
            Material water=p.waterSurface?p.waterSurface:p.windowBlue;
            Terrain(root,"Zlatitsa water surface (noncolliding)",-edge,edge,-11.5f,11.5f,(x,z)=>RealmEarthCapitalLayout.WaterSurface,water,false,.09f,80);
            Terrain(root,"Wet dock water connected to Zlatitsa",200,220,11.5f,18,(x,z)=>RealmEarthCapitalLayout.WaterSurface,water,false,.09f,4);
            foreach(var b in RealmEarthCapitalLayout.Bridges)Bridge(root,b,p,paving);
            foreach(var berth in RealmEarthCapitalLayout.Wharves){
                const float a=RealmEarthCapitalLayout.WharfZMin,b=RealmEarthCapitalLayout.WharfZMax;
                Geometry.Box("Walkable river wharf",root,V(berth.X,RealmEarthCapitalLayout.BridgeTop-.10f,(a+b)*.5f),V(18,.20f,b-a),p.oak,true);
                foreach(int side in new[]{-1,1})Geometry.Cylinder("River wharf bollard",root,V(berth.X+side*7.7f,.36f,b-.6f),.15f,.63f,p.oak);
            }
        }
        public static void RiverGates(Transform root,DemoPalette p){
            // Open 14m navigation span; old fixed rails and invisible full
            // blockade removed. City outer safety limits unchanged.
            foreach(int side in new[]{-1,1}){
                float x=side*RealmEarthCapitalLayout.HalfX;
                foreach(int shore in new[]{-1,1}){
                    Geometry.Box("River gate stone side pier",root,V(x,2.50f,shore*9.5f),V(4.5f,7f,5f),p.wall,true);
                    Geometry.Box("River gate moulded pier crown",root,V(x,6.12f,shore*9.5f),V(4.9f,.24f,5.4f),p.ivory,true);
                }
                Geometry.Box("River gate high open lintel",root,V(x,6.55f,0),V(4.5f,.8f,24),p.wall,true);
            }
        }
    }
}
