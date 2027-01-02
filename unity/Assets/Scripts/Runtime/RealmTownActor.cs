using UnityEngine;
namespace SealUnity
{
    // A real moving character, including its capsule and interaction trigger.
    // Its home/workshop and the economic stock stay put. Routes are deliberately
    // short so quest contacts remain discoverable and no actor leaves their zone.
    public sealed class RealmTownActor: MonoBehaviour
    {
        DemoBootstrap game;RealmVisualAvatar avatar;Transform rig;Vector3 home;Quaternion homeRotation;
        DemoInteractable interaction;string caption;uint identity;float radius;bool artisan,townTerrain,woodSpecialist,bakerSchedule,keepServiceHeading;
        readonly RaycastHit[] hits=new RaycastHit[20];readonly Collider[] overlaps=new Collider[20];
        float phase,gait,walkBlend,gestureBlend;int lastClock=-1;TownRoutineStep plan;
        RealmProfession? profession;RealmMotion.Activity gestureMode;RealmAuthoredNpcMotion authoredMotion;Vector3 rigHome;Quaternion rigHomeRotation;
        public static void BindGuides(Transform root,DemoBootstrap game,bool terrain)
        {
            foreach(var idle in root.GetComponentsInChildren<GuideIdle>(true)){
                if(!idle.avatar||idle.GetComponent<RealmTownActor>())continue;
                string key=root.name+"/"+idle.name+"/"+idle.transform.GetSiblingIndex();
                var actor=Bind(idle.gameObject,game,idle.avatar,idle.rig,key,false,terrain,2.25f);
                if(actor)idle.enabled=false;
            }
        }
        public static void AddRoadWorkers(Transform root,DemoBootstrap game,DemoPalette palette,Kingdom kingdom)
        {
            // Non-trading residents on the safe arrival side of the road.
            // These are scenery workers, not clones of economy artisans.
            for(int i=0;i<2;i++){
                var n=Geometry.Group(i==0?"Road watch patrol":"Roadside courier",root,new Vector3(i==0?-2.8f:2.8f,0,-8+i*2.7f));
                var rig=Geometry.Group("Travel rig",n.transform,Vector3.zero).transform;
                var avatar=RealmVisualAvatar.Build(rig,palette,i==0,i==0?RealmVisualAvatar.Style.Veteran:RealmVisualAvatar.Style.Artisan,RealmAuthoredHuman.RoadPilot(kingdom,i));
                if(kingdom==Kingdom.Sky)RealmWings.Create(rig,palette,false);
                var capsule=n.AddComponent<CapsuleCollider>();capsule.center=new Vector3(0,.9f,0);capsule.height=1.8f;capsule.radius=.30f;
                Bind(n,game,avatar,rig,root.name+"/road/"+i,false,false,2.1f);
            }
        }
        public static RealmTownActor Bind(GameObject n,DemoBootstrap game,RealmVisualAvatar avatar,Transform rig,string id,bool artisan,bool terrain=false,float radius=1.35f,RealmProfession? profession=null,bool keepServiceHeading=false)
        {
            var actor=n.AddComponent<RealmTownActor>();actor.game=game;actor.avatar=avatar;actor.rig=rig;actor.home=n.transform.localPosition;actor.homeRotation=n.transform.localRotation;
            actor.identity=RealmTownRoutine.StableId(id);actor.radius=radius;actor.artisan=artisan;actor.townTerrain=terrain;actor.profession=profession;actor.keepServiceHeading=keepServiceHeading;actor.woodSpecialist=id=="ivor";actor.bakerSchedule=id=="marta";actor.phase=RealmMotion.Offset(actor.identity)*2;
            actor.rigHome=rig.localPosition;actor.rigHomeRotation=rig.localRotation;if(avatar.UsesNaturalMotion)actor.authoredMotion.Reset(rig.position,rig.rotation);
            actor.interaction=n.GetComponent<DemoInteractable>();actor.caption=actor.interaction?actor.interaction.caption:null;
            return actor;
        }
        bool Foreign(Collider col)=>col&&!col.transform.IsChildOf(transform)&&col.transform!=transform;
        bool Clear(Vector3 delta)
        {
            // Ground is below the waist sphere. Triggers, including portal
            // and shop interactions, do not prevent walking. Solid obstacles
            // and player/enemy capsules do. Saturated buffers fail closed.
            Vector3 center=transform.position+Vector3.up*.90f;
            int count=Physics.SphereCastNonAlloc(center,.37f,delta.normalized,hits,delta.magnitude+.06f,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length)return false;
            for(int i=0;i<count;i++)if(Foreign(hits[i].collider))return false;
            count=Physics.OverlapSphereNonAlloc(center+delta,.38f,overlaps,~0,QueryTriggerInteraction.Ignore);
            if(count>=overlaps.Length)return false;
            for(int i=0;i<count;i++)if(Foreign(overlaps[i]))return false;
            return true;
        }
        RealmMotion.Activity WorkGesture()
        {
            if(!artisan||!profession.HasValue)return RealmMotion.Activity.Inspect;
            // Ivor retains the existing Smith economy profession, but is a
            // wood specialist without the blacksmith's held hammer.
            if(woodSpecialist)return RealmMotion.Activity.Inspect;
            switch(profession.Value){
                case RealmProfession.Smith:case RealmProfession.Weaponsmith:return RealmMotion.Activity.Forge;
                case RealmProfession.Alchemist:case RealmProfession.Healer:return RealmMotion.Activity.Brew;
                case RealmProfession.Trader:case RealmProfession.Caravan:return RealmMotion.Activity.Trade;
                default:return RealmMotion.Activity.Craft;
            }
        }
        void Update()
        {
            if(!game||game.Economy==null||!avatar)return;
            if(game.Area==DemoArea.EarthCapital&&game.Hero&&(game.Hero.transform.position-transform.position).sqrMagnitude>14400f)return;
            long clock=RealmLivingAtmosphere.ClockMinute(game.Economy.GameMinutes);int cycle=(int)clock;
            if(cycle!=lastClock){lastClock=cycle;plan=bakerSchedule?RealmTownRoutine.AtBaker(clock,identity):RealmTownRoutine.At(clock,identity,artisan);if(interaction)interaction.caption=caption+" · "+plan.Caption;}
            float dt=Mathf.Min(Time.deltaTime,.06f);if(dt<=0)return;phase+=dt;
            Vector3 target=home+new Vector3(artisan?0:plan.Side*radius,0,plan.Forward*radius);
            Vector3 delta=target-transform.localPosition;delta.y=0;bool talking=false;
            if(game.Hero){var toward=game.Hero.transform.position-transform.position;toward.y=0;talking=toward.sqrMagnitude<2.8f*2.8f;if(talking&&!keepServiceHeading&&toward.sqrMagnitude>.04f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(toward),180*dt);}
            bool walking=false;float travelled=0;
            if(!talking&&delta.sqrMagnitude>.0144f){
                Vector3 move=Vector3.ClampMagnitude(delta,.85f*dt);Vector3 worldMove=transform.parent.TransformVector(move);
                if(!Clear(worldMove)){
                    // Try one orthogonal component to slide along a solid
                    // obstacle instead of teleporting through it.
                    Vector3 x=new Vector3(move.x,0,0),z=new Vector3(0,0,move.z);
                    if(x.sqrMagnitude>0&&Clear(transform.parent.TransformVector(x)))move=x;
                    else if(z.sqrMagnitude>0&&Clear(transform.parent.TransformVector(z)))move=z;
                    else move=Vector3.zero;
                    worldMove=transform.parent.TransformVector(move);
                }
                if(move.sqrMagnitude>0){
                    Vector3 pos=transform.localPosition+move;
                    if(townTerrain)pos.y=home.y+DemoWorld.Height(pos.x,pos.z)-DemoWorld.Height(home.x,home.z);
                    travelled=worldMove.magnitude;transform.localPosition=pos;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(worldMove),240*dt);walking=true;
                }
            }else if(!talking||keepServiceHeading)transform.localRotation=Quaternion.RotateTowards(transform.localRotation,homeRotation,100*dt);
            // Visual-only gait amplitude, deceleration and gesture crossfade.
            // No movement/route change: these reflect actual successful steps.
            walkBlend=RealmMotion.Blend(walkBlend,walking?1:0,dt,7f);
            float speed=travelled/Mathf.Max(.001f,dt);float poseSpeed=speed,poseWalk=walkBlend,poseYaw=0;
            if(avatar.UsesNaturalMotion){
                // Keep physical actor / interactions exactly at controller
                // coordinates. Only its render child follows a small damped
                // offset; measured render travel drives the visual foot phase.
                var visual=authoredMotion.Track(transform.TransformPoint(rigHome),transform.rotation*rigHomeRotation,dt);
                rig.position=visual.Position;rig.rotation=visual.Rotation;
                poseSpeed=authoredMotion.VisualSpeed;poseWalk=authoredMotion.InputWeight;poseYaw=visual.LocalYaw;
                gait=avatar.AdvanceResidentLocomotion(gait,visual.Distance,visual.Speed);
            }else gait=avatar.AdvanceLocomotion(gait,travelled,new RealmMotion.Gait(speed,walkBlend,false));
            RealmMotion.Activity desired=talking?RealmMotion.Activity.Talk:
                plan.Activity==TownActivity.Rest?RealmMotion.Activity.Rest:
                plan.Activity==TownActivity.Social?RealmMotion.Activity.Talk:
                plan.Activity==TownActivity.Inspect?RealmMotion.Activity.Inspect:
                plan.Activity==TownActivity.Work?WorkGesture():RealmMotion.Activity.Idle;
            if(walking)desired=RealmMotion.Activity.Idle;
            // Fade out old activity before switching so wrist/torso never snap.
            RealmMotion.AdvanceResidentActivity(ref gestureMode,ref gestureBlend,desired,dt);
            avatar.PoseResident(phase,identity,gait,poseWalk,gestureMode,gestureBlend,poseSpeed,poseYaw,avatar.UsesAuthoredHuman?dt:0);

        }
    }
}
