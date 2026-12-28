using UnityEngine;
namespace SealUnity
{
    public sealed class LanternFlicker:MonoBehaviour
    {
        Light lamp;
        void Awake(){lamp=GetComponent<Light>();}
        void Update(){if(lamp)lamp.intensity=2.7f+Mathf.Sin(Time.time*7.4f)*.15f+Mathf.Sin(Time.time*12.7f)*.08f;}
    }
}
