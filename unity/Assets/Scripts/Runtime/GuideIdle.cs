using UnityEngine;
namespace SealUnity
{
    public sealed class GuideIdle:MonoBehaviour
    {
        public Transform rig;
        void Update(){if(rig)rig.localPosition=new Vector3(0,Mathf.Sin(Time.time*1.8f)*.014f,0);}
    }
}
