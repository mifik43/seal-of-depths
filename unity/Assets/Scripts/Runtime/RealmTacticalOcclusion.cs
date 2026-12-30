using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Transparent view-only cutaway. Collision, enemy sight, quests, lighting,
    // the real material assets and saved positions are left untouched.
    public sealed class RealmTacticalOcclusion
    {
        sealed class Entry {
            public Renderer renderer;
            public Material[] original,transparent;
            public Color[] colors;
            public bool priorHidden,fallback;
            public float alpha=1;
        }
        readonly Dictionary<Renderer,Entry> entries=new Dictionary<Renderer,Entry>();
        readonly HashSet<Renderer> seen=new HashSet<Renderer>();
        readonly Dictionary<Collider,Renderer[]> lookup=new Dictionary<Collider,Renderer[]>();
        readonly List<Renderer> remove=new List<Renderer>();
        public int Count=>entries.Count;
        public void Begin()=>seen.Clear();
        public static bool IsInvisibleBoundary(Collider col){
            if(!col)return false;
            string label=col.gameObject.name;
            bool explicitBoundary=label.IndexOf("boundary collider",System.StringComparison.OrdinalIgnoreCase)>=0||label=="Province frontier"||label=="Scenery collider";
            return explicitBoundary&&col.bounds.size.y>=10&&Mathf.Max(col.bounds.size.x,col.bounds.size.z)>=12&&!col.GetComponent<Renderer>();
        }
        static bool IsGround(Collider col){
            var b=col.bounds.size;
            return b.x>=18&&b.z>=18&&b.y<Mathf.Max(b.x,b.z)*.35f;
        }
        static Renderer[] Candidate(Collider blocker){
            if(!blocker||IsGround(blocker)||blocker.GetComponentInParent<DemoEnemy>()||blocker.GetComponentInParent<DemoInteractable>())return null;
            var exact=blocker.GetComponent<Renderer>();if(exact)return new[]{exact};
            var own=blocker.GetComponentsInChildren<Renderer>(false);if(own.Length>0&&own.Length<=16)return own;
            var parent=blocker.transform.parent;
            if(!parent)return null;
            // Colliders in authored architecture and walls are renderer-less
            // siblings. Never fade a whole region or arbitrary scene subtree.
            string label=blocker.name;
            // Pilot has three native PBR LOD tiers; explicit building-only
            // whitelist admits their renderers without fading the district
            // or increasing the ordinary 16-sibling lookup limit. The
            // existing 48-entry global cap still bounds temporary materials.
            if(label.StartsWith("Russian architecture collision | ",System.StringComparison.Ordinal)){
                var lod=parent.GetComponent<LODGroup>();
                if(!lod||!parent.name.StartsWith("Russian ",System.StringComparison.Ordinal))return null;
                var tiers=lod.GetLODs();if(tiers.Length!=3)return null;
                var set=new List<Renderer>(45);
                foreach(var tier in tiers){
                    if(tier.renderers.Length<1||tier.renderers.Length>15)return null;
                    foreach(var rr in tier.renderers)if(rr&&rr.transform.IsChildOf(parent))set.Add(rr);else return null;
                }
                return set.Count<=45?set.ToArray():null;
            }
            bool architectural=label.Contains("Independent grounded building collision")||label=="Solid scenery collider"||label=="Scenery collider";
            if(!architectural)return null;
            var siblings=parent.GetComponentsInChildren<Renderer>(false);
            if(siblings.Length==0||siblings.Length>16)return null;
            var bounds=siblings[0].bounds;foreach(var r in siblings)bounds.Encapsulate(r.bounds);
            return Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z))<=40?siblings:null;
        }
        static bool Supports(Material m)=>m&&m.HasProperty("_Surface")&&m.HasProperty("_BaseColor")&&m.HasProperty("_SrcBlend")&&m.HasProperty("_DstBlend")&&m.HasProperty("_ZWrite");
        static Material TransparentCopy(Material original){
            var m=new Material(original){name=original.name+" · tactical cutaway",renderQueue=(int)RenderQueue.Transparent};
            m.SetFloat("_Surface",1);if(m.HasProperty("_Blend"))m.SetFloat("_Blend",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
            if(m.HasProperty("_SrcBlendAlpha"))m.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
            if(m.HasProperty("_DstBlendAlpha"))m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            if(m.HasProperty("_AlphaClip"))m.SetFloat("_AlphaClip",0);
            m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("ShadowCaster",false);m.SetShaderPassEnabled("DepthOnly",false);
            return m;
        }
        bool Mark(Renderer renderer){
            if(!renderer||!renderer.gameObject.activeInHierarchy)return false;
            if(entries.ContainsKey(renderer)){seen.Add(renderer);return true;}
            if(entries.Count>=48)return false;
            seen.Add(renderer);
            var item=new Entry{renderer=renderer,priorHidden=renderer.forceRenderingOff,original=renderer.sharedMaterials};
            item.fallback=item.original.Length==0;foreach(var m in item.original)if(!Supports(m))item.fallback=true;
            if(!item.priorHidden&&!item.fallback){
                item.transparent=new Material[item.original.Length];item.colors=new Color[item.original.Length];
                for(int i=0;i<item.original.Length;i++){item.colors[i]=item.original[i].GetColor("_BaseColor");item.transparent[i]=TransparentCopy(item.original[i]);}
                renderer.sharedMaterials=item.transparent;
            }else if(!item.priorHidden)renderer.forceRenderingOff=true;
            entries[renderer]=item;return true;
        }
        public bool Handle(Collider blocker){
            if(!blocker)return false;
            if(IsInvisibleBoundary(blocker))return true;
            if(!lookup.TryGetValue(blocker,out var rs)){if(lookup.Count>=128)lookup.Clear();rs=Candidate(blocker);lookup[blocker]=rs;}
            if(rs==null)return false;
            bool accepted=false,all=true;
            foreach(var r in rs)if(r&&r.gameObject.activeInHierarchy){bool marked=Mark(r);accepted|=marked;all&=marked;}
            return accepted&&all;
        }
        public void End(float dt){
            remove.Clear();
            foreach(var pair in entries){
                var item=pair.Value;var renderer=item.renderer;
                bool occluded=renderer&&renderer.gameObject.activeInHierarchy&&seen.Contains(renderer);
                if(!renderer){Release(item);remove.Add(pair.Key);continue;}
                if(item.fallback||item.priorHidden){if(!occluded){Release(item);remove.Add(pair.Key);}continue;}
                float alpha=Mathf.MoveTowards(item.alpha,occluded?.16f:1,Mathf.Max(0,dt)*(occluded?9:5));
                // TransparentCopy owns these temporary materials exclusively
                // for this entry; initial copies already retain the original
                // base color. Do not dirty unchanged shader properties every
                // tactical frame once the fade has reached its exact target.
                // Exact comparison preserves every intermediate fade sample.
                if(alpha!=item.alpha){
                    item.alpha=alpha;
                    for(int i=0;i<item.transparent.Length;i++){var c=item.colors[i];c.a*=alpha;item.transparent[i].SetColor("_BaseColor",c);}
                }
                if(!occluded&&item.alpha>=.999f){Release(item);remove.Add(pair.Key);}
            }
            foreach(var r in remove)entries.Remove(r);
        }
        static void Release(Entry entry){
            if(entry.renderer){
                entry.renderer.forceRenderingOff=entry.priorHidden;
                if(entry.transparent!=null)entry.renderer.sharedMaterials=entry.original;
            }
            if(entry.transparent!=null)foreach(var m in entry.transparent)if(m){if(Application.isPlaying)UnityEngine.Object.Destroy(m);else UnityEngine.Object.DestroyImmediate(m);}
        }
        public void Reset(){foreach(var e in entries.Values)Release(e);entries.Clear();seen.Clear();lookup.Clear();}
    }
}
