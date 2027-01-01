#if UNITY_EDITOR
using System;using System.Linq;using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmSkyNpcRosterSmoke
    {
        static void Check(bool yes,string label){if(!yes)throw new InvalidOperationException("Sky NPC native world: "+label);}
        public static void VerifyWorld(DemoWorld world,DemoBootstrap game)
        {
            var sky=world.Capitals[(int)Kingdom.Sky].transform;
            var recruiter=sky.GetComponentsInChildren<DemoInteractable>(true).Single(a=>a.action==DemoInteraction.Recruit);
            Check(recruiter.GetComponentInChildren<RealmVisualAvatar>(true).AuthoredVariant==RealmAuthoredHuman.Variant.SkySirin,"Sirin identity");
            foreach(var entry in RealmSkyNpcRoster.Entries.Where(e=>e.Town==-1&&e.Slot>=5)){
                var person=sky.Find(entry.Name);Check(person,"ambient citizen "+entry.Name);
                var a=person.GetComponentInChildren<RealmVisualAvatar>(true);var w=person.GetComponentInChildren<RealmWings>(true);
                Check(a&&a.UsesAuthoredHuman&&a.AuthoredVariant==entry.Variant&&w&&w.Powerful==entry.Powerful,"authored named ambient resident "+entry.Name);
            }
            typeof(DemoBootstrap).GetMethod("SpawnMarkets",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,new object[]{Kingdom.Sky});
            foreach(var id in new[]{"sky_market","lyra","feofan","selena"}){
                var person=sky.Find("Market actor "+id);Check(person,"original commerce identity "+id);
                var a=person.GetComponentInChildren<RealmVisualAvatar>(true);var w=person.GetComponentInChildren<RealmWings>(true);
                Check(a&&a.UsesAuthoredHuman&&a.AuthoredVariant==RealmSkyNpcRoster.MarketVariant(id)&&w&&!w.Powerful,"authored shop identity "+id);
            }
            foreach(int townIndex in new[]{2,3}){
                world.EnsureMinorTown(townIndex);var town=world.MinorTowns[townIndex];
                var actors=town.GetComponentsInChildren<DemoInteractable>(true).Where(a=>a.action==DemoInteraction.TownErrand).ToArray();
                Check(actors.Length==RealmTowns.Population(townIndex)&&actors.Select(a=>a.npcIndex).Distinct().Count()==actors.Length,"original quest slots");
                foreach(var actor in actors){
                    var a=actor.GetComponentInChildren<RealmVisualAvatar>(true);var w=actor.GetComponentInChildren<RealmWings>(true);
                    Check(actor.townIndex==townIndex&&a&&a.UsesAuthoredHuman&&a.AuthoredVariant==RealmSkyNpcRoster.TownVariant(townIndex,actor.npcIndex)&&w&&w.Powerful==(actor.npcIndex==0),"individual town resident "+townIndex+"/"+actor.npcIndex);
                }
            }
        }
        static void VerifyGenericWings(DemoPalette palette)
        {
            foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style)))foreach(bool armored in new[]{false,true})foreach(bool powerful in new[]{false,true}){
                var root=new GameObject("Native generic sky wing fit");var baked=new Mesh();
                try{
                    var avatar=RealmVisualAvatar.Build(root.transform,palette,armored,style);
                    var wings=RealmWings.Create(root.transform,palette,powerful);
                    var pieces=wings.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    Check(pieces.Length==8&&pieces.All(m=>m.sharedMesh.blendShapeCount==6&&m.sharedMesh.GetBlendShapeName(5)=="Embrace100"),"generic wing style loaded "+avatar.WingGenericKey(powerful));
                    float folded=0,flight=0;
                    for(int i=0;i<90;i++){
                        wings.Flying=i>=25&&i<65;wings.AdvancePose(1f/30);
                        if(i!=0&&i!=45&&i!=89)continue;
                        float l=0,r=0;foreach(var piece in pieces){piece.BakeMesh(baked);foreach(var v in baked.vertices){var q=avatar.transform.InverseTransformPoint(piece.transform.TransformPoint(v));
                            Check(!float.IsNaN(q.x)&&!float.IsNaN(q.y)&&!float.IsNaN(q.z)&&!float.IsInfinity(q.x)&&!float.IsInfinity(q.y)&&!float.IsInfinity(q.z),"native generic feather vertex");l=Mathf.Min(l,q.x);r=Mathf.Max(r,q.x);}}
                        if(i==45)flight=r-l;else{folded=Mathf.Max(folded,r-l);Check(r-l<1.15f&&pieces.All(m=>m.GetBlendShapeWeight(5)>99.9f),"native generic folded silhouette");}
                    }
                    Check(flight>folded*3.1f,"native generic full flight span");
                }finally{UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(root);}
            }
        }
        public static void Verify()
        {
            var root=new GameObject("Independent Sky NPC rig fixture");
            try {
                var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");if(!palette)throw new InvalidOperationException("Existing generated palette missing");
                var entries=RealmSkyNpcRoster.Entries;
                if(entries.Length!=22||entries.Select(e=>e.Id).Distinct().Count()!=22)throw new InvalidOperationException("Sky roster identity count");
                foreach(var entry in entries){
                    var avatar=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,entry.Variant);
                    if(!avatar.UsesAuthoredHuman||!avatar.UsesCapturedWalk||avatar.AuthoredRenderers.Length!=3||avatar.BodyRenderer.bones.Length!=18)throw new InvalidOperationException("Missing native Sky resident model "+entry.Id);
                    var wings=RealmWings.Create(avatar.transform,palette,entry.Powerful);
                    if(wings.transform.parent!=avatar.UpperBackBone||wings.Powerful!=entry.Powerful||Vector3.Distance(wings.transform.localPosition,avatar.WingMountLocal(entry.Powerful))>.00001f)throw new InvalidOperationException("Sky wing mount "+entry.Id);
                    var baked=new Mesh();
                    try{
                        var wingParts=wings.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                        Check(wingParts.Length==8&&wingParts.All(m=>m.sharedMesh.blendShapeCount==6&&m.sharedMesh.GetBlendShapeName(0)=="Fold"&&m.sharedMesh.GetBlendShapeName(5)=="Embrace100"),"shared articulated native feather pieces "+entry.Id);
                        float foldedSpan=0,flightSpan=0;
                        for(int frame=0;frame<90;frame++){
                            wings.Flying=frame>=25&&frame<65;wings.AdvancePose(1f/30f);
                            if(frame!=0&&frame!=26&&frame!=30&&frame!=35&&frame!=45&&frame!=75&&frame!=80&&frame!=89)continue;
                            float left=0,right=0,front=float.NegativeInfinity,back=float.PositiveInfinity;
                            foreach(var wing in wingParts){wing.BakeMesh(baked);Check(baked.vertexCount>0,"native baked wing "+entry.Id);
                                foreach(var v in baked.vertices){var q=avatar.transform.InverseTransformPoint(wing.transform.TransformPoint(v));
                                    Check(!float.IsNaN(q.x)&&!float.IsNaN(q.y)&&!float.IsNaN(q.z)&&!float.IsInfinity(q.x)&&!float.IsInfinity(q.y)&&!float.IsInfinity(q.z),"finite native feather surface");
                                    left=Mathf.Min(left,q.x);right=Mathf.Max(right,q.x);front=Mathf.Max(front,q.z);back=Mathf.Min(back,q.z);
                                }
                            }
                            if(frame==0||frame==89){foldedSpan=Mathf.Max(foldedSpan,right-left);Check(right-left<1.15f&&front-back<.85f&&wingParts.All(m=>m.GetBlendShapeWeight(0)>99.9f&&m.GetBlendShapeWeight(5)>99.9f),"folded native envelope "+entry.Id);}
                            if(frame==45){flightSpan=right-left;Check(wingParts.All(m=>Enumerable.Range(0,6).All(k=>m.GetBlendShapeWeight(k)<.1f)),"native feather release "+entry.Id);}
                        }
                        Check(flightSpan>foldedSpan*3.1f,"native full flight span "+entry.Id);
                        for(int i=0;i<21;i++){
                            avatar.PoseResident(i*.1f,87,i*.09f,1,RealmMotion.Activity.Idle,0,.8f,0,.1f);
                            wings.AdvancePose(.1f);
                            avatar.BodyRenderer.BakeMesh(baked);
                            if(baked.vertexCount<=0||baked.vertices.Any(v=>float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.y)||float.IsInfinity(v.z)))throw new InvalidOperationException("Invalid Sky model native pose "+entry.Id);
                        }
                    }finally{UnityEngine.Object.DestroyImmediate(baked);}
                }
                VerifyGenericWings(palette);
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
