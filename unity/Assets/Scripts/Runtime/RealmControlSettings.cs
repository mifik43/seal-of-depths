using UnityEngine;

namespace SealUnity
{
    // Device-specific UI preferences, deliberately not part of a character
    // save; no reset here can touch progress or other PlayerPrefs keys.
    public static class RealmControlSettings
    {
        const string Prefix="seal_control_";
        static bool Flag(string k,bool value)=>PlayerPrefs.GetInt(Prefix+k,value?1:0)!=0;
        static void Set(string k,int value){PlayerPrefs.SetInt(Prefix+k,value);PlayerPrefs.Save();}
        public static bool FixedJoystick=>Flag("fixed",false);
        public static bool AutoSprint=>Flag("auto_sprint",false);
        public static bool InvertY=>Flag("invert_y",false);
        public static bool ShowWeapon=>Flag("show_weapon",true);
        static int SensitivityIndex=>Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"sens",1),0,3);
        static int ZoomIndex=>Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"zoom",1),0,2);
        static readonly float[] Sensitivities={.70f,1f,1.35f,1.70f};
        static readonly float[] Zoom={.78f,1f,1.20f};
        public static float Sensitivity=>Sensitivities[SensitivityIndex];
        public static float CameraScale=>Zoom[ZoomIndex];
        public static string CameraCaption=>ZoomIndex==0?"близко":ZoomIndex==1?"обычно":"далеко";
        public static void ToggleJoystick()=>Set("fixed",FixedJoystick?0:1);
        public static void ToggleAutoSprint()=>Set("auto_sprint",AutoSprint?0:1);
        public static void ToggleInvert()=>Set("invert_y",InvertY?0:1);
        public static void ToggleWeapon()=>Set("show_weapon",ShowWeapon?0:1);
        public static void CycleSensitivity()=>Set("sens",(SensitivityIndex+1)%Sensitivities.Length);
        public static void CycleZoom()=>Set("zoom",(ZoomIndex+1)%Zoom.Length);
        public static void Reset(){
            foreach(var k in new[]{"fixed","auto_sprint","invert_y","show_weapon","sens","zoom"})PlayerPrefs.DeleteKey(Prefix+k);
            PlayerPrefs.Save();
        }
    }
}
