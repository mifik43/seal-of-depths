using System;
namespace SealUnity {
    // Measured QA anchors in metres on island deck, not native/nav approval.
    public static class RealmSkyNpcR2Placement {
        public readonly struct Point {
            public readonly string Id;public readonly int City,Node;public readonly float X,Y,Z,SiteX,SiteY,SiteZ;
            public Point(string id,int city,int node,float x,float y,float z,float sx,float sy,float sz){Id=id;City=city;Node=node;X=x;Y=y;Z=z;SiteX=sx;SiteY=sy;SiteZ=sz;}
        }
        static readonly Point[] points={
            new Point("sky_sirin",0,25,1.800f,0.000f,-5.905f,115.500f,0.000f,-85.600f),
            new Point("sky_zarya",0,11,1.800f,0.000f,-6.183f,-43.500f,8.000f,-43.600f),
            new Point("sky_lyra",0,17,1.800f,0.000f,-5.183f,100.000f,8.000f,-43.600f),
            new Point("sky_feofan",0,16,1.800f,0.000f,-5.233f,-74.000f,8.000f,-40.400f),
            new Point("sky_selena",0,18,1.800f,0.000f,-5.233f,130.500f,8.000f,-38.800f),
            new Point("wind_0",1,42,1.800f,0.000f,-5.493f,-11.000f,10.000f,30.800f),
            new Point("wind_1",1,53,1.200f,0.000f,-5.543f,11.000f,5.000f,-1.600f),
            new Point("wind_2",1,47,1.800f,0.000f,-5.318f,-31.500f,5.000f,-3.200f),
            new Point("wind_3",1,46,1.200f,0.000f,-5.813f,33.000f,0.000f,-34.000f),
            new Point("wind_4",1,48,1.800f,0.000f,-4.058f,56.500f,0.000f,-37.200f),
            new Point("cloud_0",2,59,1.800f,0.000f,-4.860f,-53.500f,10.000f,37.200f),
            new Point("cloud_1",2,76,1.800f,0.000f,-4.460f,55.000f,10.000f,37.200f),
            new Point("cloud_2",2,62,1.800f,0.000f,-4.460f,56.500f,0.000f,-37.200f),
            new Point("cloud_3",2,63,1.800f,0.000f,-4.435f,-55.000f,5.000f,0.000f),
            new Point("cloud_4",2,64,1.800f,0.000f,-4.460f,9.500f,0.000f,-30.800f),
            new Point("cloud_5",2,65,1.800f,0.000f,-4.860f,-9.500f,0.000f,-35.600f),
            new Point("cloud_6",2,66,1.800f,0.000f,-4.460f,-56.500f,0.000f,-37.200f),
            new Point("cloud_7",2,67,1.800f,0.000f,-4.460f,11.000f,5.000f,-1.600f),
            new Point("sky_aurel",0,22,1.800f,0.000f,-9.610f,-48.000f,0.000f,-85.600f),
            new Point("sky_nadezhda",0,33,1.800f,0.000f,-4.525f,14.500f,16.000f,3.200f),
            new Point("sky_velimir",0,1,1.800f,0.000f,-11.415f,0.000f,36.000f,88.400f),
            new Point("sky_maryan",0,36,1.800f,0.000f,-3.800f,-103.000f,16.000f,0.000f),
        };
        public static bool Get(string id,out Point p){foreach(var q in points)if(q.Id==id){p=q;return true;}p=default;return false;}
        public static bool SiteMatches(Point p,float x,float y,float z)=>Math.Abs(p.SiteX-x)<.015f&&Math.Abs(p.SiteY-y)<.015f&&Math.Abs(p.SiteZ-z)<.015f;
    }
}
