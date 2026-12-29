using System;
namespace SealUnity
{
    public enum RealmLanternKind { Street, Brazier, SkyPearl, Ember, WaterPearl, HallWarm, HallWater }
    /// Portable lighting-selection math. Cosmetic only; no gameplay or physics.
    public static class RealmLanternMath
    {
        public const int Capacity=3;
        public const float SelectionInterval=.16f;
        public readonly struct Profile
        {
            public readonly float Red,Green,Blue,Range,Intensity;
            public readonly bool Flickers,DaySensitive;
            public Profile(float r,float g,float b,float range,float intensity,bool flickers,bool daySensitive=false)
            {Red=r;Green=g;Blue=b;Range=range;Intensity=intensity;Flickers=flickers;DaySensitive=daySensitive;}
        }
        public static Profile Of(RealmLanternKind kind)
        {
            switch(kind){
                case RealmLanternKind.Street:return new Profile(1,.70f,.36f,7.5f,3.0f,true,true);
                case RealmLanternKind.Brazier:return new Profile(1,.56f,.24f,6.2f,2.4f,true);
                case RealmLanternKind.SkyPearl:return new Profile(.95f,.84f,.58f,5.8f,1.8f,false);
                case RealmLanternKind.Ember:return new Profile(1,.43f,.16f,5.2f,2.1f,true);
                case RealmLanternKind.WaterPearl:return new Profile(.31f,.81f,.96f,6f,1.7f,false);
                // The two old boss-hall points retain exact color, range and
                // intensity, but now share the strict additional-light budget.
                case RealmLanternKind.HallWater:return new Profile(.17f,.71f,.91f,8,1.30f,false);
                default:return new Profile(1,.56f,.25f,8,1.30f,false);
            }
        }
        public static int Budget(int quality)=>quality<=0?1:quality==1?2:Capacity;
        public static float DayFactor(Profile p,bool openSky,float daylight)
            =>p.DaySensitive&&openSky?RealmMotion.Smooth((.60f-RealmMotion.Clamp(daylight,0,1))/.60f):1;
        public static float Power(Profile p,bool openSky,float daylight)=>p.Intensity*DayFactor(p,openSky,daylight);
        public static float Flicker(Profile p,float time,uint identity)
        {
            if(!p.Flickers)return 1;
            float offset=RealmMotion.Offset(identity);return 1+.040f*(float)Math.Sin(time*7.4f+offset)+.025f*(float)Math.Sin(time*12.7f+offset*1.7f);
        }
        // Rank nearest visible surroundings; existing assignments win small
        // distance differences to avoid rapid alternation at the midpoint.
        public static float Rank(float squaredDistance,Profile p,bool retained,float power)
        {
            float radius=p.Range+5.5f;
            if(float.IsNaN(squaredDistance)||squaredDistance<0||squaredDistance>radius*radius||power<.015f)return float.PositiveInfinity;
            return Math.Max(0,squaredDistance-(retained?5:0));
        }
        public static int InsertAt(float score,float[] ranks,int budget)
        {for(int i=0;i<budget;i++)if(score<ranks[i])return i;return -1;}
        public static float Fade(float current,bool on,float dt)
        {
            float target=on?1:0,step=RealmMotion.Clamp(dt,0,.15f)*(on?4.5f:6.5f);
            return target>current?Math.Min(target,current+step):Math.Max(target,current-step);
        }
    }
}
