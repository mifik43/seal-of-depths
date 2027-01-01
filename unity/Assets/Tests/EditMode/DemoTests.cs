using NUnit.Framework;
using UnityEngine;
namespace SealUnity.Tests
{
    public sealed class DemoTests
    {
        [Test] public void ChestRequiresQuestAndPaysOnlyOnce()
        {
            var q=new DemoProgress();Assert.IsFalse(q.OpenChest());Assert.AreEqual(0,q.Gold);
            Assert.IsTrue(q.Accept());Assert.IsFalse(q.Accept());
            Assert.IsTrue(q.OpenChest());Assert.IsFalse(q.OpenChest());Assert.AreEqual(25,q.Gold);
            Assert.IsTrue(q.Complete());Assert.IsFalse(q.Complete());Assert.AreEqual(55,q.Gold);
        }
        [Test] public void CompletionRequiresSeal()
        {
            var q=new DemoProgress();Assert.IsFalse(q.Complete());q.Accept();Assert.IsFalse(q.Complete());
        }
        [Test] public void CombatProgressAndConsumablesAreBounded()
        {
            var p=new DemoProgress();Assert.AreEqual(100,p.Hp);
            p.Hurt(70);Assert.AreEqual(30,p.Hp);Assert.IsTrue(p.DrinkPotion());Assert.AreEqual(75,p.Hp);Assert.AreEqual(2,p.Potions);
            Assert.IsFalse(p.SpendMana(61));Assert.IsTrue(p.SpendMana(12));Assert.AreEqual(48,p.Mana);
            Assert.IsFalse(p.BuyPotion());p.Reward(100,14);Assert.AreEqual(2,p.Level);Assert.AreEqual(1,p.SkillPoints);
            Assert.AreEqual(p.MaxHp,p.Hp);Assert.IsTrue(p.TrainStrength());Assert.AreEqual(2,p.Strength);Assert.IsFalse(p.TrainStrength());
            Assert.IsTrue(p.BuyPotion());Assert.AreEqual(2,p.Gold);Assert.AreEqual(3,p.Potions);
            p.Hurt(999);Assert.IsTrue(p.Defeated);Assert.IsFalse(p.DrinkPotion());p.Restore();Assert.IsFalse(p.Defeated);
        }
        [TestCase(640,360)]
        [TestCase(844,390)]
        [TestCase(320,568)]
        [TestCase(568,320)]
        [TestCase(390,844)]
        [TestCase(2048,942)]
        [TestCase(1920,1080)]
        public void TouchActionButtonsStayInsideSafeArea(int width,int height)
        {
            float scale=DemoHud.LayoutScale(width,height,true);
            float w=width/scale,h=height/scale;
            var layout=new RealmMobileHudLayout(w,h,scale);
            var expected=new[]{HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion};
            for(int i=1;i<=5;i++){
                var r=layout.Action(i);
                Assert.GreaterOrEqual(r.xMin,0);Assert.GreaterOrEqual(r.yMin,0);
                Assert.LessOrEqual(r.xMax,w);Assert.LessOrEqual(r.yMax,h);
                Assert.GreaterOrEqual(r.width*scale,43.99f);
                Assert.AreEqual(expected[i-1],layout.Hit(r.center,false,true,true,true,true,true,true));
                Assert.AreEqual(i==2?HudAction.None:expected[i-1],layout.Hit(r.center,false,true,true,true,true,true,false));
                for(int j=1;j<i;j++)Assert.IsFalse(r.Overlaps(layout.Action(j)));
            }
        }
        [Test] public void TerrainIsIndexedAndGrounded()
        {
            var mesh=Geometry.Terrain(10,8,11,9,DemoWorld.Height);
            Assert.AreEqual(99,mesh.vertexCount);Assert.AreEqual(10*8*6,mesh.triangles.Length);
            Assert.AreEqual(0f,DemoWorld.Height(0,-12),1e-4);
            Assert.AreEqual(0f,DemoWorld.Height(0,22),1e-4);
            foreach(var n in mesh.normals)Assert.IsTrue(n.y>0);
            Object.DestroyImmediate(mesh);
        }
        [Test] public void LatheHasRealUvAndSurface()
        {
            var mesh=Geometry.Lathe("fixture",new[]{new Vector2(.5f,0),new Vector2(.8f,1),new Vector2(.02f,2)},12);
            Assert.AreEqual(39,mesh.vertexCount);Assert.AreEqual(144,mesh.triangles.Length);
            Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);Assert.Greater(mesh.bounds.size.y,1.9f);
            Object.DestroyImmediate(mesh);
        }
        [Test] public void ImperialCoatIsCurvedAndTailored()
        {
            var mesh=ImperialArt.TailoredMesh("cloth",new[]{new Vector2(.35f,0),new Vector2(.22f,.5f),new Vector2(.28f,1)},.7f,.06f);
            Assert.AreEqual(99,mesh.vertexCount);
            Assert.Greater(mesh.bounds.size.x,.65f);
            Assert.Less(mesh.bounds.size.z,mesh.bounds.size.x);
            foreach(var normal in mesh.normals)Assert.IsFalse(float.IsNaN(normal.x));
            Object.DestroyImmediate(mesh);
        }
        [Test] public void CurvedArchAndSabreHaveGenuineVolume()
        {
            var arch=ImperialArt.ArchTrim(.8f,.2f,.17f);
            var sabre=ImperialArt.Sabre();
            Assert.Greater(arch.bounds.size.z,.16f);Assert.AreEqual(1.6f,arch.bounds.size.x,.01f);
            Assert.Greater(sabre.bounds.size.x,.14f);Assert.Greater(sabre.bounds.size.z,.03f);
            Assert.Greater(sabre.bounds.size.y,.69f);
            Object.DestroyImmediate(arch);Object.DestroyImmediate(sabre);
        }
        [Test] public void FrontierStoryRequiresOriginalQuestAndBothScouts()
        {
            var p=new DemoProgress();Assert.IsFalse(p.VaultUnlocked);
            p.FrontierKill();p.FrontierKill();p.FrontierKill();Assert.AreEqual(2,p.FrontierKills);
            Assert.IsFalse(p.RecoverAmber());Assert.IsFalse(p.DeliverAmber());
            p.Accept();p.OpenChest();p.Complete();Assert.IsTrue(p.VaultUnlocked);
            Assert.IsTrue(p.RecoverAmber());Assert.IsFalse(p.RecoverAmber());Assert.IsTrue(p.DeliverAmber());Assert.IsFalse(p.DeliverAmber());
        }
        [Test] public void FrontierPathIsGrounded()
        {
            foreach(int z in new[]{-18,-9,0,9,18})Assert.AreEqual(0,ImperialFrontier.Height(0,z),.0001f);
        }
        [Test] public void EveryClassCanStartInEveryRealmButOnlyNativeGetsBonus()
        {
            for(int realm=0;realm<4;realm++)for(int cls=0;cls<7;cls++){
                var k=(Kingdom)realm;var c=(RealmClass)cls;
                int bonus=RealmRules.Bonus(k,c);int[] points={bonus,0,0,0};
                var hero=new RealmCharacter(k,c,points);
                Assert.AreEqual(RealmRules.Native(k,c)?10:0,hero.InitialBonus);
                Assert.AreEqual(4*RealmRules.BaseStat+2+bonus,hero.Strength+hero.Agility+hero.Intellect+hero.Awareness);
            }
            Assert.Throws<System.ArgumentException>(()=>new RealmCharacter(Kingdom.Water,RealmClass.Tank,new[]{10,0,0,0}));
        }
        [Test] public void RealmBreathAndLiftDoNotDependOnClass()
        {
            Assert.AreEqual(240,RealmRules.Breath(Kingdom.Water));Assert.AreEqual(60,RealmRules.Breath(Kingdom.Earth));Assert.AreEqual(30,RealmRules.Breath(Kingdom.Sky));
            Assert.IsFalse(RealmRules.CanSwim(Kingdom.Underground));Assert.IsTrue(RealmRules.CanSwim(Kingdom.Sky));
            Assert.IsFalse(RealmRules.CanFly(Kingdom.Underground,WingKind.Light));Assert.IsFalse(RealmRules.CanFly(Kingdom.Underground,WingKind.Royal));
            Assert.IsTrue(RealmRules.CanFly(Kingdom.Underground,WingKind.Heavy));Assert.IsTrue(RealmRules.CanFly(Kingdom.Sky,WingKind.Light));
            var h=new RealmCharacter(Kingdom.Sky,RealmClass.Tank,new int[4]);Assert.AreEqual(WingKind.Light,h.Wings);
        }
        [Test] public void WingsRespectPriceAndLiftAndDoNotDuplicate()
        {
            var progress=new DemoProgress();var h=new RealmCharacter(Kingdom.Underground,RealmClass.Tank,new[]{10,0,0,0});
            Assert.IsTrue(progress.Choose(h));Assert.IsFalse(progress.Choose(h));
            progress.Reward(0,120);Assert.IsFalse(progress.BuyWings(WingKind.Royal));Assert.AreEqual(120,progress.Gold);
            Assert.IsTrue(progress.BuyWings(WingKind.Heavy));Assert.AreEqual(20,progress.Gold);
            Assert.IsFalse(progress.BuyWings(WingKind.Heavy));
        }
        [Test] public void RecruitmentOnlyOwnRealmAndOnce()
        {
            var p=new DemoProgress();Assert.IsTrue(p.Choose(new RealmCharacter(Kingdom.Water,RealmClass.Mage,new int[4])));
            Assert.IsFalse(p.Enlist(Kingdom.Earth));Assert.IsTrue(p.Enlist(Kingdom.Water));Assert.IsFalse(p.Enlist(Kingdom.Water));
            Assert.AreEqual(15,p.Gold);Assert.AreEqual(10,p.Xp);
        }
        [Test] public void CrownCampaignNeedsEnlistmentOrderAndGuardian()
        {
            var c=new RealmCampaign();
            foreach(Kingdom k in System.Enum.GetValues(typeof(Kingdom))){
                Assert.IsFalse(c.Accept(k,false));Assert.IsFalse(c.Recover(k,true));
                Assert.IsTrue(c.Accept(k,true));Assert.IsFalse(c.Accept(k,true));Assert.IsFalse(c.Recover(k,false));
                Assert.IsTrue(c.Recover(k,true));Assert.IsFalse(c.Recover(k,true));
                Assert.IsTrue(c.Discover(k,true));Assert.IsFalse(c.Discover(k,true));
                Assert.AreEqual(35,c.Reputation(k));
            }
            Assert.AreEqual(4,c.Parts);Assert.IsTrue(c.SealComplete);
        }
        [Test] public void EnvironmentalDetailRespectsBothAvenues()
        {
            Assert.IsFalse(RealmEnvironmentArt.ClearAvenues(1,12,5.3f,4.7f));
            Assert.IsFalse(RealmEnvironmentArt.ClearAvenues(-20,3,5.3f,4.7f));
            Assert.IsFalse(RealmEnvironmentArt.ClearAvenues(0,0,5.3f,4.7f));
            Assert.IsTrue(RealmEnvironmentArt.ClearAvenues(20,12,5.3f,4.7f));
            Assert.IsTrue(RealmEnvironmentArt.ClearAvenues(-20,-12,5.3f,4.7f));
        }

        [Test] public void RoofIsRealGable()
        {
            var mesh=Geometry.Gable(6,5,2);
            Assert.AreEqual(8,mesh.vertexCount);Assert.AreEqual(12,mesh.triangles.Length);
            Assert.AreEqual(2,mesh.bounds.size.y,1e-3);
            foreach(var normal in mesh.normals)Assert.IsTrue(normal.y>0);
            Object.DestroyImmediate(mesh);
        }
    }
}
