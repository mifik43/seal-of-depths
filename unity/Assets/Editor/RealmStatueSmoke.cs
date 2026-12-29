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
                    bool crypt=item.statueKind==RealmStatueKind.MoonstoneKeeper;world.Town.SetActive(!crypt);world.Ruins.SetActive(crypt);Set(game,"Area",crypt?DemoArea.Ruins:DemoArea.Town);
                    var box=item.GetComponent<BoxCollider>();Check(box&&box.isTrigger&&item.GetComponentsInChildren<Collider>(true).All(x=>x.isTrigger),"only a fitted non-solid trigger");
                    Check(item.GetComponentsInChildren<Renderer>(true).Length>0&&box.size.y>2&&box.size.y<3,"existing 3D scan remains");
                    foreach(var r in item.GetComponentsInChildren<Renderer>())Check(box.bounds.Contains(r.bounds.min)&&box.bounds.Contains(r.bounds.max),"trigger fits actual scan bounds");
                    Check(DemoHud.InteractionTitle(item.action,item.caption,null)=="Прочитать надпись","readable real HUD action");
                    heroObj.transform.position=item.transform.position+Vector3.back*2;cam.transform.rotation=Quaternion.LookRotation(box.bounds.center-cam.transform.position);Physics.SyncTransforms();
                    Set(hero,"Tactical",false);update.Invoke(hero,null);Check(hero.Target==item,"first-person ray selects statue");
                    hud.Dispatch(HudAction.Use);string expected=RealmStatueLore.Read(item.statueKind,game.Area,true,false,false,false);
                    Check(game.Message==expected&&journal.Dialogue.Contains(expected),"actual context button reads and logs inscription");
                    Set(hero,"Tactical",true);update.Invoke(hero,null);Check(hero.Target==item,"tactical proximity selects statue");
                    for(int i=0;i<5;i++)hud.Dispatch(HudAction.Use);
                    Check(JsonUtility.ToJson(game.Progress.ExportState())==state,"repeated statue use never grants XP, gold, healing, items or quest completion");
                    game.SetMessage("range sentinel");heroObj.transform.position+=Vector3.back*10;game.Interact(item);Check(game.Message=="range sentinel","out-of-range use rejected");
                    heroObj.transform.position=item.transform.position+Vector3.back*2;Set(game,"Area",crypt?DemoArea.Town:DemoArea.Ruins);game.Interact(item);Check(game.Message=="range sentinel","cross-area use rejected");
                    Set(game,"Area",crypt?DemoArea.Ruins:DemoArea.Town);var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=item.transform.position+Vector3.back*1+Vector3.up;wall.transform.localScale=new Vector3(2,3,.2f);Physics.SyncTransforms();
                    game.Interact(item);Check(game.Message=="range sentinel","wall blocks direct read");UnityEngine.Object.DestroyImmediate(wall);
                }
                Check(journal.Dialogue.Count==3,"distinct inscriptions retained once each");
                Debug.Log("Native statue smoke: three real scans, first-person and tactical target acquisition, HUD use, journal, range/area/wall and immutable progress.");
            }finally{UnityEngine.Object.DestroyImmediate(sceneRoot);UnityEngine.Object.DestroyImmediate(gameRoot);}
        }
    }
}
