using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity.Editor
{
    /// Native FBX/material/camera smoke invoked through the existing inventory
    /// validation. Exercises the gameplay update path, not only paper-doll art.
    public static class RealmHeldWeaponSmoke
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,Flags).SetValue(obj,value);
        static void Field(object obj,string name,object value)=>obj.GetType().GetField(name,Flags).SetValue(obj,value);
        static T Get<T>(object obj,string name)=>(T)obj.GetType().GetField(name,Flags).GetValue(obj);
        static void Call(object obj,string name)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,null);
        static void Check(bool good,string message){if(!good)throw new InvalidOperationException("Native held weapon smoke: "+message);}
        static void Models(RealmHeldWeapon h,string key,Transform hand,Transform view)
        {
            Check(h.Key==key&&h.BodyModel&&h.ViewModel&&h.BodyModel.name.EndsWith(key)&&h.ViewModel.name.EndsWith(key),"two genuine "+key+" holders");
            Check(h.BodyModel.transform.parent==hand&&h.ViewModel.transform.parent==view,"correct hand and camera parents");
            Check(hand.childCount==1&&view.childCount==1,"one current weapon, no stale holders");
            Check(h.BodyModel.GetComponentsInChildren<MeshRenderer>(true).Length==1&&h.ViewRenderers.Length>=2,"native weapon mesh and first-person glove");
            foreach(var r in h.ViewRenderers)Check(r&&r.gameObject.layer==0&&r.shadowCastingMode==ShadowCastingMode.Off,"view shadow/layer");
            foreach(var r in h.BodyModel.GetComponentsInChildren<Renderer>(true))Check(r.gameObject.layer==27,"body layer");
        }
        public static void Verify()
        {
            var host=new GameObject("Held weapon smoke host");host.SetActive(false);
            var game=host.AddComponent<DemoBootstrap>();var hud=host.AddComponent<RealmTradeHud>();hud.Game=game;
            var root=new GameObject("Held weapon native fixture");
            try{
                var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(palette,"palette present");
                var p=game.Progress;
                Check(p.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"archer fixture");
                Check(p.GrantMaterials(new Dictionary<string,int>{{"sword",1},{"steel_sword",1},{"staff",1},{"ring",1}}),"grant actual catalog weapons");
                var hero=root.AddComponent<FirstPersonHero>();Set(hero,"Game",game);
                var controller=root.GetComponent<CharacterController>();Set(hero,"Body",controller);
                var full=Geometry.Group("Full rig fixture",root.transform,Vector3.zero).transform;
                var hand=Geometry.Group("Actual held hand",full,Vector3.zero).transform;
                var eye=Geometry.Group("Camera fixture",root.transform,new Vector3(0,1.58f,0));var camera=eye.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=73;camera.nearClipPlane=.055f;
                var view=Geometry.Group("View weapon",eye.transform,new Vector3(.48f,-.57f,.94f)).transform;
                Field(hero,"fullRig",full);Field(hero,"bodyArm",hand);Field(hero,"weapon",view);Field(hero,"palette",palette);
                Set(hero,"Eyes",camera);Set(hero,"Tactical",true);Set(hero,"TouchMode",true);
                // Actual Update reaches SyncHeldWeapon before any modal/input early exit.
                Field(hero,"creationInputBlockUntil",float.MaxValue);
                Set(game,"Hero",hero);
                hud.ShowInventory();Check(hud.Open,"real inventory open");
                Call(hero,"Update");var held=Get<RealmHeldWeapon>(hero,"heldWeapon");Models(held,"bow",hand,view);
                Check(!view.gameObject.activeSelf&&held.BodyModel.GetComponentsInChildren<Renderer>()[0].shadowCastingMode==ShadowCastingMode.On,"tactical default bow");
                var oldBody=held.BodyModel;var oldView=held.ViewModel;int serial=held.BuildSerial;
                Check(p.ApplyItem("sword"),"real inventory apply sword");hud.RefreshInventoryPreview();Call(hero,"Update");
                Models(held,"saber",hand,view);Check(!oldBody&&!oldView&&held.BuildSerial==serial+1,"bow holders destroyed and sword attached");
                Check(p.EquipmentAttack==5&&p.Character.Class==RealmClass.Archer&&RealmCombatReach.AttackRange(p.Character.Class,false)==RealmCombatReach.Bow,"damage and range remain game-domain rules");
                serial=held.BuildSerial;Call(hero,"Update");Check(serial==held.BuildSerial,"stable equipment does not rebuild");
                Set(hero,"Tactical",false);Call(hero,"ApplyHeroVisibility");
                Check(held.BodyModel.GetComponentsInChildren<Renderer>(true)[0].shadowCastingMode==ShadowCastingMode.ShadowsOnly&&(camera.cullingMask&(1<<27))==0,"first-person culling hides body only");
                Check(p.ApplyItem("staff"),"actual inventory apply staff");hud.RefreshInventoryPreview();Call(hero,"Update");
                Models(held,"staff",hand,view);Check(p.EquipmentAttack==4,"staff stats unchanged");
                Check(p.ApplyItem("staff"),"unequip actual staff");Call(hero,"Update");Models(held,"bow",hand,view);
                Check(p.EquippedWeapon==null&&p.EquipmentAttack==0,"class fallback not added to inventory");
                Check(p.ApplyItem("ring"),"attack accessory fits existing slot");Call(hero,"Update");Models(held,"bow",hand,view);
                Check(p.EquipmentAttack==1,"accessory does not become random visual");
                Check(p.ApplyItem("steel_sword"),"apply steel sword");Call(hero,"Update");Models(held,"saber",hand,view);
                var restored=DemoProgress.RestoreState(p.ExportState());Check(restored!=null&&restored.EquippedWeapon=="steel_sword","existing save schema restores equipped weapon");
                Set(game,"Progress",restored);
                // A new rig attachment after save/character change must also replace holders.
                var newHand=Geometry.Group("Replacement rig hand",full,Vector3.zero).transform;Field(hero,"bodyArm",newHand);
                oldBody=held.BodyModel;oldView=held.ViewModel;Call(hero,"Update");Models(held,"saber",newHand,view);
                Check(!oldBody&&!oldView&&hand.childCount==0,"old rig has no held mesh");
                var tank=new DemoProgress();Check(tank.Choose(new RealmCharacter(Kingdom.Underground,RealmClass.Tank,new[]{10,0,0,0})),"tank fixture");
                Check(tank.GrantMaterials(new Dictionary<string,int>{{"sword",1},{"staff",1}}),"tank weapons");Set(game,"Progress",tank);
                Call(hero,"Update");Models(held,"hammer",newHand,view);
                Check(tank.ApplyItem("sword"),"tank equips sword");Call(hero,"Update");Models(held,"saber",newHand,view);
                Check(tank.ApplyItem("staff"),"tank equips staff");Call(hero,"Update");Models(held,"staff",newHand,view);
                Check(tank.ApplyItem("staff"),"tank unequips staff");Call(hero,"Update");Models(held,"hammer",newHand,view);
            }finally{hud.Close();UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(host);}
            Debug.Log("Native held weapon smoke: gameplay update with inventory open, bow/saber/staff/hammer, unchanged attack rules, both camera layers, save/rig replacement and no stale FBX holders.");
        }
    }
}
