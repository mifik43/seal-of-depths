using System;
namespace SealUnity
{
    // Deterministic, allocation-free visual animation math. Nothing here can
    // move a controller, choose a target, spend stamina, or modify a save.
    public static class RealmMotion
    {
        public const float Pi=3.14159265358979f;
        public enum Activity { Idle,Talk,Forge,Brew,Trade,Craft,Inspect,Rest }
        public readonly struct Leg
        {
            public readonly float Hip,Knee,Foot,Forward,Lift;
            public Leg(float hip,float knee,float foot,float forward,float lift){Hip=hip;Knee=knee;Foot=foot;Forward=forward;Lift=lift;}
        }
        public struct Gesture
        {
            public float Torso,Turn,HeadPitch,HeadYaw,LeftShoulder,RightShoulder,LeftElbow,RightElbow,LeftYaw,RightYaw,LeftRoll,RightRoll,LeftWrist,RightWrist;
        }
        public readonly struct Combat
        {
            public readonly float Anticipate,Strike,Recoil,Alert;
            public Combat(float anticipate,float strike,float recoil,float alert){Anticipate=anticipate;Strike=strike;Recoil=recoil;Alert=alert;}
        }
        static float Sin(float v)=>(float)Math.Sin(v);
        static float Cos(float v)=>(float)Math.Cos(v);
        static float Sqrt(float v)=>(float)Math.Sqrt(v);
        static float Atan(float y,float x)=>(float)Math.Atan2(y,x);
        static float Acos(float v)=>(float)Math.Acos(Clamp(v,-1,1));
        public static float Clamp(float v,float a,float b)=>float.IsNaN(v)||float.IsInfinity(v)?a:v<a?a:v>b?b:v;
        public static float Smooth(float v){v=Clamp(v,0,1);return v*v*(3-2*v);}
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp(t,0,1);
        public static float Blend(float current,float target,float dt,float speed)=>Lerp(current,target,1-(float)Math.Exp(-Clamp(dt,0,.25f)*speed));
        public static float Offset(uint identity)=>(identity%1021u)/1021f*2*Pi;
        // A blink is short, asymmetric, and independently timed per resident.
        // Stateless jitter within bounded slots avoids synchronized blinking,
        // clock jumps, random allocations and gameplay RNG consumption.
        public static float Blink(float time,uint identity)
        {
            if(float.IsNaN(time)||float.IsInfinity(time))return 0;
            const double slot=4.8;
            double t=Math.Max(0,time)+(identity%8191u)/8191.0*slot;
            uint cycle=(uint)(Math.Floor(t/slot)%4294967296.0);
            uint h=unchecked((identity^cycle)*747796405u+2891336453u);
            h=unchecked(((h>>((int)(h>>28)+4))^h)*277803737u);h=(h>>22)^h;
            float u=(float)(t%slot)-(.55f+2.9f*(h&65535u)/65535f);
            if(u<=0||u>=.28f)return 0;
            if(u<.085f)return Smooth(u/.085f);
            if(u<=.125f)return 1;
            return 1-Smooth((u-.125f)/.155f);
        }
        // A stride describes actual travelled distance, not requested input.
        // At sprint speeds the aerial phase is longer and steps extend farther.
        public readonly struct Gait
        {
            public readonly float Extent,Stance,Weight,Lift;
            public Gait(float speed,float weight,bool sprint)
            {
                Weight=Clamp(weight,0,1);float pace=Smooth(Clamp(speed,0,6)/6);
                Extent=Lerp(.17f,.49f,pace)*Weight;
                Stance=Lerp(.64f,.40f,pace);Lift=Lerp(.065f,.145f,pace)*Weight;
            }
        }
        public static float Advance(float phase,float distance,Gait gait)
        {
            // Linear stance sweep cancels horizontal controller travel.
            // A stopped controller contributes no phase, including collisions.
            float step=Clamp(distance,0,.65f)*gait.Stance/Math.Max(.10f,2*gait.Extent);
            float next=phase+step*2*Pi;return next-(float)Math.Floor(next/(2*Pi))*2*Pi;
        }
        public static float GroundBob(float phase,Gait gait,float time)
        {
            float reach=(float)Math.Sqrt(Math.Max(.05f,.752f*.752f-gait.Extent*gait.Extent));
            return -( .759f-reach)*gait.Weight-.012f*gait.Weight+.009f*Cos(phase*2)*gait.Weight+.003f*Sin(time*1.7f)*(1-gait.Weight);
        }
        public static Leg GroundFoot(float phase,Gait gait,float bob,float forwardSign=1)
        {
            float u=phase/(2*Pi);u-=(float)Math.Floor(u);
            float z,lift=0,roll=0;
            if(u<gait.Stance){float t=u/gait.Stance;z=gait.Extent*(1-2*t);roll=5*Sin(Pi*t)*gait.Weight;}
            else{float t=Smooth((u-gait.Stance)/(1-gait.Stance));z=gait.Extent*(2*t-1);lift=gait.Lift*Sin(Pi*t);roll=-12*Sin(Pi*t)*gait.Weight;}
            return SolveLeg(z*forwardSign,lift,bob,roll*forwardSign);
        }
        public readonly struct AttackMotion
        {
            public readonly float Draw,Impact,Follow,Weight;
            public AttackMotion(float draw,float impact,float follow,float weight){Draw=draw;Impact=impact;Follow=follow;Weight=weight;}
        }
        // Asymmetric visible preparation, quick release, longer settle.
        // Animation only: damage remains at the existing gameplay callback.
        public static AttackMotion Attack(float progress)
        {
            float t=Clamp(progress,0,1);
            return new AttackMotion(t<.25f?Smooth(t/.25f):1-Smooth((t-.25f)/.22f),
                Smooth((t-.20f)/.25f)*(1-Smooth((t-.47f)/.30f)),
                Smooth((t-.43f)/.19f)*(1-Smooth((t-.66f)/.34f)),
                Smooth(t/.16f)*(1-Smooth((t-.68f)/.32f)));
        }
        public static float Bob(float phase,float walk,bool run,float time)
        {
            walk=Clamp(walk,0,1);return (-.026f-(run?.019f:.006f)*Cos(2*phase))*walk+.004f*Sin(time*1.9f)*(1-walk);
        }
        // Actual two-link sagittal solve. While the stance foot is planted,
        // it travels aft as the controller moves forward; the other foot has
        // smooth swing lift. Only the visual pelvis is lowered for reach.
        public static Leg Foot(float phase,float walk,bool run,float pelvisBob)
        {
            walk=Clamp(walk,0,1);float u=phase/(2*Pi);u-=(float)Math.Floor(u);
            float stance=run?.54f:.62f;float z,lift=0,roll=0;
            float extent=(run?.29f:.195f)*walk;
            if(u<stance){float t=u/stance;z=extent*(1-2*t);roll=9f*Sin(Pi*t)*walk;}
            else{float t=Smooth((u-stance)/(1-stance));z=extent*(2*t-1);lift=(run?.11f:.076f)*Sin(Pi*t)*walk;roll=-13f*Sin(Pi*t)*walk;}
            return SolveLeg(z,lift,pelvisBob,roll);
        }
        static Leg SolveLeg(float z,float lift,float pelvisBob,float roll)
        {
            float l1=Sqrt(.387f*.387f+.014f*.014f),l2=Sqrt(.372f*.372f+.004f*.004f);
            float dy=-.759f-pelvisBob+lift,dz=.010f+z;
            float length=Sqrt(dy*dy+dz*dz),safe=Clamp(length,.10f,l1+l2-.0015f);
            if(length<.0001f)length=.0001f;dy*=safe/length;dz*=safe/length;
            float desired=Atan(-dz,-dy),bend=Acos((l1*l1+safe*safe-l2*l2)/(2*l1*safe));
            // Knees bend toward +Z, then the lower leg swings backward.
            float upper=desired-bend,lower=Atan(-(dz+l1*Sin(upper)),-(dy+l1*Cos(upper)));
            float u0=Atan(-.014f,.387f),l0=Atan(.004f,.372f),deg=180/Pi;
            float hip=(upper-u0)*deg,knee=((lower-l0)-(upper-u0))*deg,foot=-(lower-l0)*deg+roll;
            return new Leg(hip,knee,foot,z,lift);
        }
        public static Gesture Idle(float time,uint identity,bool resting)
        {
            float t=time+Offset(identity)*5.7f,breath=Sin(t*(resting?1.35f:1.75f));
            float scan=Sin(t*.42f+Sin(t*.17f)*1.3f),turn=Sin(t*.23f);float check=Smooth((Sin(t*.31f+.3f)-.74f)/.26f);
            return new Gesture{Torso=(resting?3f:0)+breath*1.1f,Turn=turn*3,HeadPitch=1.5f*breath+check*7,HeadYaw=scan*(resting?8:17),LeftShoulder=-3+breath*1.3f,RightShoulder=-4-check*17,LeftElbow=-12-4*breath,RightElbow=-13-check*32,LeftRoll=-7,RightRoll=7,RightWrist=check*9};
        }
        public static Gesture Act(Activity activity,float time,uint identity)
        {
            float t=time+Offset(identity)*1.9f,s=Sin(t*2.7f),slow=Sin(t*1.35f);
            switch(activity){
                case Activity.Talk:{float phrase=Smooth((Sin(t*.92f)+.2f)/1.2f),emphasis=Sin(t*3.1f)*phrase;return new Gesture{Torso=-2+slow,Turn=slow*5,HeadPitch=-4*phrase+2*Sin(t*4.2f),HeadYaw=3*slow,RightShoulder=-37-19*phrase,RightElbow=-59+emphasis*17,RightYaw=10+emphasis*14,RightRoll=12,RightWrist=12+emphasis*14,LeftShoulder=-12-17*phrase,LeftElbow=-33-16*phrase,LeftRoll=-17};}
                case Activity.Forge:{float cycle=t*1.1f;cycle-=(float)Math.Floor(cycle);float raise=cycle<.63f?Smooth(cycle/.63f):1-Smooth((cycle-.63f)/.37f);return new Gesture{Torso=9-14*raise,Turn=-6+17*raise,HeadPitch=14-5*raise,RightShoulder=-22-104*raise,RightElbow=-26-48*raise,RightRoll=15+9*raise,RightWrist=-8+15*raise,LeftShoulder=-45,LeftElbow=-60,LeftRoll=-16};}
                case Activity.Brew:return new Gesture{Torso=6,Turn=6*slow,HeadPitch=19,HeadYaw=5*slow,RightShoulder=-55-9*s,RightElbow=-71+8*s,RightRoll=14,RightWrist=16*s,LeftShoulder=-54,LeftElbow=-74,LeftRoll=-12,LeftWrist=-9*s};
                case Activity.Trade:return new Gesture{Torso=2+2*slow,Turn=slow*8,HeadPitch=4+3*s,HeadYaw=slow*12,RightShoulder=-38-10*s,RightElbow=-50+14*s,RightRoll=20,RightWrist=16*slow,LeftShoulder=-30+10*s,LeftElbow=-52-10*s,LeftRoll=-20};
                case Activity.Craft:return new Gesture{Torso=10+2*slow,HeadPitch=15,Turn=3*s,RightShoulder=-49-11*s,RightElbow=-69+12*s,RightRoll=10,RightWrist=12*s,LeftShoulder=-51+8*s,LeftElbow=-65-9*s,LeftRoll=-10};
                case Activity.Inspect:return new Gesture{Torso=4,Turn=slow*8,HeadYaw=17*slow,HeadPitch=9+6*s,RightShoulder=-18,RightElbow=-42,RightRoll=9,LeftShoulder=-9,LeftElbow=-28,LeftRoll=-9};
                default:return Idle(time,identity,activity==Activity.Rest);
            }
        }
        public static Combat Enemy(float windupRemaining,float windupSpan,float cooldownRemaining,float cooldownSpan,float stagger,bool alert)
        {
            float anticipation=windupRemaining>0?Smooth(1-windupRemaining/Math.Max(.001f,windupSpan)):0;
            // Attack visual follows the pre-existing strike on the first
            // cooldown frame, then eases out. No new combat timer is involved.
            float elapsed=Math.Max(0,cooldownSpan-cooldownRemaining);
            if(cooldownRemaining>0&&windupRemaining<=0)anticipation=1-Smooth(elapsed/.12f);
            float strike=cooldownRemaining>0?Smooth(elapsed/.085f)*(1-Smooth((elapsed-.085f)/.38f)):0;
            return new Combat(anticipation,strike,Smooth(stagger/.16f),alert?1:0);
        }
        public static float Scan(float time,uint salt,float alert)=>Sin(time*.65f+Offset(salt)+Sin(time*.17f))*Lerp(19,3,alert);
    }
}
