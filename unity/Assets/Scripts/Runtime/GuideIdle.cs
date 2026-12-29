using UnityEngine;
namespace SealUnity
{
    public sealed class GuideIdle:MonoBehaviour
    {
        public Transform rig,head,left,right;
        public RealmVisualAvatar avatar;
        void Update()
        {
            float t=Time.time;
            if(rig)rig.localPosition=new Vector3(0,Mathf.Sin(t*1.8f)*.008f,0);
            if(avatar){avatar.Pose(Mathf.Sin(t*1.4f)*3,0,false,false);avatar.Head.localRotation=Quaternion.Euler(Mathf.Sin(t*.9f)*2,Mathf.Sin(t*.65f)*7,Mathf.Sin(t*.8f)*2);return;}
            if(head)head.localRotation=Quaternion.Euler(Mathf.Sin(t*.9f)*2,Mathf.Sin(t*.65f)*7,Mathf.Sin(t*.8f)*2);
            if(left)left.localRotation=Quaternion.Euler(Mathf.Sin(t*1.4f)*3,0,9);
            if(right)right.localRotation=Quaternion.Euler(Mathf.Sin(t*1.4f+1)*3,0,-9);
        }
    }
}
