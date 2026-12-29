using NUnit.Framework;
using UnityEngine;

namespace SealUnity.Tests
{
    public sealed class RealmDungeonDepthTests
    {
        [Test] public void AllFourDeepDungeonsAreConnectedAndDeterministic()
        {
            Assert.DoesNotThrow(RealmDungeonLayout.VerifyGeneration);
        }

        [TestCase(Kingdom.Earth)]
        [TestCase(Kingdom.Sky)]
        [TestCase(Kingdom.Water)]
        [TestCase(Kingdom.Underground)]
        public void BossAndRelicCannotBypassLabyrinthGuardGate(Kingdom k)
        {
            var layout=new RealmDungeonLayout(k);
            var campaign=new RealmCampaign();Assert.IsTrue(campaign.Accept(k,true));
            Assert.IsFalse(RealmDungeonLayout.GateReady(true,layout.Guards.Count));
            Assert.IsFalse(RealmDungeonLayout.GateReady(true,1));
            Assert.IsTrue(RealmDungeonLayout.GateReady(true,0));
            Assert.IsFalse(campaign.Recover(k,false));
            Assert.IsTrue(campaign.Recover(k,true));
            Assert.IsFalse(campaign.Recover(k,true));
        }
        [Test] public void LegacyCorpsePositionCannotBeStrandedInsideLockedBossHall()
        {
            var legal=RealmDungeonLayout.SafeGround(0,38,false);
            Assert.Less(legal.z,RealmDungeonLayout.EndOfMaze);
            var open=RealmDungeonLayout.SafeGround(0,38,true);
            Assert.Greater(open.z,RealmDungeonLayout.EndOfMaze);
            Assert.Less(open.z,RealmDungeonLayout.Depth/2);
            var rescued=RealmDungeonLayout.SafeGround(-1.6f,-9,false);
            Assert.AreEqual(RealmDungeonLayout.Center(RealmDungeonLayout.NearestCell(-1.6f,-9)),rescued);
        }
    }
}
