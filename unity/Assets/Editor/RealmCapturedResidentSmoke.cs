using System;using System.Linq;using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmCapturedResidentSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Captured resident native actor smoke: "+what);}
        static void VerifyNativeMaterials(RealmVisualAvatar a,int expectedBlend)
        {
            foreach(var skin in a.AuthoredRenderers){
                int cut=0,blend=0;foreach(var m in skin.sharedMaterials){
                    Check(m&&m.shader.name.Contains("Universal Render Pipeline/Lit"),"real native URP material");
                    if(m.GetFloat("_AlphaClip")>.5f){cut++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_ALPHATEST_ON"),"actual hair/eye alpha cutout");}
                    else if(m.GetFloat("_Surface")>.5f){blend++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),"actual fine hair/lash opacity");}
                    else Check(m.GetFloat("_Cull")==2,"native opaque backface culling, no double-sided workaround");
                }
                Check(cut==2&&blend==expectedBlend,"exact alpha material counts on each LOD");
            }
        }
        public static void Verify()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(palette,"existing palette");
            string motion=RealmCapturedResidentMotionSmoke.Verify(palette);
            var root=new GameObject("Native captured resident route fixture");root.SetActive(false);
            try{
                var game=root.AddComponent<DemoBootstrap>();var economy=new RealmEconomy();typeof(DemoBootstrap).GetProperty("Economy").SetValue(game,economy);
                var capital=Geometry.Group("Златовенец",root.transform,Vector3.zero);var npc=economy.GetNpc("gurt");Check(npc!=null&&npc.Profession==RealmProfession.Smith&&npc.Location==Kingdom.Earth,"same existing Gurt economy entry");
                RealmMarketActor.Build(game,palette,capital.transform,Kingdom.Earth,npc,new Vector3(4.3f,0,-14));
                var smith=capital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();Check(smith.AuthoredVariant==RealmAuthoredHuman.Variant.Smith&&smith.UsesCapturedWalk,"actual market Build selects new smith");
                Check(capital.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="gurt")==2,"shop and absence notice retain identity");
                Check(capital.GetComponentsInChildren<RealmTownActor>(true).Length==1&&capital.GetComponentsInChildren<CapsuleCollider>(true).Any(c=>Mathf.Abs(c.radius-.30f)<1e-5f&&Mathf.Abs(c.height-1.8f)<1e-5f),"unchanged actor controller and capsule");
                Check(smith.HammerGripSocket&&smith.HammerGripSocket.parent==smith.RightHand&&smith.HammerGripSocket.Find("Imperial equipment · hammer"),"existing native hammer now mounted in actual grasp");VerifyNativeMaterials(smith,3);
                var steppe=Geometry.Group("Пепельная степь",root.transform,Vector3.zero);RealmTownActor.AddRoadWorkers(steppe.transform,game,palette,Kingdom.Earth);
                var guards=steppe.GetComponentsInChildren<RealmVisualAvatar>(true);Check(guards.Length==2&&guards.Count(x=>x.AuthoredVariant==RealmAuthoredHuman.Variant.Guard&&x.UsesCapturedWalk)==1&&guards.Count(x=>!x.UsesAuthoredHuman)==1,"actual first Earth patrol only; courier unchanged");
                VerifyNativeMaterials(guards.Single(x=>x.AuthoredVariant==RealmAuthoredHuman.Variant.Guard),2);
                Check(steppe.GetComponentsInChildren<RealmTownActor>(true).Length==2&&steppe.GetComponentsInChildren<CapsuleCollider>(true).Length==2,"both existing road actor identities and capsules");
                foreach(var realm in new[]{Kingdom.Sky,Kingdom.Water,Kingdom.Underground})Check(RealmAuthoredHuman.RoadPilot(realm,0)==RealmAuthoredHuman.Variant.Legacy,"other kingdoms unchanged");
                Check(RealmAuthoredHuman.MarketPilot("ivor")==RealmAuthoredHuman.Variant.Legacy&&RealmAuthoredHuman.MarketPilot("gurt")==RealmAuthoredHuman.Variant.Smith,"only existing Gurt changes");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native captured residents: "+motion+"; actual market and Earth patrol creation gates passed.");
        }
    }
}
