using System.Linq;
using NUnit.Framework;
namespace SealUnity.Tests
{
    public sealed class RealmSupplyTests
    {
        static RealmEconomyNpcSave Row(RealmEconomySave save,string id)=>save.Npcs.Single(n=>n.Id==id);
        static void Remove(RealmEconomyNpcSave row,string item)=>row.Stock=row.Stock.Where(s=>s.Item!=item).ToArray();
        static RealmEconomy Scarce(bool apprentice)
        {
            var old=new RealmEconomy().ExportState();old.Version=1;
            var master=Row(old,"gurt");Remove(master,"leather");Remove(Row(old,"earth_market"),"leather");
            if(apprentice){master.Experience=12;master.Observation=3;}
            var restored=RealmEconomy.RestoreState(old);Assert.NotNull(restored);
            Assert.AreEqual(2,restored.ExportState().Version);
            return restored;
        }
        [Test] public void MasterLeavesAndReturnsWithPaidLimitedSupply()
        {
            var e=Scarce(false);long gold=e.TotalNpcGold;e.Advance(60);
            var n=e.GetNpc("gurt");Assert.AreEqual("leather",n.SupplyItem);Assert.AreEqual(120,n.SupplyMinutes);
            Assert.IsTrue(n.SupplySelf&&n.Absent);Assert.That(n.SupplyCount,Is.InRange(1,3));
            Assert.AreEqual(0,e.SellPrice("gurt",Kingdom.Earth,"wood"));Assert.IsFalse(e.NpcsAt(Kingdom.Earth).Any(x=>x.Id=="gurt"));
            e.Advance(59);Assert.AreEqual(120,e.GetNpc("gurt").SupplyMinutes);
            var save=e.ExportState();var resumed=RealmEconomy.RestoreState(save);Assert.NotNull(resumed);
            resumed.Advance(61);e.Advance(61);n=resumed.GetNpc("gurt");
            Assert.IsFalse(n.Absent);Assert.AreEqual(0,n.SupplyMinutes);Assert.IsTrue(n.Journal.Any(s=>s.Contains("Мастер вернулся")));
            Assert.AreEqual(gold,resumed.TotalNpcGold);Assert.AreEqual(n.Gold,e.GetNpc("gurt").Gold);
            resumed.Advance(60);Assert.AreEqual(0,resumed.GetNpc("gurt").SupplyMinutes);
        }
        [Test] public void ExperiencedArtisanSendsApprenticeAndRemainsAvailable()
        {
            var e=Scarce(true);e.Advance(60);var n=e.GetNpc("gurt");
            Assert.AreEqual("leather",n.SupplyItem);Assert.Greater(n.SupplyMinutes,0);Assert.IsFalse(n.SupplySelf||n.Absent);
            Assert.Greater(e.SellPrice("gurt",Kingdom.Earth,"wood"),0);
            Assert.IsTrue(e.NpcsAt(Kingdom.Earth).Any(x=>x.Id=="gurt"));
            e.Advance(120);Assert.IsTrue(e.GetNpc("gurt").Journal.Any(s=>s.Contains("Подмастерье вернулся")));
        }
        [Test] public void ForeignTripPurchasesActualImportsAndCannotDuplicate()
        {
            var save=new RealmEconomy().ExportState();
            Remove(Row(save,"selena"),"iron_ingot");Remove(Row(save,"sky_market"),"iron_ingot");
            var deep=Row(save,"deep_market");deep.Stock.Single(s=>s.Item=="iron_ingot").Count=10;
            var e=RealmEconomy.RestoreState(save);Assert.NotNull(e);long gold=e.TotalNpcGold;
            e.Advance(60);var n=e.GetNpc("selena");Assert.AreEqual("iron_ingot",n.SupplyItem);Assert.AreEqual(180,n.SupplyMinutes);
            e.Advance(180);n=e.GetNpc("selena");
            Assert.IsFalse(n.Absent);Assert.IsTrue(n.Journal.Any(s=>s.Contains("Поставка: Железный слиток")&&s.Contains("Бруна")));
            Assert.AreEqual(gold,e.TotalNpcGold);
        }
        [Test] public void InvalidSupplySnapshotsRejectedAndManyDaysStayBounded()
        {
            var e=Scarce(false);e.Advance(60);
            foreach(string kind in new[]{"count","time","item","day","self"}){
                var save=e.ExportState();var n=Row(save,"gurt");
                switch(kind){case "count":n.SupplyCount=4;break;case "time":n.SupplyMinutes=1;break;case "item":n.SupplyItem="seal_fragment";break;case "day":n.LastSupplyDay=99;break;default:n.SupplySelf=false;break;}
                Assert.IsNull(RealmEconomy.RestoreState(save));
            }
            long gold=e.TotalNpcGold;
            for(int i=0;i<240;i++){
                e.Advance(60);
                var save=e.ExportState();Assert.NotNull(RealmEconomy.RestoreState(save));Assert.AreEqual(gold,e.TotalNpcGold);
                foreach(var n in e.Npcs){
                    Assert.LessOrEqual(n.Stock.Values.Sum(),RealmEconomy.MaxNpcItems);
                    Assert.IsTrue(n.Stock.Values.All(v=>v>0&&v<=RealmEconomy.MaxNpcPerItem));
                    Assert.That(n.SupplyCount,Is.InRange(0,3));
                    Assert.That(n.SupplyMinutes,Is.InRange(0,180));
                    Assert.IsFalse(n.Stock.ContainsKey("seal_fragment"));
                }
            }
        }
    }
}
