using UnityEngine;
namespace SealUnity
{
    public enum DemoInteraction { Guide, Chest, ToRuins, ToTown, Heal, ToForest, ToVault, VaultChest, ToCapital, WingMerchant, AirPocket, Recruit, ToRegion, ToRealmDungeon, RealmRelic, Evidence, Craftsman, AuctionHouse, ToMinorTown, TownErrand, Resource, Corpse, SenateChoice, Temple, HuntingBoard, Statue, ToEarthProvince, CitizenTalk }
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
        // A tall fitted sculpture's readable point is its actual trigger
        // centre, not the generic fixed 0.8 m point near its pedestal. Both
        // tactical selection and the independent use-time sight check agree.
        public Vector3 InteractionPoint {
            get {
                if(action==DemoInteraction.Statue&&TryGetComponent<BoxCollider>(out var trigger)&&trigger.isTrigger)return transform.TransformPoint(trigger.center);
                return transform.position+Vector3.up*.8f;
            }
        }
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
