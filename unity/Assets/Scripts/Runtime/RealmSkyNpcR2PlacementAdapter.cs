using UnityEngine;
namespace SealUnity {
    // Before constructing/binding any actor. NEVER spawn a fallback on Reject.
    public static class RealmSkyNpcR2PlacementAdapter {
        public enum Result { OldFallback, Staged, Reject }
        public static Result Resolve(Transform stagedCity,int city,RealmSkyNpcR2.ClaimSet claims,string id,out Transform parent,out Vector3 local){
            parent=null;local=Vector3.zero;
            if(!RealmSkyNpcR2.Active)return Result.OldFallback;
            if(!stagedCity||stagedCity.gameObject.activeInHierarchy||claims==null||!RealmSkyNpcR2Placement.Get(id,out var p)||p.City!=city)return Result.Reject;
            Transform target=null;string prefix="Sky island "+p.Node+" ";
            foreach(Transform child in stagedCity)if(child.name.StartsWith(prefix,System.StringComparison.Ordinal)){
                if(target)return Result.Reject;target=child;
            }
            if(!target||!RealmSkyNpcR2Placement.SiteMatches(p,target.localPosition.x,target.localPosition.y,target.localPosition.z))return Result.Reject;
            if(!claims.TryClaim(id,out _))return Result.Reject;
            parent=target;local=new Vector3(p.X,p.Y,p.Z);return Result.Staged;
        }
    }
}
