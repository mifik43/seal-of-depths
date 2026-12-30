using NUnit.Framework;
namespace SealUnity.Tests {
    public sealed class RealmLocalWildlifeTests {
        [Test] public void HabitatsKeepSurfaceSpeciesOutOfWaterAndSky(){
            Assert.AreEqual(RealmLocalWildlife.Habitat.None,RealmLocalWildlife.Biome(DemoArea.CoralCathedrals,false,true));
            Assert.AreEqual(RealmLocalWildlife.Habitat.None,RealmLocalWildlife.Biome(DemoArea.WaterDungeon,false,false));
            Assert.AreEqual(RealmLocalWildlife.Habitat.None,RealmLocalWildlife.Biome(DemoArea.SkyCapital,true,false));
            Assert.AreEqual(RealmLocalWildlife.Habitat.Meadow,RealmLocalWildlife.Biome(DemoArea.EarthWildlands,true,false));
            Assert.AreEqual(RealmLocalWildlife.Habitat.Cavern,RealmLocalWildlife.Biome(DemoArea.RootMines,false,false));
            Assert.AreEqual(RealmLocalWildlife.Habitat.Settlement,RealmLocalWildlife.Biome(DemoArea.Town,true,false));
        }
        [Test] public void LocalSpeciesAndCountAreBoundedForEveryQualityAndClock(){
            foreach(RealmLocalWildlife.Habitat h in System.Enum.GetValues(typeof(RealmLocalWildlife.Habitat)))
            for(int q=0;q<3;q++)foreach(bool night in new[]{true,false}){
                int max=RealmLocalWildlife.Budget(h,q,night);Assert.That(max,Is.InRange(0,RealmLocalWildlife.PoolSize));
                for(int i=0;i<max;i++)
                if(night||h==RealmLocalWildlife.Habitat.Cavern)Assert.AreNotEqual(RealmLocalWildlife.Species.Rabbit,RealmLocalWildlife.Kind(h,night,i));
            }
        }
        [Test] public void FootfallUsesActualMovementTimeRatherThanAnimationFrames(){
            foreach(int fps in new[]{30,60,90,120,240}){
                float dt=1f/fps;
                Assert.IsTrue(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,dt,.12f,.1f,dt));
                Assert.IsFalse(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.5f*dt,.12f,.1f,dt));
                Assert.IsFalse(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,0,.12f,.1f,dt));
            }
            Assert.IsTrue(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.08f,.12f,.1f,.2f));
            Assert.IsFalse(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.1f,.2f));
            Assert.IsFalse(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.1f,0));
            Assert.IsFalse(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,5f,.12f,.1f,1f/60));
        }
        [Test] public void OnlyInsectsCanBeTrampledOnFoot(){
            foreach(RealmLocalWildlife.Species species in System.Enum.GetValues(typeof(RealmLocalWildlife.Species))){
                Assert.AreEqual(species==RealmLocalWildlife.Species.Roach,RealmLocalWildlife.Crushable(species,true,.04f,.12f,.10f,1f/60));
                Assert.IsFalse(RealmLocalWildlife.Crushable(species,false,.04f,.12f,.10f,1f/60));
                Assert.IsFalse(RealmLocalWildlife.Crushable(species,true,0,.12f,.10f,1f/60));
                Assert.IsFalse(RealmLocalWildlife.Crushable(species,true,.04f,.80f,.10f,1f/60));
                Assert.IsFalse(RealmLocalWildlife.Crushable(species,true,.04f,.12f,.50f,1f/60));
            }
            Assert.Greater(RealmLocalWildlife.AlertRadius(RealmLocalWildlife.Species.Rabbit),RealmLocalWildlife.AlertRadius(RealmLocalWildlife.Species.Mouse));
        }
    }
}
