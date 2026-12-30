using UnityEngine;
namespace SealUnity
{
    // Visual-only input conditioning for the two authored NPC exemplars.
    // Do not change their controller displacement, collision, original phase
    // keys, foot IK, combat or player. The existing gait is exact at steady pace.
    public struct RealmAuthoredNpcMotion
    {
        float envelope,visualSpeed;Vector3 visiblePosition,visibleVelocity,previousTarget;
        float visibleYaw,yawVelocity,travelYaw,previousTargetYaw;bool initialized;
        public float InputWeight=>.18f*envelope;
        public float VisualSpeed=>visualSpeed;
        public readonly struct VisualFrame
        {
            public readonly Vector3 Position;public readonly Quaternion Rotation;public readonly float Distance,Speed,LocalYaw;
            public VisualFrame(Vector3 position,Quaternion rotation,float distance,float speed,float localYaw){Position=position;Rotation=rotation;Distance=distance;Speed=speed;LocalYaw=localYaw;}
        }
        static float Heading(Vector3 forward)=>(float)(System.Math.Atan2(forward.x,forward.z)*180/System.Math.PI);
        static float Delta(float from,float to){float d=to-from;return d-360f*(float)System.Math.Floor((d+180)/360);}
        static float DampedMoving(float current,float from,float to,ref float velocity,float omega,float dt)
        {
            // Exact critical damping for a linearly moving target, not a
            // sequence of end-of-frame stationary targets. Relative velocity
            // and the constant-motion equilibrium are both integrated, so a
            // 16ms/50ms frame pair produces the same visual path as even
            // 33ms frames (on the same straight controller segment).
            if(dt<=0)return current;
            double v=((double)to-from)/dt,lag=2*v/omega;
            double x=current-from+lag,dv=velocity-v;
            double temp=(dv+omega*x)*dt,e=System.Math.Exp(-omega*dt);
            velocity=(float)(v+(dv-omega*temp)*e);return (float)(to-lag+(x+temp)*e);
        }
        public void Reset(Vector3 position,Quaternion rotation)
        {
            visiblePosition=previousTarget=position;visibleVelocity=Vector3.zero;visibleYaw=previousTargetYaw=Heading(rotation*Vector3.forward);yawVelocity=0;travelYaw=0;envelope=0;visualSpeed=0;initialized=true;
        }
        public VisualFrame Track(Vector3 target,Quaternion rotation,float dt)
        {
            dt=RealmMotion.Clamp(dt,0,.06f);float yaw=Heading(rotation*Vector3.forward);
            // Zone rebuild/teleport can exceed the tiny render-only lag.
            // Snap only that invalid continuity, never drag a ghost body.
            if(!initialized||(target-visiblePosition).sqrMagnitude>.36f)Reset(target,rotation);
            Vector3 old=visiblePosition;float vx=visibleVelocity.x,vy=visibleVelocity.y,vz=visibleVelocity.z;
            visiblePosition=new Vector3(DampedMoving(old.x,previousTarget.x,target.x,ref vx,18,dt),DampedMoving(old.y,previousTarget.y,target.y,ref vy,18,dt),DampedMoving(old.z,previousTarget.z,target.z,ref vz,18,dt));visibleVelocity=new Vector3(vx,vy,vz);
            previousTarget=target;
            // Shortest-angle continuous spring, not frame-dependent abrupt
            // yaw inheritance. The gameplay collider/facing remains the root.
            float nextYaw=previousTargetYaw+Delta(previousTargetYaw,yaw);
            visibleYaw=DampedMoving(visibleYaw,previousTargetYaw,nextYaw,ref yawVelocity,16,dt);previousTargetYaw=nextYaw;
            // Keep the unwrapped angles small over a long-running town
            // session without changing their relative positions or velocities.
            if(Mathf.Abs(previousTargetYaw)>720){float wrap=360*(float)System.Math.Floor((previousTargetYaw+180)/360);previousTargetYaw-=wrap;visibleYaw-=wrap;}
            Vector3 movement=visiblePosition-old;movement.y=0;float distance=movement.magnitude,speed=distance/Mathf.Max(.001f,dt);
            float aim=speed>.025f?Mathf.Clamp(Delta(visibleYaw,Heading(movement)),-40,40):0;
            travelYaw=RealmMotion.Blend(travelYaw,aim,dt,10);if(Mathf.Abs(travelYaw)<.01f&&aim==0)travelYaw=0;
            Step(speed>.015f,speed,dt);return new VisualFrame(visiblePosition,Quaternion.Euler(0,visibleYaw,0),distance,speed,travelYaw);
        }
        public void Step(bool moving,float measuredSpeed,float dt)
        {
            float speed=moving?RealmMotion.Clamp(measuredSpeed,0,6):0;
            // Speed-dependent envelope: a rig settling at 3cm/s should not
            // make a full-amplitude step merely because it still moves.
            float target=RealmMotion.Smooth(speed/.35f);
            envelope=RealmMotion.Blend(envelope,target,dt,moving?7.0f:6.0f);
            visualSpeed=RealmMotion.Blend(visualSpeed,speed,dt,moving?11.0f:8.0f);
            if(Mathf.Abs(envelope-target)<.001f)envelope=target;
            if(Mathf.Abs(visualSpeed-speed)<.001f)visualSpeed=speed;
        }
        // Phase remains measured travel, at the approved full stride extent.
        // A tiny startup pose cannot divide by a tiny visual stride and take
        // several fast footfalls in one controller step. Stopping freezes.
        public static RealmMotion.Gait MeasuredGait(float speed)=>new RealmMotion.Gait(speed,1,false,true);
        public static RealmMotion.Gesture CalmTalk(float time,uint identity,bool female,RealmMotion.Gesture quiet)
        {
            float t=RealmMotion.Clamp(time,0,10000000)+RealmMotion.Offset(identity)*2.3f;
            float phrase=RealmMotion.Smooth((Mathf.Sin(t*(female?1.06f:.84f)-.36f)+.30f)/1.30f);
            float soft=Mathf.Sin(t*1.65f);var g=quiet;
            g.Torso=.5f+.75f*Mathf.Sin(t*1.5f);g.Turn=(female?-1:1)*2.1f*phrase;
            g.HeadPitch=-1.6f*phrase+.65f*soft;g.HeadYaw=(female?-1:1)*1.6f*phrase;
            // One arm offers a calm low gesture. The other remains relaxed,
            // avoiding the former two raised arms held wide in front of face.
            if(female){
                g.LeftShoulder=Mathf.Lerp(-13,-31,phrase);g.LeftElbow=Mathf.Lerp(-18,-45,phrase);g.LeftYaw=-3-6*phrase;g.LeftRoll=-8-5*phrase;g.LeftWrist=3+6*phrase;
                g.RightShoulder=-10-4*phrase;g.RightElbow=-16-7*phrase;g.RightYaw=2;g.RightRoll=7;g.RightWrist=0;
            }else{
                g.RightShoulder=Mathf.Lerp(-13,-29,phrase);g.RightElbow=Mathf.Lerp(-18,-44,phrase);g.RightYaw=3+6*phrase;g.RightRoll=8+5*phrase;g.RightWrist=3+6*phrase;
                g.LeftShoulder=-10-4*phrase;g.LeftElbow=-16-7*phrase;g.LeftYaw=-2;g.LeftRoll=-7;g.LeftWrist=0;
            }
            return g;
        }
    }
}
