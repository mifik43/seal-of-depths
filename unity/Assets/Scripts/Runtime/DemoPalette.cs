using UnityEngine;

namespace SealUnity
{
    [CreateAssetMenu(menuName = "Seal of Depths/Demo Palette")]
    public sealed class DemoPalette : ScriptableObject
    {
        public Material wall, plaster, oak, cobble, forest, trail, bark, tile, slate;
        public Material steel, brass, leather, cloth, skin, pine, leaf, pale, glow, dark;
        public Material rockScan, barrelScan, crateScan, statueScan, sky;
        public GameObject rockPrefab, barrelPrefab, cratePrefab, statuePrefab, stumpPrefab, doorPrefab, headPrefab;
        public Material stumpScan, doorScan;
        public Material wolfSkin,ramSkin,dragonSkin;
        public Material cliffScan,firePitScan,fernScan,natureDetail,waterSurface,causticOverlay;
        public GameObject cliffPrefab,firePitPrefab,fernPrefab;
        public GameObject[] architectureHigh,architectureLow;
        public GameObject wolfPrefab,ramPrefab,dragonPrefab;
        public Material imperialTeal, imperialRose, ivory, roofTeal, roofRed, imperialGold, uniformBlue, imperialRed, windowBlue;
        // Artist-authored surface finishes for the two Earth homes only.
        public Material earthHomeTeal, earthHomeRose, earthHomeTrim, earthHomeCopper, earthHomeOxide, earthHomeGlass;
        public Material Require(Material value, string label)
        {
            if (value == null) throw new System.InvalidOperationException("Missing demo material " + label + ". Run Seal of Depths > Create demo.");
            return value;
        }
    }
}
