using System;
namespace SealUnity
{
    // Same geometry as signed 0.59.2. Presence is visual only, never a save,
    // resource, combat, economy or local-character authority.
    public static class RealmCoopPresence
    {
        public const string World="unity-0592";
        public readonly struct State
        {
            public readonly int Area,Wings;
            public readonly float X,Y,Z,Yaw;
            public readonly bool Run,Fly,Swim;
            public State(int area,float x,float y,float z,float yaw,int wings,bool run,bool fly,bool swim){Area=area;X=x;Y=y;Z=z;Yaw=yaw;Wings=wings;Run=run;Fly=fly;Swim=swim;}
        }
        static bool Within(float v,float low,float high)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>=low&&v<=high;
        static float OriginX(int area)=>area==4?4000:area<=3?area*100:area<=7?400+(area-4)*100:area<=12?800+(area-8)*100:area<=16?1300+(area-13)*100:1700+(area-17)*100;
        public static bool Valid(State p){
            if(p.Area<0||p.Area>25||p.Wings<0||p.Wings>3||p.Fly&&p.Swim||!Within(p.Y,-9,32)||!Within(p.Yaw,0,360))return false;
            if(p.Area==25)return Within(p.X,256,1920)&&Within(p.Z,-256,256);
            if(p.Area==4)return Within(p.X,3740,4260)&&Within(p.Z,-280,280);
            float origin=OriginX(p.Area);return Within(p.X,origin-64,origin+64)&&Within(p.Z,-64,64);
        }
        public static int AreaId(int area,bool seamless)=>seamless&&(area==9||area==17||area==18||area==25)?25:area;
        public static bool ValidName(string name){
            if(string.IsNullOrEmpty(name)||name.Length>24||name.Trim()!=name)return false;
            foreach(char c in name)if(char.IsControl(c)||char.IsSurrogate(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format)return false;
            return true;
        }
        public static string SafeName(string name){
            var b=new System.Text.StringBuilder();if(name!=null)foreach(char c in name){if(b.Length>=24)break;if(!char.IsControl(c)&&!char.IsSurrogate(c)&&char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format)b.Append(c);}
            string n=b.ToString().Trim();return ValidName(n)?n:"Герой";
        }
        public static bool ValidAppearance(int origin,int profession)=>origin>=0&&origin<=3&&profession>=0&&profession<=6;
    }
}
