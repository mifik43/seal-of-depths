using System;
using System.Collections.Generic;

namespace SealUnity
{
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
            public readonly float X,HalfX,HalfZ;
            public Site(DemoArea area,float x,float hx,float hz){Area=area;X=x;HalfX=hx;HalfZ=hz;}
            public bool Contains(float x,float z,float padding=0)=>Math.Abs(x-X)<=HalfX+padding&&Math.Abs(z)<=HalfZ+padding;
            public string Name=>Area==DemoArea.EarthCapital?"Ворота Златовенца":Area==DemoArea.AshSteppe?"Пепельная степь":Area==DemoArea.SaltFord?"Соляной брод":"Медовая застава";
            public float Distance(float x,float z)=>(float)Math.Sqrt((x-X)*(x-X)+z*z);
        }
        public static readonly IReadOnlyList<Site> Sites=Array.AsReadOnly(new[]{
            new Site(DemoArea.EarthCapital,400,33,31),new Site(DemoArea.AshSteppe,900,24,23),
            new Site(DemoArea.SaltFord,1700,19,21),new Site(DemoArea.HoneyOutpost,1800,19,21)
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
                float dx=Math.Max(0,Math.Abs(x-site.X)-site.HalfX),dz=Math.Max(0,Math.Abs(z)-site.HalfZ);
                distance=Math.Min(distance,(float)Math.Sqrt(dx*dx+dz*dz));
            }
            float outside=Smooth(distance/25);
            float roadside=Smooth((Math.Abs(z)-RoadHalf)/22);
            float hill=(float)(2.4+2.3*Math.Sin(x*.034+z*.029)+1.8*Math.Cos(x*.016-z*.045)+.65*Math.Sin(x*.091+z*.067));
            float road=(float)(.36*Math.Sin(x*.025)+.17*Math.Sin(x*.074));
            return -.09f+outside*(road*(1-roadside)+hill*roadside);
        }
    }
}
