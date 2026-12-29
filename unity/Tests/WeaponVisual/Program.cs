using System;
using System.Collections.Generic;
using SealUnity;
using UnityEngine;
using UnityEngine.Rendering;

static class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static DemoProgress New(RealmClass cls){
        var p=new DemoProgress();var realm=Kingdom.Sky;int bonus=RealmRules.Bonus(realm,cls);
        Check(p.Choose(new RealmCharacter(realm,cls,new[]{bonus,0,0,0})),"character");
        Check(p.GrantMaterials(new Dictionary<string,int>{{"sword",1},{"steel_sword",1},{"staff",1},{"ring",1},{"pearl_ring",1}}),"catalog gear");
        return p;
    }
    static void Visual(RealmHeldWeapon held,string key,Transform hand,Transform view)
    {
        Check(held.Key==key&&held.BodyModel.name.EndsWith(key)&&held.ViewModel.name.EndsWith(key),"both held models");
        Check(held.BodyModel.transform.parent==hand&&held.ViewModel.transform.parent==view,"mounts");
        Check(held.ViewRenderers.Length==2,"native shape + glove stub");
        foreach(var r in held.ViewRenderers)Check(r&&r.gameObject.layer==0&&r.shadowCastingMode==ShadowCastingMode.Off&&!r.receiveShadows,"view visibility");
        UnityEngine.Object.EndFrame();
        Check(hand.childCount==1&&view.childCount==1,"one active model after deferred destruction");
    }
    static void Main()
    {
        foreach(RealmClass cls in Enum.GetValues(typeof(RealmClass))){
            var p=New(cls);var holder=new RealmHeldWeapon();var pal=new DemoPalette();
            var hand=new GameObject("hand").transform;var view=new GameObject("view").transform;
            string starter=RealmWeaponLook.Key(cls,null);
            Check(holder.Sync(hand,view,pal,cls,p.EquippedWeapon),"starter sync");
            Visual(holder,starter,hand,view);
            Check(!holder.Sync(hand,view,pal,cls,p.EquippedWeapon),"unchanged no rebuild");
            float reach=RealmCombatReach.AttackRange(cls,false);
            var priorBody=holder.BodyModel;var priorView=holder.ViewModel;int serial=holder.BuildSerial;
            Check(p.ApplyItem("sword"),"equip sword");
            bool changed=holder.Sync(hand,view,pal,cls,p.EquippedWeapon);
            Check(changed==(starter!="saber"),"different shape rebuild only");
            if(changed)Check(!priorBody.activeSelf&&!priorView.activeSelf&&holder.BuildSerial==serial+1,"old holders invisible before frame ends");
            Visual(holder,"saber",hand,view);
            Check(p.EquipmentAttack==5&&p.Character.Class==cls&&RealmCombatReach.AttackRange(p.Character.Class,false)==reach,"balance and class unchanged");
            Check(RealmWeaponLook.PoseClass(cls,p.EquippedWeapon)==(cls==RealmClass.Duelist?RealmClass.Duelist:RealmClass.Warrior),"sword animation");
            Check(p.ApplyItem("steel_sword"),"steel sword");
            Check(!holder.Sync(hand,view,pal,cls,p.EquippedWeapon)&&p.EquipmentAttack==10,"same authored blade, actual stats");
            Check(p.ApplyItem("staff"),"staff equipped");holder.Sync(hand,view,pal,cls,p.EquippedWeapon);Visual(holder,"staff",hand,view);
            Check(p.EquipmentAttack==4,"actual staff stats");
            Check(p.ApplyItem("staff")&&p.EquippedWeapon==null,"remove staff");holder.Sync(hand,view,pal,cls,p.EquippedWeapon);Visual(holder,starter,hand,view);
            Check(p.ApplyItem("ring"),"ring equipped");Check(!holder.Sync(hand,view,pal,cls,p.EquippedWeapon)&&p.EquipmentAttack==1,"ring preserves class weapon model");
            Check(p.ApplyItem("pearl_ring"),"pearl ring");Check(!holder.Sync(hand,view,pal,cls,p.EquippedWeapon)&&p.EquipmentAttack==2,"pearl ring preserves model");
            Check(p.ApplyItem("sword"),"sword again");holder.Sync(hand,view,pal,cls,p.EquippedWeapon);
            var restored=DemoProgress.RestoreState(p.ExportState());Check(restored!=null&&restored.EquippedWeapon=="sword"&&restored.EquipmentAttack==5,"old save equipment persists");
            var newHand=new GameObject("new hand").transform;priorBody=holder.BodyModel;priorView=holder.ViewModel;
            Check(holder.Sync(newHand,view,pal,cls,restored.EquippedWeapon),"restored rig parent");
            Check(!priorBody.activeSelf&&!priorView.activeSelf,"old rig invisible");Visual(holder,"saber",newHand,view);Check(hand.childCount==0,"old rig cleared");
            holder.Clear();UnityEngine.Object.EndFrame();Check(newHand.childCount==0&&view.childCount==0&&holder.ViewRenderers.Length==0,"both models disposed");
            Check(RealmWeaponLook.Key(cls,"bow")=="bow"&&RealmWeaponLook.Key(cls,"mace")=="hammer","explicit shapes future-ready without catalog changes");
        }
        Console.WriteLine("Held weapon domain + lifecycle: "+checks+" checks passed");
    }
}
