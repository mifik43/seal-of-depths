using System;

namespace SealUnity
{
    // Visual pose only: input is measured local displacement per second,
    // never a target position, movement command, stamina or network state.
    public static class RealmFlightVisual
    {
        public readonly struct Input
        {
            public readonly float Right,Forward,Vertical,Yaw,DeltaTime,WingPhase,WingSpread;
            public readonly bool Discontinuity,WingsOpen;
            public Input(float right,float forward,float vertical,float yaw,float deltaTime,bool discontinuity=false,bool wingsOpen=true,float wingPhase=float.NaN,float wingSpread=1)
            {Right=right;Forward=forward;Vertical=vertical;Yaw=yaw;DeltaTime=deltaTime;Discontinuity=discontinuity;WingsOpen=wingsOpen;WingPhase=wingPhase;WingSpread=wingSpread;}
        }
        public readonly struct Angles
        {
            public readonly float Pitch,Yaw,Roll;
            public Angles(float pitch,float yaw=0,float roll=0){Pitch=pitch;Yaw=yaw;Roll=roll;}
        }
        public readonly struct Frame
        {
            public readonly float Influence,Articulation,Motion,Forward,Bank,Rise;
            public readonly Angles Pelvis,Spine,Neck,Head,LeftHip,RightHip,LeftKnee,RightKnee,LeftFoot,RightFoot,LeftArm,RightArm,LeftElbow,RightElbow;
            public Frame(float influence,float articulation,float motion,float forward,float bank,float rise,
                Angles pelvis,Angles spine,Angles neck,Angles head,Angles leftHip,Angles rightHip,Angles leftKnee,Angles rightKnee,
                Angles leftFoot,Angles rightFoot,Angles leftArm,Angles rightArm,Angles leftElbow,Angles rightElbow)
            {Influence=influence;Articulation=articulation;Motion=motion;Forward=forward;Bank=bank;Rise=rise;Pelvis=pelvis;Spine=spine;Neck=neck;Head=head;
             LeftHip=leftHip;RightHip=rightHip;LeftKnee=leftKnee;RightKnee=rightKnee;LeftFoot=leftFoot;RightFoot=rightFoot;
             LeftArm=leftArm;RightArm=rightArm;LeftElbow=leftElbow;RightElbow=rightElbow;}
        }
        public sealed class State
        {
            // Wrapped wings take up to 1/6 s to leave the body and 1/3.5 s
            // to open. Keep the existing safe launch pose until then.
            public const float OpeningHold=.46f;
            public const float Transition=.24f;
            float elapsed,motion,forward,bank,rise,lastYaw;
            bool yawReady;
            public void Reset(){elapsed=motion=forward=bank=rise=lastYaw=0;yawReady=false;}
            public Frame Advance(Input input,float time)
            {
                if(input.Discontinuity)Reset();
                float dt=input.Discontinuity?0:Clamp(Finite(input.DeltaTime),0,.12f);
                float right=Clamp(Finite(input.Right),-12,12);
                float f=Clamp(Finite(input.Forward),-12,12);
                float up=Clamp(Finite(input.Vertical),-4,4);
                float yaw=Finite(input.Yaw)%360;
                float yawRate=0;
                if(yawReady&&dt>.001f)yawRate=Clamp(DeltaAngle(lastYaw,yaw)/dt/180,-1,1);
                lastYaw=yaw;yawReady=true;
                if(input.Discontinuity){right=f=up=0;yawRate=0;}
                float planar=(float)Math.Sqrt(right*right+f*f);
                float targetMotion=Smooth(Clamp((planar-.12f)/5.38f,0,1));
                float targetForward=Clamp(f/5.5f,-1,1);
                float targetBank=Clamp(.78f*right/4.5f+.48f*yawRate,-1,1);
                float targetRise=Clamp(up/3,-1,1);
                float priorMotion=motion;
                float a=1-(float)Math.Exp(-dt*8);
                motion=Lerp(motion,targetMotion,a);forward=Lerp(forward,targetForward,a);
                bank=Lerp(bank,targetBank,a);rise=Lerp(rise,targetRise,a);
                elapsed=Math.Min(elapsed+dt,input.WingsOpen?OpeningHold+Transition:OpeningHold);
                float articulation=input.WingsOpen?Smooth(Clamp((elapsed-OpeningHold)/Transition,0,1)):0;
                // Rigid visual root can rise/lean as feathers unfold; the
                // relative head/foot articulation waits for fully-open wings.
                float rootW=Smooth(Clamp(elapsed/.34f,0,1));
                float spread=Clamp(Finite(input.WingSpread),0,1);
                double phase=float.IsNaN(input.WingPhase)||float.IsInfinity(input.WingPhase)?(double)Finite(time)*8.5d:input.WingPhase;
                float stroke=(float)Math.Sin((double)phase-.55d);
                float brake=Clamp((priorMotion-motion)/Math.Max(.001f,dt)*1.2f,0,1);
                float landing=Smooth(Clamp(-rise*(1-motion)*1.25f,0,1));

                // Actual travelling lean, not animation phase pretending to
                // move. A hovering flyer remains relaxed; directional movement
                // banks/leans relative to the avatar and the head counter-tilts.
                
                float steadyPitch=-2+21*Math.Max(0,forward)+11*Math.Min(0,forward)-2*rise;
                // A gentle flapping response moves the WHOLE visual skeleton,
                // not the wing joints relative to shoulders. Slow descent
                // relaxes toward the established airborne landing posture.
                float totalPitch=Lerp(steadyPitch-4*brake*motion,-11,landing)+(1.1f+.5f*motion)*stroke*spread*(1-landing);
                float totalRoll=-13*bank+.65f*stroke*spread*(1-motion)*(1-landing);
                // Tilt the visual root bone (not the world/physics root).
                // Spine keeps its existing -11 degree relative angle, so
                // the feather mount and the whole body share the bank/lean.
                // This was selected after actual open-wing BVH comparisons.
                float pelvisPitch=totalPitch+11;
                float pelvisRoll=totalRoll;
                // Preserve the production neck/shoulder relationship;
                // aim through the Head bone only, above the wing socket.
                // Native flight diagnostics: neutral relative head preserves the\n                // accepted upper rig while the entire visual trunk still banks.
                // In the signed +Z-forward, +Y-up skeleton the negative
                // flying knee pitch (-26/-30) was reverse flex. Positive X
                // makes the shank trail behind the knee; preserve moderate
                // asymmetry and compensate the ankle. Only actual air pose
                // uses these angles; existing swimming/ground stays intact.
                float legClearance=Smooth(Clamp(spread/.70f,0,1));
                // Actual native 173-frame comparative diagnostics found no new\n                // contacts at this conservative forward thigh stance. Blend in\n                // only as the wing clears the body; avoid a backward shin near\n                // the long primaries during slow descent.\n                const float hipL=-12,hipR=-10;
                float kneeL=Lerp(7-1*motion+.3f*stroke*(1-motion),5,landing);
                float kneeR=Lerp(9-1*motion-.3f*stroke*(1-motion),6,landing);
                float ankleL=Lerp(-5-.5f*motion+.3f*stroke,-3,landing);
                float ankleR=Lerp(-6-.5f*motion-.3f*stroke,-4,landing);
                return new Frame(rootW,articulation,motion,forward,bank,rise,
                    A(0,0,0,pelvisPitch,0,pelvisRoll,rootW),
                    new Angles(-11),
                    new Angles(8),
                    new Angles(0),
                    A(-5,0,-2,hipL,0,-1,legClearance),
                    A(-6,0,2,hipR,0,1,legClearance),
                    A(4,0,0,kneeL,0,0,legClearance),
                    A(4,0,0,kneeR,0,0,legClearance),
                    A(-3,0,0,ankleL,0,0,legClearance),
                    A(-4,0,0,ankleR,0,0,legClearance),
                    // Do not sweep arms backwards through feather roots.
                    // Preserve the established flying arm poses.
                    new Angles(-28,0,-24),
                    new Angles(-24,0,24),
                    new Angles(-13),
                    new Angles(-11));
            }
        }
        static Angles A(float ap,float ay,float ar,float bp,float by,float br,float t)
            =>new Angles(Lerp(ap,bp,t),Lerp(ay,by,t),Lerp(ar,br,t));
        static float Finite(float v)=>float.IsNaN(v)||float.IsInfinity(v)?0:v;
        static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(b,v));
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Smooth(float t)=>t*t*(3-2*t);
        static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d< -180)d+=360;return d;}
    }
}
