using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    /// <summary>
    /// Original tailored imperial-fantasy avatar. A single UV-mapped skinned
    /// mesh carries shaped limbs, garments, lining, folded split coattails and
    /// ornament; the existing CC0 anatomical head follows its own head bone.
    /// No visual colliders, animator/controller dependency, or gameplay state.
    /// Forward is +Z, metres, origin at soles.
    /// </summary>
    public sealed class RealmVisualAvatar : MonoBehaviour
    {
        public Transform RightArm { get; private set; }
        public Transform LeftArm { get; private set; }
        public Transform LeftLeg { get; private set; }
        public Transform RightLeg { get; private set; }
        public Transform RightHand { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform Head { get; private set; }
        public SkinnedMeshRenderer BodyRenderer { get; private set; }
        public int BodyTriangleCount { get; private set; }

        enum B { Pelvis, Spine, Neck, Head, LArm, LElbow, LHand, RArm, RElbow, RHand, LHip, LKnee, LFoot, RHip, RKnee, RFoot, LTail, RTail }
        enum M { Coat, Trousers, Leather, Gold, Steel, Ivory, Dark, Accent, Skin }
        Transform[] bones;
        public enum Style { Adventurer, Veteran, Scholar, Artisan }
        static readonly Mesh[] cachedBodies = new Mesh[8];
        static readonly Dictionary<int, Material[]> cachedMaterials = new Dictionary<int, Material[]>();
        static Texture2D weave;

        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector2 UV(float x,float y)=>new Vector2(x,y);
        static BoneWeight Weight(B b)=>new BoneWeight{boneIndex0=(int)b,weight0=1};
        static BoneWeight Blend(B a,B b,float amount)
        {
            float t=Mathf.Clamp01(amount);
            return new BoneWeight{boneIndex0=(int)a,boneIndex1=(int)b,weight0=1-t,weight1=t};
        }
        static float Ease(float a,float b,float y)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,y));

        // Authored fictional town residents with feminine names use the
        // unbearded portrait variants. They still vary in face and clothing.
        public static Style ResidentStyle(int town,int index)
        {
            int[] clean={18,82,2,69,10,85,24,164};
            int variant=(town+index)%4;
            if(town>=0&&town<clean.Length&&(clean[town]&(1<<index))!=0)
                return (variant&1)==0?Style.Adventurer:Style.Scholar;
            return (Style)variant;
        }
        public static Style MarketStyle(string name,Style preferred)
        {
            foreach(var resident in new[]{"Марфа","Лира","Нахара","Рута","Селена","Ксения","Марта","Нева","Веста"})
                if(name==resident)return (resident[0]%2)==0?Style.Adventurer:Style.Scholar;
            return preferred;
        }

        public static RealmVisualAvatar Build(Transform parent,DemoPalette p,bool armored,Style style=Style.Adventurer)
        {
            if(p==null)throw new ArgumentNullException(nameof(p));
            var obj=Geometry.Group("Tailored imperial avatar",parent,Vector3.zero);
            var avatar=obj.AddComponent<RealmVisualAvatar>();
            avatar.MakeBones();
            var skin=Geometry.Group("Continuous weighted garment and limbs",obj.transform,Vector3.zero);
            var renderer=skin.AddComponent<SkinnedMeshRenderer>();
            int slot=(int)style*2+(armored?1:0);
            if(!cachedBodies[slot])
                cachedBodies[slot]=avatar.MakeBody(armored,style);
            renderer.sharedMesh=cachedBodies[slot];
            renderer.sharedMaterials=Materials(p,armored,style);
            renderer.bones=avatar.bones;
            renderer.rootBone=obj.transform;
            // Keep normal animation bounds stable when a sleeve/coat swings.
            renderer.localBounds=new Bounds(V(0,.92f,.02f),V(1.6f,2.4f,1.3f));
            renderer.updateWhenOffscreen=false;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.receiveShadows=true;
            avatar.BodyRenderer=renderer;
            int indexCount=0;
            for(int i=0;i<renderer.sharedMesh.subMeshCount;i++)indexCount+=(int)renderer.sharedMesh.GetIndexCount(i);
            avatar.BodyTriangleCount=indexCount/3;

            // Small derived mobile head from the same existing CC0 anatomy;
            // older projects can still use their configured original prefab.
            var headPrefab=Resources.Load<GameObject>("Models/realm_portrait_"+style.ToString().ToLowerInvariant());
            if(headPrefab) avatar.AttachPortrait(headPrefab,p,style);
            else {
            headPrefab=Resources.Load<GameObject>("Models/realm_avatar_head");
            if(!headPrefab)headPrefab=p.headPrefab;
            if(headPrefab)
            {
                var head=Geometry.Scan("Sculpted anatomical face (CC0)",headPrefab,avatar.Head,Vector3.zero,.309f,p.skin);
                // The existing source model looks down -Z; our rig uses +Z.
                head.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            else
            {
                // A missing model must not introduce a floating absent head
                // during editor tests. This is a sculpted backup profile only.
                var d=new Draft();
                d.Profile(M.Skin,new[]{R(0,.025f,.034f),R(.04f,.060f,.061f),R(.09f,.084f,.078f),R(.17f,.091f,.091f),R(.23f,.089f,.090f),R(.29f,.057f,.055f),R(.31f,.004f,.005f)},16,_=>Weight(B.Head));
                var mesh=d.Finish("Emergency face profile",null);
                var fallback=Geometry.MeshObject("Anatomical fallback",avatar.Head,Vector3.zero,mesh,p.skin);
                var fallbackMats=new Material[mesh.subMeshCount];for(int i=0;i<fallbackMats.Length;i++)fallbackMats[i]=p.skin;
                fallback.GetComponent<Renderer>().sharedMaterials=fallbackMats;
            }
            }
            avatar.Pose(0,0,false,false);
            return avatar;
        }

        static readonly Dictionary<string,Material> portraits=new Dictionary<string,Material>();
        static Material PortraitMaterial(DemoPalette p,Style style,string role)
        {
            string key=p.GetInstanceID()+":"+style+":"+role;
            if(portraits.TryGetValue(key,out var old)&&old)return old;
            int i=(int)style;
            Color[] skins={new Color(.74f,.50f,.36f),new Color(.64f,.43f,.31f),new Color(.82f,.62f,.48f),new Color(.54f,.34f,.23f)};
            Color[] hairs={new Color(.18f,.09f,.052f),new Color(.47f,.44f,.40f),new Color(.32f,.11f,.07f),new Color(.12f,.09f,.06f)};
            Color[] eyes={new Color(.27f,.41f,.19f),new Color(.28f,.47f,.52f),new Color(.47f,.29f,.13f),new Color(.37f,.25f,.12f)};
            Color tint=skins[i];float smooth=.24f;
            if(role.Contains("Lip")){tint=new Color(tint.r*.81f,tint.g*.64f,tint.b*.62f);smooth=.37f;}
            else if(role.Contains("Lid"))tint*=.85f;
            else if(role.Contains("Hair"))tint=hairs[i];
            else if(role.Contains("Strand"))tint=hairs[i]*1.3f;
            else if(role.Contains("Sclera")){tint=new Color(.83f,.80f,.73f);smooth=.62f;}
            else if(role.Contains("Iris")){tint=eyes[i];smooth=.65f;}
            else if(role.Contains("Pupil")){tint=new Color(.01f,.009f,.008f);smooth=.70f;}
            tint.a=1;
            var m=new Material(p.windowBlue){name=role+" "+style,enableInstancing=true};
            m.SetColor("_BaseColor",tint);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
            portraits[key]=m;return m;
        }
        void AttachPortrait(GameObject prefab,DemoPalette p,Style style)
        {
            var holder=Geometry.Group("Detailed imperial portrait",Head,Vector3.zero);
            var model=Instantiate(prefab,holder.transform,false);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0){Destroy(holder);return;}
            // Same orientation as original MakeHuman fixture. Anchor sole of
            // neck, preserving head height and weapon mounting transforms.
            var b=renderers[0].bounds;
            foreach(var r in renderers){b.Encapsulate(r.bounds);var mats=r.sharedMaterials;
                for(int j=0;j<mats.Length;j++){
                    string raw=mats[j]?mats[j].name:"PortraitSkin";string role="PortraitSkin";
                    foreach(string part in new[]{"Lip","Lid","Hair","Strand","Sclera","Iris","Pupil"})if(raw.Contains("Portrait"+part)){role="Portrait"+part;break;}
                    mats[j]=PortraitMaterial(p,style,role);
                }r.sharedMaterials=mats;}
            model.transform.localScale*=.332f/Mathf.Max(.001f,b.size.y);
            b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
            model.transform.position+=new Vector3(holder.transform.position.x-b.center.x,holder.transform.position.y-b.min.y,holder.transform.position.z-b.center.z);
            holder.transform.localRotation=Quaternion.Euler(0,180,0);
        }

        Transform Bone(B id,Transform parent,Vector3 local)
        {
            var n=Geometry.Group(id.ToString(),parent,local).transform;
            bones[(int)id]=n;return n;
        }
        void MakeBones()
        {
            bones=new Transform[Enum.GetValues(typeof(B)).Length];
            var pelvis=Bone(B.Pelvis,transform,V(0,.865f,0));
            var spine=Bone(B.Spine,pelvis,V(0,.142f,0));
            var neck=Bone(B.Neck,spine,V(0,.465f,0));
            Head=Bone(B.Head,neck,V(0,.018f,0)); // base of head y=1.49
            LeftArm=Bone(B.LArm,spine,V(-.219f,.354f,.002f));
            var le=Bone(B.LElbow,LeftArm,V(-.018f,-.275f,.009f));
            LeftHand=Bone(B.LHand,le,V(-.005f,-.251f,.005f));
            RightArm=Bone(B.RArm,spine,V(.219f,.354f,.002f));
            var re=Bone(B.RElbow,RightArm,V(.018f,-.275f,.009f));
            RightHand=Bone(B.RHand,re,V(.005f,-.251f,.005f));
            LeftLeg=Bone(B.LHip,pelvis,V(-.125f,-.020f,0));
            var lk=Bone(B.LKnee,LeftLeg,V(-.009f,-.387f,.014f));
            Bone(B.LFoot,lk,V(0,-.372f,-.004f));
            RightLeg=Bone(B.RHip,pelvis,V(.125f,-.020f,0));
            var rk=Bone(B.RKnee,RightLeg,V(.009f,-.387f,.014f));
            Bone(B.RFoot,rk,V(0,-.372f,-.004f));
            Bone(B.LTail,pelvis,V(-.12f,-.035f,-.03f));
            Bone(B.RTail,pelvis,V(.12f,-.035f,-.03f));
        }

        static Material[] Materials(DemoPalette p,bool armored,Style style)
        {
            int id=unchecked(p.GetInstanceID()*8+(int)style*2+(armored?1:0));
            if(cachedMaterials.TryGetValue(id,out var old)&&old[0])return old;
            if(!weave)
            {
                // Shared, original 64x64 woven variation; no new downloaded
                // images or one texture/material allocation per citizen.
                weave=new Texture2D(64,64,TextureFormat.RGBA32,true){name="Imperial fine woven wool",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
                var pixels=new Color32[64*64];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float thread=Mathf.Sin(x*Mathf.PI*.5f)+Mathf.Sin(y*Mathf.PI*.5f+.8f);
                    float mot=.96f+.022f*thread+.021f*Mathf.Sin(x*.39f+y*.55f);
                    byte v=(byte)Mathf.Clamp(Mathf.RoundToInt(mot*255),215,255);
                    pixels[y*64+x]=new Color32(v,v,v,255);
                }
                weave.SetPixels32(pixels);weave.Apply(true,true);
            }
            Material cloth(Material basis,Color tint,string name)
            {
                // Keep the actual PBR cloth normal/roughness from 0.10 for
                // every color variant; tint must not inherit plaster normals.
                var result=new Material(p.uniformBlue){name=name,enableInstancing=true};
                tint.a=1;
                result.SetColor("_BaseColor",tint);
                if(result.HasProperty("_DetailAlbedoMap")&&result.HasProperty("_DetailAlbedoMapScale")){
                    result.SetTexture("_DetailAlbedoMap",weave);
                    result.SetTextureScale("_DetailAlbedoMap",UV(4,4));
                    result.SetFloat("_DetailAlbedoMapScale",.28f);result.EnableKeyword("_DETAIL_SCALED");
                }
                return result;
            }
            var coat=armored?p.imperialRed:style==Style.Scholar?p.imperialTeal:style==Style.Artisan?p.leather:style==Style.Veteran?p.imperialRed:p.uniformBlue;
            Color wool=coat.GetColor("_BaseColor");
            var lining=armored?p.uniformBlue:style==Style.Scholar?p.imperialGold:style==Style.Artisan?p.imperialTeal:p.imperialRed;
            Color liningColor=lining.GetColor("_BaseColor");
            var materials=new[]{
                cloth(coat,wool,"Tailored wool"),cloth(p.uniformBlue,wool*.48f,"Dark woven trousers"),
                p.leather,p.imperialGold,p.steel,p.ivory,p.dark,
                cloth(lining,liningColor*.77f,"Velvet facing and lining"),PortraitMaterial(p,style,"PortraitSkin")
            };
            cachedMaterials[id]=materials;return materials;
        }

        struct Row
        {
            public float y,x,z,cx,cz;
            public Row(float y,float x,float z,float cx=0,float cz=0){this.y=y;this.x=x;this.z=z;this.cx=cx;this.cz=cz;}
        }
        static Row R(float y,float x,float z,float cx=0,float cz=0)=>new Row(y,x,z,cx,cz);

        sealed class Draft
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<BoneWeight> w=new List<BoneWeight>();
            readonly List<int>[] tris=new List<int>[Enum.GetValues(typeof(M)).Length];
            public Draft(){for(int i=0;i<tris.Length;i++)tris[i]=new List<int>();}
            int Point(Vector3 value,Vector2 tex,BoneWeight weight){int index=v.Count;v.Add(value);uv.Add(tex);w.Add(weight);return index;}
            void Tri(M mat,int a,int b,int c){var t=tris[(int)mat];t.Add(a);t.Add(b);t.Add(c);}
            void Quad(M mat,int a,int b,int c,int d){Tri(mat,a,b,c);Tri(mat,a,c,d);}
            // Closed or open elliptic ring surface. Adjacent rows share mesh
            // vertices; the cuff, elbow and knee really deform together.
            public void Profile(M mat,Row[] rows,int sides,Func<float,BoneWeight> weight,float fold=0,float start=-Mathf.PI,float end=Mathf.PI,bool reverse=false,float frontHem=0,bool hemShape=false)
            {
                int begin=v.Count;
                for(int r=0;r<rows.Length;r++)
                for(int j=0;j<=sides;j++)
                {
                    var q=rows[r];float u=(float)j/sides,a=Mathf.Lerp(start,end,u);
                    float rip=1+fold*(Mathf.Sin(a*7+q.y*11)+.34f*Mathf.Sin(a*13-q.y*19));
                    float hem=hemShape?frontHem*Mathf.Cos(a)*(rows.Length==2?1:1-(float)r/(rows.Length-1)):0;
                    var pt=V(q.cx+Mathf.Sin(a)*q.x*rip,q.y+hem,q.cz+Mathf.Cos(a)*q.z*rip);
                    Point(pt,UV(u,q.y*2),weight(q.y));
                }
                for(int r=0;r<rows.Length-1;r++)for(int j=0;j<sides;j++)
                {
                    int a=begin+r*(sides+1)+j,b=a+1,c=a+sides+1,d=c+1;
                    // At +Z, increasing angle points +X and height +Y.
                    // Order faces outward; lining uses reversed triangles.
                    if(!reverse)Quad(mat,a,b,d,c);else Quad(mat,a,c,d,b);
                }
            }
            public void Ribbon(M mat,Vector3[] center,float[] widths,Func<float,BoneWeight> weight,Vector3 across)
            {
                int first=v.Count;
                for(int i=0;i<center.Length;i++)
                {
                    var p=center[i];float half=widths[i]*.5f;
                    Point(p-across*half,UV(0,(float)i/(center.Length-1)),weight(p.y));
                    Point(p+across*half,UV(1,(float)i/(center.Length-1)),weight(p.y));
                }
                for(int i=0;i<center.Length-1;i++)
                {
                    int a=first+i*2;
                    Quad(mat,a,a+1,a+3,a+2);
                }
            }
            // Oval embossed medallion / button, with a real beveled rim.
            // Front +Z; one smooth face and a recessed radial edge.
            public void Disc(M mat,Vector3 c,float rx,float ry,float depth,BoneWeight weight,int sides=10)
            {
                int start=v.Count;
                int center=Point(c+V(0,0,depth),UV(.5f,.5f),weight);
                for(int ring=0;ring<2;ring++)
                for(int i=0;i<=sides;i++)
                {
                    float a=2*Mathf.PI*i/sides,rad=ring==0?.79f:1;
                    Point(c+V(Mathf.Sin(a)*rx*rad,Mathf.Cos(a)*ry*rad,ring==0?depth:0),UV(.5f+.5f*Mathf.Sin(a)*rad,.5f+.5f*Mathf.Cos(a)*rad),weight);
                }
                for(int i=0;i<sides;i++)
                {
                    int a=start+1+i,b=a+1,d=a+sides+1,e=d+1;
                    Tri(mat,center,b,a);
                    Quad(mat,a,b,e,d);
                }
            }
            public Mesh Finish(string name,Matrix4x4[] bindposes)
            {
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt16};
                mesh.SetVertices(v);mesh.SetUVs(0,uv);
                if(bindposes!=null){mesh.bindposes=bindposes;mesh.boneWeights=w.ToArray();}
                mesh.subMeshCount=tris.Length;
                for(int i=0;i<tris.Length;i++)mesh.SetTriangles(tris[i],i,false);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                return mesh;
            }
        }

        Mesh MakeBody(bool armored,Style style)
        {
            var d=new Draft();
            BoneWeight Torso(float y)=>Blend(B.Pelvis,B.Spine,Ease(.87f,1.12f,y));
            // Fitted waist, chest volume, shoulder slope and high collar.
            var chest=new[]{
                R(.845f,.178f,.126f),R(.89f,.180f,.124f),R(.97f,.159f,.112f),
                R(1.04f,.158f,.112f),R(1.13f,.181f,.129f,0,.005f),
                R(1.24f,.204f,.136f,0,.007f),R(1.33f,.222f,.119f),
                R(1.385f,.206f,.103f),R(1.43f,.145f,.086f),
                R(1.46f,.079f,.065f),R(1.475f,.065f,.061f)
            };
            d.Profile(M.Coat,chest,18,Torso,.027f);
            // Split, lined long coat: two independently weighted curved
            // skirts with asymmetric hem. The inner cloth is genuine volume.
            foreach(int side in new[]{-1,1})
            {
                B tail=side<0?B.LTail:B.RTail;
                float start=side<0?-Mathf.PI+.045f:.15f,end=side<0?-.15f:Mathf.PI-.045f;
                BoneWeight Tail(float y)=>Blend(tail,B.Pelvis,Ease(.61f,.93f,y));
                var hem=new[]{R(.43f,.280f,.189f,0,-.014f),R(.48f,.278f,.187f,0,-.013f),R(.58f,.273f,.184f),R(.71f,.262f,.177f),R(.83f,.252f,.170f),R(.885f,.231f,.154f),R(.94f,.180f,.132f)};
                var inner=new Row[hem.Length];
                for(int i=0;i<hem.Length;i++){var r=hem[i];inner[i]=R(r.y+.006f,r.x-.006f,r.z-.006f,r.cx,r.cz);}
                d.Profile(M.Coat,hem,9,Tail,.052f,start,end,false,.075f,true);
                d.Profile(M.Accent,inner,9,Tail,.052f,start,end,true,.075f,true);
                // Gold piping follows the hem itself, not a floating belt.
                var lower=new[]{R(.446f,.285f,.194f,0,-.014f),R(.456f,.284f,.193f,0,-.014f)};
                d.Profile(M.Gold,lower,10,Tail,.052f,start,end,false,.075f,true);
            }
            // Standing velvet collar with thin gilt crest, open at the throat.
            d.Profile(M.Skin,new[]{R(1.465f,.058f,.055f),R(1.50f,.064f,.059f),R(1.515f,.062f,.057f)},12,_=>Weight(B.Neck));
            d.Profile(M.Accent,new[]{R(1.43f,.082f,.076f),R(1.46f,.078f,.070f),R(1.50f,.075f,.066f)},16,_=>Weight(B.Neck),0,.29f,2*Mathf.PI-.29f);
            d.Profile(M.Gold,new[]{R(1.493f,.076f,.068f),R(1.503f,.074f,.067f)},16,_=>Weight(B.Neck),0,.29f,2*Mathf.PI-.29f);
            // Slanted imperial lapels, embroidered gold piping and double
            // row of delicate metal fasteners, following chest curvature.
            foreach(int side in new[]{-1,1})
            {
                var seam=new[]{V(side*.035f,1.065f,.123f),V(side*.072f,1.15f,.132f),V(side*.092f,1.25f,.131f),V(side*.104f,1.35f,.111f),V(side*.060f,1.445f,.073f)};
                d.Ribbon(M.Accent,seam,new[]{.025f,.045f,.058f,.062f,.022f},Torso,Vector3.right);
                var edge=new Vector3[seam.Length];for(int i=0;i<edge.Length;i++)edge[i]=seam[i]+V(side*.028f,0,.004f);
                d.Ribbon(M.Gold,edge,new[]{.007f,.007f,.007f,.007f,.005f},Torso,Vector3.right);
                for(int i=0;i<4;i++)d.Disc(M.Gold,V(side*.050f,1.055f+i*.077f,.139f),.012f,.012f,.007f,Torso(1.055f+i*.077f),6);
            }
            d.Profile(M.Leather,new[]{R(.925f,.181f,.139f),R(.936f,.184f,.140f),R(.984f,.181f,.137f),R(.994f,.177f,.134f)},16,Torso);
            d.Disc(M.Gold,V(0,.959f,.147f),.044f,.027f,.009f,Torso(.959f),12);
            d.Disc(M.Dark,V(0,.959f,.158f),.027f,.014f,.004f,Torso(.959f),10);
            BuildLimb(d,-1,armored);
            BuildLimb(d,1,armored);
            if(armored)
            {
                // Shaped segmented cuirass. Extra material follows the body
                // rather than a giant spherical breastplate detached from it.
                d.Profile(M.Steel,new[]{R(1.025f,.169f,.124f),R(1.12f,.189f,.143f),R(1.23f,.211f,.153f,0,.003f),R(1.32f,.218f,.140f),R(1.38f,.192f,.111f)},14,Torso,0,-1.47f,1.47f);
                d.Profile(M.Gold,new[]{R(1.027f,.172f,.126f),R(1.037f,.172f,.126f)},14,Torso,0,-1.47f,1.47f);
                d.Ribbon(M.Gold,new[]{V(0,1.09f,.151f),V(0,1.22f,.163f),V(0,1.33f,.143f)},new[]{.013f,.016f,.007f},Torso,Vector3.right);
                d.Disc(M.Gold,V(0,1.265f,.162f),.043f,.052f,.009f,Torso(1.265f),12);
                d.Disc(M.Accent,V(0,1.265f,.174f),.024f,.035f,.008f,Torso(1.265f),10);
            }
            // Occupation-specific costume geometry over weighted fabric.
            if(style==Style.Artisan)
            {
                // Heavy curved leather smith/apothecary apron, stitched edges.
                d.Profile(M.Leather,new[]{R(.49f,.252f,.192f,0,.011f),R(.68f,.257f,.185f,0,.011f),R(.86f,.240f,.166f,0,.009f),R(1.05f,.163f,.127f,0,.010f),R(1.22f,.140f,.147f,0,.010f)},12,Torso,.018f,-.89f,.89f);
                foreach(int side in new[]{-1,1})d.Ribbon(M.Gold,new[]{V(side*.175f,.53f,.148f),V(side*.179f,.75f,.146f),V(side*.105f,1.05f,.113f),V(side*.091f,1.24f,.122f)},new[]{.006f,.006f,.005f,.005f},Torso,Vector3.right);
            }
            else if(style==Style.Scholar)
            {
                // Asymmetrical embroidered stole over velvet facing.
                var path=new[]{V(-.151f,.57f,.155f),V(-.13f,.87f,.167f),V(-.09f,1.05f,.135f),V(-.045f,1.22f,.151f),V(.11f,1.38f,.111f),V(.08f,1.45f,.085f)};
                d.Ribbon(M.Ivory,path,new[]{.068f,.065f,.061f,.053f,.048f,.031f},Torso,Vector3.right);
                for(int i=0;i<4;i++)d.Disc(M.Gold,V(-.14f+i*.009f,.62f+i*.09f,.179f),.018f,.012f,.004f,Torso(.62f+i*.09f),8);
            }
            else if(style==Style.Veteran)
            {
                // Woven ceremonial sash loops across fitted torso.
                d.Profile(M.Accent,new[]{R(.868f,.222f,.161f),R(.89f,.234f,.162f),R(.923f,.19f,.142f)},18,Torso,.035f);
                d.Profile(M.Gold,new[]{R(.89f,.237f,.166f),R(.899f,.235f,.165f)},18,Torso,.035f);
                for(int i=0;i<3;i++)d.Disc(M.Gold,V(-.093f+i*.043f,1.31f,.149f),.013f,.024f,.005f,Torso(1.31f),8);
            }
            Matrix4x4[] bind=new Matrix4x4[bones.Length];
            for(int i=0;i<bones.Length;i++)bind[i]=bones[i].worldToLocalMatrix*transform.localToWorldMatrix;
            return d.Finish(armored?"Imperial weighted armour":"Imperial weighted frock coat",bind);
        }

        void BuildLimb(Draft d,int side,bool armored)
        {
            B upper=side<0?B.LArm:B.RArm,fore=side<0?B.LElbow:B.RElbow,hand=side<0?B.LHand:B.RHand;
            B thigh=side<0?B.LHip:B.RHip,shin=side<0?B.LKnee:B.RKnee,foot=side<0?B.LFoot:B.RFoot;
            float sx=side*.219f,lx=side*.125f;
            BoneWeight Arm(float y)=>Blend(fore,upper,Ease(1.045f,1.15f,y));
            BoneWeight Leg(float y)=>Blend(shin,thigh,Ease(.39f,.53f,y));
            BoneWeight Boot(float y)=>Blend(foot,shin,Ease(.09f,.19f,y));
            d.Profile(M.Coat,new[]{R(.826f,.038f,.037f,sx+side*.023f,.015f),R(.87f,.047f,.045f,sx+side*.023f,.016f),R(.96f,.057f,.056f,sx+side*.022f,.016f),R(1.07f,.058f,.059f,sx+side*.018f,.012f),R(1.14f,.062f,.063f,sx+side*.014f,.008f),R(1.22f,.073f,.070f,sx+side*.010f,.005f),R(1.32f,.079f,.073f,sx,0),R(1.385f,.063f,.059f,sx-side*.012f,0),R(1.427f,.016f,.020f,sx-side*.029f,0)},12,Arm,.035f);
            // Layered cuffs and leather wrist, fitted to the deforming arm.
            d.Profile(M.Accent,new[]{R(.829f,.051f,.049f,sx+side*.023f,.014f),R(.842f,.056f,.053f,sx+side*.023f,.014f),R(.887f,.061f,.058f,sx+side*.021f,.014f),R(.901f,.061f,.058f,sx+side*.021f,.014f)},10,_=>Weight(fore));
            foreach(float y in new[]{.837f,.892f})
                d.Profile(M.Gold,new[]{R(y,.064f,.061f,sx+side*.023f,.014f),R(y+.007f,.063f,.060f,sx+side*.023f,.014f)},10,_=>Weight(fore));
            // Tapered closed glove with a separate anatomically placed
            // thumb. Fist geometry follows the actual wrist bone.
            float hx=sx+side*.023f;
            d.Profile(M.Leather,new[]{R(.704f,.014f,.016f,hx,.017f),R(.722f,.034f,.028f,hx,.020f),R(.759f,.041f,.035f,hx,.021f),R(.800f,.036f,.032f,hx,.018f),R(.84f,.030f,.030f,hx,.015f)},10,_=>Weight(hand),.025f);
            d.Profile(M.Leather,new[]{R(.743f,.005f,.007f,hx-side*.043f,.037f),R(.755f,.018f,.017f,hx-side*.035f,.036f),R(.794f,.016f,.017f,hx-side*.030f,.028f),R(.808f,.008f,.009f,hx-side*.022f,.022f)},8,_=>Weight(hand));
            // Soft, connected trousers: thigh -> narrowed knee -> calf.
            d.Profile(M.Trousers,new[]{R(.26f,.049f,.052f,lx+side*.008f,.009f),R(.33f,.062f,.068f,lx+side*.009f,.006f),R(.40f,.061f,.063f,lx+side*.009f,.009f),R(.46f,.058f,.065f,lx+side*.008f,.018f),R(.52f,.073f,.078f,lx+side*.005f,.018f),R(.63f,.088f,.087f,lx,.007f),R(.76f,.099f,.095f,lx,.004f),R(.865f,.096f,.089f,lx*.97f,0)},12,Leg,.032f);
            // Shaped leather riding boot with forward toe, arch and welt.
            d.Profile(M.Leather,new[]{R(.035f,.065f,.143f,lx+side*.009f,.057f),R(.055f,.074f,.152f,lx+side*.009f,.061f),R(.100f,.071f,.143f,lx+side*.009f,.052f),R(.145f,.065f,.095f,lx+side*.009f,.030f),R(.19f,.054f,.063f,lx+side*.009f,.008f),R(.27f,.058f,.065f,lx+side*.009f,.006f),R(.36f,.066f,.071f,lx+side*.009f,.006f),R(.385f,.065f,.069f,lx+side*.009f,.006f)},12,Boot,.022f);
            d.Profile(M.Dark,new[]{R(.014f,.064f,.142f,lx+side*.009f,.057f),R(.019f,.075f,.153f,lx+side*.009f,.061f),R(.042f,.075f,.153f,lx+side*.009f,.061f),R(.049f,.069f,.146f,lx+side*.009f,.060f)},10,_=>Weight(foot));
            d.Profile(M.Gold,new[]{R(.364f,.067f,.072f,lx+side*.009f,.006f),R(.371f,.067f,.072f,lx+side*.009f,.006f)},10,_=>Weight(shin));
            // Layered rounded shoulder ornament grows from the shoulder
            // shape. Armored uses steel scales instead of cloth epaulettes.
            d.Profile(armored?M.Steel:M.Accent,new[]{R(1.305f,.077f,.076f,sx,0),R(1.33f,.090f,.084f,sx-side*.002f,0),R(1.371f,.093f,.083f,sx-side*.012f,0),R(1.408f,.066f,.060f,sx-side*.024f,0),R(1.431f,.020f,.022f,sx-side*.031f,0)},10,_=>Weight(upper));
            d.Profile(M.Gold,new[]{R(1.321f,.088f,.084f,sx,0),R(1.332f,.092f,.085f,sx-side*.003f,0)},10,_=>Weight(upper));
        }

        /// <param name="stride">Signed foot swing in degrees, typically -32..32.</param>
        /// <param name="attack">Normalized attack envelope/progress, 0 idle, 0..1 swing.</param>
        public void Pose(float stride,float attack,bool guarding,bool flying)
        {
            if(bones==null)return;
            float s=Mathf.Clamp(stride,-42,42),a=Mathf.Clamp01(attack);
            float strike=Mathf.Sin(a*Mathf.PI);
            float walking=flying?0:Mathf.Abs(s)/42;
            bones[(int)B.Pelvis].localRotation=Quaternion.Euler(0,s*.035f,s*.025f);
            bones[(int)B.Spine].localRotation=Quaternion.Euler(flying?-11:guarding?6:-walking*3,-s*.10f,s*-.045f);
            bones[(int)B.Neck].localRotation=Quaternion.Euler(flying?8:0,s*.045f,0);
            Head.localRotation=Quaternion.Euler(0,s*.055f,-s*.018f);
            LeftLeg.localRotation=Quaternion.Euler(flying?17:s,0,flying?-5:0);
            RightLeg.localRotation=Quaternion.Euler(flying?24:-s,0,flying?5:0);
            bones[(int)B.LKnee].localRotation=Quaternion.Euler(flying?-26:Mathf.Max(0,-s)*1.12f,0,0);
            bones[(int)B.RKnee].localRotation=Quaternion.Euler(flying?-30:Mathf.Max(0,s)*1.12f,0,0);
            bones[(int)B.LFoot].localRotation=Quaternion.Euler(flying?12:-s*.22f,0,0);
            bones[(int)B.RFoot].localRotation=Quaternion.Euler(flying?16:s*.22f,0,0);
            LeftArm.localRotation=Quaternion.Euler(flying?-28:guarding?-53:-s*.42f,0,flying?24:guarding?25:8);
            RightArm.localRotation=Quaternion.Euler(flying?-24:guarding?-62:s*.36f-95*strike,0,flying?-24:guarding?-21:-9-17*strike);
            bones[(int)B.LElbow].localRotation=Quaternion.Euler(guarding?-72:-13-walking*18,0,0);
            bones[(int)B.RElbow].localRotation=Quaternion.Euler(guarding?-69:-11-30*strike-walking*16,0,0);
            LeftHand.localRotation=Quaternion.Euler(guarding?14:0,0,0);
            RightHand.localRotation=Quaternion.Euler(14*strike,0,0);
            bones[(int)B.LTail].localRotation=Quaternion.Euler(flying?-18:Mathf.Min(0,-s)*.34f,0,s*.11f);
            bones[(int)B.RTail].localRotation=Quaternion.Euler(flying?-18:Mathf.Min(0,s)*.34f,0,s*-.11f);
        }
        // A separate blended upper-body pose for each weapon class. At the
        // start and end of an attack the ordinary gait is fully restored.
        public void PoseClassAttack(RealmClass cls,float progress,bool guarding,bool flying){
            if(bones==null||guarding||flying||progress<=0)return;
            float t=Mathf.Clamp01(progress),weight=Mathf.Sin(t*Mathf.PI);
            Quaternion Blend(Transform b,Vector3 e)=>Quaternion.Slerp(b.localRotation,Quaternion.Euler(e),weight);
            if(cls==RealmClass.Archer){
                RightArm.localRotation=Blend(RightArm,new Vector3(-69,-19,-25));
                LeftArm.localRotation=Blend(LeftArm,new Vector3(-58,42,18));
                var elbow=bones[(int)B.LElbow];elbow.localRotation=Blend(elbow,new Vector3(-88,-18,0));
                var draw=bones[(int)B.RElbow];draw.localRotation=Blend(draw,new Vector3(-23,0,0));
            }else if(cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman){
                RightArm.localRotation=Blend(RightArm,new Vector3(-88,9,-15));
                LeftArm.localRotation=Blend(LeftArm,new Vector3(-59,0,42));
                var elbow=bones[(int)B.RElbow];elbow.localRotation=Blend(elbow,new Vector3(-35,0,0));
            }else if(cls==RealmClass.Tank){
                RightArm.localRotation=Blend(RightArm,new Vector3(Mathf.Lerp(-135,-55,Mathf.SmoothStep(0,1,t)),0,-28));
                LeftArm.localRotation=Blend(LeftArm,new Vector3(-70,24,25));
                var spine=bones[(int)B.Spine];spine.localRotation=Blend(spine,new Vector3(-12,Mathf.Sin(t*Mathf.PI*2)*16,0));
            }
        }
    }
}
