using System;
namespace SealUnity
{
    /// Original visual-only distance-driven gait and bounded two-link IK.
    /// No dependence on physics, input, targeting, combat, or a save file.
    public static class RealmQuadrupedMotion
    {
        const float Pi=RealmMotion.Pi;
        static float Sin(float v)=>(float)Math.Sin(v);
        static float Cos(float v)=>(float)Math.Cos(v);
        static float Sqrt(float v)=>(float)Math.Sqrt(v);
        static float Angle(float z,float y)=>(float)Math.Atan2(-z,-y);
        static float Wrap(float v)=>v-(float)Math.Floor(v);
        public readonly struct Stride
        {
            public readonly float Pace,Weight,CycleDistance,Stance,Scale,Lift;
            public Stride(bool ram,float speed,float motion,float unit)
            {
                Scale=RealmMotion.Clamp(unit,.05f,12);
                Pace=RealmMotion.Smooth((speed-.82f)/1.28f);
                Weight=RealmMotion.Smooth(motion/.65f);
                CycleDistance=Scale*RealmMotion.Lerp(ram?.46f:.58f,ram?.73f:.90f,Pace);
                Stance=RealmMotion.Lerp(ram?.70f:.67f,.52f,Pace);
                Lift=Scale*RealmMotion.Lerp(ram?.052f:.065f,ram?.095f:.115f,Pace)*Weight;
            }
        }
        public readonly struct Foot
        {
            public readonly float Forward,Lift,Toe,Phase;
            public readonly bool Planted;
            public Foot(float forward,float lift,float toe,float phase,bool planted){Forward=forward;Lift=lift;Toe=toe;Phase=phase;Planted=planted;}
        }
        public static float Advance(float phase,float travelled,Stride stride)
        {
            // Exactly zero actual displacement -> exactly no phase advance.
            if(!(travelled>0))return phase;
            float cycles=phase/(2*Pi)+RealmMotion.Clamp(travelled,0,.65f)/Math.Max(.06f,stride.CycleDistance);
            return Wrap(cycles)*2*Pi;
        }
        public static Foot Sample(float phase,int leg,Stride stride)
        {
            // FL, FR, RL, RR. Four distinct beats in walk; rear legs
            // smoothly shift a quarter cycle into diagonal pairs in trot.
            float offset=leg==0?.25f:leg==1?.75f:leg==2?-.25f*stride.Pace:.50f-.25f*stride.Pace;
            float u=Wrap(phase/(2*Pi)+offset),extent=stride.CycleDistance*stride.Stance*.5f*stride.Weight;
            if(u<stride.Stance){float t=u/stride.Stance;return new Foot(extent*(1-2*t),0,0,u,true);}
            float swing=(u-stride.Stance)/(1-stride.Stance),e=RealmMotion.Smooth(swing);
            return new Foot(extent*(2*e-1),stride.Lift*Sin(Pi*e),-12*stride.Weight*Sin(Pi*e),u,false);
        }
        public static float BodyHeight(float phase,float time,Stride stride,bool ram,float ready,float strike)
        {
            float breath=Sin(time*(ram?1.7f:2.55f));
            // Give the nearly straight source legs actual bend/reach headroom.
            return stride.Scale*(.005f*breath*(1-stride.Weight)-stride.Weight*(.058f+.022f*stride.Pace)+.010f*Cos(2*phase)*stride.Weight-.055f*ready-.025f*strike);
        }
        public readonly struct Angles
        {
            public readonly float Upper,Lower,TargetY,TargetZ;
            public readonly bool Clamped;
            public Angles(float upper,float lower,float y,float z,bool clamped){Upper=upper;Lower=lower;TargetY=y;TargetZ=z;Clamped=clamped;}
        }
        public static Angles Solve(float dy,float dz,float upperLength,float lowerLength,float bend,float margin)
        {
            if(!(upperLength>.0001f)||!(lowerLength>.0001f))return new Angles(0,0,dy,dz,true);
            margin=RealmMotion.Clamp(margin,.00001f,Math.Min(upperLength,lowerLength)*.2f);
            float length=Sqrt(dy*dy+dz*dz),safe=RealmMotion.Clamp(length,Math.Abs(upperLength-lowerLength)+margin,upperLength+lowerLength-margin);
            bool clamped=Math.Abs(length-safe)>.00001f;
            if(length<.000001f){dy=-safe;dz=0;}else{dy*=safe/length;dz*=safe/length;}
            float desired=Angle(dz,dy),delta=(float)Math.Acos(RealmMotion.Clamp((upperLength*upperLength+safe*safe-lowerLength*lowerLength)/(2*upperLength*safe),-1,1));
            float upper=desired+(bend>=0?1:-1)*delta;
            float lower=Angle(dz+upperLength*Sin(upper),dy+upperLength*Cos(upper));
            return new Angles(upper,lower,dy,dz,clamped);
        }
    }
}
