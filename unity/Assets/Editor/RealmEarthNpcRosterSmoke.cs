#if UNITY_EDITOR
using System;using System.Linq;using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmEarthNpcRosterSmoke
    {
        public static void Verify()
        {
            var root=new GameObject("Independent Earth NPC rig fixture");
            try {
                var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");if(!palette)throw new InvalidOperationException("Existing generated palette missing");
                var entries=RealmEarthNpcRoster.Entries;
                if(entries.Length!=26||entries.Select(e=>e.Id).Distinct().Count()!=26)throw new InvalidOperationException("Earth roster identity count");
                foreach(var entry in entries){
                    var avatar=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,entry.Variant);
                    if(!avatar.UsesAuthoredHuman||!avatar.UsesCapturedWalk||avatar.AuthoredRenderers.Length!=3||avatar.BodyRenderer.bones.Length!=18)throw new InvalidOperationException("Missing native Earth resident model "+entry.Id);
                    var baked=new Mesh();
                    try{
                        for(int i=0;i<21;i++){
                            avatar.PoseResident(i*.1f,87,i*.09f,1,RealmMotion.Activity.Idle,0,.8f,0,.1f);
                            avatar.BodyRenderer.BakeMesh(baked);
                            if(baked.vertexCount<=0||baked.vertices.Any(v=>float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.y)||float.IsInfinity(v.z)))throw new InvalidOperationException("Invalid Earth model native pose "+entry.Id);
                        }
                    }finally{UnityEngine.Object.DestroyImmediate(baked);}
                }
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
