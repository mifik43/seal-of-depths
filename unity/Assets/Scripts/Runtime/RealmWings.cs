using System;
using System.IO;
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
        // Read-only visual gate: no change to spreading, flight or fit.
        public bool FlightVisualFullyOpen=>Flying&&spread>=.98f&&(!embracing||embrace<=.001f);
        public float FlightVisualSpread=>spread;
        public float FlightVisualPhase=>phase;

        readonly Transform[] shoulders = new Transform[2];
        readonly Transform[] wrists = new Transform[2];
        readonly SkinnedMeshRenderer[,] feathers = new SkinnedMeshRenderer[2,4];
        float shoulderHalfWidth,backClearance,movementBackClearance,embrace;
        RealmVisualAvatar wearer;
        bool embracing;
        float spread;
        float phase;

        sealed class WingMeshes
        {
            public Mesh inner, innerCover, outer, outerCover;
        }
        // Shared mesh templates for all sky residents, not rebuilt per NPC.
        static readonly WingMeshes[,] templates = new WingMeshes[2,2];
        sealed class WrapAsset
        {
            public Vector3[][][] groups;public bool customRelaxed;
            public readonly WingMeshes[] templates=new WingMeshes[2];
        }
        static readonly Dictionary<string,WrapAsset> wraps=new Dictionary<string,WrapAsset>();
        static WrapAsset LoadWrap(RealmVisualAvatar avatar,bool powerful)
        {
            if(!avatar)return null;
            string key;
            if(avatar.UsesAuthoredHuman){if(!RealmSkyNpcRoster.Find(avatar.AuthoredVariant,out var entry)||entry.Powerful!=powerful)return null;key=entry.Id;}
            else key=avatar.WingGenericKey(powerful);
            string root=avatar.UsesAuthoredHuman?avatar.AuthoredResourceRoot:RealmAuthoredHuman.ResourceRoot;
            string cacheKey=root+key;
            if(wraps.TryGetValue(cacheKey,out var known))return known;
            var bytes=Resources.Load<TextAsset>(root+key+"_wingwrap");
            if(!bytes)return null;
            try{
                using(var stream=new MemoryStream(bytes.bytes))using(var reader=new BinaryReader(stream)){
                    uint magic=reader.ReadUInt32();int groups=reader.ReadByte(),stages=reader.ReadByte();
                    if(groups!=8||!((magic==0x31505757&&stages==4)||(magic==0x32505757&&stages==5)))throw new InvalidDataException("wing wrap format");
                    var data=new WrapAsset{groups=new Vector3[8][][],customRelaxed=stages==5};
                    for(int i=0;i<8;i++){
                        int n=reader.ReadUInt16();if(n<1||n>2500)throw new InvalidDataException("wing wrap vertex count");
                        data.groups[i]=new Vector3[stages][];
                        for(int j=0;j<stages;j++){
                            var points=new Vector3[n];for(int k=0;k<n;k++){
                                var v=V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                                if(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.y)||float.IsInfinity(v.z)||v.magnitude>3)throw new InvalidDataException("wing wrap vertex bounds");
                                points[k]=v;
                            }data.groups[i][j]=points;
                        }
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("wing wrap trailing bytes");
                    wraps.Add(cacheKey,data);return data;
                }
            }catch(Exception e){Debug.LogWarning("Wing wrap "+key+": "+e.Message+"; using fitted folded wings");return null;}
        }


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
            wings.shoulderHalfWidth=shoulderHalfWidth;
            wings.backClearance=avatar?avatar.WingBackClearance:.035f;
            wings.movementBackClearance=avatar?avatar.WingMovementBackClearance:wings.backClearance;
            wings.wearer=avatar;
            var wrap=LoadWrap(avatar,powerful);wings.embracing=wrap!=null;wings.embrace=wings.embracing?1:0;
            if(wrap!=null&&wrap.customRelaxed)wings.movementBackClearance=0;
            if(wings.embracing&&avatar)avatar.BindWingArt(wings);
            wings.phase = (obj.GetInstanceID() & 31) * .19f;
            float size = powerful ? 1.24f : 1f;
            Material feathers = powerful ? p.uniformBlue : p.ivory;
            Material coverts = powerful ? p.imperialGold : p.pale;
            for (int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                var mesh=wrap!=null?wrap.templates[i]:templates[i,powerful?1:0];
                if(mesh==null||!mesh.inner){
                    if(wrap!=null)wrap.templates[i]=mesh=BuildWing(sign,powerful,wrap.groups,i*4);
                    else templates[i,powerful?1:0]=mesh=BuildWing(sign,powerful);
                }
                var shoulder=Geometry.Group("Feathered shoulder",obj.transform,new Vector3(sign*shoulderHalfWidth,0,0)).transform;
                shoulder.localScale=Vector3.one*size;
                wings.shoulders[i]=shoulder;
                wings.feathers[i,0]=FeatherRenderer("Layered secondary feathers",shoulder,mesh.inner,feathers);
                wings.feathers[i,1]=FeatherRenderer("Sculpted shoulder coverts",shoulder,mesh.innerCover,coverts);

                var wrist=Geometry.Group("Flexible feathered wrist",shoulder,new Vector3(sign*.67f,.27f,-.065f)).transform;
                wings.wrists[i]=wrist;
                wings.feathers[i,2]=FeatherRenderer("Long individual flight feathers",wrist,mesh.outer,feathers);
                wings.feathers[i,3]=FeatherRenderer("Overlapping primary coverts",wrist,mesh.outerCover,coverts);
            }
            wings.ApplyPose(0);
            return wings;
        }

        void OnDestroy(){if(wearer)wearer.UnbindWingArt(this);}
        void Update()=>AdvancePose(Time.deltaTime);
        // Explicit visual timestep also lets the editor smoke verify the
        // actual flight/landing sequence without requiring Play mode.
        public void AdvancePose(float dt)
        {
            dt=Mathf.Max(0,dt);
            // Start by unwrapping from the body surface. Only then open the
            // wings to the flight silhouette, so no wing passes through its wearer.
            if(embracing){
                float wanted=Flying||spread>.001f?0:1-(wearer?wearer.WingGestureClearance:0);
                embrace=Mathf.MoveTowards(embrace,wanted,dt*(wanted<embrace?(Flying?6f:12f):4f));
            }
            spread=Mathf.MoveTowards(spread,Flying&&(!embracing||embrace<.0001f)?1:0,dt*(Flying?3.5f:2.6f));
            phase += dt*Mathf.Lerp(1.7f,8.5f,spread);
            ApplyPose(spread);
        }
        static SkinnedMeshRenderer FeatherRenderer(string name,Transform joint,Mesh mesh,Material mat)
        {
            var node=Geometry.Group(name,joint,Vector3.zero);
            var renderer=node.AddComponent<SkinnedMeshRenderer>();
            // One rigid joint, plus a shared feather-fold morph. No per-person
            // mesh copies, and the same eight renderer groups as before.
            renderer.sharedMesh=mesh;
            renderer.sharedMaterials=new[]{mat};
            renderer.bones=new[]{joint};renderer.rootBone=joint;
            renderer.localBounds=new Bounds(Vector3.zero,new Vector3(3.2f,3.2f,2.2f));
            return renderer;
        }
        static Vector3 OpenWrist(int side)=>V(side*.67f,.27f,-.065f);
        static Vector3 FoldWrist(int side)=>V(side*.035f,-.23f,-.045f);
        void ApplyPose(float amount)
        {
            // Smoothstep folds tips and wrist together, keeping the roots
            // seated while grounded and retaining the full flight silhouette.
            float open=Mathf.SmoothStep(0,1,amount);
            float wave=Mathf.Sin(phase), wristWave=Mathf.Sin(phase-.65f);
            for(int i=0;i<2;i++)
            {
                if(!shoulders[i]||!wrists[i])continue;
                int side=i==0?-1:1;
                shoulders[i].localPosition=V(side*shoulderHalfWidth*Mathf.Lerp(.72f,1,open),0,.017f*(1-open));
                float flap=29f*wave*open;
                float shoulderYaw=(8f+wave*2.7f)*open;
                shoulders[i].localRotation=Quaternion.Euler(5f*open,side*shoulderYaw,side*(-3f*open+flap));
                wrists[i].localPosition=Vector3.Lerp(FoldWrist(side),OpenWrist(side),open);
                wrists[i].localRotation=Quaternion.Euler(wristWave*3.5f*open,side*7f*open,
                    side*(5f+wristWave*15f)*open);
                for(int j=0;j<4;j++){
                    var feather=feathers[i,j];feather.SetBlendShapeWeight(0,100f*(1-open));
                    if(!embracing)feather.SetBlendShapeWeight(1,(100f*backClearance/.16f)*(1-open));
                    else {
                        // Four measured envelope-following stages, not a straight
                        // morph through the character's arms/chest.
                        float stage=4*embrace;
                        float foldedFactor=Mathf.Clamp01(1-stage);
                        feather.SetBlendShapeWeight(1,(100f*movementBackClearance/.16f)*(1-open)*foldedFactor);
                        for(int k=1;k<=4;k++)feather.SetBlendShapeWeight(1+k,100f*Mathf.Max(0,1-Mathf.Abs(stage-k))*(1-open));
                    }
                }
            }
        }

        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        static WingMeshes BuildWing(int sign,bool powerful,Vector3[][][] wrap=null,int offset=0)
        {
            var inner=new FeatherMesh(sign);
            var innerCover=new FeatherMesh(sign,true);
            var outer=new FeatherMesh(sign);
            var outerCover=new FeatherMesh(sign,true);
            float extra=powerful?1.09f:1f;
            // Corresponding folded feathers keep the same topology but are
            // nested like overlapping shingles along the back, rather than
            // compressing the outline of an open fan into thin spikes.
            var foldInner=new FeatherMesh(sign);var foldInnerCover=new FeatherMesh(sign,true);
            var foldOuter=new FeatherMesh(sign);var foldOuterCover=new FeatherMesh(sign,true);

            // Proximal coverts start inside the shoulder-blade socket and
            // sweep outward into the first flight feathers. They are part of
            // the same shared covert mesh, not a floating extra renderer.
            for(int i=0;i<3;i++)
            {
                float t=i/2f;
                innerCover.Feather(V(-.105f+t*.028f,.055f-t*.08f,.055f),
                    V(.21f+t*.038f,-.03f-t*.13f,-.042f),.078f-.008f*t,.031f,-.018f,.024f);
                foldInnerCover.Feather(V(-.048f+t*.034f,.08f-t*.025f,.012f),
                    V(-.035f+t*.065f,-.14f-t*.027f,-.021f),.037f,.011f,.008f,.009f);
            }

            // Eight rounded secondaries overlap from the shoulder to the
            // wrist, with their tips sweeping down the back.
            for(int i=0;i<8;i++)
            {
                float t=i/7f;
                var from=V(.055f+t*.56f,.03f+t*.26f,-.045f+t*.025f);
                var to=V(.075f+t*.61f,-.50f-t*.21f,-.095f-t*.055f);
                inner.Feather(from,to,.104f-.015f*t,.031f,-.025f,.040f);
                var ffrom=V(-.065f+t*.11f,.025f-t*.075f,-.025f-t*.018f);
                var fto=V(-.06f+t*.15f,-.36f-t*.10f,-.043f-t*.013f);
                foldInner.Feather(ffrom,fto,.043f-.008f*t,.013f,.007f,.010f);
                // Smaller overlapping front and rear coverts conceal each
                // shaft's root and form a separate scalloped silhouette.
                innerCover.Feather(from+V(-.025f,.026f,.024f),
                    Vector3.Lerp(from,to,.48f)+V(.02f,.01f,.03f),.078f,.025f,-.012f,.026f);
                innerCover.Feather(from+V(-.01f,.016f,-.045f),
                    Vector3.Lerp(from,to,.40f)+V(.02f,0,-.045f),.074f,.023f,.015f,.020f);
                foldInnerCover.Feather(ffrom+V(-.009f,.018f,.014f),Vector3.Lerp(ffrom,fto,.66f)+V(0,0,.012f),.030f,.010f,.004f,.008f);
                foldInnerCover.Feather(ffrom+V(0,.01f,-.019f),Vector3.Lerp(ffrom,fto,.62f)+V(0,0,-.018f),.029f,.010f,-.004f,.008f);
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
                var ffrom=V(.055f-.11f*t,.055f-t*.068f,-.008f-.012f*t);
                // Rounded, staggered ends form a slimmer tapered feather
                // stack with a broad shoulder and no loose projecting pins.
                var fto=V(.10f-.15f*t,-(.29f+.23f*Mathf.Sin(Mathf.PI*t*.78f)),-.045f+.013f*t);
                foldOuter.Feather(ffrom,fto,.042f-.008f*t,.013f,.009f-.009f*t,.010f);
                // Two sculpted covert layers partly wrap the wing's wrist.
                var mid=Vector3.Lerp(from,to,.48f);
                outerCover.Feather(from+V(.005f,.017f,.035f),mid+V(0,.01f,.055f),
                    .085f,.025f,.028f,.03f);
                outerCover.Feather(from+V(0,.013f,-.05f),Vector3.Lerp(from,to,.37f)+V(-.005f,0,-.055f),
                    .072f,.023f,-.012f,.017f);
                foldOuterCover.Feather(ffrom+V(.006f,.02f,.017f),Vector3.Lerp(ffrom,fto,.64f)+V(.004f,0,.010f),.028f,.010f,.005f,.008f);
                foldOuterCover.Feather(ffrom+V(0,.015f,-.021f),Vector3.Lerp(ffrom,fto,.60f)+V(0,0,-.017f),.028f,.010f,-.006f,.008f);
            }
            return new WingMeshes{
                inner=inner.Bake("Sky wing secondary feathers",foldInner,false,wrap==null?null:wrap[offset]),
                innerCover=innerCover.Bake("Sky wing shoulder coverts",foldInnerCover,false,wrap==null?null:wrap[offset+1]),
                outer=outer.Bake("Sky wing primary feathers",foldOuter,true,wrap==null?null:wrap[offset+2]),
                outerCover=outerCover.Bake("Sky wing wrist coverts",foldOuterCover,true,wrap==null?null:wrap[offset+3])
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
            // Both states share topology, UVs and vertex order. Delta normals
            // are authored from the gathered surface, not the open fan.
            Vector3[] Normals(IList<Vector3> pos)
            {
                var result=new Vector3[pos.Count];
                for(int i=0;i<triangles.Count;i+=3){int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    var n=Vector3.Cross(pos[b]-pos[a],pos[c]-pos[a]);result[a]+=n;result[b]+=n;result[c]+=n;}
                for(int i=0;i<result.Length;i++)result[i]=result[i].normalized;
                return result;
            }
            public Mesh Bake(string name,FeatherMesh fold,bool outer=false,Vector3[][] wrap=null)
            {
                var mesh=Geometry.Make(name,vertices,uv,triangles);
                var folded=wrap!=null&&wrap.Length==5?new List<Vector3>(wrap[0]):fold.vertices;var delta=new Vector3[vertices.Count];
                if(folded.Count!=vertices.Count||fold.triangles.Count!=triangles.Count)throw new System.InvalidOperationException("Mismatched feather fold topology");
                var weights=new BoneWeight[vertices.Count];
                for(int i=0;i<vertices.Count;i++){
                    delta[i]=folded[i]-vertices[i];weights[i]=new BoneWeight{boneIndex0=0,weight0=1};
                }
                var originalNormals=Normals(vertices);var normalDelta=Normals(folded);
                for(int i=0;i<normalDelta.Length;i++)normalDelta[i]-=originalNormals[i];
                mesh.boneWeights=weights;mesh.bindposes=new[]{Matrix4x4.Translate(Vector3.zero)};
                mesh.AddBlendShapeFrame("Fold",100,delta,normalDelta,null);
                var fitPositions=new Vector3[folded.Count];var fitDelta=new Vector3[folded.Count];
                for(int i=0;i<folded.Count;i++){
                    float y=folded[i].y+(outer?FoldWrist(mirror).y:0);
                    float curve=Mathf.SmoothStep(0,1,(-y-.10f)/.22f);
                    fitDelta[i]=V(0,0,-.16f*curve);fitPositions[i]=folded[i]+fitDelta[i];
                }
                var fitNormals=Normals(fitPositions);var foldedNormals=Normals(folded);
                for(int i=0;i<fitNormals.Length;i++)fitNormals[i]-=foldedNormals[i];
                mesh.AddBlendShapeFrame("BackClearance",100,fitDelta,fitNormals,null);
                if(wrap!=null){
                    if(wrap.Length!=4&&wrap.Length!=5)throw new InvalidDataException("wing wrap stage count");
                    int start=wrap.Length==5?1:0;
                    for(int j=0;j<4;j++){
                        var stage=wrap[j+start];if(stage.Length!=folded.Count)throw new InvalidDataException("wing wrap topology mismatch");
                        var wd=new Vector3[stage.Length];var wn=Normals(stage);
                        for(int i=0;i<wd.Length;i++){wd[i]=stage[i]-folded[i];wn[i]-=foldedNormals[i];}
                        mesh.AddBlendShapeFrame("Embrace"+(25*(j+1)),100,wd,wn,null);
                    }
                }
                return mesh;
            }
        }
    }
}
