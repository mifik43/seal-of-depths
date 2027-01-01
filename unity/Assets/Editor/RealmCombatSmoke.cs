using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmCombatSmoke
    {
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(obj,value);
        static void Check(bool good,string message){if(!good)throw new InvalidOperationException("Native combat smoke: "+message);}
        static void VerifyInk(){
            var meshes=new[]{RealmCombatVisuals.Ribbon(false),RealmCombatVisuals.Ribbon(true),RealmCombatVisuals.SparkBurst(),RealmCombatVisuals.Projectile(false),RealmCombatVisuals.Projectile(true)};
            try{
                Check(Resources.Load<Shader>("Shaders/CombatInk")!=null,"combat ink shader packaged");
                Check(RealmCombatVisuals.Capacity==12,"bounded mobile effect pool");
                foreach(var mesh in meshes){
                    Check(mesh.vertexCount>=60&&mesh.vertexCount<=120&&mesh.triangles.Length<=480,"compact shared effect mesh");
                    bool transparent=false,bright=false;foreach(var col in mesh.colors){transparent|=col.a==0;bright|=col.a>.9f;}
                    Check(transparent&&bright,"soft faded edges and bright centers");
                    foreach(var vertex in mesh.vertices)Check(vertex.sqrMagnitude<4,"world effect mesh cannot enclose camera");
                }
                Check(RealmCombatVisuals.Element(DamageKind.Fire)!=RealmCombatVisuals.Element(DamageKind.Water),"element palette differentiates fire and frost");
                Check(RealmCombatVisuals.SwipeRoll("hammer")!=RealmCombatVisuals.SwipeRoll("saber")&&RealmCombatVisuals.SwipeRoll("staff")!=RealmCombatVisuals.SwipeRoll("saber"),"held weapons vary sweep angles");
                for(int i=3;i<5;i++){
                    float minZ=0,maxZ=float.MinValue;foreach(var vertex in meshes[i].vertices){minZ=Mathf.Min(minZ,vertex.z);maxZ=Mathf.Max(maxZ,vertex.z);}
                    Check(minZ<-.5f&&Mathf.Abs(maxZ)<.00001f,"projectile tail always behind exact tip/impact point");
                }
                Check(RealmCombatVisuals.FlightTime(1,false)<RealmCombatVisuals.FlightTime(9,false),"near projectile arrives sooner");
                VerifyPool();
            }finally{foreach(var mesh in meshes)UnityEngine.Object.DestroyImmediate(mesh);}
        }
        static void VerifyPool(){
            // Null graphics devices may import the shader but cannot support its
            // renderer; still run mesh and domain tests above on such workers.
            var shader=Resources.Load<Shader>("Shaders/CombatInk");
            if(!shader.isSupported){Debug.Log("Native FX pool smoke skipped: shader unsupported on graphics device.");return;}
            var host=new GameObject("Combat FX native pool smoke");
            try{
                var fx=RealmCombatVisuals.For(host.transform);var start=Vector3.up*1.5f;var target=start+Vector3.forward*8;
                fx.Strike(start,start,target,DamageKind.Water,true,true,true,"staff",true);
                var parts=host.GetComponentsInChildren<MeshFilter>(true);
                Check(parts.Length==3&&host.GetComponentsInChildren<Collider>(true).Length==0,"pooled rune, impact, critical halo without colliders");
                MeshFilter projectile=null,impact=null;foreach(var part in parts){if(part.sharedMesh.name=="Elemental rune bolt")projectile=part;if(part.sharedMesh.name=="Crossed impact sparks")impact=part;}
                Check(projectile&&impact,"actual projectile and impact meshes present");
                Check(projectile.sharedMesh.name=="Elemental rune bolt"&&!impact.GetComponent<Renderer>().enabled,"impact waits for projectile");
                float flight=RealmCombatVisuals.FlightTime(8,true);fx.Advance(flight*.5f);
                Check(Vector3.Distance(projectile.transform.position,Vector3.Lerp(start,target,.5f))<.001f&&!impact.GetComponent<Renderer>().enabled,"actual mesh travels halfway before impact");
                fx.Advance(flight*.5f+.001f);
                Check(!projectile.gameObject.activeSelf&&impact.GetComponent<Renderer>().enabled&&Vector3.Distance(impact.transform.position,target)<.001f,"actual impact at same endpoint on arrival");
                fx.Clear();foreach(var part in parts)Check(!part.gameObject.activeSelf,"location clear hides old effects");
                for(int i=0;i<50;i++)fx.Strike(start,start,target,DamageKind.Fire,true,false,true,"bow",true);
                Check(host.GetComponentsInChildren<MeshFilter>(true).Length==RealmCombatVisuals.Capacity,"ranged bursts respect same fixed pool under load");
                fx.Advance(2);foreach(var part in host.GetComponentsInChildren<MeshFilter>(true))Check(!part.gameObject.activeSelf,"all FX expire");
            }finally{UnityEngine.Object.DestroyImmediate(host);}
        }
        public static void Verify(){
            VerifyInk();
            var gameRoot=new GameObject("Combat smoke host");gameRoot.SetActive(false);
            var game=gameRoot.AddComponent<DemoBootstrap>();
            var world=new GameObject("Combat geometry smoke");world.transform.position=new Vector3(7000,2,7000);
            try{
                var heroObj=new GameObject("Smoke hero");heroObj.transform.SetParent(world.transform,false);
                var cc=heroObj.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.33f;cc.center=Vector3.up*.90f;
                var hero=heroObj.AddComponent<FirstPersonHero>();Set(hero,"Body",cc);Set(hero,"Game",game);
                var eye=new GameObject("Smoke eye");eye.transform.SetParent(heroObj.transform,false);eye.transform.localPosition=Vector3.up*1.5f;
                var cam=eye.AddComponent<Camera>();cam.enabled=false;Set(hero,"Eyes",cam);Set(hero,"TouchMode",true);Set(hero,"Tactical",true);
                Set(game,"Hero",hero);Set(game,"Area",DemoArea.Ruins);
                var hud=gameRoot.AddComponent<DemoHud>();hud.Game=game;Set(game,"Hud",hud);
                Check(game.Progress.Choose(new RealmCharacter(Kingdom.Earth,RealmClass.Warrior,new[]{0,0,0,10})),"actual hero fixture");
                var p=Resources.Load<DemoPalette>("Generated/DemoPalette");
                var near=DemoEnemy.Create(game,p,world.transform,new Vector3(0,0,3.05f),false);
                var wolf=DemoEnemy.Create(game,p,world.transform,new Vector3(2.2f,0,0),false,false,null,"wolf");
                var list=(List<DemoEnemy>)typeof(DemoBootstrap).GetField("enemies",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);
                list.Add(near);list.Add(wolf);Physics.SyncTransforms();
                Check(near.CombatDistance(hero.AimOrigin)<RealmCombatReach.Melee,"body radius counts for melee distance");
                Check(wolf.CombatDistance(hero.AimOrigin)<RealmCombatReach.Melee&&wolf.CombatCenter.y<near.CombatCenter.y,"wolf not aimed above its body");
                Check(game.FindEnemy(RealmCombatReach.Melee,true)!=null,"tactical mobile attack finds near enemy");
                Set(hero,"LockedEnemy",wolf);Set(hero,"Tactical",false);
                Check(game.FindEnemy(RealmCombatReach.Melee,true)==wolf,"deliberately selected mobile enemy does not fail camera cone");
                var barrier=GameObject.CreatePrimitive(PrimitiveType.Cube);barrier.transform.SetParent(world.transform,false);barrier.transform.localPosition=new Vector3(1.05f,.85f,0);barrier.transform.localScale=new Vector3(.35f,3,2);
                Physics.SyncTransforms();Check(!game.EnemyVisible(wolf)&&game.FindEnemy(RealmCombatReach.Melee,true)==null,"no attack or redirection through real wall");
                int hp=wolf.Hp;float stamina=hero.Stamina;hero.Attack(false);
                Check(wolf.Hp==hp&&hero.Stamina==stamina&&hero.AttackCooldown==0,"blocked strike consumes no stamina or cooldown");
                UnityEngine.Object.DestroyImmediate(barrier);Physics.SyncTransforms();
                hero.Attack(false);Check(wolf.Hp<hp&&hero.Stamina<stamina&&hero.AttackCooldown>0,"real mobile attack entry point applies damage");
                wolf.transform.localPosition=new Vector3(4,0,7);Physics.SyncTransforms();
                Check(game.FindEnemy(RealmCombatReach.Melee,true)==null&&game.FindEnemy(RealmCombatReach.Acquire,true)==wolf,"out of range selected target is an approach target, not a hit");
                // Exercise the same public touch attack for a real ranged and
                // magical hit. The visuals must never deduct extra resources.
                near.transform.localPosition=new Vector3(20,0,20);wolf.transform.localPosition=new Vector3(-20,0,20);
                var rangedTarget=DemoEnemy.Create(game,p,world.transform,new Vector3(0,0,6),true);list.Add(rangedTarget);
                Set(hero,"LockedEnemy",rangedTarget);Set(hero,"Tactical",true);Physics.SyncTransforms();
                foreach(var cls in new[]{RealmClass.Warrior,RealmClass.Archer,RealmClass.Tank,RealmClass.Duelist}){
                    var physical=new DemoProgress();Check(physical.Choose(new RealmCharacter(Kingdom.Earth,cls,new[]{0,0,0,RealmRules.Bonus(Kingdom.Earth,cls)})),"physical hero fixture");Set(game,"Progress",physical);
                    typeof(FirstPersonHero).GetField("attackCooldown",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(hero,0f);
                    int enemyHp=rangedTarget.Hp,beforeMana=physical.Mana,beforeHeroHp=physical.Hp;float beforeStamina=hero.Stamina;
                    var beforeApproach=typeof(FirstPersonHero).GetField("approachTarget",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hero);
                    hero.Attack(true);game.Attack(true,rangedTarget);hud.Dispatch(HudAction.Magic);
                    Check(rangedTarget.Hp==enemyHp&&physical.Mana==beforeMana&&physical.Hp==beforeHeroHp&&hero.Stamina==beforeStamina&&hero.AttackCooldown==0&&beforeApproach==typeof(FirstPersonHero).GetField("approachTarget",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hero),"physical class cannot cast through any attack entry or start approach");
                }
                foreach(var cls in new[]{RealmClass.Archer,RealmClass.Mage}){
                    var progress=new DemoProgress();Check(progress.Choose(new RealmCharacter(Kingdom.Earth,cls,new[]{0,0,0,RealmRules.Bonus(Kingdom.Earth,cls)})),"ranged hero fixture");Set(game,"Progress",progress);
                    typeof(FirstPersonHero).GetField("attackCooldown",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(hero,0f);
                    rangedTarget.RestoreHealth(rangedTarget.MaxHp);int beforeHp=rangedTarget.Hp,beforeMana=progress.Mana;float beforeStamina=hero.Stamina;
                    bool magic=cls==RealmClass.Mage;hero.Attack(magic);
                    Check(rangedTarget.Hp<beforeHp&&hero.AttackCooldown>0,"actual ranged touch attack damages distant enemy");
                    Check(magic?progress.Mana==beforeMana-12&&Mathf.Abs(hero.Stamina-beforeStamina)<.001f:progress.Mana==beforeMana&&Mathf.Abs(hero.Stamina-(beforeStamina-10))<.001f,"actual attack resource rules unchanged");
                }
                Set(game,"Area",DemoArea.Town);Check(game.FindEnemy(RealmCombatReach.Acquire,true)==null,"safe town rejects combat");
            }finally{UnityEngine.Object.DestroyImmediate(world);UnityEngine.Object.DestroyImmediate(gameRoot);}
            Debug.Log("Native mobile combat smoke: real humanoid and wolf capsules, selected target bypass only on touch, wall physically denies hit, actual damage and no-cost block, approach and town safety.");
        }
    }
}
