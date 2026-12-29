using UnityEngine;
namespace SealUnity
{
    public enum DemoInteraction { Guide, Chest, ToRuins, ToTown, Heal, ToForest, ToVault, VaultChest, ToCapital, WingMerchant, AirPocket, Recruit, ToRegion, ToRealmDungeon, RealmRelic, Evidence, Craftsman, AuctionHouse, ToMinorTown, TownErrand, Resource, Corpse, SenateChoice, Temple, HuntingBoard, Statue }
    public sealed class DemoInteractable : MonoBehaviour
    {
        public DemoInteraction action;
        public Kingdom targetRealm;
        public int regionIndex;
        public int townIndex,npcIndex;
        public SenateParty senateParty;
        public string resourceId,materialId;
        public string npcId;
        public WingKind offeredWing;
        public RealmStatueKind statueKind;
        [SerializeField] public string caption;
        public Transform lid;
        public GameObject loot;
        public bool Opened { get; private set; }
        float openAngle;
        public void OpenLid() { if (Opened) return; Opened=true; }
        public void RestoreOpened(){Opened=true;openAngle=108;if(lid)lid.localRotation=Quaternion.Euler(openAngle,0,0);if(loot)loot.SetActive(false);}
        void Update()
        {
            if (!lid || !Opened) return;
            openAngle=Mathf.MoveTowards(openAngle, 108f,Time.deltaTime*120f);
            lid.localRotation=Quaternion.Euler(openAngle,0,0);
            if(openAngle>70f&&loot)loot.SetActive(false);
        }
        public static DemoInteractable Bind(GameObject root,DemoInteraction action,string caption, Vector3 center,Vector3 size)
        {
            var i=root.AddComponent<DemoInteractable>();i.action=action;i.caption=caption;
            var trigger=root.AddComponent<BoxCollider>();trigger.center=center;trigger.size=size;trigger.isTrigger=true;
            return i;
        }
    }
}
