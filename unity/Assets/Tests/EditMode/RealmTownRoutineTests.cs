using NUnit.Framework;
using System.Collections.Generic;
namespace SealUnity.Tests
{
    public sealed class RealmTownRoutineTests
    {
        [Test] public void AllDailyActivitiesAreBoundedAndDeterministic()
        {
            for(int actor=0;actor<24;actor++){
                var id=RealmTownRoutine.StableId("resident/"+actor);
                var seen=new HashSet<TownActivity>();
                for(int minute=0;minute<1440;minute++){
                    var a=RealmTownRoutine.At(minute,id,actor%2==0);
                    var b=RealmTownRoutine.At(minute+1440,id,actor%2==0);
                    Assert.AreEqual(a.Activity,b.Activity);
                    Assert.AreEqual(a.Side,b.Side);
                    Assert.AreEqual(a.Forward,b.Forward);
                    Assert.LessOrEqual(System.Math.Abs(a.Side),1);
                    Assert.LessOrEqual(System.Math.Abs(a.Forward),1);
                    seen.Add(a.Activity);
                }
                Assert.AreEqual(5,seen.Count);
            }
        }
        [Test] public void EconomyClockRestoresIdenticalSchedulesAndContinues()
        {
            var economy=new RealmEconomy();
            economy.Advance(480);
            var restored=RealmEconomy.RestoreState(economy.ExportState());
            Assert.NotNull(restored);
            var id=RealmTownRoutine.StableId("gurt");
            var before=RealmTownRoutine.At(economy.GameMinutes,id,true);
            var after=RealmTownRoutine.At(restored.GameMinutes,id,true);
            Assert.AreEqual(before.Activity,after.Activity);
            restored.Advance(8);
            var next=RealmTownRoutine.At(restored.GameMinutes,id,true);
            Assert.AreNotEqual(before.Activity,next.Activity);
        }
        [Test] public void CapsuleRouteRejectsWallsButIgnoresOwnColliderAndTriggers()
        {
            var a=new UnityEngine.GameObject("Route actor");
            var wall=new UnityEngine.GameObject("Route wall");
            try{
                a.transform.position=new UnityEngine.Vector3(10000,10000,10000);
                var own=a.AddComponent<UnityEngine.CapsuleCollider>();own.center=new UnityEngine.Vector3(0,.9f,0);own.radius=.3f;own.height=1.8f;
                var actor=a.AddComponent<RealmTownActor>();
                wall.transform.position=a.transform.position+new UnityEngine.Vector3(1,.9f,0);
                var obstacle=wall.AddComponent<UnityEngine.BoxCollider>();obstacle.size=new UnityEngine.Vector3(.2f,2,2);
                var clear=typeof(RealmTownActor).GetMethod("Clear",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                Assert.NotNull(clear);
                UnityEngine.Physics.SyncTransforms();
                Assert.IsFalse((bool)clear.Invoke(actor,new object[]{new UnityEngine.Vector3(1.3f,0,0)}));
                obstacle.isTrigger=true;
                UnityEngine.Physics.SyncTransforms();
                Assert.IsTrue((bool)clear.Invoke(actor,new object[]{new UnityEngine.Vector3(1.3f,0,0)}));
            }finally{UnityEngine.Object.DestroyImmediate(wall);UnityEngine.Object.DestroyImmediate(a);}
        }
        [Test] public void ExtremeAndNegativeClocksStayValid()
        {
            var id=RealmTownRoutine.StableId(null);
            Assert.AreEqual(RealmTownRoutine.At(0,id,true).Activity,RealmTownRoutine.At(-1,id,true).Activity);
            Assert.DoesNotThrow(()=>RealmTownRoutine.At(long.MaxValue,id,true));
        }
    }
}
