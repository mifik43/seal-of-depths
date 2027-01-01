using System;
namespace SealUnity
{
    // Private visualization scope; protocol 6 and legacy world stay unchanged.
    public static class RealmSkyPresence
    {
        #if SEAL_CLOSED_PRESENCE_R3
        public const string World="unity-0596-sky-r3",EarthWorld="unity-0596-earth-r3";
        public const int Revision=3,Capacity=8;
#else
        public const string World="unity-0596-sky-r2",EarthWorld=RealmCoopPresence.World;
        public const int Revision=2,Capacity=4;
#endif
        public const int Area=26,Protocol=6;
        public const float XMin=5380,XMax=6620,ZMin=-180,ZMax=180,YMin=-9,YMax=70;
        static bool Within(float n,float a,float b)=>!float.IsNaN(n)&&!float.IsInfinity(n)&&n>=a&&n<=b;
        public static string Desired(bool active)=>active?World:EarthWorld;
        public static bool Known(string scope)=>scope==EarthWorld||scope==World;
        public static int AreaId(int logical,bool seamless,bool skyActive)=>skyActive?Area:RealmCoopPresence.AreaId(logical,seamless);
        public static bool Valid(string scope,RealmCoopPresence.State state)
        {
            if(scope==EarthWorld)return RealmCoopPresence.Valid(state);
            return scope==World&&state.Area==Area&&state.Wings>=0&&state.Wings<=3&&!state.Swim&&
                Within(state.X,XMin,XMax)&&Within(state.Y,YMin,YMax)&&Within(state.Z,ZMin,ZMax)&&Within(state.Yaw,0,360);
        }
        public static bool SnapshotRevision(string scope,int revision)
        {
#if SEAL_CLOSED_PRESENCE_R3
            return Known(scope)&&revision==Revision;
#else
            return scope==EarthWorld?revision==0:scope==World&&revision==Revision;
#endif
        }
    }
    // Per-authenticated-connection handshake + serialized scope switch.
    // No persistent account identity, tokens, saves, endpoint or permissions.
    public sealed class RealmSkyPresenceSession
    {
        public string World{get;private set;}
        public bool Capable{get;private set;}
        public int Own{get;private set;}
        public bool Pending=>PendingWorld!=null;
        public string PendingWorld{get;private set;}
        public int PendingTransition{get;private set;}
        public string RequestedWorld=>requested;
        string requested;bool probed;int lastTransition;
        public void Reset(){World=null;Capable=false;Own=0;PendingWorld=null;PendingTransition=0;requested=null;probed=false;lastTransition=0;}
        public bool RequestJoin(string desired,bool probe)
        {
            if(requested!=null||World!=null||!RealmSkyPresence.Known(desired)||desired==RealmSkyPresence.World&&!probe)return false;
            #if SEAL_CLOSED_PRESENCE_R3
            if(!probe)return false;
#endif
            requested=desired;probed=probe;return true;
        }
        public bool AcceptWelcome(int version,string world,int revision,int id)
        {
            if(requested==null||World!=null||version!=RealmSkyPresence.Protocol||world!=requested||id<=0)return false;
            #if SEAL_CLOSED_PRESENCE_R3
            if(!probed||revision!=RealmSkyPresence.Revision)return false;
#else
            if(world==RealmSkyPresence.World&&(!probed||revision!=RealmSkyPresence.Revision))return false;
            if(world==RealmCoopPresence.World&&revision!=0&&(!probed||revision!=RealmSkyPresence.Revision))return false;
#endif
            World=world;Capable=probed&&revision==RealmSkyPresence.Revision;Own=id;requested=null;return true;
        }
        public bool CanSend(string desired)=>World!=null&&!Pending&&World==desired;
        public bool AcceptSnapshot(string world,int revision,string desired)=>CanSend(desired)&&world==World&&RealmSkyPresence.SnapshotRevision(world,revision);
        public bool BeginSwitch(string desired,out int transition)
        {
            transition=0;
            if(World==null||!Capable||Pending||!RealmSkyPresence.Known(desired)||desired==World||lastTransition==int.MaxValue)return false;
            PendingWorld=desired;PendingTransition=++lastTransition;transition=PendingTransition;return true;
        }
        public bool AcceptSwitch(int version,string world,string target,int revision,int id,int transition)
        {
            if(!Pending||version!=RealmSkyPresence.Protocol||revision!=RealmSkyPresence.Revision||id!=Own||transition!=PendingTransition||world!=PendingWorld||target!=PendingWorld)return false;
            World=world;PendingWorld=null;PendingTransition=0;return true;
        }
        public bool IsRejection(int version,string world,string target,int revision,int id,int transition)
            =>Pending&&version==RealmSkyPresence.Protocol&&revision==RealmSkyPresence.Revision&&id==Own&&transition==PendingTransition&&world==World&&target==PendingWorld;
    }
}
