using System;
namespace SealUnity
{
    // Visual-only delayed travelling wave. The seven existing combat/leg
    // inputs remain authoritative; this never changes speed, attack timing,
    // collision, saves or strength. Pure and allocation-free for mobile.
    public static class RealmTideTailMotion
    {
        public readonly struct Segment
        {
            public readonly float Pitch,Yaw,Roll;
            public Segment(float pitch,float yaw,float roll){Pitch=pitch;Yaw=yaw;Roll=roll;}
        }
        public readonly struct TailPose
        {
            public readonly Segment Base,Middle,Tip;
            public TailPose(Segment a,Segment b,Segment c){Base=a;Middle=b;Tip=c;}
        }
        static float Clamp(float x)=>Math.Max(0,Math.Min(1,x));
        static float Sin(float x)=>(float)Math.Sin(x);
        public static TailPose Evaluate(float time,float stridePhase,float walk,float anticipate,float strike,float recoil,float alert)
        {
            float w=Clamp(walk),wind=Clamp(anticipate),release=Clamp(strike),hit=Clamp(recoil),a=Clamp(alert);
            // Idle is slow and curious, gait increases amplitude, anticipation
            // coils the tail but release follows through without a snap.
            // StridePhase wraps at 2π in RealmMotion.Advance. Modulate
            // with a periodic sine rather than multiplying the raw angle:
            // a gait cycle boundary must never snap the tail.
            float phase=time*1.65f+Sin(stridePhase)*.82f*w;
            float amplitude=(6+10*w+2*a)*(1-.33f*wind);
            float coil=wind*7-release*9+hit*4;
            return new TailPose(
                new Segment(1.6f+Sin(phase*.72f)*2+wind*2-release*1.6f,Sin(phase)*amplitude+coil,Sin(phase-.2f)*2*w),
                new Segment(-1+Sin(phase*.85f-.45f)*2.8f+wind*2,Sin(phase-.67f)*amplitude*1.30f+coil*.64f,Sin(phase-.75f)*3.2f),
                new Segment(1+Sin(phase*.96f-.93f)*3.2f+release*2,Sin(phase-1.29f)*amplitude*1.52f+coil*.29f,Sin(phase-1.38f)*4.5f));
        }
    }
}
