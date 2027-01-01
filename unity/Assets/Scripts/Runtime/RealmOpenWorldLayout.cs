using System;
using System.Collections.Generic;

namespace SealUnity
{
    // The approved east-only two-town expansion retains the historic local origin.
    public static class RealmEarthMinorTownLayout
    {
        public const float West=-19f,East=35f,South=-21f,North=21f,Width=54f,Depth=42f;
        public const float OldEast=19f,ExtensionWidth=16f,ExtensionCenter=27f,MapCenter=8f,MapSpan=68f;
        public const float LaneCenter=21.7f,LaneWidth=3.2f,LaneEdge=23.3f,LaneHalfLength=18.1f,LinkWidth=1.8f;
        public static bool Applies(DemoArea area)=>area==DemoArea.SaltFord||area==DemoArea.HoneyOutpost;
        public static bool AppliesToTown(int town)=>town==0||town==1;
        public static float LinkZ(int town)=>town==0?1f:6f;
        public static bool SavePosition(float x,float z)=>x>=West+.5f&&x<=East-.5f&&z>=South+.5f&&z<=North-.5f;
        public static bool OnExtensionRoad(int town,float x,float z)
            =>AppliesToTown(town)&&((Math.Abs(x-LaneCenter)<=LaneWidth*.5f&&Math.Abs(z)<=LaneHalfLength)
                ||x>=3.2f&&x<=LaneCenter&&Math.Abs(z-LinkZ(town))<=LinkWidth*.5f);
        public static bool ReserveGround(int town,float x,float z)=>OnExtensionRoad(town,x,z);
    }

    // Stable logical site IDs/centres. Existing save offsets and enemy IDs
    // are not moved. Earth is the first continuously traversable province.
    public static class RealmOpenWorldLayout
    {
        public const int Cell=64,MinX=256,MaxX=1920,MinZ=-256,MaxZ=256,OriginX=400,Radius=2;
        public const int MaxResidentCells=(Radius*2+1)*(Radius*2+1);
        public const float RoadHalf=3.5f;
        public readonly struct Site
        {
            public readonly DemoArea Area;
            public readonly float X,HalfX,HalfZ,EastExtent;
            public Site(DemoArea area,float x,float hx,float hz,float eastExtent=0){Area=area;X=x;HalfX=hx;HalfZ=hz;EastExtent=eastExtent>0?eastExtent:hx;}
            public bool Contains(float x,float z,float padding=0)=>x>=X-HalfX-padding&&x<=X+EastExtent+padding&&Math.Abs(z)<=HalfZ+padding;
            public float DistanceOutside(float x,float z){
                float dx=Math.Max(0,Math.Max(X-HalfX-x,x-X-EastExtent)),dz=Math.Max(0,Math.Abs(z)-HalfZ);
                return (float)Math.Sqrt(dx*dx+dz*dz);
            }
            public string Name=>Area==DemoArea.EarthCapital?"Ворота Златовенца":Area==DemoArea.AshSteppe?"Пепельная степь":Area==DemoArea.SaltFord?"Соляной брод":"Медовая застава";
            public float Distance(float x,float z)=>(float)Math.Sqrt((x-X)*(x-X)+z*z);
        }
        public static readonly IReadOnlyList<Site> Sites=Array.AsReadOnly(new[]{
            new Site(DemoArea.EarthCapital,400,33,31),new Site(DemoArea.AshSteppe,900,24,23),
            new Site(DemoArea.SaltFord,1700,-RealmEarthMinorTownLayout.West,RealmEarthMinorTownLayout.North,RealmEarthMinorTownLayout.East),new Site(DemoArea.HoneyOutpost,1800,-RealmEarthMinorTownLayout.West,RealmEarthMinorTownLayout.North,RealmEarthMinorTownLayout.East)
        });
        static float Smooth(float value){float v=Math.Max(0,Math.Min(1,value));return v*v*(3-2*v);}
        public static bool Supports(DemoArea area)=>area==DemoArea.EarthWildlands||area==DemoArea.AshSteppe||area==DemoArea.SaltFord||area==DemoArea.HoneyOutpost;
        public static bool Within(float x,float z)=>!float.IsNaN(x)&&!float.IsNaN(z)&&x>=MinX&&x<MaxX&&z>=MinZ&&z<MaxZ;
        public static bool SavePosition(float localX,float z)=>Within(OriginX+localX,z);
        public static DemoArea AreaAt(float x,float z,DemoArea prior){
            // Hysteresis covers the crossing only, not a second invisible wall.
            foreach(var site in Sites)if(site.Area!=DemoArea.EarthCapital&&site.Area==prior&&site.Contains(x,z,0.35f))return prior;
            foreach(var site in Sites)if(site.Area!=DemoArea.EarthCapital&&site.Contains(x,z))return site.Area;
            return DemoArea.EarthWildlands;
        }
        public static Site Nearest(float x,float z){
            Site nearest=Sites[0];float best=nearest.Distance(x,z);
            for(int i=1;i<Sites.Count;i++){float d=Sites[i].Distance(x,z);if(d<best){best=d;nearest=Sites[i];}}
            return nearest;
        }
        public static bool NearSite(float x,float z,float padding){
            foreach(var site in Sites)if(site.Contains(x,z,padding))return true;
            return false;
        }
        public static int CellIndex(float value)=>(int)Math.Floor(value/Cell);
        public static bool ValidCell(int x,int z)=>x>=MinX/Cell&&x<MaxX/Cell&&z>=MinZ/Cell&&z<MaxZ/Cell;
        public static float Height(float x,float z){
            // Analytic global height: same sample on either side of every
            // chunk border. Existing places remain flat underneath authored floors.
            float distance=float.MaxValue;
            foreach(var site in Sites){
                distance=Math.Min(distance,site.DistanceOutside(x,z));
            }
            float outside=Smooth(distance/25);
            float roadside=Smooth((Math.Abs(z)-RoadHalf)/22);
            float hill=(float)(2.4+2.3*Math.Sin(x*.034+z*.029)+1.8*Math.Cos(x*.016-z*.045)+.65*Math.Sin(x*.091+z*.067));
            float road=(float)(.36*Math.Sin(x*.025)+.17*Math.Sin(x*.074));
            return -.09f+outside*(road*(1-roadside)+hill*roadside);
        }
    }
}
