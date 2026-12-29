using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Bounded world-space, cosmetic-only effects. One material and five shared
    // meshes; no lights, colliders, physics, per-strike mesh or texture allocation.
    public sealed class RealmCombatVisuals : MonoBehaviour
    {
        public const int Capacity=12;
        static readonly int Tint=Shader.PropertyToID("_Tint");
        sealed class Slot {public GameObject Node;public MeshFilter Mesh;public MeshRenderer Renderer;public MaterialPropertyBlock Props;public Color Colour;public float Age,Delay,Life,Start,End;public bool Travel,Spin;public Vector3 From,To;public Quaternion Rotation;}
        readonly Slot[] slots=new Slot[Capacity];
        Material material;Mesh slash,burst,halo,arrow,bolt;int cursor;
        public static Color Element(DamageKind kind)
        {
            switch(kind){case DamageKind.Fire:return new Color(1,.32f,.08f);case DamageKind.Water:return new Color(.26f,.77f,1);case DamageKind.Light:return new Color(1,.88f,.48f);case DamageKind.Wind:return new Color(.48f,1,.76f);case DamageKind.Heavy:return new Color(1,.47f,.20f);default:return new Color(1,.78f,.36f);}
        }
        public static RealmCombatVisuals For(Transform host)
        {
            var fx=host.GetComponent<RealmCombatVisuals>();return fx?fx:host.gameObject.AddComponent<RealmCombatVisuals>();
        }
        bool Setup(){
            if(material)return true;
            var shader=Resources.Load<Shader>("Shaders/CombatInk");if(!shader||!shader.isSupported)return false;
            material=new Material(shader){name="Shared combat ink"};slash=Ribbon(false);halo=Ribbon(true);burst=SparkBurst();arrow=Projectile(false);bolt=Projectile(true);return true;
        }
        public static Mesh Ribbon(bool circle)
        {
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();int segments=circle?36:28;
            for(int i=0;i<=segments;i++){
                float u=i/(float)segments,a=(circle?u*360:-80+u*160)*Mathf.Deg2Rad;
                float taper=circle?1:Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),.7f);
                float radius=circle?.8f:1.02f+.19f*u,width=(circle?.10f:.20f)*taper;
                for(int j=0;j<3;j++){
                    float r=radius+(j-1)*width;
                    v.Add(new Vector3(Mathf.Sin(a)*r,circle?0:.15f*Mathf.Sin(a),Mathf.Cos(a)*r));
                    c.Add(new Color(j==1?1:0,1,1,j==1?taper:0));
                }
                if(i==segments)continue;int n=i*3;for(int j=0;j<2;j++){t.Add(n+j);t.Add(n+j+3);t.Add(n+j+1);t.Add(n+j+1);t.Add(n+j+3);t.Add(n+j+4);}
            }
            return Make(circle?"Ground healing halo":"Tapered sabre ink",v,c,t);
        }
        public static Mesh SparkBurst()
        {
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            for(int i=0;i<10;i++){
                float a=i*2.399963f;float y=(i%3-1)*.52f;
                var dir=new Vector3(Mathf.Cos(a),y,Mathf.Sin(a)).normalized;
                var tangent=Vector3.Cross(dir,Vector3.up).normalized;
                var side=Vector3.Cross(dir,tangent).normalized;
                float length=.48f+(i%4)*.105f;float width=.065f+(i%3)*.016f;
                foreach(var axis in new[]{tangent,side}){
                    int n=v.Count;v.Add(dir*.08f);v.Add(dir*.24f+axis*width);v.Add(dir*length);v.Add(dir*.24f-axis*width);v.Add(dir*.24f);
                    c.Add(new Color(1,1,1,0));c.Add(new Color(0,1,1,0));c.Add(new Color(0,1,1,0));c.Add(new Color(0,1,1,0));c.Add(Color.white);
                    for(int j=0;j<4;j++){t.Add(n+j);t.Add(n+(j+1)%4);t.Add(n+4);}
                }
            }
            return Make("Crossed impact sparks",v,c,t);
        }
        // Each bolt uses two perpendicular tapered strips. The tip is local
        // Z=0, so its travel endpoint and the impact origin are identical.
        // Unlike a TrailRenderer this is a shared mesh with a fixed tail budget.
        public static Mesh Projectile(bool magic)
        {
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            // readable arrowhead + narrow shaft + fletching, or bright pointed
            // rune core with a long luminous taper. Invisible outer vertices
            // allow soft additive edges without a texture or particle system.
            float[] z=magic?new[]{-1.10f,-.78f,-.40f,-.26f,-.12f,0f}:new[]{-.72f,-.63f,-.49f,-.23f,-.21f,-.01f,0f};
            float[] w=magic?new[]{0f,.035f,.055f,.145f,.115f,0f}:new[]{0f,.105f,.026f,.024f,.112f,.018f,0f};
            float[] alpha=magic?new[]{0f,.28f,.65f,.92f,1f,1f}:new[]{0f,.75f,.85f,.95f,1f,1f,1f};
            foreach(var axis in new[]{Vector3.right,Vector3.up}){
                int start=v.Count;
                for(int i=0;i<z.Length;i++){
                    // Five across means the narrow bright core has a real width,
                    // while the transparent last edge softens the silhouette.
                    for(int j=0;j<5;j++){
                        float u=(j-2)*.5f;
                        v.Add(new Vector3(0,0,z[i])+axis*(w[i]*u));
                        float a=j==0||j==4?0:alpha[i]*(j==2?1:.7f);
                        c.Add(new Color(j==2?1:0,1,1,a));
                    }
                    if(i==z.Length-1)continue;
                    int n=start+i*5;for(int j=0;j<4;j++){
                        t.Add(n+j);t.Add(n+j+5);t.Add(n+j+1);t.Add(n+j+1);t.Add(n+j+5);t.Add(n+j+6);
                    }
                }
            }
            if(magic){
                // Two original helical rune streamers wrap the solid core.
                // They share the same mesh/material and rotate with the bolt.
                for(int strand=0;strand<2;strand++){
                    int start=v.Count;const int segments=8;
                    for(int i=0;i<=segments;i++){
                        float u=i/(float)segments,a=(u*2+strand)*Mathf.PI;
                        float taper=Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),radius=.035f+.111f*taper;
                        var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                        for(int j=0;j<3;j++){
                            v.Add(radial*(radius+(j-1)*.025f*taper)+new Vector3(0,0,-.98f+.84f*u));
                            c.Add(new Color(j==1?1:0,1,1,j==1?taper*.83f:0));
                        }
                        if(i==segments)continue;
                        int n=start+i*3;for(int j=0;j<2;j++){
                            t.Add(n+j);t.Add(n+j+3);t.Add(n+j+1);t.Add(n+j+1);t.Add(n+j+3);t.Add(n+j+4);
                        }
                    }
                }
            }
            return Make(magic?"Elemental rune bolt":"Forged arrow ink",v,c,t);
        }
        // Cosmetic only; damage and resource consumption have already happened.
        // The impact delay MUST match the projectile life, for all distances.
        public static float FlightTime(float distance,bool magic)=>magic?Mathf.Clamp(.13f+distance*.013f,.14f,.26f):Mathf.Clamp(.10f+distance*.015f,.12f,.25f);
        public static float SwipeRoll(string weapon)=>weapon=="hammer"?-68f:weapon=="staff"?-43f:-12f;
        static Mesh Make(string name,List<Vector3> v,List<Color> c,List<int> t){var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateBounds();return mesh;}
        void Spawn(Mesh mesh,Vector3 at,Quaternion rotation,Color colour,float start,float end,float life,float delay=0,Vector3? destination=null,bool spin=false)
        {
            var s=slots[cursor];if(s==null){
                s=new Slot{Node=new GameObject("Combat ink effect"),Props=new MaterialPropertyBlock()};slots[cursor]=s;s.Node.transform.SetParent(transform,false);
                s.Mesh=s.Node.AddComponent<MeshFilter>();s.Renderer=s.Node.AddComponent<MeshRenderer>();s.Renderer.sharedMaterial=material;s.Renderer.shadowCastingMode=ShadowCastingMode.Off;s.Renderer.receiveShadows=false;
            }
            cursor=(cursor+1)%Capacity;s.Node.SetActive(true);s.Mesh.sharedMesh=mesh;s.Node.transform.SetPositionAndRotation(at,rotation);s.Node.transform.localScale=Vector3.one*start;
            s.Age=0;s.Delay=delay;s.Life=life;s.Start=start;s.End=end;s.Colour=colour;s.Travel=destination.HasValue;s.Spin=spin;s.From=at;s.To=destination??at;s.Rotation=rotation;s.Renderer.enabled=delay<=0;Apply(s,0);
        }
        static void Apply(Slot s,float progress){
            float fade=s.Travel?Mathf.Clamp01(progress/.14f):Mathf.Clamp01(progress/.11f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1,progress)));
            if(s.Travel)s.Node.transform.SetPositionAndRotation(Vector3.Lerp(s.From,s.To,progress),s.Rotation*Quaternion.AngleAxis(s.Spin?progress*150:0,Vector3.forward));
            var col=s.Colour;col.a*=fade;s.Props.SetColor(Tint,col);s.Renderer.SetPropertyBlock(s.Props);s.Node.transform.localScale=Vector3.one*Mathf.Lerp(s.Start,s.End,1-(1-progress)*(1-progress));
        }
        public void Strike(Vector3 hero,Vector3 start,Vector3 target,DamageKind element,bool ranged,bool magic,bool critical,string weapon,bool impact)
        {
            if(!Setup())return;var col=Element(element);var dir=target-hero;dir.y=0;
            float hitDelay=.07f;
            if(ranged){
                var flight=target-start;
                if(flight.sqrMagnitude>.0001f){
                    hitDelay=FlightTime(flight.magnitude,magic);
                    var up=Mathf.Abs(flight.normalized.y)>.98f?Vector3.forward:Vector3.up;
                    Spawn(magic?bolt:arrow,start,Quaternion.LookRotation(flight,up),col,magic?.78f:.84f,1f,hitDelay,0,target,magic);
                }else hitDelay=0;
            }else if(dir.sqrMagnitude>.0001f){
                // The class still determines melee/ranged rules. The sweep
                // uses the actual held shape only, never the damage class.
                Spawn(slash,hero,Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,SwipeRoll(weapon)),col,.72f,weapon=="hammer"?1.38f:1.52f,.24f);
            }
            if(!impact)return;
            Spawn(burst,target,Quaternion.identity,col,critical?.65f:.45f,critical?1.55f:1.1f,critical?.40f:.29f,hitDelay);
            // Extra ring is shared with the healer halo, bounded by the same
            // pool. No additional damage, light, collider or area of effect.
            if(critical||(!ranged&&weapon=="hammer"))Spawn(halo,target,Quaternion.identity,col,.30f,critical?1.35f:1.05f,.32f,hitDelay);
        }
        public void Heal(Vector3 feet){if(Setup())Spawn(halo,feet+Vector3.up*.045f,Quaternion.identity,new Color(.47f,1,.72f),.65f,1.65f,.7f);}
        void Update()=>Advance(Time.deltaTime);
        public void Advance(float dt){if(dt<0||float.IsNaN(dt)||float.IsInfinity(dt))return;foreach(var s in slots){if(s==null||!s.Node.activeSelf)continue;s.Age+=dt;if(s.Age<s.Delay)continue;s.Renderer.enabled=true;float p=(s.Age-s.Delay)/s.Life;if(p>=1){s.Node.SetActive(false);continue;}Apply(s,Mathf.Clamp01(p));}}
        public void Clear(){foreach(var s in slots)if(s!=null&&s.Node)s.Node.SetActive(false);}
        void OnDisable()=>Clear();
        void OnDestroy(){Release(material);Release(slash);Release(burst);Release(halo);Release(arrow);Release(bolt);}
        static void Release(Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    }
}
