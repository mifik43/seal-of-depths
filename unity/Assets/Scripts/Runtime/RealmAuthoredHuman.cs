using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    /// <summary>Named authored resident models. Source geometry, UV seams,
    /// unit skeleton and top-4 skin weights come from reviewed R2 skinned LODs.
    /// No animator controller or physics/character-state changes.</summary>
    public static class RealmAuthoredHuman
    {
        public enum Variant { Legacy, Male, Female, Smith, Guard, Fisherwoman, Ivor=6, Yaromir=7, Ruta=8, Marta=9, PortWorker=10, Stablekeeper=11, Pharmacist=12, Bathkeeper=13, EarthRecruiter=14, EarthEnvoyPeace=15, EarthEnvoyWar=16, EarthEnvoyEmperor=17, Salt0=18, Salt1=19, Salt2=20, Salt3=21, Salt4=22, Honey0=23, Honey1=24, Honey2=25, Honey3=26, Honey4=27, Honey5=28, Honey6=29, Honey7=30, EarthTikhon=31, EarthMiroslava=32, SaltStorekeeper=33, SaltPotter=34, SaltClerk=35, SaltGranary=36, HoneyBeekeeper=37, HoneyBaker=38, HoneyMiller=39, SkySirin=40, SkyZarya=41, SkyLyra=42, SkyFeofan=43, SkySelena=44, Wind0=45, Wind1=46, Wind2=47, Wind3=48, Wind4=49, Cloud0=50, Cloud1=51, Cloud2=52, Cloud3=53, Cloud4=54, Cloud5=55, Cloud6=56, Cloud7=57, SkyAurel=58, SkyNadezhda=59, SkyVelimir=60, SkyMaryan=61 }
        public static Variant MarketPilot(string id)=>id=="earth_market"?Variant.Male:id=="marfa"?Variant.Female:id=="gurt"?Variant.Smith:id=="ivor"?Variant.Ivor:id=="yaromir"?Variant.Yaromir:id=="ruta"?Variant.Ruta:id=="marta"?Variant.Marta:Variant.Legacy;
        public static Variant RoadPilot(Kingdom kingdom,int ordinal)=>kingdom==Kingdom.Earth&&ordinal==0?Variant.Guard:Variant.Legacy;
        public static bool CapturedPilot(Variant variant)=>variant==Variant.Smith||variant==Variant.Guard||variant==Variant.Fisherwoman||variant==Variant.Ivor||variant==Variant.Yaromir||variant==Variant.Ruta||variant==Variant.Marta||variant==Variant.PortWorker||variant==Variant.Stablekeeper||variant==Variant.Pharmacist||variant==Variant.Bathkeeper||RealmEarthNpcRoster.IsNew(variant)||RealmSkyNpcRoster.IsNew(variant);
        public static bool FemaleVariant(Variant variant)=>variant==Variant.Female||variant==Variant.Guard||variant==Variant.Fisherwoman||variant==Variant.Ruta||variant==Variant.Marta||variant==Variant.Pharmacist||variant==Variant.Bathkeeper||RealmEarthNpcRoster.IsFemale(variant)||RealmSkyNpcRoster.IsFemale(variant);
        public const string ResourceRoot="AuthoredHumans/";
        static readonly int[] CanonicalParents={-1,0,1,2,1,4,5,1,7,8,0,10,11,0,13,14,0,0};
        static readonly Dictionary<string,Asset> assets=new Dictionary<string,Asset>(StringComparer.Ordinal);
        static readonly HashSet<string> failed=new HashSet<string>(StringComparer.Ordinal);
        public sealed class Level
        {
            public readonly Mesh Mesh;public readonly Material[] Materials;public readonly int Triangles;
            public Level(Mesh mesh,Material[] materials,int triangles){Mesh=mesh;Materials=materials;Triangles=triangles;}
        }
        public sealed class Asset
        {
            public readonly Vector3[] Joints;public readonly int[] Parents;public readonly Level[] Lods;
            public readonly Vector3[][] Soles;public readonly Vector3[] RollPivots;public readonly float Lane;public readonly string SourceRoot;
            public Asset(Vector3[] joints,int[] parents,Level[] levels,string sourceRoot=RealmAuthoredHuman.ResourceRoot)
            {
                SourceRoot=sourceRoot;
                Joints=joints;Parents=parents;Lods=levels;Lane=(Mathf.Abs(joints[12].x)+Mathf.Abs(joints[15].x))*.5f;
                Soles=new Vector3[2][];RollPivots=new Vector3[2];
                // Derive geometric supports from every actual LOD. Lowest
                // point and toe/heel envelope remain stable across switches.
                for(int side=0;side<2;side++){
                    int foot=side==0?12:15;var points=new List<Vector3>();
                    foreach(var level in levels){var mesh=level.Mesh;var v=mesh.vertices;var w=mesh.boneWeights;for(int j=0;j<v.Length;j++)if(v[j].y<.065f&&w[j].boneIndex0==foot&&w[j].weight0>.95f)points.Add(v[j]-joints[foot]);}
                    Require(points.Count>=40,"actual rigid sole samples");Soles[side]=points.ToArray();float floor=float.PositiveInfinity,heel=float.PositiveInfinity,toe=float.NegativeInfinity;
                    foreach(var p in points)floor=Mathf.Min(floor,p.y);
                    foreach(var p in points)if(p.y<floor+.007f){heel=Mathf.Min(heel,p.z);toe=Mathf.Max(toe,p.z);}
                    Require(toe-heel>.12f&&toe-heel<.32f,"actual rolling foot length");RollPivots[side]=new Vector3(heel,floor,toe);
                }
            }
            public SkinnedMeshRenderer[] Attach(Transform parent,Transform[] bones)
            {
                var group=Geometry.Group("Authored character shared LOD",parent,Vector3.zero);var lodGroup=group.AddComponent<LODGroup>();
                var skins=new SkinnedMeshRenderer[3];var lods=new LOD[3];float[] thresholds={.18f,.085f,.018f};
                for(int i=0;i<skins.Length;i++){
                    var n=Geometry.Group("Authored LOD "+i,group.transform,Vector3.zero);var skin=n.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=Lods[i].Mesh;skin.sharedMaterials=Lods[i].Materials;skin.bones=bones;skin.rootBone=parent;
                    skin.localBounds=new Bounds(new Vector3(0,.95f,.04f),new Vector3(1.7f,2.4f,1.35f));skin.updateWhenOffscreen=false;skin.shadowCastingMode=ShadowCastingMode.On;skin.receiveShadows=true;skin.quality=SkinQuality.Bone4;
                    skins[i]=skin;lods[i]=new LOD(thresholds[i],new Renderer[]{skin});
                }
                // No crossfade double rendering of three skinned bodies.
                lodGroup.fadeMode=LODFadeMode.None;lodGroup.SetLODs(lods);lodGroup.RecalculateBounds();return skins;
            }
        }
        static void DisposeFailedObject(UnityEngine.Object item){
#if UNITY_EDITOR
            if(!Application.isPlaying){UnityEngine.Object.DestroyImmediate(item);return;}
#endif
            UnityEngine.Object.Destroy(item);
        }
        static void Require(bool ok,string why){if(!ok)throw new InvalidDataException("Authored human: "+why);}
        static string ReadString(BinaryReader r){int n=r.ReadUInt16();Require(n<256,"short text field");var bytes=r.ReadBytes(n);Require(bytes.Length==n,"complete text");return System.Text.Encoding.UTF8.GetString(bytes);}
        static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        static float Channel(float x)=>x<=.0031308f?12.92f*x:1.055f*Mathf.Pow(x,1f/2.4f)-.055f;
        static Texture2D Texture(string name,string root){if(name.Length==0)return null;Require(name.StartsWith("h_",StringComparison.Ordinal)&&name.IndexOf('/')<0&&name.IndexOf('\\')<0,"resource name");var t=Resources.Load<Texture2D>(root+name);Require(t!=null,"texture "+name);return t;}
        static Material ReadMaterial(BinaryReader r,DemoPalette palette,Dictionary<string,Material> materials,string root)
        {
            string name=ReadString(r),albedo=ReadString(r),normal=ReadString(r);var color=V(r);float smooth=r.ReadSingle(),metal=r.ReadSingle(),strength=r.ReadSingle(),repeat=r.ReadSingle(),mix=r.ReadSingle();int alpha=r.ReadByte();Require(alpha>=0&&alpha<=2,"alpha mode");
            Require(Finite(color)&&Finite(smooth)&&Finite(metal)&&Finite(strength)&&Finite(repeat)&&Finite(mix),"finite material");
            if(materials.TryGetValue(name,out var cache))return cache;
            var shader=palette.uniformBlue.shader;Require(shader&&shader.name.Contains("Universal Render Pipeline/Lit"),"existing URP/Lit shader");
            var mat=new Material(shader){name=name,enableInstancing=true};materials.Add(name,mat);
            // Correct outward geometry uses ordinary Back culling; do not
            // hide inside-out payload errors with double-sided opaque skin.
            mat.SetFloat("_Cull",2);
            // Blender source factors are linear; Unity material colors use
            // sRGB inspector representation, texture importer decodes maps.
            mat.SetColor("_BaseColor",new Color(Channel(color.x),Channel(color.y),Channel(color.z),1));mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",metal);
            var main=Texture(albedo,root);if(main){mat.SetTexture("_BaseMap",main);mat.SetTextureScale("_BaseMap",new Vector2(repeat,repeat));}
            var nm=Texture(normal,root);if(nm){mat.SetTexture("_BumpMap",nm);mat.SetFloat("_BumpScale",strength);mat.EnableKeyword("_NORMALMAP");}
            // The eye texture has a transparent front-cornea UV island.
            // Treating it as opaque makes the iris black. Thin lash/brow
            // opacity is graduated, not an opaque painted strip.
            if(alpha==1){mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.35f);mat.SetFloat("_Cull",0);mat.SetFloat("_AlphaToMask",1);mat.EnableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=(int)RenderQueue.AlphaTest;}
            if(alpha==2){
                mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);mat.SetFloat("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetShaderPassEnabled("ShadowCaster",false);mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=(int)RenderQueue.Transparent;
            }
            return mat;
        }
        static Level ReadLevel(byte[] data,DemoPalette palette,Dictionary<string,Material> materials,ref Vector3[] joints,ref int[] parents,string root)
        {
            using(var stream=new MemoryStream(data,false))using(var r=new BinaryReader(stream)){
                Require(r.ReadUInt32()==0x31484453,"SDH1 header");int count=r.ReadInt32(),slots=r.ReadInt32(),triangles=r.ReadInt32();
                Require(count>0&&count<65536&&slots>0&&slots<=16&&triangles>0&&triangles<=35000,"mobile mesh cap");
                var p=new int[18];var j=new Vector3[18];for(int i=0;i<18;i++){p[i]=r.ReadInt32();Require(p[i]==CanonicalParents[i],"parent topology");}
                for(int i=0;i<18;i++){j[i]=V(r);Require(Finite(j[i])&&j[i].magnitude<3,"finite metre joints");if(joints!=null)Require(Vector3.Distance(j[i],joints[i])<.00001f,"all LODs share bind rig");}
                if(joints==null){joints=j;parents=p;}
                var mat=new Material[slots];for(int i=0;i<slots;i++)mat[i]=ReadMaterial(r,palette,materials,root);
                var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var weights=new BoneWeight[count];
                for(int i=0;i<count;i++){
                    vertices[i]=V(r);normals[i]=V(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    int a=r.ReadByte(),b=r.ReadByte(),c=r.ReadByte(),d=r.ReadByte();float w=r.ReadSingle(),x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle();
                    Require(Finite(vertices[i])&&vertices[i].magnitude<3&&Finite(normals[i])&&Mathf.Abs(normals[i].magnitude-1)<.01f&&Finite(uv[i].x)&&Finite(uv[i].y),"finite normal/UV/vertex");
                    Require(a<18&&b<18&&c<18&&d<18&&w>=0&&x>=0&&y>=0&&z>=0&&Mathf.Abs(w+x+y+z-1)<.0001f,"valid four skin weights");
                    weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,boneIndex3=d,weight0=w,weight1=x,weight2=y,weight3=z};
                }
                var indices=new int[slots][];int total=0;for(int i=0;i<slots;i++){
                    int n=r.ReadInt32();Require(n>=0&&n%3==0&&n<=triangles*3-total,"triangle table count");total+=n;var row=new int[n];for(int k=0;k<n;k++){row[k]=r.ReadInt32();Require(row[k]>=0&&row[k]<count,"mesh index");}indices[i]=row;
                }
                Require(total==triangles*3&&r.BaseStream.Position==r.BaseStream.Length,"exact mesh stream");
                // The original procedural Profile uses outward +X cross +Y
                // = +Z. This fails closed on the signed 0.50 inward payload
                // rather than rendering eyes/cuffs/lining through missing skin.
                int outward=0;foreach(var row in indices)for(int k=0;k<row.Length;k+=3){
                    int a=row[k],b=row[k+1],c=row[k+2];var cross=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);var n=normals[a]+normals[b]+normals[c];
                    if(cross.x*n.x+cross.y*n.y+cross.z*n.z>0)outward++;
                }
                Require(outward>triangles*.94f,"outward triangle winding agrees with authored normals");
                var mesh=new Mesh{name="Authored human surface",indexFormat=IndexFormat.UInt16};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.boneWeights=weights;
                var bind=new Matrix4x4[18];for(int i=0;i<18;i++)bind[i]=Matrix4x4.Translate(-joints[i]);mesh.bindposes=bind;mesh.subMeshCount=slots;
                for(int i=0;i<slots;i++)mesh.SetTriangles(indices[i],i,false);mesh.RecalculateTangents();mesh.RecalculateBounds();
                return new Level(mesh,mat,triangles);
            }
        }
        static void ReadBlink(Mesh mesh,byte[] bytes)
        {
            using(var stream=new MemoryStream(bytes,false))using(var r=new BinaryReader(stream)){
                Require(r.ReadUInt32()==0x31424453,"SDB1 facial morph header");int vertices=r.ReadInt32(),rows=r.ReadInt32();
                Require(vertices==mesh.vertexCount&&rows>200&&rows<2000,"exact sparse eyelid morph count");
                var delta=new Vector3[vertices];var normals=new Vector3[vertices];var tangents=new Vector3[vertices];int last=-1,changed=0;
                for(int i=0;i<rows;i++){
                    int at=r.ReadInt32();Require(at>last&&at<vertices,"ordered distinct morph vertex");last=at;
                    delta[at]=V(r);normals[at]=V(r);Require(Finite(delta[at])&&Finite(normals[at])&&delta[at].magnitude<.025f&&normals[at].magnitude<2.01f,"bounded anatomical eyelid/normal delta");if(delta[at].magnitude>.000001f)changed++;
                }
                Require(changed>200&&r.BaseStream.Position==r.BaseStream.Length,"actual nonempty lid/lash motion");
                mesh.AddBlendShapeFrame("Blink",100f,delta,normals,tangents);
            }
        }
        // A separate sparse anatomical right-hand grip on all three Gurt
        // meshes. Existing body, weights, bind rig, UVs and blink remain exact.
        static void ReadHammerGrip(Mesh mesh,byte[] bytes)
        {
            using(var stream=new MemoryStream(bytes,false))using(var r=new BinaryReader(stream)){
                Require(r.ReadUInt32()==0x31474453,"SDG1 hand grip header");int vertices=r.ReadInt32(),rows=r.ReadInt32();
                Require(vertices==mesh.vertexCount&&rows>300&&rows<2200,"exact sparse hammer grip vertex count");
                var delta=new Vector3[vertices];var normals=new Vector3[vertices];var tangents=new Vector3[vertices];var weights=mesh.boneWeights;int last=-1,changed=0;
                for(int i=0;i<rows;i++){
                    int at=r.ReadInt32();Require(at>last&&at<vertices,"ordered distinct grip vertex");last=at;delta[at]=V(r);normals[at]=V(r);
                    var w=weights[at];float hand=(w.boneIndex0==9?w.weight0:0)+(w.boneIndex1==9?w.weight1:0)+(w.boneIndex2==9?w.weight2:0)+(w.boneIndex3==9?w.weight3:0);
                    Require(hand>.44f&&Finite(delta[at])&&Finite(normals[at])&&delta[at].magnitude<.085f&&normals[at].magnitude<2.01f,"right hand only, bounded finger and normal displacement");if(delta[at].magnitude>.000001f)changed++;
                }
                Require(changed>300&&r.BaseStream.Position==r.BaseStream.Length,"actual nonempty localized digit curl");mesh.AddBlendShapeFrame("HammerGrip",100f,delta,normals,tangents);
            }
        }
        public static bool TryGet(Variant variant,DemoPalette palette,out Asset asset)=>TryGetAtRoot(variant,palette,RealmSkyNpcR2.RootForVariant((int)variant,ResourceRoot),out asset);
        // QA can parse isolated R2 bodies before any stage activation.
        internal static bool TryGetR2ForQa(Variant variant,DemoPalette palette,out Asset asset){
            if(!RealmSkyNpcR2.ByVariant((int)variant,out _)){asset=null;return false;}
            return TryGetAtRoot(variant,palette,RealmSkyNpcR2.ResourceRoot,out asset);
        }
        static bool TryGetAtRoot(Variant variant,DemoPalette palette,string root,out Asset asset)
        {
            string key=root+variant.ToString();
            if(assets.TryGetValue(key,out asset))return true;if(variant==Variant.Legacy||failed.Contains(key))return false;
            var loaded=new List<Level>();var materials=new Dictionary<string,Material>();
            try{
                Vector3[] joints=null;int[] parents=null;var gender=variant==Variant.Male?"male":variant==Variant.Female?"female":variant==Variant.Smith?"smith":variant==Variant.Guard?"guard":variant==Variant.Fisherwoman?"fisherwoman":variant==Variant.Ivor?"ivor":variant==Variant.Yaromir?"yaromir":variant==Variant.Ruta?"ruta":variant==Variant.Marta?"marta":variant==Variant.PortWorker?"port":variant==Variant.Stablekeeper?"stable":variant==Variant.Pharmacist?"aglaya":variant==Variant.Bathkeeper?"evdokia":null;if(gender==null)gender=RealmEarthNpcRoster.Stem(variant)??RealmSkyNpcRoster.Stem(variant);Require(gender!=null,"known variant");
                for(int i=0;i<3;i++){var file=Resources.Load<TextAsset>(root+gender+"_lod"+i);Require(file!=null,"missing LOD "+i);loaded.Add(ReadLevel(file.bytes,palette,materials,ref joints,ref parents,root));}
                Require(loaded[0].Triangles>loaded[1].Triangles&&loaded[1].Triangles>loaded[2].Triangles,"strictly reduced LODs");
                // Near-only eyelid shape. Lower LODs have no facial morph
                // allocation and their eyes are not discernible at distance.
                var blink=Resources.Load<TextAsset>(root+gender+"_blink");Require(blink!=null,"missing anatomical blink");ReadBlink(loaded[0].Mesh,blink.bytes);
                if(variant==Variant.Smith)for(int i=0;i<3;i++){var grip=Resources.Load<TextAsset>(ResourceRoot+"smith_grip"+i);Require(grip!=null,"missing anatomical hammer grip "+i);ReadHammerGrip(loaded[i].Mesh,grip.bytes);}
                asset=new Asset(joints,parents,loaded.ToArray(),root);assets.Add(key,asset);return true;
            }catch(Exception e){
                foreach(var level in loaded)DisposeFailedObject(level.Mesh);foreach(var mat in materials.Values)DisposeFailedObject(mat);
                failed.Add(key);Debug.LogWarning(e.Message+" — keeping legacy NPC visual");asset=null;return false;
            }
        }
    }
}
