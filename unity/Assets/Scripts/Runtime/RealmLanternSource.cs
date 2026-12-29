using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // Marker only: no Light, renderer, collider, gameplay state or Update.
    public sealed class RealmLanternSource:MonoBehaviour
    {
        static readonly List<RealmLanternSource> active=new List<RealmLanternSource>();
        internal static List<RealmLanternSource> Active=>active;
        public RealmLanternKind Kind{get;private set;}
        public static RealmLanternSource Place(Transform parent,Vector3 position,RealmLanternKind kind)
        {
            var marker=Geometry.Group("Cosmetic light source · "+kind,parent,position).AddComponent<RealmLanternSource>();
            marker.Kind=kind;if(marker.isActiveAndEnabled)marker.Register();return marker;
        }
        void Register(){if(!active.Contains(this))active.Add(this);}
        void OnEnable(){Register();}
        void OnDisable(){active.Remove(this);}
        void OnDestroy(){active.Remove(this);}
    }
}
