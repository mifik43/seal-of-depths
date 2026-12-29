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
                    foreach(var r in item.GetComponentsInChildren<Renderer>())Check(box.bounds.Contains(r.bounds.min)&&box.bounds.Contains(r.bounds.max),"trigger fits actual scan bounds");
                    Check(DemoHud.InteractionTitle(item.action,item.caption,null)=="Прочитать надпись","readable real HUD action");
                    Check(Vector3.Distance(item.InteractionPoint,box.bounds.center)<.01f,"shared read point is actual fitted trigger centre: "+item.statueKind);
                    // The fixture must stand on a real accessible side, not
                    // inside another solid object or behind a portal wall.
                    // Prefer the previous back approach but test real geometry
                    // if architecture occupies it; never skip any sculpture.
                    Vector3 approach=Vector3.back,readPosition=Vector3.zero;bool reachable=false;
                    Set(hero,"Tactical",false);
                    foreach(var dir in new[]{Vector3.back,Vector3.forward,Vector3.left,Vector3.right}){
                        heroObj.transform.position=item.transform.position+dir*2+Vector3.up*.12f;
                        cam.transform.rotation=Quaternion.LookRotation(item.InteractionPoint-cam.transform.position);Physics.SyncTransforms();
                        var feet=heroObj.transform.position;
                        bool bodyClear=Physics.OverlapCapsule(feet+Vector3.up*.38f,feet+Vector3.up*1.38f,.30f,~0,QueryTriggerInteraction.Ignore).All(c=>c.transform==heroObj.transform||c.transform.IsChildOf(heroObj.transform));
                        if(!bodyClear||!game.ClearSight(hero.AimOrigin,item.InteractionPoint,hero.transform,item.transform))continue;
                        update.Invoke(hero,null);if(hero.Target!=item)continue;
                        approach=dir;readPosition=feet;reachable=true;break;
                    }
                    Check(reachable,"real accessible first-person reading approach exists: "+item.statueKind);
                    Debug.Log("Native statue approach: "+item.statueKind+" · "+approach+" · old lower ray clear="+game.ClearSight(hero.AimOrigin,item.transform.position+Vector3.up*.8f,hero.transform,item.transform));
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
                    game.SetMessage("range sentinel");heroObj.transform.position=readPosition+approach*10;game.Interact(item);Check(game.Message=="range sentinel","out-of-range use rejected");
                    heroObj.transform.position=readPosition;Physics.SyncTransforms();Set(game,"Area",crypt?DemoArea.Town:DemoArea.Ruins);game.Interact(item);Check(game.Message=="range sentinel","cross-area use rejected");
                    Set(game,"Area",crypt?DemoArea.Ruins:DemoArea.Town);var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=item.transform.position+approach+Vector3.up;wall.transform.rotation=Quaternion.LookRotation(-approach);wall.transform.localScale=new Vector3(2,3,.2f);Physics.SyncTransforms();
                    Check(!game.ClearSight(hero.AimOrigin,item.InteractionPoint,hero.transform,item.transform),"actual full-height wall occludes shared read centre");game.Interact(item);Check(game.Message=="range sentinel","wall blocks direct read");UnityEngine.Object.DestroyImmediate(wall);Physics.SyncTransforms();
                }
                Check(journal.Dialogue.Count==3,"distinct inscriptions retained once each");
                Debug.Log("Native statue smoke: three real scans, first-person and tactical target acquisition, HUD use, journal, range/area/wall and immutable progress.");
            }finally{UnityEngine.Object.DestroyImmediate(sceneRoot);UnityEngine.Object.DestroyImmediate(gameRoot);}
        }
    }
}
