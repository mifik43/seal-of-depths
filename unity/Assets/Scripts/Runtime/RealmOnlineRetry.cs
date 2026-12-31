using System;

namespace SealUnity
{
    // Bounded reconnection schedule. No keys, endpoint, or save data here.
    public sealed class RealmOnlineRetry
    {
        static readonly float[] Backoff={2f,5f,15f};
        public bool Enabled{get;private set;}
        public bool Rejected{get;private set;}
        public int Failures{get;private set;}
        public float NextAt{get;private set;}=float.PositiveInfinity;
        public bool Scheduled=>Enabled&&!Rejected&&!float.IsPositiveInfinity(NextAt);
        public void SetEnabled(bool value,float now){Enabled=value;Rejected=false;Failures=0;NextAt=value?now+.75f:float.PositiveInfinity;}
        public bool Due(float now)=>Scheduled&&now>=NextAt;
        public void Started(){NextAt=float.PositiveInfinity;}
        public void Manual(){Rejected=false;Failures=0;Started();}
        public void Connected(){Failures=0;Started();}
        public void Lost(float now,bool rejected)
        {
            if(rejected)Rejected=true;
            NextAt=float.PositiveInfinity;
            if(Enabled&&!Rejected&&Failures<Backoff.Length)NextAt=now+Backoff[Failures++];
        }
        public void Pause()=>Started();
        public void Resume(float now){if(Enabled&&!Rejected){Failures=0;NextAt=now+.75f;}}
    }
}
