using UnityEngine;
namespace SealUnity
{
    /// Bounded additional-light pool for existing emissive fixtures. Nearest
    /// selection is throttled; only three transforms can ever illuminate. No
    /// shadow maps, particles, material clones, or per-frame collections.
    public sealed class RealmLanternLighting
    {
        readonly Transform owner;
        readonly GameObject root;
        readonly Light[] lamps=new Light[RealmLanternMath.Capacity];
        readonly RealmLanternSource[] current=new RealmLanternSource[RealmLanternMath.Capacity],desired=new RealmLanternSource[RealmLanternMath.Capacity],picked=new RealmLanternSource[RealmLanternMath.Capacity];
        readonly float[] fade=new float[RealmLanternMath.Capacity],ranks=new float[RealmLanternMath.Capacity];
        float until;int lastBudget=-1;
        public int ActiveCount{get{int n=0;foreach(var light in lamps)if(light&&light.isActiveAndEnabled)n++;return n;}}
        public RealmLanternSource Assigned(int index)=>index>=0&&index<current.Length?current[index]:null;
        public RealmLanternLighting(Transform owner,Transform parent)
        {
            this.owner=owner;root=Geometry.Group("Mobile local illumination pool",parent,Vector3.zero);
            for(int i=0;i<lamps.Length;i++){
                var lamp=Geometry.Group("Local point light "+i,root.transform,Vector3.zero).AddComponent<Light>();
                lamp.type=LightType.Point;lamp.shadows=LightShadows.None;lamp.renderMode=LightRenderMode.Auto;lamp.bounceIntensity=0;lamp.enabled=false;lamps[i]=lamp;
            }
        }
        bool Valid(RealmLanternSource s)=>s&&s.isActiveAndEnabled&&owner&&s.transform.IsChildOf(owner);
        bool Retained(RealmLanternSource s){for(int i=0;i<current.Length;i++)if(current[i]==s)return true;return false;}
        bool Chosen(RealmLanternSource s,int budget){for(int i=0;i<budget;i++)if(desired[i]==s)return true;return false;}
        void Select(Vector3 observer,bool surface,float daylight,int budget)
        {
            for(int i=0;i<lamps.Length;i++){picked[i]=desired[i]=null;ranks[i]=float.PositiveInfinity;}
            var list=RealmLanternSource.Active;
            for(int i=list.Count-1;i>=0;i--){
                var source=list[i];if(!source){list.RemoveAt(i);continue;}if(!Valid(source))continue;
                var profile=RealmLanternMath.Of(source.Kind);float power=RealmLanternMath.Power(profile,surface,daylight);
                float rank=RealmLanternMath.Rank((source.transform.position-observer).sqrMagnitude,profile,Retained(source),power);
                int next=RealmLanternMath.InsertAt(rank,ranks,budget);if(next<0)continue;
                for(int j=budget-1;j>next;j--){ranks[j]=ranks[j-1];picked[j]=picked[j-1];}
                ranks[next]=rank;picked[next]=source;
            }
            // Preserve slot identity for retained sources. Only newcomers
            // use empty slots; an assigned lamp fades before changing place.
            for(int i=0;i<budget;i++)for(int j=0;j<budget;j++)if(picked[j]&&picked[j]==current[i]){desired[i]=current[i];break;}
            for(int j=0;j<budget;j++){var s=picked[j];if(!s||Chosen(s,budget))continue;for(int i=0;i<budget;i++)if(!desired[i]){desired[i]=s;break;}}
        }
        void Clear(int i){current[i]=null;fade[i]=0;var l=lamps[i];if(l.intensity!=0)l.intensity=0;if(l.enabled)l.enabled=false;}
        void Assign(int i,RealmLanternSource source){
            current[i]=source;var profile=RealmLanternMath.Of(source.Kind);var light=lamps[i];
            light.transform.position=source.transform.position;light.color=new Color(profile.Red,profile.Green,profile.Blue);light.range=profile.Range;
        }
        public void Tick(Vector3 observer,bool surface,float daylight,int quality,float dt,float time)
        {
            if(!root)return;
            int budget=RealmLanternMath.Budget(quality);until-=Mathf.Max(0,dt);
            if(until<=0||lastBudget!=budget){Select(observer,surface,daylight,budget);until=RealmLanternMath.SelectionInterval;lastBudget=budget;}
            for(int i=0;i<lamps.Length;i++){
                var light=lamps[i];if(i>=budget){Clear(i);continue;} // hard budget cap even during quality changes
                if(!Valid(current[i]))Clear(i);
                if(current[i]&&current[i]!=desired[i]){
                    fade[i]=RealmLanternMath.Fade(fade[i],false,dt);
                    if(fade[i]<=.0001f)Clear(i);
                }
                if(!current[i]&&Valid(desired[i]))Assign(i,desired[i]);
                var source=current[i];if(!source)continue;
                if(source==desired[i])fade[i]=RealmLanternMath.Fade(fade[i],true,dt);
                var profile=RealmLanternMath.Of(source.Kind);float power=RealmLanternMath.Power(profile,surface,daylight);
                var pos=source.transform.position;if((light.transform.position-pos).sqrMagnitude>.000001f)light.transform.position=pos;
                float intensity=power*fade[i]*RealmLanternMath.Flicker(profile,time,unchecked((uint)source.GetInstanceID()));
                if(Mathf.Abs(light.intensity-intensity)>.002f)light.intensity=intensity;
                bool enabled=intensity>.015f;if(light.enabled!=enabled)light.enabled=enabled;
            }
        }
        public void Dispose(){if(!root)return;for(int i=0;i<lamps.Length;i++)Clear(i);root.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(root);else UnityEngine.Object.DestroyImmediate(root);}
    }
}
