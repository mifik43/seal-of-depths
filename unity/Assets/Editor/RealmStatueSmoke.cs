using UnityEngine;
using System;
using System.Linq;
using System.Reflection;
namespace SealUnity.Editor
{
    public static class RealmStatueSmoke
    {
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(obj,value);
        static void Check(bool good,string message){if(!good)throw new InvalidOperationException("Native statue smoke: "+message);}
        static float HorizontalGap(Bounds bounds,Vector3 point){
            float dx=Mathf.Max(0,Mathf.Max(bounds.min.x-point.x,point.x-bounds.max.x));
            float dz=Mathf.Max(0,Mathf.Max(bounds.min.z-point.z,point.z-bounds.max.z));
            return Mathf.Sqrt(dx*dx+dz*dz);
        }
        static bool HorizontalOverlap(Bounds bounds,float minX,float maxX,float minZ,float maxZ)
            =>bounds.min.x<maxX&&bounds.max.x>minX&&bounds.min.z<maxZ&&bounds.max.z>minZ;
        // Match the production teleport's CharacterController placement;
        // never rely on a stale enabled controller's internal physics pose.
        static void PlaceHero(FirstPersonHero hero,Vector3 position){
            hero.Body.enabled=false;hero.transform.position=position;hero.Body.enabled=true;Physics.SyncTransforms();
        }
        // Sampling only the named ground MeshCollider prevents a ray from
        // treating a roof, pedestal, portal trigger or bridge deck as ground.
        static bool GroundAt(MeshCollider ground,Vector3 at,out RaycastHit hit){
            float top=ground.bounds.max.y+3;
            return ground.Raycast(new Ray(new Vector3(at.x,top,at.z),Vector3.down),out hit,top-ground.bounds.min.y+3)&&hit.normal.y>.65f;
        }
        static string HitNames(Vector3 from,Vector3 to,Transform hero,QueryTriggerInteraction triggers){
            var delta=to-from;
            return string.Join(", ",Physics.RaycastAll(from,delta.normalized,delta.magnitude,~0,triggers)
                .Where(h=>h.collider.transform!=hero&&!h.collider.transform.IsChildOf(hero)).OrderBy(h=>h.distance).Take(4)
                .Select(h=>h.collider.name+"@"+h.distance.ToString("0.00")+(h.collider.isTrigger?"(trigger)":"(solid)")));
        }
        // Bounded, deterministic ring search around each original physical
        // sculpture. Every candidate must be truly floor-supported, free of
        // solid colliders, in the unchanged first-person and use ranges, and
        // independently visible/selectable in both cameras. Never bypass LOS.
        static bool FindApproach(DemoBootstrap game,FirstPersonHero hero,Camera cam,DemoInteractable item,BoxCollider box,MeshCollider ground,MethodInfo update,out Vector3 approach,out Vector3 feet,out string detail){
            approach=Vector3.back;feet=Vector3.zero;int tried=0,noGround=0,bodyBlocked=0,outsideRange=0,insideTrigger=0,sightBlocked=0,wrongRay=0,wrongTactical=0;
            string bodyExample="none",sightExample="none",rayExample="none",tacticalExample="none";
            foreach(float radius in new[]{2f,2.5f,3f,1.5f})for(int i=0;i<16;i++){
                tried++;var dir=Quaternion.AngleAxis(i*22.5f,Vector3.up)*Vector3.back;
                var candidate=item.transform.position+dir*radius;
                if(!GroundAt(ground,candidate,out var floor)){noGround++;continue;}
                PlaceHero(hero,floor.point+Vector3.up*.12f);
                var stand=hero.transform.position;var origin=hero.AimOrigin;var target=item.InteractionPoint;
                Check(Vector3.Distance(origin,cam.transform.position)<.01f,"fixture eye follows physically placed hero aim origin");
                // Use the fixture's real controller dimensions, not a smaller
                // approximation. Its feet are already above sampled ground.
                float bodyRadius=hero.Body.radius,halfLine=Mathf.Max(0,hero.Body.height*.5f-bodyRadius);
                var bodyCenter=hero.transform.TransformPoint(hero.Body.center);
                var blockers=Physics.OverlapCapsule(bodyCenter-Vector3.up*halfLine,bodyCenter+Vector3.up*halfLine,bodyRadius,~0,QueryTriggerInteraction.Ignore)
                    .Where(c=>c.transform!=hero.transform&&!c.transform.IsChildOf(hero.transform)).ToArray();
                if(blockers.Length!=0){bodyBlocked++;if(bodyExample=="none")bodyExample=string.Join(", ",blockers.Take(4).Select(c=>c.name));continue;}
                if(box.bounds.Contains(origin)){insideTrigger++;continue;}
                // The original first-person ray is 3.15 m; direct-use range
                // remains 4.4 m to the pivot. Check both without expanding either.
                if(Vector3.Distance(origin,target)>3.15f||Vector3.Distance(origin,item.transform.position)>4.4f){outsideRange++;continue;}
                if(!game.ClearSight(origin,target,hero.transform,item.transform)){
                    sightBlocked++;if(sightExample=="none")sightExample=HitNames(origin,target,hero.transform,QueryTriggerInteraction.Ignore);continue;
                }
                cam.transform.rotation=Quaternion.LookRotation(target-cam.transform.position);Physics.SyncTransforms();
                Set(hero,"Tactical",false);update.Invoke(hero,null);
                if(hero.Target!=item){wrongRay++;if(rayExample=="none")rayExample=(hero.Target?hero.Target.caption:"none")+"; hits="+HitNames(cam.transform.position,cam.transform.position+cam.transform.forward*3.15f,hero.transform,QueryTriggerInteraction.Collide);continue;}
                Set(hero,"Tactical",true);update.Invoke(hero,null);
                if(hero.Target!=item){wrongTactical++;if(tacticalExample=="none")tacticalExample=hero.Target?hero.Target.caption:"none";continue;}
                approach=dir;feet=stand;detail="radius="+radius+" · groundY="+floor.point.y.ToString("0.00")+" · tried="+tried+"; prior rejected body="+bodyBlocked+", sight="+sightBlocked+", ray="+wrongRay+", tactical="+wrongTactical;
                Set(hero,"Tactical",false);update.Invoke(hero,null);return hero.Target==item;
            }
            detail="tried="+tried+" no ground="+noGround+" body="+bodyBlocked+" range="+outsideRange+" inside trigger="+insideTrigger+" sight="+sightBlocked+" ray="+wrongRay+" tactical="+wrongTactical+"; body example="+bodyExample+"; sight hits="+sightExample+"; ray example="+rayExample+"; tactical example="+tacticalExample;
            return false;
        }
        public static void Verify()
        {
            var gameRoot=new GameObject("Statue smoke host");gameRoot.SetActive(false);
            var game=gameRoot.AddComponent<DemoBootstrap>();var sceneRoot=new GameObject("Native statue world");sceneRoot.transform.position=new Vector3(7000,2,7000);
            try{
                var world=new DemoWorld(Resources.Load<DemoPalette>("Generated/DemoPalette"));world.Build(sceneRoot.transform);Set(game,"SceneWorld",world);
                var town=world.Town.GetComponentsInChildren<DemoInteractable>(true).Where(x=>x.action==DemoInteraction.Statue).ToArray();
                var ruins=world.Ruins.GetComponentsInChildren<DemoInteractable>(true).Where(x=>x.action==DemoInteraction.Statue).ToArray();
                Check(town.Length==2&&ruins.Length==1,"exact three original sculptures");
                var heroObj=new GameObject("Statue smoke hero");heroObj.transform.SetParent(sceneRoot.transform,false);
                var cc=heroObj.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.33f;cc.center=Vector3.up*.90f;
                var hero=heroObj.AddComponent<FirstPersonHero>();Set(hero,"Body",cc);Set(hero,"Game",game);Set(game,"Hero",hero);
                var eye=new GameObject("Statue smoke eye");eye.transform.SetParent(heroObj.transform,false);eye.transform.localPosition=Vector3.up*1.50f;
                var cam=eye.AddComponent<Camera>();cam.enabled=false;Set(hero,"Eyes",cam);
                var hud=gameRoot.AddComponent<DemoHud>();hud.Game=game;Set(game,"Hud",hud);
                Check(game.Progress.Choose(new RealmCharacter(Kingdom.Earth,RealmClass.Warrior,new[]{0,0,0,10}))&&game.Progress.Accept(),"synthetic existing quest");
                game.Progress.Hurt(20);game.Progress.SpendMana(5);
                string state=JsonUtility.ToJson(game.Progress.ExportState());
                var journal=(RealmDialogueJournal)typeof(DemoHud).GetField("journal",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hud);
                var update=typeof(FirstPersonHero).GetMethod("UpdateTarget",BindingFlags.Instance|BindingFlags.NonPublic);
                foreach(var item in town.Concat(ruins)){
                    bool crypt=item.statueKind==RealmStatueKind.MoonstoneKeeper;world.Town.SetActive(!crypt);world.Ruins.SetActive(crypt);Set(game,"Area",crypt?DemoArea.Ruins:DemoArea.Town);Physics.SyncTransforms();
                    var box=item.GetComponent<BoxCollider>();Check(box&&box.isTrigger&&item.GetComponentsInChildren<Collider>(true).All(x=>x.isTrigger),"only a fitted non-solid trigger");
                    Check(item.GetComponentsInChildren<Renderer>(true).Length>0&&box.size.y>2&&box.size.y<3,"existing 3D scan remains");
                    Check(box.size.x>1.8f&&box.size.x<2.65f&&box.size.z>1.8f&&box.size.z<2.65f,"normalized fitted scan footprint remains physical: "+item.statueKind);
                    foreach(var r in item.GetComponentsInChildren<Renderer>())Check(box.bounds.Contains(r.bounds.min)&&box.bounds.Contains(r.bounds.max),"trigger fits actual scan bounds");
                    Check(DemoHud.InteractionTitle(item.action,item.caption,null)=="Прочитать надпись","readable real HUD action");
                    Check(Vector3.Distance(item.InteractionPoint,box.bounds.center)<.01f,"shared read point is actual fitted trigger centre: "+item.statueKind);
                    var ground=(crypt?world.Ruins:world.Town).GetComponentsInChildren<MeshCollider>(true).Single(c=>c.name==(crypt?"Stone floor":"Photographic ground"));
                    Check(ground&&!ground.isTrigger&&ground.enabled,"named physical floor remains active: "+item.statueKind);
                    Check(GroundAt(ground,item.transform.position,out var sculptureGround)&&Mathf.Abs(sculptureGround.point.y-item.transform.position.y)<.12f,"original sculpture is grounded on actual mesh: "+item.statueKind);
                    if(!crypt){
                        var pillars=item.transform.parent.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name=="Arch pillar"&&!c.isTrigger).ToArray();
                        Check(pillars.Length==2&&pillars.All(c=>!c.bounds.Intersects(box.bounds)),"fitted harbor sculpture no longer overlaps actual solid arch pillar: "+item.statueKind);
                        var nearPillar=pillars.OrderBy(c=>Mathf.Abs(c.bounds.center.x-box.bounds.center.x)).First();
                        float clearance=box.bounds.center.x>nearPillar.bounds.center.x?box.bounds.min.x-nearPillar.bounds.max.x:nearPillar.bounds.min.x-box.bounds.max.x;
                        Check(clearance>.10f,"actual fitted trigger has positive pillar clearance: "+item.statueKind);
                        Debug.Log("Native harbor statue fitted size="+box.bounds.size+" · prior clearance="+(clearance-.45f).ToString("0.000")+"m · new clearance="+clearance.ToString("0.000")+"m");
                        // CI identified the seeded solid Weathered boulder as
                        // the real blocker. Check every rotated native collider
                        // (not just one chosen ray) and the whole approach ring.
                        var boulders=world.Town.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name=="Weathered boulder"&&!c.isTrigger).ToArray();
                        Check(boulders.Length==13&&boulders.All(c=>c.enabled&&c.gameObject.activeInHierarchy),"all thirteen authored perimeter rocks remain solid and active");
                        Check(boulders.All(c=>!c.bounds.Intersects(box.bounds)),"no real boulder intersects the fitted harbor sculpture: "+item.statueKind);
                        float rockGap=boulders.Min(c=>HorizontalGap(c.bounds,item.transform.position));
                        Check(rockGap>3f+hero.Body.radius,"all real boulder bounds clear the complete statue approach ring: "+item.statueKind+" · nearest="+rockGap.ToString("0.00")+"m");
                        var gate=world.Town.transform.TransformPoint(new Vector3(0,0,22));
                        Check(boulders.All(c=>!HorizontalOverlap(c.bounds,gate.x-2.5f,gate.x+2.5f,gate.z-34.5f,gate.z+3.6f)),"real boulders clear passage from town spawn through ruin gate");
                        var corner=world.Town.transform.TransformPoint(new Vector3(27,0,24));
                        var relocated=boulders.Single(c=>Mathf.Abs(c.transform.position.x-corner.x)<.01f&&Mathf.Abs(c.transform.position.z-corner.z)<.01f);
                        Check(relocated.bounds.size.x>1f&&relocated.bounds.size.z>1f,"relocated original boulder retained real physical footprint");
                        Check(boulders.Where(c=>c!=relocated).All(c=>!c.bounds.Intersects(relocated.bounds)),"relocated boulder does not overlap another perimeter rock");
                        var townOrigin=world.Town.transform.position;
                        Check(relocated.bounds.min.x>townOrigin.x-34.65f&&relocated.bounds.max.x<townOrigin.x+34.65f&&relocated.bounds.min.z>townOrigin.z-30.65f&&relocated.bounds.max.z<townOrigin.z+30.65f,"relocated boulder stays inside physical town boundary");
                        Debug.Log("Native harbor boulder clearance: "+item.statueKind+" · nearest="+rockGap.ToString("0.00")+"m · relocated rotated size="+relocated.bounds.size);
                    }else{
                        var masonry=world.Ruins.GetComponentsInChildren<BoxCollider>(true).Where(c=>!c.isTrigger&&(c.name=="Long masonry wall"||c.name=="End wall"||c.name=="Plinth")).ToArray();
                        Check(masonry.Length==10&&masonry.All(c=>!c.bounds.Intersects(box.bounds)),"original crypt sculpture has no real wall/plinth overlap");
                        Debug.Log("Native crypt statue fitted size="+box.bounds.size+" · unchanged physical location clear of walls and plinths");
                    }
                    bool reachable=FindApproach(game,hero,cam,item,box,ground,update,out var approach,out var readPosition,out var diagnostics);
                    Check(reachable,"real accessible first-person and tactical reading approach exists: "+item.statueKind+" · "+diagnostics);
                    Debug.Log("Native statue approach: "+item.statueKind+" · "+approach+" · "+diagnostics+" · old lower ray clear="+game.ClearSight(hero.AimOrigin,item.transform.position+Vector3.up*.8f,hero.transform,item.transform));
                    Check(!game.CreationOpen&&game.Progress.Accepted&&game.Hud==hud&&item.gameObject.activeInHierarchy&&item.transform.IsChildOf((crypt?world.Ruins:world.Town).transform),"real active quest, HUD and area fixture: "+item.statueKind);
                    Check(Vector3.Distance(hero.AimOrigin,item.transform.position)<=4.4f,"independent use range is satisfied: "+item.statueKind);
                    Set(hero,"Tactical",false);update.Invoke(hero,null);Check(hero.Target==item,"first-person ray selects statue: "+item.statueKind);
                    Check(game.ClearSight(hero.AimOrigin,item.InteractionPoint,hero.transform,item.transform),"selected statue centre has unblocked real sight: "+item.statueKind);
                    hud.Dispatch(HudAction.Use);string expected=RealmStatueLore.Read(item.statueKind,game.Area,true,false,false,false);
                    Check(game.Message==expected,"actual context button reads inscription: "+item.statueKind+" · expected "+expected+" · actual "+game.Message);
                    Check(journal.Dialogue.Contains(expected),"actual context button logs exact inscription: "+item.statueKind);
                    // Reproduce the distinct low-ray defect: a small obstacle
                    // at the old 0.8 m aim point may obscure the pedestal while
                    // the visible centre remains readable. A full-height wall
                    // below must still block the independently checked use.
                    var oldPoint=item.transform.position+Vector3.up*.8f;
                    var from=hero.AimOrigin;var oldMid=Vector3.Lerp(from,oldPoint,.70f);var newMid=Vector3.Lerp(from,item.InteractionPoint,.70f);
                    var low=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    try{
                        low.transform.position=oldMid;low.transform.rotation=Quaternion.LookRotation(-approach);low.transform.localScale=new Vector3(.38f,Mathf.Max(.035f,Mathf.Abs(newMid.y-oldMid.y)*.45f),.055f);Physics.SyncTransforms();
                        Check(!game.ClearSight(from,oldPoint,hero.transform,item.transform),"old hardcoded lower ray is genuinely blocked: "+item.statueKind);
                        Check(game.ClearSight(from,item.InteractionPoint,hero.transform,item.transform),"actual readable centre remains visible above low obstacle: "+item.statueKind);
                        Set(hero,"Tactical",false);update.Invoke(hero,null);Check(hero.Target==item,"first-person still selects visible sculpture above low obstacle");
                        game.SetMessage("visible statue sentinel");hud.Dispatch(HudAction.Use);Check(game.Message==expected,"context still reads visible inscription above lower obstacle");
                        Set(hero,"Tactical",true);update.Invoke(hero,null);Check(hero.Target==item,"tactical selection uses the same visible centre above obstacle");
                    }finally{UnityEngine.Object.DestroyImmediate(low);Physics.SyncTransforms();}
                    Set(hero,"Tactical",true);update.Invoke(hero,null);Check(hero.Target==item,"tactical proximity selects statue");
                    for(int i=0;i<5;i++)hud.Dispatch(HudAction.Use);
                    Check(JsonUtility.ToJson(game.Progress.ExportState())==state,"repeated statue use never grants XP, gold, healing, items or quest completion");
                    game.SetMessage("range sentinel");PlaceHero(hero,readPosition+approach*10);game.Interact(item);Check(game.Message=="range sentinel","out-of-range use rejected");
                    PlaceHero(hero,readPosition);Set(game,"Area",crypt?DemoArea.Town:DemoArea.Ruins);game.Interact(item);Check(game.Message=="range sentinel","cross-area use rejected");
                    Set(game,"Area",crypt?DemoArea.Ruins:DemoArea.Town);var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=Vector3.Lerp(hero.AimOrigin,item.InteractionPoint,.5f);wall.transform.rotation=Quaternion.LookRotation(-approach);wall.transform.localScale=new Vector3(2,3,.2f);Physics.SyncTransforms();
                    Check(!game.ClearSight(hero.AimOrigin,item.InteractionPoint,hero.transform,item.transform),"actual full-height wall occludes shared read centre");game.Interact(item);Check(game.Message=="range sentinel","wall blocks direct read");UnityEngine.Object.DestroyImmediate(wall);Physics.SyncTransforms();
                }
                Check(journal.Dialogue.Count==3,"distinct inscriptions retained once each");
                Debug.Log("Native statue smoke: three real scans, first-person and tactical target acquisition, HUD use, journal, range/area/wall and immutable progress.");
            }finally{UnityEngine.Object.DestroyImmediate(sceneRoot);UnityEngine.Object.DestroyImmediate(gameRoot);}
        }
    }
}
