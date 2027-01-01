using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace SealUnity {
    // All entry decisions happen on the Unity main thread. A token is only in
    // process memory or Android Keystore-encrypted storage; no credentials in PlayerPrefs.
    public static class RealmAccountSession {
        public enum Entry { Pending, Offline, Legacy, Email }
        const string LegacyBlockedPref="seal_auth_legacy_auto_blocked_v1";
        const string RestoreBlockedPref="seal_auth_restore_blocked_v1";
        const string LegacySignedOutPref="seal_online_signed_out";
        public static string Token {get;private set;}
        public static Entry Mode {get;private set;}=Entry.Pending;
        public static bool RestoreAttempted {get;set;}
        public static bool Ready=>Mode!=Entry.Pending;
        public static bool LegacyAllowed=>Mode==Entry.Legacy;
        public static bool OnlineAllowed=>Mode==Entry.Email||Mode==Entry.Legacy;
        public static bool AutoConnectAllowed {get;private set;}=true;
        public static void SetAutoConnect(bool enabled){AutoConnectAllowed=enabled;}
        internal static Entry StartupDecision(bool hasSession,bool hasLegacy,bool blockedLegacy,bool signedOutLegacy,bool blockedRestore){
            return !hasSession&&!blockedRestore&&hasLegacy&&!blockedLegacy&&!signedOutLegacy?Entry.Legacy:Entry.Pending;
        }
        public static bool TryResumeLegacyAtStartup(bool hasSession,bool hasLegacy){
            if(Mode!=Entry.Pending)return false;
            if(StartupDecision(hasSession,hasLegacy,PlayerPrefs.GetInt(LegacyBlockedPref,0)==1,
                PlayerPrefs.GetInt(LegacySignedOutPref,0)==1,PlayerPrefs.GetInt(RestoreBlockedPref,0)==1)!=Entry.Legacy)return false;
            Mode=Entry.Legacy;AutoConnectAllowed=true;return true;
        }
        public static bool TryChooseLegacy(bool hasLegacy){
            if(!hasLegacy||RealmAccountScope.Active!=null||Token!=null)return false;
            // Deliberate use of a previously installed key this process only.
            Mode=Entry.Legacy;AutoConnectAllowed=true;PlayerPrefs.SetInt(LegacySignedOutPref,0);PlayerPrefs.Save();return true;
        }
        public static bool MayRestore=>PlayerPrefs.GetInt(RestoreBlockedPref,0)!=1;
        [Serializable] sealed class Profile { public string type,account_id; }
        internal static bool ProfileMatches(string expected,string received)=>RealmIdentityClient.TokenValid(expected)&&
            string.Equals(expected,received,StringComparison.Ordinal);
        internal static async Task<string> ReadVerifiedProfileAsync(Func<CancellationToken,Task<string>> receive,CancellationToken cancel){
            for(int i=0;i<8;i++){
                var packet=await receive(cancel);
                cancel.ThrowIfCancellationRequested();
                if(packet==null)return null;
                var m=JsonUtility.FromJson<Profile>(packet);
                if(m?.type=="profile")return RealmIdentityClient.TokenValid(m.account_id)?m.account_id:null;
                if(m?.type=="notice")return null;
            }
            return null;
        }
        public static async Task<string> VerifyAsync(string token,CancellationToken cancel){
            if(!RealmIdentityClient.TokenValid(token))return null;
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var transport=new RealmCoopTransport()){
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await transport.ConnectAsync(RealmCoopInvite.Server,true,timeout.Token);
                await transport.LoginSessionAsync(token,timeout.Token);
                var account=await ReadVerifiedProfileAsync(transport.ReceiveAsync,timeout.Token);
                // One account may only have one socket. Await the close handshake
                // before changing scope/starting a separate join_roam connection.
                if(account!=null)await transport.CloseAsync(timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                return account;
            }
        }
        public static bool HasStored(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopSessionStore"))return store.CallStatic<bool>("has",activity);}catch(Exception){return true;} // unavailable storage: fail closed
#else
            return false;
#endif
        }
        public static string ReadStored(){
            if(!MayRestore)return "";
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopSessionStore"))return store.CallStatic<string>("read",activity)??"";}catch(Exception){}
#endif
            return "";
        }
        static bool Persist(string token){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopSessionStore"))return store.CallStatic<bool>("save",activity,token);}catch(Exception){return false;}
#else
            return true;
#endif
        }
        public static bool ClearStored(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopSessionStore"))return store.CallStatic<bool>("clear",activity);}catch(Exception){return false;}
#else
            return true;
#endif
        }
        public static bool ActivateVerified(string token,string id){
            if(!RealmIdentityClient.TokenValid(token)||!RealmIdentityClient.TokenValid(id)||!Persist(token))return false;
            PlayerPrefs.SetInt(LegacyBlockedPref,1);
            PlayerPrefs.SetInt(RestoreBlockedPref,0);
            PlayerPrefs.Save();
            if(!RealmAccountScope.TrySetVerified(id))return false;
            Token=token;Mode=Entry.Email;AutoConnectAllowed=true;return true;
        }
        public static void BlockAutomaticEntry(){
            PlayerPrefs.SetInt(LegacyBlockedPref,1);
            PlayerPrefs.SetInt(RestoreBlockedPref,1);
            PlayerPrefs.Save();
        }
        public static void SetOffline(){
            BlockAutomaticEntry();Token=null;RealmAccountScope.SetOffline();Mode=Entry.Offline;AutoConnectAllowed=false;
        }
        public static void ReturnToEntry(){
            BlockAutomaticEntry();Token=null;RealmAccountScope.SetOffline();Mode=Entry.Pending;AutoConnectAllowed=false;
        }
    }
}
