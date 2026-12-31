using System;
namespace SealUnity
{
    public enum TownActivity { Rest,Work,Inspect,Deliver,Social }
    public readonly struct TownRoutineStep
    {
        public readonly TownActivity Activity;
        public readonly float Side,Forward;
        public TownRoutineStep(TownActivity activity,float side,float forward){Activity=activity;Side=side;Forward=forward;}
        public string Caption=>Activity==TownActivity.Rest?"отдых":Activity==TownActivity.Inspect?"осмотр":Activity==TownActivity.Deliver?"поручение":Activity==TownActivity.Social?"беседа":"за работой";
    }
    // Calendar derives exclusively from the existing per-character economy clock.
    // No additional saved state, rewards, inventory mutations or random global state.
    public static class RealmTownRoutine
    {
        public static uint StableId(string text){unchecked{uint h=2166136261;foreach(char c in text??string.Empty)h=(h^(uint)c)*16777619;return h;}}
        public static TownRoutineStep At(long minutes,uint identity,bool artisan)
        {
            minutes=Math.Max(0,minutes);
            int day=(int)(minutes%1440),hour=day/60;
            int shift=(int)(identity%3),phase=(int)(((minutes/8)%6+identity%6)%6);
            float side=(identity&1)==0?1f:-1f;
            // Short errands break up the full-day calendar so the town is
            // observably alive even during a short visit. Every destination is
            // relative to a validated permanent home, never another map/quest.
            if(hour>=22||hour<5+shift){
                return phase==1?new TownRoutineStep(TownActivity.Inspect,side*.35f,.48f):new TownRoutineStep(TownActivity.Rest,0,-.8f);
            }
            if(hour>=18+shift){return phase%2==0?new TownRoutineStep(TownActivity.Social,side*.62f,.72f):new TownRoutineStep(TownActivity.Rest,0,0);}
            if(phase==0)return new TownRoutineStep(TownActivity.Inspect,side*.50f,.20f);
            if(phase==2)return new TownRoutineStep(TownActivity.Deliver,-side*.42f,.80f);
            if(phase==4)return new TownRoutineStep(TownActivity.Social,side*.60f,-.5f);
            return new TownRoutineStep(TownActivity.Work,0,artisan?0:.28f);
        }
        // Existing baker Marta tends morning batches before the market crowd,
        // makes local deliveries and pauses earlier in the evening. No new
        // economy clock, state, random effects or global role changes.
        public static TownRoutineStep AtBaker(long minutes,uint identity)
        {
            minutes=Math.Max(0,minutes);
            int hour=(int)((minutes%1440)/60),phase=(int)(((minutes/8)%6+identity%6)%6);
            if(hour<4||hour>=21)return phase==1?new TownRoutineStep(TownActivity.Inspect,0,.30f):new TownRoutineStep(TownActivity.Rest,0,-.8f);
            if(hour<10){
                if(phase==2)return new TownRoutineStep(TownActivity.Deliver,0,.80f);
                if(phase==4)return new TownRoutineStep(TownActivity.Inspect,0,.20f);
                return new TownRoutineStep(TownActivity.Work,0,0);
            }
            if(hour<18){
                if(phase==0)return new TownRoutineStep(TownActivity.Inspect,0,.36f);
                if(phase==2)return new TownRoutineStep(TownActivity.Deliver,0,.80f);
                if(phase==4)return new TownRoutineStep(TownActivity.Social,0,-.50f);
                return new TownRoutineStep(TownActivity.Work,0,0);
            }
            return phase%2==0?new TownRoutineStep(TownActivity.Social,0,.72f):new TownRoutineStep(TownActivity.Rest,0,0);
        }

    }
}
