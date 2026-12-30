using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Distinct silhouettes for the existing Water interactions; render only.
    // No additional collision, behaviour, particles, light or material copies.
    public static class RealmWaterStationArt
    {
        public static readonly Color AirColor=new Color(.32f,.82f,1f);
        public static readonly Color AirEmission=new Color(.12f,.58f,.92f)*1.3f;
        public static readonly Color PowerColor=new Color(1f,.58f,.09f);
        public static readonly Color PowerEmission=new Color(.90f,.32f,.015f)*1.3f;
        static void Bubble(Transform root,Vector3 at,float diameter,DemoPalette p,MaterialPropertyBlock properties)
        {
            var bubble=Geometry.Ball("Air bubble",root,at,Vector3.one*diameter,p.glow);
            var renderer=bubble.GetComponent<Renderer>();
            renderer.SetPropertyBlock(properties);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        public static void Air(Transform root,Vector3 at,float diameter,DemoPalette p)
        {
            var marker=Geometry.Group("Blue air bubbles",root,at).transform;
            // Keep the familiar central sphere and two rising pearls. Use a
            // renderer override so the shared amber materials remain intact.
            var properties=new MaterialPropertyBlock();
            properties.SetColor("_BaseColor",AirColor);
            properties.SetColor("_EmissionColor",AirEmission);
            Bubble(marker,Vector3.zero,diameter,p,properties);
            Bubble(marker,new Vector3(diameter*.56f,diameter*.46f,0),diameter*.28f,p,properties);
            Bubble(marker,new Vector3(diameter*.26f,diameter*.76f,0),diameter*.18f,p,properties);
        }
        public static void Power(Transform root,Vector3 at,DemoPalette p)
        {
            // Warm amber remains the colour for HP/MP restoration; the
            // pointed stone is distinct from round air bubbles in monochrome.
            var jewel=Geometry.MeshObject("Amber restoration diamond",root,at,
                Geometry.Lathe("Restoration diamond",new[]{
                    new Vector2(.001f,-.27f),new Vector2(.26f,0),new Vector2(.001f,.27f)},4),p.glow);
            var renderer=jewel.GetComponent<Renderer>();
            var properties=new MaterialPropertyBlock();
            properties.SetColor("_BaseColor",PowerColor);
            properties.SetColor("_EmissionColor",PowerEmission);
            renderer.SetPropertyBlock(properties);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
