using System;
using System.IO;
namespace SealUnity {
    // Stable account ID is obtained from the game server profile only.
    public static class RealmAccountScope {
        static string active;
        public static string Active=>active;
        public static bool TrySetVerified(string accountId){
            if(!RealmIdentityClient.TokenValid(accountId))return false;
            active=accountId;return true;
        }
        public static void SetOffline(){active=null;}
        public static string SaveRoot(string persistentRoot,string accountId){
#if SEAL_SKY_0596_CLOSED_QA
            persistentRoot=Path.Combine(persistentRoot,"closed-tester-0596-v1");
#endif
            if(accountId==null)return persistentRoot;
            if(!RealmIdentityClient.TokenValid(accountId))throw new ArgumentException("invalid verified account scope");
            return Path.Combine(persistentRoot,"online-accounts-v1",accountId);
        }
        public static string LastSlotPref=>active==null?"seal_last_character":"seal_last_character_"+active;
        public static bool Owns(string capturedId)=>string.Equals(active,capturedId,StringComparison.Ordinal);
    }
}
