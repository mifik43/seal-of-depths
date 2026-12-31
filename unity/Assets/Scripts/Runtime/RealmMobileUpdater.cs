using UnityEngine;
using System;

namespace SealUnity
{
    /// <summary>Android-only, opt-in system installation; startup check does not block Unity.</summary>
    public sealed class RealmMobileUpdater : MonoBehaviour
    {
        private static RealmMobileUpdater instance;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Application.identifier != "com.sealofdepths.unitydemo") return;
            if (instance != null) return;
            var obj = new GameObject("Realm Mobile Updater");
            DontDestroyOnLoad(obj);
            instance = obj.AddComponent<RealmMobileUpdater>();
            instance.Check(false);
#endif
        }

        // Optional existing game-menu action.
        public static void CheckNow()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Application.identifier != "com.sealofdepths.unitydemo") return;
            if (instance == null) {
                var obj = new GameObject("Realm Mobile Updater");
                DontDestroyOnLoad(obj);
                instance = obj.AddComponent<RealmMobileUpdater>();
            }
            instance.Check(true);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        void OnApplicationPause(bool paused)
        {
            try {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var updater = new AndroidJavaClass("com.sealofdepths.updater.RealmUpdater"))
                    updater.CallStatic("onPaused", activity, paused);
            } catch (Exception ex) {
                Debug.LogWarning("Android update lifecycle unavailable: " + ex.GetType().Name);
            }
        }
        void Check(bool manual)
        {
            try {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var updater = new AndroidJavaClass("com.sealofdepths.updater.RealmUpdater"))
                    updater.CallStatic("check", activity, manual);
            } catch (Exception ex) {
                Debug.LogWarning("Android update check unavailable: " + ex.GetType().Name);
            }
        }
#endif
    }
}
