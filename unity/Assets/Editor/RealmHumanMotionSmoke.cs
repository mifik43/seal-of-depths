using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity.Editor
{
    // Same production pose methods and generated weighted body as Android.
    // The test double executes this gate too; native CI uses real BakeMesh.
    public static class RealmHumanMotionSmoke
    {
        static void Check(bool yes,string label){if(!yes)throw new InvalidOperationException("Human stance: "+label);}
        static float UnitCycle(float phase){float u=phase/(2*Mathf.PI);return u-(float)Math.Floor(u);}
        public static void Verify(RealmVisualAvatar actor,bool campaign=true)
        {
            Check(actor.UsesNaturalMotion,"every tested humanoid uses supported natural gait");
            if(campaign)Check(Mathf.Abs(actor.PortraitHeight-.270f)<.0001f,"one adult civilian portrait");
            var skin=actor.BodyRenderer;var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var bones=skin.bones;
            Check(bones.Length==18&&mesh.subMeshCount==9,"same supported skeleton and material slots");
            if(campaign)Check(actor.BodyTriangleCount==4394&&vertices.Length==2731,"compact authored anatomy budget");
            var soles=new List<int>[2]{new List<int>(),new List<int>()};
            for(int i=0;i<vertices.Length;i++)if(vertices[i].y<.05f&&weights[i].weight0>.95f){
                if(weights[i].boneIndex0==12)soles[0].Add(i);else if(weights[i].boneIndex0==15)soles[1].Add(i);
            }
            Check(soles[0].Count>=40&&soles[1].Count>=40,"actual authored sole vertices");
            var baked=new Mesh();var root=actor.transform.position;int contacts=0,poses=0;
            Vector3 Ankle(int side)=>actor.transform.InverseTransformPoint(bones[side==0?12:15].position);
            float Sole(int side,Vector3[] points){float y=float.PositiveInfinity;foreach(int i in soles[side])y=Mathf.Min(y,actor.transform.InverseTransformPoint(skin.transform.TransformPoint(points[i])).y);return y;}
            // Independently derive geometric roll pivot from rest mesh and
            // test that the actual deformed reference travels with support.
            // Do not mistake moving ankle during heel roll for contact slip.
            var bind=mesh.bindposes;var pivotY=new float[2];var heel=new float[2];var toe=new float[2];
            for(int side=0;side<2;side++){
                int bone=side==0?12:15;float low=float.PositiveInfinity;
                foreach(int v in soles[side])low=Mathf.Min(low,bind[bone].MultiplyPoint3x4(vertices[v]).y);
                pivotY[side]=low;heel[side]=float.PositiveInfinity;toe[side]=float.NegativeInfinity;
                foreach(int v in soles[side]){var pos=bind[bone].MultiplyPoint3x4(vertices[v]);if(pos.y<low+.007f){heel[side]=Mathf.Min(heel[side],pos.z);toe[side]=Mathf.Max(toe[side],pos.z);}}
                Check(heel[side]<toe[side]-.10f,"real sole heel/toe extent");
            }
            Vector3 SupportAnchor(int side,RealmMotion.FootTarget target,float yaw){
                float pitch=target.Pitch;
                int bone=side==0?12:15;var pivot=new Vector3(0,pivotY[side],pitch<0?heel[side]:toe[side]);
                var actualPivot=actor.transform.InverseTransformPoint(bones[bone].TransformPoint(pivot));
                return Ankle(side)+(actualPivot-Quaternion.Euler(0,yaw,0)*pivot-Ankle(side))*target.RollWeight;
            }
            try{
                foreach(float speed in new[]{.7f,1.5f,3.3f,5.5f,6f})foreach(float direction in new[]{-1f,1f})foreach(float yaw in new[]{-45f,0f,35f}){
                    float walk=Mathf.Clamp01(speed/3.3f);var oldGait=new RealmMotion.Gait(speed,walk,speed>4);var gait=new RealmMotion.Gait(speed,walk,speed>4,true);
                    var last=new Quaternion[18];
                    for(int i=0;i<=32;i++){
                        float phase=i*Mathf.PI/16;actor.PoseLocomotion(i*.10f,phase,walk,speed>4,0,false,false,speed,yaw,direction);
                        skin.BakeMesh(baked);var points=baked.vertices;poses++;
                        for(int side=0;side<2;side++){
                            float angle=phase+side*Mathf.PI;var target=RealmMotion.NaturalFoot(angle,gait,direction);
                            float lane=.134f-.025f*target.RollWeight*gait.Weight;
                            var expected=Quaternion.Euler(0,yaw,0)*new Vector3(side==0?-lane:lane,0,.010f+target.Forward+(side==0?-.021f:.028f)*(1-gait.Weight));
                            var actual=SupportAnchor(side,target,yaw);Check(Mathf.Abs(actual.x-expected.x)<.0015f&&Mathf.Abs(actual.z-expected.z)<.0015f,"actual 3D rolling support anchor reaches computed target");
                            float floor=Sole(side,points);Check(floor>-.002f,"actual sole does not tunnel into floor");
                            if(UnitCycle(angle)<gait.Stance){
                                Check(Mathf.Abs(floor-.004f)<.0025f,"measured sole remains planted");contacts++;
                            }
                            float flex=Quaternion.Angle(Quaternion.identity,bones[side==0?11:14].localRotation);
                            Check(flex>12&&flex<120,"anatomical knee flexion never locks or overbends");
                        }
                        if(i>0)for(int bone=4;bone<16;bone++)Check(Quaternion.Angle(last[bone],bones[bone].localRotation)<29,"continuous measured bone step "+bone+" speed "+speed+" yaw "+yaw+" sign "+direction+" phase "+phase+" angle "+Quaternion.Angle(last[bone],bones[bone].localRotation));
                        for(int bone=0;bone<18;bone++)last[bone]=bones[bone].localRotation;
                        Check(Vector3.Distance(actor.transform.position,root)<.00001f,"visual solve never moves controller root");
                    }
                    // Measure the actual production phase advance after a
                    // real 1.5cm displacement, inside the left stance.
                    float before=.12f,next=actor.AdvanceLocomotion(before,.015f,oldGait);
                    Check(actor.AdvanceLocomotion(before,0,oldGait)==before,"blocked visual phase freezes");
                    actor.PoseLocomotion(1,before,walk,speed>4,0,false,false,speed,yaw,direction);var old=SupportAnchor(0,RealmMotion.NaturalFoot(before,gait,direction),yaw);
                    actor.PoseLocomotion(1+.015f/speed,next,walk,speed>4,0,false,false,speed,yaw,direction);var now=SupportAnchor(0,RealmMotion.NaturalFoot(next,gait,direction),yaw);
                    Check(UnitCycle(next)<gait.Stance,"fixture stays in stance");
                    var travel=Quaternion.Euler(0,yaw,0)*Vector3.forward*(.015f*direction);var delta=old-now;delta.y=0;
                    Check(Vector3.Distance(delta,travel)<.0015f,"actual rolling support cancels measured travel at every pace");
                }
                // Ordinary walk cadence: old half-blend traveled ~0.3m
                // per cycle. The adult gait's measured phase is ~1.1m.
                var oldWalk=new RealmMotion.Gait(1.5f,1.5f/3.3f,false);
                var naturalWalk=new RealmMotion.Gait(1.5f,1.5f/3.3f,false,true);
                Check(2*oldWalk.Extent/oldWalk.Stance<.40f&&2*naturalWalk.Extent/naturalWalk.Stance>1.0f&&2*naturalWalk.Extent/naturalWalk.Stance<1.3f,"ordinary adult stride not rapid shuffle");
                // Actual new walk authoring: opposite arms at contact, heel
                // and toe keys, C1 cyclic track, and a real 60 Hz walk for
                // both ordinary hero and resident, not just Euler strings.
                Check(RealmMotion.AuthoredWalkWeight(naturalWalk)>.999f&&RealmMotion.AuthoredWalkWeight(new RealmMotion.Gait(5.5f,1,true,true))==0,"ordinary walk only, preserve sprint");
                var contact=RealmMotion.AuthoredWalk(0,naturalWalk,1);Check(contact.LeftArm>4&&contact.RightArm<-12,"opposite arm leads at heel contact");
                Check(RealmMotion.NaturalFoot(0,naturalWalk).Pitch<-11&&RealmMotion.NaturalFoot((naturalWalk.Stance-.003f)*2*Mathf.PI,naturalWalk).Pitch>21,"heel strike and toe-off keys");
                float[] Channels(float phase){var p=RealmMotion.AuthoredWalk(phase,naturalWalk,1);return new[]{p.HipYaw,p.HipRoll,p.HipShift*100,p.BodyRise*100,p.LeftArm,p.RightArm,p.LeftElbow,p.RightElbow,p.LeftWrist,p.RightWrist};}
                for(int key=0;key<=8;key++){
                    float angle=key*Mathf.PI/4,eps=.002f;var left=Channels(angle-eps);var middle=Channels(angle);var right=Channels(angle+eps);
                    for(int channel=0;channel<left.Length;channel++)Check(Mathf.Abs((middle[channel]-left[channel])-(right[channel]-middle[channel]))<.0015f,"continuous authored tangent at phase key "+key+" channel "+channel);
                }
                var previous=new Quaternion[18];var heroPose=new Quaternion[18];float livePhase=0;
                for(int frame=0;frame<=120;frame++){
                    float t=frame/60f;actor.PoseLocomotion(t,livePhase,oldWalk.Weight,false,0,false,false,1.5f);
                    for(int k=0;k<18;k++){heroPose[k]=bones[k].localRotation;if(frame>0)Check(Quaternion.Angle(previous[k],heroPose[k])<13,"actual authored 60Hz bone step "+k+" phase "+livePhase+" frame "+frame+" angle "+Quaternion.Angle(previous[k],heroPose[k]));previous[k]=heroPose[k];}
                    actor.PoseResident(t,87,livePhase,oldWalk.Weight,RealmMotion.Activity.Idle,0,1.5f);
                    for(int k=0;k<18;k++)Check(Quaternion.Angle(heroPose[k],bones[k].localRotation)<.1f,"walking NPC not overwritten by idle pose "+k);
                    livePhase=actor.AdvanceLocomotion(livePhase,1.5f/60,oldWalk);
                }
                // Independent resident breath / weight shifts keep the same
                // two stationary foot contacts over multiple accent cycles.
                actor.PoseResident(0,87,0,0,RealmMotion.Activity.Idle,0,0);
                var idleL=Ankle(0);var idleR=Ankle(1);var lastHead=actor.Head.localRotation;bool living=false;
                for(int i=1;i<=80;i++){
                    actor.PoseResident(i*.15f,87,0,0,RealmMotion.Activity.Idle,0,0);skin.BakeMesh(baked);var p=baked.vertices;poses++;
                    var l=Ankle(0)-idleL;var r=Ankle(1)-idleR;l.y=r.y=0;
                    Check(l.magnitude<.0015f&&r.magnitude<.0015f,"no sliding feet during living idle");
                    Check(Mathf.Abs(Sole(0,p)-.004f)<.0025f&&Mathf.Abs(Sole(1,p)-.004f)<.0025f,"idle supports remain real");
                    float head=Quaternion.Angle(lastHead,actor.Head.localRotation);Check(head<14,"smooth actual idle head");
                    living|=head>.08f;lastHead=actor.Head.localRotation;
                }
                Check(living&&contacts>800,"nontrivial living pose and dense actual contact samples");
            }finally{UnityEngine.Object.DestroyImmediate(baked);actor.Pose(0,0,false,false);}
        }
    }
}
