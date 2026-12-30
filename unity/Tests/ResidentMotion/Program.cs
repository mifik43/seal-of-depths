using System;
using SealUnity;
class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static float[] Fields(RealmMotion.Gesture g)=>new[]{g.Torso,g.Turn,g.HeadPitch,g.HeadYaw,g.LeftShoulder,g.RightShoulder,g.LeftElbow,g.RightElbow,g.LeftYaw,g.RightYaw,g.LeftRoll,g.RightRoll,g.LeftWrist,g.RightWrist};
    static float Delta(RealmMotion.Gesture a,RealmMotion.Gesture b){var x=Fields(a);var y=Fields(b);float d=0;for(int i=0;i<x.Length;i++)d=Math.Max(d,Math.Abs(x[i]-y[i]));return d;}
    static void Main()
    {
        // Recreate the reported case: max joystick, auto enabled on an old
        // install, then explicit walk. Neither release nor re-grip may undo it.
        foreach(bool automatic in new[]{false,true}){
            var mode=new RealmRunMode();
            Check(mode.Requested(automatic,1)==automatic,"initial auto/default mode");
            if(!automatic)mode.Toggle(automatic,1);
            Check(mode.Requested(automatic,1),"HUD signifies run before walk press");
            mode.Toggle(automatic,1);
            foreach(float magnitude in new[]{0f,.3f,.95f,1f})Check(!mode.Requested(automatic,magnitude),"explicit walk defeats full-stick auto, including re-grip");
            mode.Toggle(automatic,0);
            foreach(float magnitude in new[]{0f,.3f,1f})Check(mode.Requested(automatic,magnitude),"explicit run survives stick release");
            Check(!RealmRunMode.IsRunning(1,3,false,mode.Requested(automatic,1)),"stamina gate remains");
            Check(!RealmRunMode.IsRunning(0,100,false,mode.Requested(automatic,0)),"idle never running");
            Check(RealmRunMode.IsRunning(1,100,true,false),"desktop shift remains");
            mode.Reset();Check(mode.Requested(automatic,1)==automatic,"settings re-enable selected auto policy");
        }
        // Same class/medium multipliers on either mode, including flying,
        // swimming and walking on seabed. Integrate the existing acceleration
        // clamp at variable frame rates; steady gait responds to true speed.
        foreach(float multiplier in new[]{1f,.86f,1.08f,1.24f,.72f,.92f})
        foreach(float dt in new[]{1f/120,1f/60,1f/30,.08f}){
            float walk=0,run=0;
            for(float elapsed=0;elapsed<2;elapsed+=dt){walk=Math.Min(RealmRunMode.BaseSpeed(false)*multiplier,walk+dt*16);run=Math.Min(RealmRunMode.BaseSpeed(true)*multiplier,run+dt*16);}
            Check(run>walk*1.7f,"run physically faster than walk after acceleration");
            var walkGait=new RealmMotion.Gait(walk,1,false);var runGait=new RealmMotion.Gait(run,1,true);
            Check(runGait.Extent>walkGait.Extent&&runGait.Lift>walkGait.Lift,"travel-driven gait changes with speed");
        }
        const float t=56.783f;const uint id=1;
        foreach(float walk in new[]{0f,.35f,1f}){
            var basis=RealmMotion.ResidentLayers(t,id,walk,RealmMotion.Activity.Idle,0);
            foreach(RealmMotion.Activity activity in Enum.GetValues(typeof(RealmMotion.Activity))){
                var zero=RealmMotion.ResidentLayers(t,id,walk,activity,0);
                Check(Delta(basis.BaseGesture,zero.BaseGesture)==0,"activity cannot change idle base when blend is zero");
                Check(basis.BaseWeight==zero.BaseWeight&&zero.OverlayWeight==0,"zero-weight transition contract");
                var full=RealmMotion.ResidentLayers(t,id,walk,activity,1);
                Check(Math.Abs(full.OverlayWeight-(activity==RealmMotion.Activity.Idle?0:1-walk))<.00001f,"gait suppresses overlay smoothly");
            }
        }
        var rest=RealmMotion.ResidentLayers(t,id,0,RealmMotion.Activity.Rest,1);
        var half=RealmMotion.ResidentLayers(t,id,0,RealmMotion.Activity.Rest,.5f);
        Check(rest.OverlayWeight==1&&half.OverlayWeight==.5f,"rest really fades in");
        Check(Delta(rest.BaseGesture,rest.OverlayGesture)>1,"rest retains an individual visible pose");
        Check(Delta(rest.OverlayGesture,RealmMotion.Idle(t,id,true))==0,"rest uses resting breathing and gaze");
        int quiet=0,total=0,left=0,right=0;bool[] seen=new bool[4];float maxFrame=0;
        for(uint actor=1;actor<=24;actor++){
            var previous=RealmMotion.Idle(0,actor,false);var oldRest=RealmMotion.Idle(0,actor,true);
            for(int frame=1;frame<=3600;frame++){
                float now=frame/60f;var beat=RealmMotion.ResidentBeat(now,actor);var g=RealmMotion.Idle(now,actor,false);var r=RealmMotion.Idle(now,actor,true);
                // Bound every upper-body pose and keep respiration/gestures continuous.
                foreach(var value in Fields(g))Check(!float.IsNaN(value)&&!float.IsInfinity(value)&&Math.Abs(value)<50,"finite bounded resident pose");
                float diff=Math.Max(Delta(g,previous),Delta(r,oldRest));maxFrame=Math.Max(maxFrame,diff);Check(diff<2.8f,"no abrupt 60Hz idle snap");
                Check(beat.Envelope>=0&&beat.Envelope<=1&&beat.Strength>=0&&beat.Strength<=1,"bounded accent envelope");
                seen[(int)beat.Accent]=true;total++;
                if(beat.Accent==RealmMotion.IdleAccent.Quiet)quiet++;
                else if(beat.Side<0)left++;else right++;
                var again=RealmMotion.ResidentBeat(now,actor);Check(again.Accent==beat.Accent&&again.Envelope==beat.Envelope&&again.Side==beat.Side&&again.Strength==beat.Strength,"deterministic resident timing");
                previous=g;oldRest=r;
            }
        }
        foreach(bool found in seen)Check(found,"all four idle modes appear");
        Check(left>0&&right>0&&quiet>total/2,"asymmetric gestures separated by quiet intervals");
        Check(Delta(RealmMotion.Idle(12.7f,51,false),RealmMotion.Idle(12.7f,52,false))>.1f,"neighbours do not mirror the same idle");
        // The actual TownActor now uses this visual-only state transition.
        // Observe switching at real frame rates and after zero-dt suspension.
        float minSwitch=10,maxSwitch=0,worstOld=0,worstNew=0;
        foreach(float dt in new[]{.001f,1f/120,1f/60,1f/30,.06f})
        foreach(RealmMotion.Activity source in Enum.GetValues(typeof(RealmMotion.Activity)))
        foreach(RealmMotion.Activity target in Enum.GetValues(typeof(RealmMotion.Activity))){
            if(source==target)continue;
            var mode=source;float weight=1,elapsed=0;
            RealmMotion.AdvanceResidentActivity(ref mode,ref weight,target,0);
            Check(mode==source&&weight==1,"zero dt does not consume visual fade");
            int limit=(int)Math.Ceiling(.65f/dt);
            for(int frame=0;frame<limit&&mode!=target;frame++){
                RealmMotion.AdvanceResidentActivity(ref mode,ref weight,target,dt);elapsed+=dt;
            }
            Check(mode==target&&weight==0&&elapsed>=.5f&&elapsed<=.65f,"activity switch terminates after bounded positive dt");
            minSwitch=Math.Min(minSwitch,elapsed);maxSwitch=Math.Max(maxSwitch,elapsed);
            for(int frame=0;frame<(int)Math.Ceiling(.7f/dt);frame++)RealmMotion.AdvanceResidentActivity(ref mode,ref weight,target,dt);
            Check(mode==target&&weight>.98f&&weight<=1,"new pose fades in and settles");
        }
        // Use the actual activity parameters across time and identities. Euler
        // component residual below is a scalar bound; the native smoke above
        // separately measures real quaternion bones at the switch cutoff.
        for(uint actor=1;actor<=24;actor++)for(int n=0;n<600;n++)foreach(RealmMotion.Activity activity in Enum.GetValues(typeof(RealmMotion.Activity))){
            float now=n/60f;float d=Delta(RealmMotion.Idle(now,actor,false),RealmMotion.Act(activity,now,actor));
            worstOld=Math.Max(worstOld,d*.06f);worstNew=Math.Max(worstNew,d*RealmMotion.ResidentSwitchCutoff);
        }
        Check(worstOld>5&&worstNew<.9f&&worstNew<worstOld*.09f,"worst real gesture residual shrinks below one degree per component");
        Console.WriteLine($"Resident switch: {minSwitch:F3}–{maxSwitch:F3}s, worst original component residual {worstOld:F3}°, new {worstNew:F3}° (native quaternion probe in Unity CI).");
        // Gait math remains untouched: no measured travel means no phase advancement.
        var gait=new RealmMotion.Gait(.85f,1,false);Check(RealmMotion.Advance(.4f,0,gait)==.4f,"visual idle does not advance locomotion");
        Console.WriteLine($"PASS resident motion: {checks} assertions, {total} 60Hz samples, max per-frame angle delta {maxFrame:F3}°, quiet {100f*quiet/total:F1}%, both sides/4 modes, zero blend switch preserved.");
    }
}
