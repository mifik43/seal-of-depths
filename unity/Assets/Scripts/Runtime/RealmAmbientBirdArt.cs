using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace SealUnity
{
    /// A small adult wood-dove, authored separately from decorative fish.
    /// Six shared closed mesh sections, articulated shoulders/wrists and feet;
    /// no colliders, progression, sprites, or alpha overdraw.
    public sealed class RealmAmbientBirdArt : IDisposable
    {
        public static readonly Vector3 Shoulder=new Vector3(.057f,.031f,.033f),Wrist=new Vector3(.166f,.013f,-.030f),FeetOrigin=new Vector3(0,-.045f,-.024f);
        public const int Mantle=0,Breast=1,Flight=2,Bill=3,Eye=4;
        static readonly Color[] Colors={new Color(.31f,.29f,.26f),new Color(.74f,.68f,.55f),new Color(.18f,.19f,.20f),new Color(.48f,.33f,.21f),new Color(.035f,.028f,.022f)};
        public static Color Plumage(int slot)=>Colors[slot];
        public sealed class MeshData
        {
            public readonly int Detail;public MeshData(int detail=0){Detail=Math.Max(0,Math.Min(2,detail));}
            public readonly List<Vector3> Vertices=new List<Vector3>();
            public readonly List<int>[] Faces={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            public int Triangles{get{int n=0;foreach(var f in Faces)n+=f.Count/3;return n;}}
            public void Tri(int role,int a,int b,int c){Faces[role].Add(a);Faces[role].Add(b);Faces[role].Add(c);}
            // Mirror true vertex geometry and winding, not negative-scale renderers.
            public MeshData Mirror(){var m=new MeshData(Detail);foreach(var v in Vertices)m.Vertices.Add(new Vector3(-v.x,v.y,v.z));for(int s=0;s<Faces.Length;s++)for(int i=0;i<Faces[s].Count;i+=3)m.Tri(s,Faces[s][i],Faces[s][i+2],Faces[s][i+1]);return m;}
            public Mesh Mesh(string name){
                // One atlas material/draw per section; split vertices only at
                // pigment boundaries and preserve original smooth normals.
                var normals=new Vector3[Vertices.Count];foreach(var f in Faces)for(int i=0;i<f.Count;i+=3){int a=f[i],b=f[i+1],c=f[i+2];var n=Vector3.Cross(Vertices[b]-Vertices[a],Vertices[c]-Vertices[a]);normals[a]+=n;normals[b]+=n;normals[c]+=n;}
                var v=new List<Vector3>();var uv=new List<Vector2>();var smooth=new List<Vector3>();var t=new List<int>();
                for(int role=0;role<Faces.Length;role++){
                    var map=new Dictionary<int,int>();foreach(int original in Faces[role]){
                        if(!map.TryGetValue(original,out int j)){j=v.Count;map.Add(original,j);v.Add(Vertices[original]);smooth.Add(normals[original].normalized);uv.Add(new Vector2((role+.5f)/Faces.Length,.5f));}t.Add(j);
                    }
                }
                var m=new Mesh{name=name};m.SetVertices(v);m.SetNormals(smooth);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateBounds();return m;
            }
        }
        // Profile = centre Z, centre Y, half width, half height. Actual sealed rings.
        static void Profile(MeshData m,float[,] sections,int sides,int top,int bottom)
        {
            int start=m.Vertices.Count,rows=sections.GetLength(0);
            for(int i=0;i<rows;i++)for(int j=0;j<sides;j++){
                float a=j*Mathf.PI*2/sides;m.Vertices.Add(new Vector3(Mathf.Cos(a)*sections[i,2],sections[i,1]+Mathf.Sin(a)*sections[i,3],sections[i,0]));
            }
            for(int i=0;i<rows-1;i++)for(int j=0;j<sides;j++){
                int a=start+i*sides+j,b=start+i*sides+(j+1)%sides,c=a+sides,d=b+sides;
                int role=Mathf.Sin((j+.5f)*Mathf.PI*2/sides)>-.12f?top:bottom;
                m.Tri(role,a,b,c);m.Tri(role,b,d,c);
            }
            int rear=m.Vertices.Count;m.Vertices.Add(new Vector3(0,sections[0,1],sections[0,0]-.003f));
            int front=m.Vertices.Count;m.Vertices.Add(new Vector3(0,sections[rows-1,1],sections[rows-1,0]+.003f));
            for(int j=0;j<sides;j++){int n=(j+1)%sides,role=Mathf.Sin((j+.5f)*Mathf.PI*2/sides)>-.12f?top:bottom;m.Tri(role,rear,start+n,start+j);m.Tri(role,front,start+(rows-1)*sides+j,start+(rows-1)*sides+n);}
        }
        // Real poles: no collapsed latitude triangles.
        static void Oval(MeshData m,Vector3 c,Vector3 r,int sides,int rows,int role)
        {
            if(m.Detail>0){sides=Math.Min(sides,m.Detail==1?6:5);rows=Math.Min(rows,m.Detail==1?4:3);}
            int first=m.Vertices.Count;m.Vertices.Add(c+Vector3.down*r.y);
            for(int i=1;i<rows;i++){
                float b=-Mathf.PI*.5f+i*Mathf.PI/rows;
                for(int j=0;j<sides;j++){float a=j*Mathf.PI*2/sides;m.Vertices.Add(c+new Vector3(Mathf.Sin(a)*Mathf.Cos(b)*r.x,Mathf.Sin(b)*r.y,Mathf.Cos(a)*Mathf.Cos(b)*r.z));}
            }
            int last=m.Vertices.Count;m.Vertices.Add(c+Vector3.up*r.y);
            for(int j=0;j<sides;j++){int n=(j+1)%sides;m.Tri(role,first,first+1+n,first+1+j);m.Tri(role,last,last-sides+j,last-sides+n);}
            for(int i=0;i<rows-2;i++)for(int j=0;j<sides;j++){
                int a=first+1+i*sides+j,b=first+1+i*sides+(j+1)%sides,c0=a+sides,d=b+sides;m.Tri(role,a,b,c0);m.Tri(role,b,d,c0);
            }
        }
        // Each closed feather has its own curved shaft, overlapping broad vane,
        // tapered tip, and finite thickness. No membrane or alpha card.
        static void Feather(MeshData m,Vector3 root,Vector3 tip,float width,float thick,int role,float arch=.006f)
        {
            var axis=(tip-root).normalized;var across=Vector3.Cross(Vector3.up,axis).normalized;if(across.sqrMagnitude<.1f)across=Vector3.right;var normal=Vector3.Cross(axis,across).normalized;
            float[] ts=m.Detail==0?new[]{0f,.24f,.52f,.83f,1f}:new[]{0f,.52f,1f};
            float[] widths=m.Detail==0?new[]{.18f,.82f,1f,.71f,.08f}:new[]{.18f,1f,.08f};float[] depths=m.Detail==0?new[]{.32f,.88f,1f,.53f,.10f}:new[]{.32f,1f,.10f};
            int start=m.Vertices.Count,sides=m.Detail==0?6:m.Detail==1?4:3;
            for(int i=0;i<ts.Length;i++){
                float t=ts[i];Vector3 c=Vector3.Lerp(root,tip,t)+normal*(Mathf.Sin(t*Mathf.PI)*arch);
                for(int j=0;j<sides;j++){float a=j*Mathf.PI*2/sides;m.Vertices.Add(c+across*(Mathf.Cos(a)*width*widths[i])+normal*(Mathf.Sin(a)*thick*depths[i]));}
            }
            for(int i=0;i<ts.Length-1;i++)for(int j=0;j<sides;j++){
                int a=start+i*sides+j,b=start+i*sides+(j+1)%sides,c=a+sides,d=b+sides;m.Tri(role,a,b,c);m.Tri(role,b,d,c);
            }
            int lo=m.Vertices.Count;m.Vertices.Add(root-axis*.0008f);int hi=m.Vertices.Count;m.Vertices.Add(tip+axis*.0008f);
            for(int j=0;j<sides;j++){int n=(j+1)%sides;m.Tri(role,lo,start+n,start+j);m.Tri(role,hi,start+(ts.Length-1)*sides+j,start+(ts.Length-1)*sides+n);}
        }
        public static MeshData Body(int detail=0)
        {
            var m=new MeshData(detail);int rings=detail==0?14:detail==1?8:6;
            Profile(m,new float[,]{{-.145f,.008f,.009f,.013f},{-.119f,.009f,.037f,.034f},{-.077f,.009f,.059f,.053f},{-.015f,.005f,.068f,.063f},{.039f,.009f,.061f,.060f},{.079f,.022f,.041f,.043f},{.109f,.043f,.029f,.030f},{.123f,.054f,.015f,.019f}},rings,Mantle,Breast);
            Profile(m,new float[,]{{.061f,.061f,.014f,.023f},{.082f,.069f,.034f,.037f},{.116f,.074f,.047f,.047f},{.148f,.072f,.044f,.042f},{.173f,.065f,.031f,.031f},{.187f,.052f,.015f,.015f}},rings,Mantle,Breast);
            Profile(m,new float[,]{{.178f,.055f,.015f,.013f},{.194f,.052f,.014f,.010f},{.218f,.047f,.007f,.006f},{.236f,.042f,.0018f,.002f}},detail==0?10:detail==1?8:6,Bill,Bill);
            foreach(int s in new[]{-1,1}){
                Oval(m,new Vector3(s*.039f,.081f,.153f),new Vector3(.008f,.009f,.009f),10,6,Flight);
                Oval(m,new Vector3(s*.044f,.082f,.155f),new Vector3(.0046f,.006f,.006f),10,5,Eye);
            }
            for(int i=0;i<7;i++){
                if(detail>0&&(i==1||i==5))continue;
                float t=(i-3)/3f;Feather(m,new Vector3(t*.013f,.004f,-.112f),new Vector3(t*.066f,-.012f,-.249f+.034f*Mathf.Abs(t)),.016f,.0037f,i%2==0?Flight:Mantle,.004f);
            }
            return m;
        }
        public static MeshData Wing(bool distal,bool right,int detail=0)
        {
            var m=new MeshData(detail);
            if(!distal){
                Feather(m,new Vector3(0,0,.026f),new Vector3(-.174f,.014f,-.037f),.033f,.009f,Mantle,.006f);
                for(int i=0;i<7;i++){
                    if(detail==2&&(i==1||i==3))continue;
                    float t=i/6f;var a=new Vector3(-.022f-.125f*t,.001f,.017f-.019f*t);var b=new Vector3(-.060f-.120f*t,-.008f,-.104f-.029f*t);Feather(m,a,b,.0185f,.0040f,i%3==0?Mantle:Flight,.006f);
                    if(detail==0||(detail==1&&i%3==0))Feather(m,a+Vector3.up*.015f,Vector3.Lerp(a,b,.61f)+Vector3.up*.011f,.019f,.0045f,i%2==0?Mantle:Breast,.006f);
                }
            }else{
                Feather(m,new Vector3(.010f,0,.018f),new Vector3(-.173f,.014f,-.022f),.026f,.008f,Mantle,.006f);
                for(int i=0;i<8;i++){
                    if(detail==2&&(i==1||i==3||i==5))continue;
                    float t=i/7f;var a=new Vector3(-.008f-.124f*t,.001f,.018f-.015f*t);var b=new Vector3(-.066f-.155f*t,-.008f,-.134f+.102f*t);Feather(m,a,b,.017f-.004f*t,.0038f,Flight,.005f);
                    if(detail==0||(detail==1&&i%3==0))Feather(m,a+Vector3.up*.012f,Vector3.Lerp(a,b,.55f)+Vector3.up*.009f,.0155f,.0040f,i%3==0?Breast:Mantle,.004f);
                }
            }
            return right?m.Mirror():m;
        }
        public static MeshData Feet(int detail=0)
        {
            var m=new MeshData(detail);foreach(int s in new[]{-1,1}){
                float x=s*.028f;Vector3 a=new Vector3(x,0,-.005f),h=new Vector3(x,-.040f,-.013f),toe=new Vector3(x,-.079f,.013f);
                Feather(m,a,h,.0070f,.0060f,Bill,0);Feather(m,h,toe,.0062f,.0054f,Bill,0);if(detail==0)Oval(m,toe,new Vector3(.008f,.007f,.009f),8,4,Bill);
                for(int i=-1;i<=1;i++)if(detail<2||i==0)Feather(m,toe,new Vector3(x+i*.016f,-.085f,.042f-.004f*Mathf.Abs(i)),.0043f,.0035f,Bill,0);
                Feather(m,toe,new Vector3(x,-.085f,-.019f),.0038f,.003f,Bill,0);
            }return m;
        }
        public readonly struct PoseSample
        {
            public readonly float ShoulderYaw,ShoulderRoll,WristYaw,WristRoll,LegPitch;
            public PoseSample(float yaw,float roll,float wristYaw,float wristRoll,float leg){ShoulderYaw=yaw;ShoulderRoll=roll;WristYaw=wristYaw;WristRoll=wristRoll;LegPitch=leg;}
        }
        // Fold=0: flight, fold=1: folded along the flank with primary tips back.
        // Independent flock phase, brisk flap and slow glide accents.
        public static PoseSample Sample(float seconds,int index,float fold,bool escaping)
        {
            fold=Mathf.SmoothStep(0,1,Mathf.Clamp01(fold));float p=seconds*(escaping?33f:26f)+index*1.73f;
            float carrier=Mathf.Sin(p),lag=Mathf.Sin(p-.62f);
            float glide=escaping?1:Mathf.Lerp(.48f,1,Mathf.SmoothStep(0,1,(Mathf.Sin(seconds*1.14f+index*2.35f)+1)*.5f));
            float roll=(carrier*(escaping?55f:43f)+Mathf.Sin(2*p)*7f)*glide;
            float yaw=-12f+carrier*7f*glide,wristYaw=-8f+lag*13f*glide,wristRoll=lag*18f*glide;
            return new PoseSample(Mathf.Lerp(yaw,-95f,fold),Mathf.Lerp(roll,-18f,fold),Mathf.Lerp(wristYaw,35f,fold),Mathf.Lerp(wristRoll,60f,fold),Mathf.Lerp(108f,0,fold));
        }
        public sealed class Rig
        {
            public readonly Transform Root,Left,Right,LeftWrist,RightWrist,Feet;
            public float Fold{get;private set;}public int Lod{get;private set;}
            readonly MeshFilter[] slots;readonly Mesh[,] meshes;
            internal Rig(Transform root,Transform l,Transform r,Transform lw,Transform rw,Transform feet,MeshFilter[] slots,Mesh[,] meshes){Root=root;Left=l;Right=r;LeftWrist=lw;RightWrist=rw;Feet=feet;this.slots=slots;this.meshes=meshes;}
            // Only mesh references change; exact same bones, pose and anchors.
            public void SelectLod(float distance,bool lowQuality){
                float near=lowQuality?3.5f:5f,far=lowQuality?12f:17f;int next=Lod;
                if(Lod==0){if(distance>far+.7f)next=2;else if(distance>near+.7f)next=1;}
                else if(Lod==1){if(distance<near-.7f)next=0;else if(distance>far+.7f)next=2;}
                else if(distance<near-.7f)next=0;else if(distance<far-.7f)next=1;
                if(next==Lod)return;for(int i=0;i<slots.Length;i++)slots[i].sharedMesh=meshes[next,i];Lod=next;
            }
            public void Apply(PoseSample s){
                Left.localRotation=Quaternion.Euler(0,s.ShoulderYaw,s.ShoulderRoll);Right.localRotation=Quaternion.Euler(0,-s.ShoulderYaw,-s.ShoulderRoll);
                LeftWrist.localRotation=Quaternion.Euler(0,s.WristYaw,s.WristRoll);RightWrist.localRotation=Quaternion.Euler(0,-s.WristYaw,-s.WristRoll);
                Feet.localRotation=Quaternion.Euler(s.LegPitch,0,0);
            }
            public void Pose(float now,int index,float foldTarget,bool escaping,float dt){Fold=Mathf.MoveTowards(Fold,Mathf.Clamp01(foldTarget),Mathf.Max(0,dt)*(escaping?6f:3.6f));Apply(Sample(now,index,Fold,escaping));}
        }
        readonly Mesh[,] meshes=new Mesh[3,6];readonly Material material;readonly Texture2D atlas;
        public RealmAmbientBirdArt(DemoPalette palette)
        {
            for(int d=0;d<3;d++){
                meshes[d,0]=Body(d).Mesh("Wood-dove: body, head, bill and feather fan LOD"+d);meshes[d,1]=Wing(false,false,d).Mesh("Wood-dove: left coverts/secondaries LOD"+d);meshes[d,2]=Wing(false,true,d).Mesh("Wood-dove: right coverts/secondaries LOD"+d);meshes[d,3]=Wing(true,false,d).Mesh("Wood-dove: left primaries LOD"+d);meshes[d,4]=Wing(true,true,d).Mesh("Wood-dove: right primaries LOD"+d);meshes[d,5]=Feet(d).Mesh("Wood-dove: toes LOD"+d);
            }
            atlas=new Texture2D(20,4,TextureFormat.RGBA32,false){name="Wood-dove opaque pigment atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[20*4];for(int y=0;y<4;y++)for(int x=0;x<20;x++)pixels[y*20+x]=Colors[x/4];atlas.SetPixels(pixels);atlas.Apply(false,true);
            material=new Material(palette.dark){name="Wood-dove matte opaque plumage"};
            if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",atlas);else material.mainTexture=atlas;
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",Color.white);if(material.HasProperty("_Color"))material.SetColor("_Color",Color.white);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.12f);if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.12f);if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",0);
        }
        static Transform Group(string label,Transform parent,Vector3 pos)=>Geometry.Group(label,parent,pos).transform;
        MeshFilter Part(string label,Transform parent,Mesh mesh){var n=Geometry.MeshObject(label,parent,Vector3.zero,mesh,material);n.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return n.GetComponent<MeshFilter>();}
        public Rig Build(Transform root)
        {
            var slots=new MeshFilter[6];slots[0]=Part("Round torso, head, eyes, bill and tail feather fan",root,meshes[0,0]);
            var l=Group("Left shoulder",root,new Vector3(-Shoulder.x,Shoulder.y,Shoulder.z));var r=Group("Right shoulder",root,Shoulder);
            slots[1]=Part("Left overlapping secondaries",l,meshes[0,1]);slots[2]=Part("Right overlapping secondaries",r,meshes[0,2]);
            var lw=Group("Left wrist",l,new Vector3(-Wrist.x,Wrist.y,Wrist.z));var rw=Group("Right wrist",r,Wrist);
            slots[3]=Part("Left feather primaries",lw,meshes[0,3]);slots[4]=Part("Right feather primaries",rw,meshes[0,4]);
            var f=Group("Retractable feet",root,FeetOrigin);slots[5]=Part("Two feet with toes",f,meshes[0,5]);
            var rig=new Rig(root,l,r,lw,rw,f,slots,meshes);rig.Apply(Sample(0,0,0,false));return rig;
        }
        public void Dispose(){foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);if(material)UnityEngine.Object.Destroy(material);if(atlas)UnityEngine.Object.Destroy(atlas);}
    }
}
