using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Original, fully volumetric feather sculpture. Four shared articulated
    // mesh groups per wing: secondaries, primary pinions and two covert layers.
    // Back of a humanoid rig faces -Z; no wing colliders are created.
    public sealed class RealmWings : MonoBehaviour
    {
        public bool Flying { get; set; }
        public bool Powerful { get; private set; }

        readonly Transform[] shoulders = new Transform[2];
        readonly Transform[] wrists = new Transform[2];
        float spread;
        float phase;

        sealed class WingMeshes
        {
            public Mesh inner, innerCover, outer, outerCover;
        }
        // Shared mesh templates for all sky residents, not rebuilt per NPC.
        static readonly WingMeshes[,] templates = new WingMeshes[2,2];

        public static RealmWings Create(Transform parent, DemoPalette p, bool powerful)
        {
            // The same builder serves worn wings and freestanding merchant
            // displays. During character replacement the old rig is inactive
            // until Destroy runs; skip it rather than attaching to dead bones.
            RealmVisualAvatar avatar=null;
            foreach(var candidate in parent.GetComponentsInChildren<RealmVisualAvatar>(true))
                if(candidate.gameObject.activeSelf){avatar=candidate;break;}
            var mount=avatar?avatar.UpperBackBone:parent;
            var offset=avatar?avatar.WingMountLocal(powerful):new Vector3(0,powerful?1.39f:1.35f,-.21f);
            float shoulderHalfWidth=avatar?avatar.WingShoulderHalfWidth(powerful):.145f;
            var obj = Geometry.Group(powerful ? "Imperial storm wings" : "Ivory sky wings", mount,offset);
            var wings = obj.AddComponent<RealmWings>();
            wings.Powerful = powerful;
            wings.phase = (obj.GetInstanceID() & 31) * .19f;
            float size = powerful ? 1.24f : 1f;
            Material feathers = powerful ? p.uniformBlue : p.ivory;
            Material coverts = powerful ? p.imperialGold : p.pale;
            for (int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                var mesh=templates[i,powerful?1:0];
                if(mesh==null || !mesh.inner)
                    templates[i,powerful?1:0]=mesh=BuildWing(sign,powerful);
                var shoulder=Geometry.Group("Feathered shoulder",obj.transform,new Vector3(sign*shoulderHalfWidth,0,0)).transform;
                shoulder.localScale=Vector3.one*size;
                wings.shoulders[i]=shoulder;
                Geometry.MeshObject("Layered secondary feathers",shoulder,Vector3.zero,mesh.inner,feathers);
                Geometry.MeshObject("Sculpted shoulder coverts",shoulder,Vector3.zero,mesh.innerCover,coverts);

                var wrist=Geometry.Group("Flexible feathered wrist",shoulder,new Vector3(sign*.67f,.27f,-.065f)).transform;
                wings.wrists[i]=wrist;
                Geometry.MeshObject("Long individual flight feathers",wrist,Vector3.zero,mesh.outer,feathers);
                Geometry.MeshObject("Overlapping primary coverts",wrist,Vector3.zero,mesh.outerCover,coverts);
            }
            wings.ApplyPose(0);
            return wings;
        }

        void Update()
        {
            float dt=Time.deltaTime;
            spread=Mathf.MoveTowards(spread,Flying?1:0,dt*(Flying?3.5f:2.6f));
            phase += dt*Mathf.Lerp(1.7f,8.5f,spread);
            ApplyPose(spread);
        }
        void ApplyPose(float amount)
        {
            // Each mirrored shoulder folds backwards around the character's
            // shoulder blade, then the wrist follows with a slight phase lag.
            float wave=Mathf.Sin(phase), wristWave=Mathf.Sin(phase-.65f);
            for (int i=0;i<2;i++)
            {
                if(!shoulders[i]||!wrists[i])continue;
                int side=i==0?-1:1;
                float flap=Mathf.Lerp(1.7f,29f,amount)*wave;
                float shoulderYaw=Mathf.Lerp(60f,8f,amount)+wave*2.7f;
                float shoulderPitch=Mathf.Lerp(-8f,5f,amount);
                shoulders[i].localRotation=Quaternion.Euler(shoulderPitch,side*shoulderYaw,side*(Mathf.Lerp(-28f,-3f,amount)+flap));
                wrists[i].localRotation=Quaternion.Euler(wristWave*3.5f,side*Mathf.Lerp(24f,7f,amount),
                    side*(Mathf.Lerp(-12f,5f,amount)+wristWave*Mathf.Lerp(1.3f,15f,amount)));
            }
        }

        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        static WingMeshes BuildWing(int sign,bool powerful)
        {
            var inner=new FeatherMesh(sign);
            var innerCover=new FeatherMesh(sign,true);
            var outer=new FeatherMesh(sign);
            var outerCover=new FeatherMesh(sign,true);
            float extra=powerful?1.09f:1f;

            // Proximal coverts start inside the shoulder-blade socket and
            // sweep outward into the first flight feathers. They are part of
            // the same shared covert mesh, not a floating extra renderer.
            for(int i=0;i<3;i++)
            {
                float t=i/2f;
                innerCover.Feather(V(-.105f+t*.028f,.055f-t*.08f,.055f),
                    V(.21f+t*.038f,-.03f-t*.13f,-.042f),.078f-.008f*t,.031f,-.018f,.024f);
            }

            // Eight rounded secondaries overlap from the shoulder to the
            // wrist, with their tips sweeping down the back.
            for(int i=0;i<8;i++)
            {
                float t=i/7f;
                var from=V(.055f+t*.56f,.03f+t*.26f,-.045f+t*.025f);
                var to=V(.075f+t*.61f,-.50f-t*.21f,-.095f-t*.055f);
                inner.Feather(from,to,.104f-.015f*t,.031f,-.025f,.040f);
                // Smaller overlapping front and rear coverts conceal each
                // shaft's root and form a separate scalloped silhouette.
                innerCover.Feather(from+V(-.025f,.026f,.024f),
                    Vector3.Lerp(from,to,.48f)+V(.02f,.01f,.03f),.078f,.025f,-.012f,.026f);
                innerCover.Feather(from+V(-.01f,.016f,-.045f),
                    Vector3.Lerp(from,to,.40f)+V(.02f,0,-.045f),.074f,.023f,.015f,.020f);
            }
            // Distinctly separated, swept primaries. Outer end forms the wing's
            // crown; lower primaries taper towards the secondaries.
            var ends=new[]{
                V(1.00f,.46f,-.18f), V(1.12f,.18f,-.19f), V(1.08f,-.10f,-.19f),
                V(.98f,-.35f,-.18f), V(.82f,-.58f,-.16f), V(.61f,-.76f,-.14f),
                V(.36f,-.88f,-.12f), V(.11f,-.93f,-.105f), V(-.105f,-.84f,-.083f)};
            for(int i=0;i<ends.Length;i++)
            {
                float t=i/(ends.Length-1f);
                var from=V(.045f-.17f*t,.055f-.16f*t,-.038f-.02f*t);
                var to=ends[i]*extra;
                outer.Feather(from,to,.12f-.028f*t,.033f,.06f-.095f*t,.075f);
                // Two sculpted covert layers partly wrap the wing's wrist.
                var mid=Vector3.Lerp(from,to,.48f);
                outerCover.Feather(from+V(.005f,.017f,.035f),mid+V(0,.01f,.055f),
                    .085f,.025f,.028f,.03f);
                outerCover.Feather(from+V(0,.013f,-.05f),Vector3.Lerp(from,to,.37f)+V(-.005f,0,-.055f),
                    .072f,.023f,-.012f,.017f);
            }
            return new WingMeshes{
                inner=inner.Bake("Sky wing secondary feathers"),
                innerCover=innerCover.Bake("Sky wing shoulder coverts"),
                outer=outer.Bake("Sky wing primary feathers"),
                outerCover=outerCover.Bake("Sky wing wrist coverts")
            };
        }

        sealed class FeatherMesh
        {
            readonly int Rings,Sides;
            readonly int mirror;
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> triangles=new List<int>();
            public FeatherMesh(int side,bool small=false){mirror=side;Rings=small?5:7;Sides=small?6:8;}
            void Vertex(Vector3 p,Vector2 tex)
            {
                p.x*=mirror;
                vertices.Add(p);uv.Add(tex);
            }
            void Tri(int a,int b,int c)
            {
                if(mirror<0){triangles.Add(a);triangles.Add(c);triangles.Add(b);}
                else{triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            }

            // Seven (five for small coverts) curved elliptical sections. Rounded
            // front and underside meet at narrow sealed tips, giving a real
            // quill-like cross-section rather than a planar sprite.
            public void Feather(Vector3 from,Vector3 to,float halfWidth,float thickness,float bend,float arch)
            {
                var direction=to-from;
                var normal=new Vector3(direction.y,-direction.x,0).normalized;
                int start=vertices.Count;
                for(int row=0;row<Rings;row++)
                {
                    float t=row/(Rings-1f);
                    float swell=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.72f)*(1.12f-.36f*t);
                    float w=halfWidth*Mathf.Max(.035f,swell);
                    float h=thickness*Mathf.Max(.055f,swell);
                    var center=Vector3.Lerp(from,to,t)+normal*(bend*Mathf.Sin(Mathf.PI*t));
                    center.z+=arch*Mathf.Sin(Mathf.PI*t);
                    for(int j=0;j<Sides;j++)
                    {
                        float a=j*Mathf.PI*2/Sides;
                        // Slight off-centre ridge produces the feather's gently
                        // asymmetric convex face; the back remains smooth.
                        float lateral=Mathf.Cos(a),depth=Mathf.Sin(a);
                        var p=center+normal*(lateral*w)+Vector3.forward*(depth*h*(1-.18f*lateral));
                        Vertex(p,new Vector2(j/(float)Sides,t));
                    }
                }
                for(int row=0;row<Rings-1;row++)
                for(int j=0;j<Sides;j++)
                {
                    int a=start+row*Sides+j,b=start+(row+1)*Sides+j;
                    int c=start+row*Sides+(j+1)%Sides,d=start+(row+1)*Sides+(j+1)%Sides;
                    Tri(a,b,c);Tri(c,b,d);
                }
                // Cap both tips using the shared ring vertices, no open edges.
                int baseCenter=vertices.Count;Vertex(from,new Vector2(.5f,0));
                int endCenter=vertices.Count;Vertex(to,new Vector2(.5f,1));
                for(int j=0;j<Sides;j++)
                {
                    int next=(j+1)%Sides;
                    Tri(baseCenter,start+j,start+next);
                    int last=start+(Rings-1)*Sides;
                    Tri(endCenter,last+next,last+j);
                }
            }
            public Mesh Bake(string name)=>Geometry.Make(name,vertices,uv,triangles);
        }
    }
}
