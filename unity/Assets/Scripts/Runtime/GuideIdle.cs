using UnityEngine;
namespace SealUnity
{
    public sealed class GuideIdle:MonoBehaviour
    {
        public Transform rig,head,left,right;
        public RealmVisualAvatar avatar;
        uint identity;
        void Awake(){identity=RealmTownRoutine.StableId(gameObject.name+"/"+transform.GetSiblingIndex());}
        void Update()
        {
            float t=Time.time;
            if(avatar){avatar.PoseResident(t,identity,t,0,RealmMotion.Activity.Idle,0);return;}
            if(head)head.localRotation=Quaternion.Euler(Mathf.Sin(t*.9f)*2,Mathf.Sin(t*.65f)*7,Mathf.Sin(t*.8f)*2);
            if(left)left.localRotation=Quaternion.Euler(Mathf.Sin(t*1.4f)*3,0,9);
            if(right)right.localRotation=Quaternion.Euler(Mathf.Sin(t*1.4f+1)*3,0,-9);
        }
    }
}
