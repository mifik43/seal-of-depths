// Actual production avatar geometry and TownActor visual root/pose conditioning.
// This is a CPU host double, not device framerate or a Unity render.
using System;using System.Linq;using SealUnity;using UnityEngine;
static class AuthoredNpcMotionHostSmoke
{
    static int checks;
    static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Authored NPC transition host: "+s);checks++;}
    static float Delta(float f,float t){float d=t-f;return d-360f*(float)Math.Floor((d+180)/360);}
    static float Heading(Quaternion q){var v=q*Vector3.forward;return (float)(Math.Atan2(v.x,v.z)*180/Math.PI);}
    static void VerifyVariableFrames(GameObject root,DemoPalette palette,RealmAuthoredHuman.Variant variant)
    {
        // Same physical straight walk, from the exact same start to stop.
        // Compare all poses on common 0.2s timestamps instead of equating
        // frame indexes. 99 is the deliberately uneven 16.7/50ms schedule.
        var referenceRoot=new Vector3[11];var referenceFoot=new Vector3[11,2];var referencePhase=new float[11];
        uint identity=variant==RealmAuthoredHuman.Variant.Male?87u:193u;
        foreach(int schedule in new[]{60,30,20,99}){
            var avatar=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,variant);var bones=avatar.BodyRenderer.bones;
            var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.identity);float phase=0;int tick=0,frame=0;Vector3 prior=Vector3.zero;float travelled=0;
            while(tick<120){
                int next=schedule==99?(frame++%2==0?1:3):60/schedule;tick+=next;float dt=next/60f,t=tick/60f;
                Vector3 target=Vector3.forward*(.85f*Mathf.Min(t,1.6f));var vis=state.Track(target,Quaternion.identity,dt);phase=avatar.AdvanceLocomotion(phase,vis.Distance,RealmAuthoredNpcMotion.MeasuredGait(vis.Speed));travelled+=vis.Distance;
                avatar.PoseResident(t,identity,phase,state.InputWeight,RealmMotion.Activity.Idle,0,state.VisualSpeed,vis.LocalYaw,dt);
                Check(Vector3.Distance(vis.Position,target)<.12f,"bounded uneven-frame render lag");Check(Vector3.Distance(vis.Position,prior)<.045f,"no irregular-frame position spike");prior=vis.Position;
                if(tick%12!=0)continue;int index=tick/12;
                if(schedule==60){referenceRoot[index]=vis.Position;referencePhase[index]=phase;for(int side=0;side<2;side++)referenceFoot[index,side]=avatar.transform.InverseTransformPoint(bones[side==0?12:15].position);}
                else{
                    Check(Vector3.Distance(referenceRoot[index],vis.Position)<.00001f,"analytic body trajectory invariant to frame interval");
                    Check(Mathf.Abs(Delta(referencePhase[index]*180/Mathf.PI,phase*180/Mathf.PI))<.8f,"distance-driven phase remains synchronized across schedules");
                    for(int side=0;side<2;side++)Check(Vector3.Distance(referenceFoot[index,side],avatar.transform.InverseTransformPoint(bones[side==0?12:15].position))<.009f,"actual uneven-frame ankle pose within nine millimeters");
                }
            }
            Check(travelled>1.3f&&travelled<1.37f,"same measured path and settled braking");
        }
        // Exact analytic turn, including the +/-180-degree seam, on matching
        // linear targets; no wrap discontinuity and no hidden gameplay move.
        var turnRef=new Quaternion[11];foreach(int schedule in new[]{60,30,20,99}){
            var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.Euler(0,170,0));int tick=0,frame=0;
            while(tick<120){int next=schedule==99?(frame++%2==0?1:3):60/schedule;tick+=next;float dt=next/60f,t=tick/60f;var vis=state.Track(Vector3.zero,Quaternion.Euler(0,170+60*t,0),dt);if(tick%12!=0)continue;int idx=tick/12;if(schedule==60)turnRef[idx]=vis.Rotation;else Check(Quaternion.Angle(turnRef[idx],vis.Rotation)<.1f,"same continuous yaw through +/-180 across frame schedules");}
        }
        var reset=new RealmAuthoredNpcMotion();reset.Reset(Vector3.zero,Quaternion.identity);var tele=reset.Track(new Vector3(100,0,100),Quaternion.Euler(0,90,0),.05f);Check(Vector3.Distance(tele.Position,new Vector3(100,0,100))<.00001f&&tele.Distance<.00001f,"teleport resets target history without a ghost stride");
    }
    public static void Verify(DemoPalette palette)
    {
        var root=new GameObject("Authored NPC motion transition probe");int poses=0;
        foreach(var variant in new[]{RealmAuthoredHuman.Variant.Male,RealmAuthoredHuman.Variant.Female}){
            var fixture=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,variant);Check(fixture.UsesAuthoredHuman,"loaded corrected exact mesh");uint identity=variant==RealmAuthoredHuman.Variant.Male?87u:193u;
            foreach(var r in fixture.AuthoredRenderers){var m=r.sharedMesh;int aligned=0,all=0;for(int s=0;s<m.subMeshCount;s++){var tri=m.GetTriangles(s);for(int k=0;k<tri.Length;k+=3){int a=tri[k],b=tri[k+1],c=tri[k+2];var cross=Vector3.Cross(m.vertices[b]-m.vertices[a],m.vertices[c]-m.vertices[a]);var n=m.normals[a]+m.normals[b]+m.normals[c];if(cross.x*n.x+cross.y*n.y+cross.z*n.z>0)aligned++;all++;}}Check(aligned>all*.94f,"outward topology");}
            Check(RealmAuthoredHuman.TryGet(variant,palette,out var asset),"exact shared asset");VerifyVariableFrames(root,palette,variant);
            foreach(int fps in new[]{20,30,60}){
                var avatar=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,variant);var bones=avatar.BodyRenderer.bones;
                var state=new RealmAuthoredNpcMotion();float dt=1f/fps,phase=0,clock=RealmMotion.Offset(identity)*2,blend=0,controllerYaw=0;var mode=RealmMotion.Activity.Idle;Vector3 controller=Vector3.zero;state.Reset(controller,Quaternion.identity);
                var old=new Quaternion[18];var prevFoot=new Vector3[2];var priorSupport=new Vector3[2];var priorPlanted=new bool[2];float maxStep=0,maxRotation=0,maxSlip=0,maxLag=0,maxRootAccel=0,maxAngularAccel=0,priorYaw=0,priorAngularVelocity=0;int contacts=0;Vector3 priorPosition=Vector3.zero,priorVelocity=Vector3.zero;
                for(int f=0;f<=fps*5;f++){
                    float t=f*dt;bool walking=(t>=.60f&&t<2.10f)||(t>=3.25f&&t<4.15f),talk=t>=2.10f&&t<3.25f;float distance=walking?.85f*dt:0;clock+=dt;
                    if(walking){controller+=(t<2.10f?Vector3.forward:Vector3.right)*distance;controllerYaw+=Mathf.Clamp(Delta(controllerYaw,t<2.10f?0:90),-240*dt,240*dt);}
                    else controllerYaw+=Mathf.Clamp(Delta(controllerYaw,talk?90:0),-(talk?180:100)*dt,(talk?180:100)*dt);
                    var vis=state.Track(controller,Quaternion.Euler(0,controllerYaw,0),dt);float next=avatar.AdvanceLocomotion(phase,vis.Distance,RealmAuthoredNpcMotion.MeasuredGait(vis.Speed));Check(vis.Distance>.000001f||Mathf.Abs(next-phase)<.001f,"zero displayed travel keeps phase");phase=next;RealmMotion.AdvanceResidentActivity(ref mode,ref blend,talk?RealmMotion.Activity.Talk:RealmMotion.Activity.Idle,dt);
                    avatar.PoseResident(clock,identity,phase,state.InputWeight,mode,blend,state.VisualSpeed,vis.LocalYaw,dt);poses++;
                    bool transition=new[]{.60f,2.10f,3.25f,4.15f}.Any(x=>t>=x&&t<x+.32f);
                    for(int i=0;i<18;i++){Quaternion q=bones[i].localRotation;if(f>0&&transition)maxRotation=Mathf.Max(maxRotation,Quaternion.Angle(old[i],q));old[i]=q;}
                    var vg=new RealmMotion.Gait(state.VisualSpeed,state.InputWeight,false,true);bool steady=t>=1.55f&&t<2.10f&&state.VisualSpeed>.83f&&vg.Weight>.98f&&Mathf.Abs(vis.LocalYaw)<.2f;
                    for(int side=0;side<2;side++){
                        var bk=bones[side==0?12:15];var ankle=avatar.transform.InverseTransformPoint(bk.position);if(f>0&&transition)maxStep=Mathf.Max(maxStep,Vector3.Distance(ankle,prevFoot[side]));prevFoot[side]=ankle;
                        float angle=phase+side*Mathf.PI,u=angle/(2*Mathf.PI);u-=(float)Math.Floor(u);bool planted=u<vg.Stance;var target=RealmMotion.NaturalFoot(angle,vg);var rr=asset.RollPivots[side];var pivot=new Vector3(0,rr.y,target.Pitch<0?rr.x:rr.z);var actualPivot=avatar.transform.InverseTransformPoint(bk.TransformPoint(pivot));var actual=ankle+(actualPivot-Quaternion.Euler(0,vis.LocalYaw,0)*pivot-ankle)*target.RollWeight;var world=vis.Position+vis.Rotation*actual;
                        if(steady&&priorPlanted[side]&&planted){Vector3 d=world-priorSupport[side];d.y=0;maxSlip=Mathf.Max(maxSlip,d.magnitude);contacts++;}priorSupport[side]=world;priorPlanted[side]=steady&&planted;
                    }
                    maxLag=Mathf.Max(maxLag,Vector3.Distance(vis.Position,controller));float yaw=Heading(vis.Rotation);
                    if(f>0){var velocity=(vis.Position-priorPosition)/dt;float angular=Delta(priorYaw,yaw)/dt;if(f>1){maxRootAccel=Mathf.Max(maxRootAccel,(velocity-priorVelocity).magnitude/dt);maxAngularAccel=Mathf.Max(maxAngularAccel,Mathf.Abs(angular-priorAngularVelocity)/dt);}priorVelocity=velocity;priorAngularVelocity=angular;}priorPosition=vis.Position;priorYaw=yaw;
                    Check(avatar.transform.position.magnitude<.000001f,"controller probe position untouched");
                }
                Check(maxStep<=(fps==20?.12f:fps==30?.085f:.05f),"bounded actual ankle transition step");Check(maxRotation<=(fps==20?16:fps==30?12:7),"bounded actual joint angular transition");
                Check(maxLag<.12f&&maxRootAccel<8f&&maxAngularAccel<1500f,"bounded render lag and smooth root/yaw acceleration");Check(contacts>4&&maxSlip<.002f,"actual steady rolling contact in world space");
            }
            // Same approved actual steady leg and core gait; upper smoothing
            // is only temporal presentation via explicit actual actor dt.
            var b0=fixture.BodyRenderer.bones;for(int f=0;f<60;f++){
                float phase=f*.11f,t=f/60f;fixture.PoseResident(t,identity,phase,1,RealmMotion.Activity.Idle,0,.85f);var old=b0.Select(b=>b.localRotation).ToArray();var p=b0.Select(b=>fixture.transform.InverseTransformPoint(b.position)).ToArray();
                fixture.PoseResident(t,identity,phase,.18f,RealmMotion.Activity.Idle,0,.85f);for(int i=0;i<18;i++)Check(Quaternion.Angle(old[i],b0[i].localRotation)<.1f&&Vector3.Distance(p[i],fixture.transform.InverseTransformPoint(b0[i].position))<.00001f,"approved steady actual gait unchanged");
            }
        }
        Console.WriteLine("Authored NPC winding/transition host: "+checks+" checks, "+poses+" real input-transition poses at 20/30/60Hz, approved steady gait, actual world support and variable-frame continuous target checks.");
    }
}
