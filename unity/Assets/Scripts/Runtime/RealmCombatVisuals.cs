using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Bounded world-space, cosmetic-only effects. One material and three shared
    // meshes; no lights, colliders, physics, per-strike mesh or texture allocation.
    public sealed class RealmCombatVisuals : MonoBehaviour
    {
        public const int Capacity=12;
        static readonly int Tint=Shader.PropertyToID("_Tint");
        sealed class Slot {public GameObject Node;public MeshFilter Mesh;public MeshRenderer Renderer;public MaterialPropertyBlock Props;public Color Colour;public float Age,Delay,Life,Start,End;}
        readonly Slot[] slots=new Slot[Capacity];
        Material material;Mesh slash,burst,halo;int cursor;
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
            material=new Material(shader){name="Shared combat ink"};slash=Ribbon(false);halo=Ribbon(true);burst=SparkBurst();return true;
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
        static Mesh Make(string name,List<Vector3> v,List<Color> c,List<int> t){var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateBounds();return mesh;}
        void Spawn(Mesh mesh,Vector3 at,Quaternion rotation,Color colour,float start,float end,float life,float delay=0)
        {
            var s=slots[cursor];if(s==null){
                s=new Slot{Node=new GameObject("Combat ink effect"),Props=new MaterialPropertyBlock()};slots[cursor]=s;s.Node.transform.SetParent(transform,false);
                s.Mesh=s.Node.AddComponent<MeshFilter>();s.Renderer=s.Node.AddComponent<MeshRenderer>();s.Renderer.sharedMaterial=material;s.Renderer.shadowCastingMode=ShadowCastingMode.Off;s.Renderer.receiveShadows=false;
            }
            cursor=(cursor+1)%Capacity;s.Node.SetActive(true);s.Mesh.sharedMesh=mesh;s.Node.transform.SetPositionAndRotation(at,rotation);s.Node.transform.localScale=Vector3.one*start;
            s.Age=0;s.Delay=delay;s.Life=life;s.Start=start;s.End=end;s.Colour=colour;s.Renderer.enabled=delay<=0;Apply(s,0);
        }
        static void Apply(Slot s,float progress){
            float fade=Mathf.Clamp01(progress/.11f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1,progress)));
            var col=s.Colour;col.a*=fade;s.Props.SetColor(Tint,col);s.Renderer.SetPropertyBlock(s.Props);s.Node.transform.localScale=Vector3.one*Mathf.Lerp(s.Start,s.End,1-(1-progress)*(1-progress));
        }
        public void Strike(Vector3 hero,Vector3 target,DamageKind element,bool ranged,bool magic,bool critical)
        {
            if(!Setup())return;var col=Element(element);var dir=target-hero;dir.y=0;
            if(!ranged&&dir.sqrMagnitude>.0001f)Spawn(slash,hero,Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,-12),col,.72f,1.52f,.24f);
            Spawn(burst,target,Quaternion.identity,col,critical?.65f:.45f,critical?1.55f:1.1f,critical?.40f:.29f,ranged?(magic?.24f:.25f):.07f);
        }
        public void Heal(Vector3 feet){if(Setup())Spawn(halo,feet+Vector3.up*.045f,Quaternion.identity,new Color(.47f,1,.72f),.65f,1.65f,.7f);}
        void Update(){foreach(var s in slots){if(s==null||!s.Node.activeSelf)continue;s.Age+=Time.deltaTime;if(s.Age<s.Delay)continue;s.Renderer.enabled=true;float p=(s.Age-s.Delay)/s.Life;if(p>=1){s.Node.SetActive(false);continue;}Apply(s,Mathf.Clamp01(p));}}
        void OnDisable(){foreach(var s in slots)if(s!=null&&s.Node)s.Node.SetActive(false);}
        void OnDestroy(){Release(material);Release(slash);Release(burst);Release(halo);}
        static void Release(Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    }
}
