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
            var meshes=new[]{RealmCombatVisuals.Ribbon(false),RealmCombatVisuals.Ribbon(true),RealmCombatVisuals.SparkBurst()};
            try{
                Check(Resources.Load<Shader>("Shaders/CombatInk")!=null,"combat ink shader packaged");
                Check(RealmCombatVisuals.Capacity==12,"bounded mobile effect pool");
                foreach(var mesh in meshes){
                    Check(mesh.vertexCount>60&&mesh.vertexCount<=120&&mesh.triangles.Length<=480,"compact shared effect mesh");
                    bool transparent=false,bright=false;foreach(var col in mesh.colors){transparent|=col.a==0;bright|=col.a>.9f;}
                    Check(transparent&&bright,"soft faded edges and bright centers");
                    foreach(var vertex in mesh.vertices)Check(vertex.sqrMagnitude<4,"world effect mesh cannot enclose camera");
                }
                Check(RealmCombatVisuals.Element(DamageKind.Fire)!=RealmCombatVisuals.Element(DamageKind.Water),"element palette differentiates fire and frost");
            }finally{foreach(var mesh in meshes)UnityEngine.Object.DestroyImmediate(mesh);}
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
                Set(game,"Area",DemoArea.Town);Check(game.FindEnemy(RealmCombatReach.Acquire,true)==null,"safe town rejects combat");
            }finally{UnityEngine.Object.DestroyImmediate(world);UnityEngine.Object.DestroyImmediate(gameRoot);}
            Debug.Log("Native mobile combat smoke: real humanoid and wolf capsules, selected target bypass only on touch, wall physically denies hit, actual damage and no-cost block, approach and town safety.");
        }
    }
}
