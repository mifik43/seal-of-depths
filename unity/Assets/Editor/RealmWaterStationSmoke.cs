using System;
using UnityEngine;

namespace SealUnity.Editor
{
    public static class RealmWaterStationSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Water station smoke: "+what);}
        // SetColor/GetColor converts sRGB to linear and back in this project.
        // Compare by channel, not Unity's vector-equality epsilon.
        static bool NearColor(Color a,Color b)=>Mathf.Abs(a.r-b.r)<.001f&&Mathf.Abs(a.g-b.g)<.001f&&Mathf.Abs(a.b-b.b)<.001f&&Mathf.Abs(a.a-b.a)<.001f;
        public static void Verify()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(palette&&palette.glow,"generated glow material");
            var warm=palette.glow.GetColor("_BaseColor");var emission=palette.glow.GetColor("_EmissionColor");
            Check(warm.r>warm.b&&emission.r>emission.b&&emission.r>.01f,"unchanged warm base and nonblack amber emission "+warm+" / "+emission);
            var flags=palette.glow.globalIlluminationFlags;
            Check((flags&MaterialGlobalIlluminationFlags.AnyEmissive)!=0&&(flags&MaterialGlobalIlluminationFlags.EmissiveIsBlack)==0&&palette.glow.IsKeywordEnabled("_EMISSION"),"durable URP emission keyword and flags after import: "+flags);
            var root=new GameObject("Isolated visual water stations");
            Mesh diamond=null;
            try{
                foreach(float d in new[]{.7f,.50f}){
                    var air=Geometry.Group("Air",root.transform,Vector3.zero);
                    RealmWaterStationArt.Air(air.transform,new Vector3(0,1.15f,0),d,palette);
                    var item=DemoInteractable.Bind(air,DemoInteraction.AirPocket,"Источник воздуха",new Vector3(0,1,0),new Vector3(1.6f,2,1.6f));
                    var renderers=air.GetComponentsInChildren<Renderer>(true);Check(renderers.Length==3,"three round bubbles");
                    var props=new MaterialPropertyBlock();
                    foreach(var renderer in renderers){
                        renderer.GetPropertyBlock(props);
                        Check(renderer.sharedMaterial==palette.glow&&NearColor(props.GetColor("_BaseColor"),RealmWaterStationArt.AirColor)&&NearColor(props.GetColor("_EmissionColor"),RealmWaterStationArt.AirEmission),"cyan override on shared unchanged material");
                        Check(renderer.GetComponent<MeshFilter>().sharedMesh&&renderer.name=="Air bubble","round bubble mesh");
                    }
                    var colliders=air.GetComponentsInChildren<Collider>(true);
                    Check(colliders.Length==1&&item.action==DemoInteraction.AirPocket&&colliders[0].isTrigger,"existing air trigger only");
                    var box=(BoxCollider)colliders[0];Check(box.center==new Vector3(0,1,0)&&box.size==new Vector3(1.6f,2,1.6f),"same air interaction volume");
                }
                var power=Geometry.Group("Power",root.transform,Vector3.zero);
                RealmWaterStationArt.Power(power.transform,new Vector3(0,1.15f,0),palette);
                var heal=DemoInteractable.Bind(power,DemoInteraction.Heal,"Святилище · восстановление",new Vector3(0,1,0),new Vector3(1.6f,2,1.6f));
                var shape=power.GetComponentInChildren<MeshFilter>();diamond=shape.sharedMesh;
                Check(shape.name=="Amber restoration diamond"&&diamond.vertexCount==15,"faceted four-sided stone");
                var jewel=shape.GetComponent<Renderer>();var powerProps=new MaterialPropertyBlock();jewel.GetPropertyBlock(powerProps);
                Check(jewel.sharedMaterial==palette.glow&&NearColor(powerProps.GetColor("_BaseColor"),RealmWaterStationArt.PowerColor)&&NearColor(powerProps.GetColor("_EmissionColor"),RealmWaterStationArt.PowerEmission),"saturated amber override on same shared material");
                Check(power.GetComponentsInChildren<Collider>(true).Length==1&&heal.action==DemoInteraction.Heal,"existing restoration trigger only");
                Check(palette.glow.GetColor("_BaseColor")==warm&&palette.glow.GetColor("_EmissionColor")==emission&&palette.glow.globalIlluminationFlags==flags&&palette.glow.IsKeywordEnabled("_EMISSION"),"unrelated warm materials and emission state untouched");
                Check(DemoHud.InteractionTitle(DemoInteraction.AirPocket,"",null)=="Набрать воздух"&&DemoHud.InteractionTitle(DemoInteraction.Heal,"",null)=="Восстановить силы","existing distinct action text");
            }finally{UnityEngine.Object.DestroyImmediate(root);if(diamond)UnityEngine.Object.DestroyImmediate(diamond);}
            Debug.Log("Native water station smoke: cyan bubble cluster and amber diamond, unchanged shared material, original triggers and action labels.");
        }
    }
}
