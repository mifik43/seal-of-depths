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
        // Wing mounts belong to the same animated upper-torso bone as the
        // weighted coat and shoulders. They are visual, never physics joints.
        public Transform UpperBackBone=>bones[(int)B.Spine];
        public Vector3 WingMountLocal(bool powerful)
        {
            float y=powerful?1.39f:1.35f;
            return V(0,y-1.007f,-.076f*Depth(y,bodyStyle));
        }
        public float WingShoulderHalfWidth(bool powerful)=>.145f*Width(powerful?1.39f:1.35f,bodyStyle);

        public int BodyTriangleCount { get; private set; }

        enum B { Pelvis, Spine, Neck, Head, LArm, LElbow, LHand, RArm, RElbow, RHand, LHip, LKnee, LFoot, RHip, RKnee, RFoot, LTail, RTail }
        enum M { Coat, Trousers, Leather, Gold, Steel, Ivory, Dark, Accent, Skin }
        Transform[] bones;
        SkinnedMeshRenderer portraitBlink;int blinkIndex=-1;float lastBlink;
        public SkinnedMeshRenderer PortraitBlinkRenderer=>portraitBlink;
        public int PortraitBlinkIndex=>blinkIndex;
        public void UpdatePortrait(float time,uint identity)
        {
            if(!portraitBlink||blinkIndex<0)return;
            float value=RealmMotion.Blink(time,identity)*100;
            if(Mathf.Abs(value-lastBlink)<.001f)return;
            portraitBlink.SetBlendShapeWeight(blinkIndex,value);lastBlink=value;
        }
        public enum Style { Adventurer, Veteran, Scholar, Artisan }
        static readonly Mesh[] cachedBodies = new Mesh[8];
        Style bodyStyle;
        const float HeadHeight=.306f;
        static readonly Dictionary<int, Material[]> cachedMaterials = new Dictionary<int, Material[]>();
        static Texture2D weave,campaignCoatDetail,workshopApronDetail;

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
            avatar.bodyStyle=style;avatar.MakeBones();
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
        static Texture2D portraitHairDetail,portraitIrisDetail;
        static Material PortraitMaterial(DemoPalette p,Style style,string role)
        {
            string key=p.GetInstanceID()+":"+style+":"+role;
            if(portraits.TryGetValue(key,out var old)&&old)return old;
            int i=(int)style;
            Color[] skins={new Color(.74f,.50f,.36f),new Color(.64f,.43f,.31f),new Color(.82f,.62f,.48f),new Color(.54f,.34f,.23f)};
            // Muted chestnut, silver, auburn and walnut pigments match the original
            // imperial concept instead of over-bright, painted plastic tones.
            Color[] hairs={new Color(.088f,.046f,.028f),new Color(.42f,.40f,.37f),new Color(.215f,.080f,.048f),new Color(.082f,.060f,.040f)};
            Color[] eyes={new Color(.21f,.31f,.14f),new Color(.24f,.37f,.43f),new Color(.38f,.20f,.08f),new Color(.28f,.17f,.065f)};
            Color tint=skins[i];float smooth=.24f;
            if(role.Contains("Lip")){tint=new Color(tint.r*.81f,tint.g*.64f,tint.b*.62f);smooth=.37f;}
            else if(role.Contains("Lid"))tint=new Color(tint.r*.79f,tint.g*.72f,tint.b*.70f);
            // Connected sculpted hair uses a shared directional detail map;
            // subtle same-pigment highlights rather than detached bright leaves.
            else if(role.Contains("Hair")){tint=hairs[i];smooth=.33f;}
            else if(role.Contains("Strand")){tint=hairs[i]*1.055f;smooth=.36f;}
            else if(role.Contains("Sclera")){tint=new Color(.77f,.73f,.70f);smooth=.42f;}
            else if(role.Contains("Iris")){tint=eyes[i];smooth=.44f;}
            else if(role.Contains("Pupil")){tint=new Color(.008f,.007f,.006f);smooth=.46f;}
            tint.a=1;
            var m=new Material(p.windowBlue){name=role+" "+style,enableInstancing=true};
            m.SetColor("_BaseColor",tint);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
            if(role.Contains("Hair")||role.Contains("Strand")){
                if(!portraitHairDetail)portraitHairDetail=Resources.Load<Texture2D>("Textures/portrait_hair_detail_albedo");
                // Older local asset sets still have a valid base material.
                if(portraitHairDetail)m.SetTexture("_BaseMap",portraitHairDetail);
            }else if(role.Contains("Iris")){
                if(!portraitIrisDetail)portraitIrisDetail=Resources.Load<Texture2D>("Textures/portrait_iris_albedo");
                if(portraitIrisDetail)m.SetTexture("_BaseMap",portraitIrisDetail);
            }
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
                }r.sharedMaterials=mats;
                if(r is SkinnedMeshRenderer face&&face.sharedMesh){
                    for(int i=0;i<face.sharedMesh.blendShapeCount;i++){
                        string shape=face.sharedMesh.GetBlendShapeName(i);
                        if(shape=="Blink"||shape.EndsWith(".Blink",StringComparison.Ordinal)){portraitBlink=face;blinkIndex=i;break;}
                    }
                }
            }
            model.transform.localScale*=HeadHeight/Mathf.Max(.001f,b.size.y);
            b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
            model.transform.position+=new Vector3(holder.transform.position.x-b.center.x,holder.transform.position.y-b.min.y,holder.transform.position.z-b.center.z);
            holder.transform.localRotation=Quaternion.Euler(0,180,0);
        }

        Transform Bone(B id,Transform parent,Vector3 local)
        {
            // Every joint uses the same body-shape map as the weighted rest mesh.
            var parentOriginal=parent==transform?Vector3.zero:Unshape(transform.InverseTransformPoint(parent.position),bodyStyle);
            var original=parentOriginal+local;
            var shaped=Shape(original,bodyStyle);
            var n=Geometry.Group(id.ToString(),parent,parent.InverseTransformPoint(transform.TransformPoint(shaped))).transform;
            bones[(int)id]=n;return n;
        }
        // Soft anatomical body profiles, not an overall uniform scale.
        // Shoulder breadth, rib-cage depth and pelvis breadth vary smoothly.
        static float Width(float y,Style style)
        {
            float chest=Mathf.Exp(-Mathf.Pow((y-1.30f)/.26f,2));
            float hip=Mathf.Exp(-Mathf.Pow((y-.82f)/.22f,2));
            float shoulder=style==Style.Scholar?-.095f:style==Style.Artisan?.095f:style==Style.Veteran?.055f:0;
            float pelvis=style==Style.Scholar?-.025f:style==Style.Artisan?.055f:style==Style.Veteran?.018f:0;
            return 1+shoulder*chest+pelvis*hip;
        }
        static float Depth(float y,Style style)
        {
            float chest=Mathf.Exp(-Mathf.Pow((y-1.18f)/.35f,2));
            return 1+chest*(style==Style.Scholar?-.085f:style==Style.Artisan?.105f:style==Style.Veteran?.065f:0);
        }
        static Vector3 Shape(Vector3 p,Style style)=>V(p.x*Width(p.y,style),p.y,p.z*Depth(p.y,style));
        static Vector3 Unshape(Vector3 p,Style style)=>V(p.x/Width(p.y,style),p.y,p.z/Depth(p.y,style));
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
            Material[] materials;
            // Construct only the selected outfit's materials: no orphan
            // copies of the old coat/lining when the campaign variant loads.
            // Untouched armour and other professions keep their prior slots.
            if(style==Style.Adventurer&&!armored){
                var navy=cloth(p.uniformBlue,new Color(.10f,.15f,.23f),"Imperial campaign embroidery");
                if(!campaignCoatDetail)campaignCoatDetail=Resources.Load<Texture2D>("Textures/imperial_campaign_embroidery");
                if(campaignCoatDetail){navy.SetTexture("_BaseMap",campaignCoatDetail);navy.SetColor("_BaseColor",Color.white);}
                navy.SetFloat("_BumpScale",.38f);navy.SetFloat("_Smoothness",.36f);
                var breeches=cloth(p.uniformBlue,new Color(.58f,.52f,.40f),"Woven campaign breeches");
                var waistcoat=cloth(p.uniformBlue,new Color(.77f,.69f,.53f),"Woven ivory waistcoat");
                waistcoat.SetTextureScale("_BaseMap",UV(3,3));
                breeches.SetTextureScale("_BaseMap",UV(2,2));
                var warm=cloth(p.uniformBlue,new Color(.41f,.30f,.19f),"Warm campaign lining");
                var hide=new Material(p.leather){name="Dark campaign riding leather",enableInstancing=true};
                hide.SetColor("_BaseColor",new Color(.056f,.048f,.041f));hide.SetFloat("_Smoothness",.27f);
                materials=new[]{navy,breeches,hide,p.imperialGold,p.steel,waistcoat,p.dark,warm,PortraitMaterial(p,style,"PortraitSkin")};
            }else if(style==Style.Artisan&&!armored){
                // Workwear uses the same nine material slots. Real leather
                // apron and linen, not a reskinned ceremonial uniform.
                var apron=new Material(p.leather){name="Workshop stitched leather",enableInstancing=true};
                apron.SetColor("_BaseColor",new Color(.31f,.18f,.095f));apron.SetFloat("_Smoothness",.20f);
                if(!workshopApronDetail)workshopApronDetail=Resources.Load<Texture2D>("Textures/imperial_workshop_leather");
                if(workshopApronDetail){apron.SetTexture("_BaseMap",workshopApronDetail);apron.SetColor("_BaseColor",Color.white);}
                var linen=cloth(p.uniformBlue,new Color(.67f,.60f,.49f),"Workshop woven linen");linen.SetTextureScale("_BaseMap",UV(4,4));
                var breeches=cloth(p.uniformBlue,new Color(.28f,.24f,.18f),"Workshop dark woven trousers");breeches.SetTextureScale("_BaseMap",UV(2,2));
                var canvas=cloth(p.uniformBlue,new Color(.34f,.23f,.14f),"Workshop canvas lining");
                var hide=new Material(p.leather){name="Workshop oiled riding leather",enableInstancing=true};hide.SetColor("_BaseColor",new Color(.075f,.058f,.042f));hide.SetFloat("_Smoothness",.23f);
                var brass=new Material(p.imperialGold){name="Workshop aged brass",enableInstancing=true};brass.SetColor("_BaseColor",new Color(.54f,.38f,.19f));brass.SetFloat("_Smoothness",.35f);
                materials=new[]{apron,breeches,hide,brass,p.steel,linen,p.dark,canvas,PortraitMaterial(p,style,"PortraitSkin")};
            }else{
                var coat=armored?p.imperialRed:style==Style.Scholar?p.imperialTeal:style==Style.Artisan?p.leather:style==Style.Veteran?p.imperialRed:p.uniformBlue;
                Color wool=coat.GetColor("_BaseColor");
                var lining=armored?p.uniformBlue:style==Style.Scholar?p.imperialGold:style==Style.Artisan?p.imperialTeal:p.imperialRed;
                Color liningColor=lining.GetColor("_BaseColor");
                materials=new[]{
                    cloth(coat,wool,"Tailored wool"),cloth(p.uniformBlue,wool*.48f,"Dark woven trousers"),
                    p.leather,p.imperialGold,p.steel,p.ivory,p.dark,
                    cloth(lining,liningColor*.77f,"Velvet facing and lining"),PortraitMaterial(p,style,"PortraitSkin")
                };
            }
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
            public void Profile(M mat,Row[] rows,int sides,Func<float,BoneWeight> weight,float fold=0,float start=-Mathf.PI,float end=Mathf.PI,bool reverse=false,float frontHem=0,bool hemShape=false,bool closeCaps=false,Func<float,float,BoneWeight> surfaceWeight=null,Func<float,float,Vector2> texture=null,Func<int,int,M> panelMaterial=null,Func<int,float,float> sampleAngle=null)
            {
                int begin=v.Count;
                for(int r=0;r<rows.Length;r++)
                for(int j=0;j<=sides;j++)
                {
                    var q=rows[r];float u=(float)j/sides,a=sampleAngle==null?Mathf.Lerp(start,end,u):sampleAngle(r,u);
                    float rip=1+fold*(Mathf.Sin(a*7+q.y*11)+.34f*Mathf.Sin(a*13-q.y*19));
                    float hem=hemShape?frontHem*Mathf.Cos(a)*(rows.Length==2?1:1-(float)r/(rows.Length-1)):0;
                    var pt=V(q.cx+Mathf.Sin(a)*q.x*rip,q.y+hem,q.cz+Mathf.Cos(a)*q.z*rip);
                    Point(pt,texture==null?UV(u,q.y*2):texture(u,q.y),surfaceWeight==null?weight(q.y):surfaceWeight(q.y,a));
                }
                for(int r=0;r<rows.Length-1;r++)for(int j=0;j<sides;j++)
                {
                    int a=begin+r*(sides+1)+j,b=a+1,c=a+sides+1,d=c+1;
                    // At +Z, increasing angle points +X and height +Y.
                    // Order faces outward; lining uses reversed triangles.
                    M part=panelMaterial==null?mat:panelMaterial(r,j);
                    if(!reverse)Quad(part,a,b,d,c);else Quad(part,a,c,d,b);
                }
                if(closeCaps&&Mathf.Abs(end-start)>6.2f){
                    for(int cap=0;cap<2;cap++){
                        int r=cap==0?0:rows.Length-1;var q=rows[r];int center=Point(V(q.cx,q.y,q.cz),UV(.5f,.5f),surfaceWeight==null?weight(q.y):surfaceWeight(q.y,0));
                        for(int j=0;j<sides;j++){int a=begin+r*(sides+1)+j; if(cap==0)Tri(mat,center,a+1,a);else Tri(mat,center,a,a+1);}
                    }
                }
            }
            // A real lined cloth panel: paired shell vertices share exactly
            // the same two-bone influence, and every slit/hem/top edge is
            // sewn closed. Every outer ring retains its exact original
            // shape and weights. The narrow gilded welt is the actual
            // bevel between cloth and lining, not a separately floating,
            // differently weighted strip.
            public void LinedPanel(Row[] rows,int sides,Func<float,BoneWeight> weight,float fold,float start,float end,float frontHem,bool campaign=false,int side=1,bool workshop=false)
            {
                const float thickness=.006f;
                int first=v.Count,stride=sides+1,count=rows.Length*stride;
                Vector3 Sample(int r,int j,bool inner){
                    var q=rows[r];float u=(float)j/sides,a=Mathf.Lerp(start,end,u);
                    if(campaign){
                        float flare=1-Ease(.82f,.94f,q.y);
                        float lower=1-Ease(.57f,.72f,q.y);
                        float front=Mathf.Lerp(.87f,1.20f,flare)-.30f*lower,back=Mathf.Lerp(.12f,1.10f,flare)-.11f*lower;
                        a=side>0?Mathf.Lerp(front,Mathf.PI-back,u):Mathf.Lerp(-Mathf.PI+back,-front,u);
                    }else if(workshop){
                        float flare=1-Ease(.82f,.94f,q.y);
                        float lower=1-Ease(.69f,.78f,q.y);
                        float front=Mathf.Lerp(.98f,1.24f,flare)-.42f*lower,back=Mathf.Lerp(.24f,1.18f,flare)-.08f*lower;
                        a=side>0?Mathf.Lerp(front,Mathf.PI-back,u):Mathf.Lerp(-Mathf.PI+back,-front,u);
                    }
                    float rip=(campaign||workshop)?1+fold*(.75f*Mathf.Sin(u*Mathf.PI*4.4f+q.y*6)+.25f*Mathf.Sin(u*Mathf.PI*8.2f-q.y*9)):1+fold*(Mathf.Sin(a*7+q.y*11)+.34f*Mathf.Sin(a*13-q.y*19));
                    float hem=frontHem*Mathf.Cos(a)*(1-(float)r/(rows.Length-1));
                    float inset=inner?thickness:0;
                    return V(q.cx+Mathf.Sin(a)*(q.x-inset)*rip,q.y+hem+inset,q.cz+Mathf.Cos(a)*(q.z-inset)*rip);
                }
                for(int layer=0;layer<2;layer++)
                for(int r=0;r<rows.Length;r++)
                for(int j=0;j<=sides;j++){
                    bool inner=layer!=0;float y=rows[r].y;
                    Vector2 tex=(campaign||workshop)&&!inner?UV(.05f+.90f*j/sides,.055f+.40f*r/(rows.Length-1)):UV((float)j/sides,y*2);
                    Point(Sample(r,j,inner),tex,weight(y));
                }
                for(int r=0;r<rows.Length-1;r++)
                for(int j=0;j<sides;j++){
                    int a=first+r*stride+j,b=a+1,c=a+stride,d=c+1;
                    Quad(M.Coat,a,b,d,c);
                    Quad(M.Accent,a+count,c+count,d+count,b+count);
                }
                // Each bridge traverses the corresponding outer and inner
                // edge in the opposite direction from their face winding.
                for(int j=0;j<sides;j++){
                    int a=first+j,b=a+1;Quad(M.Gold,b,a,a+count,b+count);
                    a=first+(rows.Length-1)*stride+j;b=a+1;Quad(M.Coat,a,b,b+count,a+count);
                }
                for(int r=0;r<rows.Length-1;r++){
                    int a=first+r*stride,b=a+stride;Quad(M.Accent,a,b,b+count,a+count);
                    a+=sides;b+=sides;Quad(M.Accent,b,a,a+count,b+count);
                }
            }
            static Vector3 Cross(Vector3 a,Vector3 b)=>V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
            static Vector3 Unit(Vector3 v)=>v/Mathf.Max(.000001f,v.magnitude);
            // A rounded swept tube follows the actual bent digit centerline,
            // including the undercut between phalanges. Same single hand bone
            // as before: no new skeleton, deformers or runtime allocations.
            public void Digit(M mat,Vector3[] center,float[] width,float[] depth,BoneWeight weight,int sides=8)
            {
                int first=v.Count;
                for(int r=0;r<center.Length;r++){
                    var tangent=Unit(center[Math.Min(r+1,center.Length-1)]-center[Math.Max(r-1,0)]);
                    var normal=Unit(Cross(V(0,0,1),tangent));var across=Unit(Cross(tangent,normal));
                    for(int j=0;j<=sides;j++){float a=2*Mathf.PI*j/sides;
                        Point(center[r]+normal*(Mathf.Cos(a)*depth[r])+across*(Mathf.Sin(a)*width[r]),UV((float)j/sides,(float)r/(center.Length-1)),weight);}
                }
                for(int r=0;r<center.Length-1;r++)for(int j=0;j<sides;j++){int a=first+r*(sides+1)+j;Quad(mat,a,a+1,a+sides+2,a+sides+1);}
                for(int cap=0;cap<2;cap++){int row=cap==0?0:center.Length-1;int c=Point(center[row],UV(.5f,.5f),weight);
                    for(int j=0;j<sides;j++){int a=first+row*(sides+1)+j;if(cap==0)Tri(mat,c,a+1,a);else Tri(mat,c,a,a+1);}}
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
            public Mesh Finish(string name,Matrix4x4[] bindposes,Style style=Style.Adventurer)
            {
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt16};
                if(bindposes!=null)for(int i=0;i<v.Count;i++)v[i]=Shape(v[i],style);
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
            var d=new Draft();bool campaign=style==Style.Adventurer&&!armored,workshop=style==Style.Artisan&&!armored;
            Vector2 Plain(float u,float y)=>UV(.04f+.43f*u,.57f+.38f*Mathf.InverseLerp(.80f,1.51f,y));
            BoneWeight Torso(float y)=>Blend(B.Pelvis,B.Spine,Ease(.87f,1.12f,y));
            // Fitted waist, chest volume, shoulder slope and high collar.
            var chest=new[]{
                R(.845f,.178f,.126f),R(.89f,.180f,.124f),R(.97f,.159f,.112f),
                R(1.00f,.161f,.115f),R(1.04f,.158f,.112f),R(1.13f,.181f,.129f,0,.005f),
                R(1.24f,.204f,.136f,0,.007f),R(1.33f,.210f,.123f),
                R(1.385f,.191f,.107f),R(1.43f,.145f,.086f),
                R(1.46f,.079f,.065f),R(1.475f,.065f,.061f)
            };
            if(campaign){
                // The center front is real fitted waistcoat, sharing the
                // torso ring rather than a flat rectangle over the chest.
                float Angle(int row,float u){
                    float f=chest[row].y;float open=.31f+.24f*Ease(1.02f,1.32f,f)-.22f*Ease(1.34f,1.475f,f);
                    float q=(u-.5f)*2,sign=q<0?-1:1;q=Mathf.Abs(q);
                    return sign*(q<=2f/9?Mathf.Lerp(0,open,q/(2f/9)):Mathf.Lerp(open,Mathf.PI,(q-2f/9)/(7f/9)));
                }
                d.Profile(M.Coat,chest,18,Torso,.027f,texture:Plain,panelMaterial:(r,j)=>j>=7&&j<=10?(chest[r].y<.93f?M.Trousers:M.Ivory):M.Coat,sampleAngle:Angle);
            }else if(workshop)d.Profile(M.Ivory,chest,18,Torso,.024f,panelMaterial:(r,j)=>chest[r].y<.93f?M.Trousers:M.Ivory);
            else d.Profile(M.Coat,chest,18,Torso,.046f);
            // Split, lined long coat: two independently weighted curved
            // skirts with asymmetric hem. The inner cloth is genuine volume.
            foreach(int side in new[]{-1,1})
            {
                B tail=side<0?B.LTail:B.RTail;
                float start=side<0?-Mathf.PI+.045f:.15f,end=side<0?-.15f:Mathf.PI-.045f;
                BoneWeight Tail(float y)=>Blend(tail,B.Pelvis,Ease(.61f,.93f,y));
                float hemRise=style==Style.Adventurer?.095f:style==Style.Artisan?.075f:style==Style.Veteran?.065f:.015f;
                float HemY(float y)=>y+hemRise*(1-Ease(.45f,.86f,y));
                var hem=new[]{R(.43f,.280f,.189f,0,-.014f),R(.48f,.278f,.187f,0,-.013f),R(.58f,.273f,.184f),R(.71f,.262f,.177f),R(.83f,.252f,.170f),R(.885f,.231f,.154f),R(.94f,.180f,.132f)};
                for(int i=0;i<hem.Length;i++)hem[i].y=HemY(hem[i].y);
                if(campaign){
                    // Split riding skirt: cut away the lower front and back
                    // around the leg swing; on the side the long fabric still
                    // hangs to the knee, with close waist and larger clearance.
                    for(int i=0;i<hem.Length;i++){
                        float flare=1-Ease(.76f,.93f,hem[i].y);
                        hem[i].x+=.060f*flare;hem[i].z+=.035f*flare;
                    }
                    d.LinedPanel(hem,11,Tail,.035f,start,end,.040f,true,side);
                }else if(workshop){
                    // A short split work apron, not the ceremonial knee-length
                    // coat. Warm flexible lining and matched weights stay sewn
                    // together, with clearance around moving upper thighs.
                    hem=new[]{R(.65f,.325f,.205f),R(.68f,.320f,.201f),R(.72f,.314f,.193f),R(.77f,.303f,.186f),R(.84f,.278f,.171f),R(.89f,.243f,.153f),R(.94f,.181f,.132f)};
                    d.LinedPanel(hem,11,Tail,.026f,start,end,.014f,false,side,true);
                }else d.LinedPanel(hem,11,Tail,.078f,start,end,.075f);
            }
            // Standing velvet collar with thin gilt crest, open at the throat.
            d.Profile(M.Skin,new[]{R(1.465f,.058f,.055f),R(1.50f,.064f,.059f),R(1.515f,.062f,.057f)},12,_=>Weight(B.Neck));
            d.Profile(workshop?M.Ivory:M.Accent,new[]{R(1.43f,.082f,.076f),R(1.46f,.078f,.070f),R(1.50f,.075f,.066f)},16,_=>Weight(B.Neck),0,.29f,2*Mathf.PI-.29f);
            if(!workshop)d.Profile(M.Gold,new[]{R(1.493f,.076f,.068f),R(1.503f,.074f,.067f)},16,_=>Weight(B.Neck),0,.29f,2*Mathf.PI-.29f);
            // Slanted imperial lapels, embroidered gold piping and double
            // row of delicate metal fasteners, following chest curvature.
            if(!workshop)foreach(int side in new[]{-1,1})
            {
                var seam=new[]{V(side*.035f,1.065f,.139f),V(side*.072f,1.15f,.149f),V(side*.092f,1.25f,.149f),V(side*.104f,1.35f,.132f),V(side*.060f,1.445f,.084f)};
                if(campaign){
                    // Tailored edge follows the actual curved coat/waistcoat
                    // transition, not the broad floating contrasting panels.
                    seam=new[]{V(side*.053f,1.065f,.115f),V(side*.080f,1.15f,.126f),V(side*.100f,1.25f,.131f),V(side*.102f,1.35f,.111f),V(side*.034f,1.445f,.081f)};
                    d.Ribbon(M.Gold,seam,new[]{.006f,.009f,.009f,.008f,.005f},Torso,Vector3.right);
                }else{
                    d.Ribbon(M.Accent,seam,new[]{.025f,.045f,.058f,.062f,.022f},Torso,Vector3.right);
                    var edge=new Vector3[seam.Length];for(int i=0;i<edge.Length;i++)edge[i]=seam[i]+V(side*.028f,0,.004f);
                    d.Ribbon(M.Gold,edge,new[]{.007f,.007f,.007f,.007f,.005f},Torso,Vector3.right);
                }
                for(int i=0;i<4;i++)d.Disc(M.Gold,V(side*(campaign?.034f:.050f),1.055f+i*.077f,campaign?new[]{.117f,.136f,.138f,.131f}[i]:.154f),campaign?.0075f:.012f,campaign?.0085f:.012f,campaign?.0035f:.007f,Torso(1.055f+i*.077f),6);
            }
            if(workshop){
                // Lay the apron tie over the bib, not through its surface.
                // The smaller working buckle is seated in this outer band.
                d.Profile(M.Leather,new[]{R(.94f,.192f,.166f),R(.945f,.195f,.170f),R(.975f,.193f,.168f),R(.982f,.189f,.164f)},16,Torso);
                d.Disc(M.Gold,V(0,.961f,.174f),.030f,.020f,.006f,Torso(.961f),12);
                d.Disc(M.Dark,V(0,.961f,.182f),.018f,.010f,.003f,Torso(.961f),10);
            }else{
                d.Profile(M.Leather,new[]{R(.925f,.189f,.147f),R(.936f,.192f,.148f),R(.984f,.189f,.145f),R(.994f,.185f,.141f)},16,Torso);
                d.Disc(M.Gold,V(0,.959f,.155f),.044f,.027f,.009f,Torso(.959f),12);
                d.Disc(M.Dark,V(0,.959f,.166f),.027f,.014f,.004f,Torso(.959f),10);
            }
            BuildLimb(d,-1,armored,campaign,workshop);
            BuildLimb(d,1,armored,campaign,workshop);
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
            if(workshop)
            {
                // Fitted leather bib and real layered utility pocket. The
                // bib stops at the waist; lower protection is the two split
                // tailored panels above, not a second clipping full skirt.
                Vector2 Bib(float u,float y)=>UV(.04f+.43f*u,.57f+.38f*Mathf.InverseLerp(.93f,1.29f,y));
                d.Profile(M.Coat,new[]{R(.935f,.170f,.145f),R(.975f,.170f,.147f),R(1.05f,.169f,.144f,0,.005f),R(1.13f,.176f,.147f,0,.006f),R(1.22f,.157f,.151f,0,.005f),R(1.285f,.140f,.145f,0,.005f)},12,Torso,.013f,-.89f,.89f,texture:Bib);
                Vector2 Pocket(float u,float y)=>UV(.55f+.40f*u,.62f+.27f*Mathf.InverseLerp(1.01f,1.15f,y));
                d.Profile(M.Coat,new[]{R(1.015f,.145f,.150f,0,.006f),R(1.035f,.154f,.159f,0,.006f),R(1.13f,.160f,.157f,0,.007f),R(1.145f,.161f,.153f,0,.006f)},8,Torso,.008f,-.48f,.48f,texture:Pocket);
                foreach(int side in new[]{-1,1}){
                    // The straps curve over the shirt shoulders and back,
                    // use the existing torso weights and tie into the bib.
                    var strap=new[]{V(side*.092f,1.263f,.123f),V(side*.107f,1.34f,.113f),V(side*.082f,1.43f,.071f),V(side*.078f,1.448f,.004f),V(side*.087f,1.425f,-.081f),V(side*.099f,1.30f,-.115f),V(side*.105f,1.14f,-.116f),V(side*.119f,.953f,-.110f)};
                    d.Ribbon(M.Accent,strap,new[]{.029f,.030f,.029f,.028f,.030f,.029f,.026f,.024f},Torso,Vector3.right);
                    d.Disc(M.Gold,V(side*.091f,1.271f,.131f),.010f,.012f,.004f,Torso(1.271f),8);
                }
            }
            else if(style==Style.Artisan)
            {
                // Heavy curved leather smith/apothecary apron, stitched edges.
                BoneWeight Apron(float y,float angle)=>y>.94f?Torso(y):Blend(angle<0?B.LTail:B.RTail,B.Pelvis,1-(1-Ease(.62f,.94f,y))*Ease(0,.40f,Mathf.Abs(angle)));
                d.Profile(M.Leather,new[]{R(.49f,.273f,.218f,0,.014f),R(.68f,.274f,.212f,0,.013f),R(.86f,.246f,.186f,0,.012f),R(.94f,.205f,.159f,0,.012f),R(1.05f,.169f,.140f,0,.010f),R(1.22f,.140f,.153f,0,.010f)},12,Torso,.024f,-.89f,.89f,surfaceWeight:Apron);
                foreach(int side in new[]{-1,1})d.Ribbon(M.Gold,new[]{V(side*.204f,.53f,.162f),V(side*.198f,.75f,.157f),V(side*.126f,1.05f,.114f),V(side*.103f,1.22f,.122f)},new[]{.006f,.006f,.005f,.005f},y=>Apron(y,side*.8f),Vector3.right);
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
            return d.Finish(armored?"Imperial weighted armour":"Imperial weighted frock coat",bind,style);
        }

        void BuildLimb(Draft d,int side,bool armored,bool campaign,bool workshop)
        {
            B upper=side<0?B.LArm:B.RArm,fore=side<0?B.LElbow:B.RElbow,hand=side<0?B.LHand:B.RHand;
            B thigh=side<0?B.LHip:B.RHip,shin=side<0?B.LKnee:B.RKnee,foot=side<0?B.LFoot:B.RFoot;
            float sx=side*.219f,lx=side*.125f;
            BoneWeight Arm(float y)=>Blend(fore,upper,Ease(1.045f,1.15f,y));
            BoneWeight Leg(float y)=>Blend(shin,thigh,Ease(.39f,.53f,y));
            BoneWeight Boot(float y)=>Blend(foot,shin,Ease(.09f,.19f,y));
            BoneWeight Shoulder(float y,float angle)
            {
                if(y<=1.19f)return Arm(y);
                // The inner armhole shares torso motion; outer deltoid stays
                // with the arm. This smooth attachment replaces the old cap
                // and secondary shoulder blob that separated at high poses.
                float medial=1-Ease(-.85f,.15f,side*Mathf.Sin(angle));
                float torso=Ease(1.19f,1.43f,y)*(.30f+.65f*medial);
                return Blend(upper,B.Spine,torso);
            }
            Vector2 Plain(float u,float y)=>UV(.53f+.43f*u,.57f+.38f*Mathf.InverseLerp(.80f,1.51f,y));
            d.Profile(workshop?M.Ivory:M.Coat,new[]{R(.826f,.032f,.037f,sx+side*.023f,.015f),R(.87f,.041f,.043f,sx+side*.023f,.016f),R(.96f,.051f,.052f,sx+side*.022f,.016f),R(1.015f,.052f,.055f,sx+side*.020f,.017f),R(1.045f,.055f,.054f,sx+side*.019f,.014f),R(1.075f,.051f,.052f,sx+side*.018f,.012f),R(1.10f,.054f,.054f,sx+side*.016f,.009f),R(1.15f,.060f,.061f,sx+side*.014f,.008f),R(1.22f,.066f,.065f,sx+side*.010f,.005f),R(1.30f,.072f,.069f,sx,0),R(1.365f,.066f,.061f,sx-side*.014f,0),R(1.409f,.049f,.049f,sx-side*.040f,0),R(1.435f,.032f,.034f,sx-side*.067f,0)},12,Arm,workshop?.040f:campaign?.032f:.058f,closeCaps:true,surfaceWeight:Shoulder,texture:campaign?Plain:null);
            // Layered cuffs and leather wrist, fitted to the deforming arm.
            d.Profile(workshop?M.Ivory:campaign?M.Leather:M.Accent,new[]{R(.829f,.036f,.041f,sx+side*.023f,.014f),R(.842f,.041f,.045f,sx+side*.023f,.014f),R(.887f,.048f,.051f,sx+side*.021f,.014f),R(.901f,.048f,.051f,sx+side*.021f,.014f)},10,_=>Weight(fore));
            if(!workshop)foreach(float y in new[]{.837f,.892f})
                d.Profile(M.Gold,new[]{R(y,y<.86f?.044f:.052f,y<.86f?.047f:.055f,sx+side*.023f,.014f),R(y+.005f,y<.86f?.043f:.051f,y<.86f?.046f:.054f,sx+side*.023f,.014f)},10,_=>Weight(fore));
            // Anatomical glove: a shallow palm, four individually visible
            // curled phalanges and opposing thumb. At rest palms face inward
            // and thumbs face +Z, rather than a flat mitten facing forward.
            float hx=sx+side*.023f;
            BoneWeight Wrist(float y)=>Blend(hand,fore,Ease(.803f,.851f,y));
            d.Profile(M.Leather,new[]{R(.750f,.017f,.029f,hx,.017f),R(.765f,.024f,.039f,hx,.017f),R(.787f,.027f,.037f,hx,.017f),R(.813f,.025f,.031f,hx,.015f),R(.845f,.030f,.029f,hx,.015f)},10,Wrist,.015f,closeCaps:true);
            for(int finger=0;finger<4;finger++){
                float z=.047f-finger*.020f;float length=finger==1?1.00f:finger==2?.95f:finger==0?.89f:.77f;
                float bottom=.761f-.056f*length;float radius=finger==3?.008f:.010f;
                // Each centerline curls away from the back of the hand,
                // across the knuckle and in toward the thumb/palm surface.
                var path=new[]{V(hx+side*.009f,.768f,z),V(hx+side*.016f,.744f,z),V(hx+side*.011f,bottom+.007f,z),V(hx-side*.008f,bottom,z),V(hx-side*.023f,bottom+.012f,z),V(hx-side*.025f,bottom+.028f,z)};
                d.Digit(M.Leather,path,new[]{radius*.87f,radius,radius*.98f,radius*.92f,radius*.84f,radius*.51f},new[]{.010f,.011f,.010f,.010f,.008f,.004f},Weight(hand),7);
            }
            // Thumb extends from medial-forward then opposes the curled
            // index digit. Rounded pads leave the finger gap readable.
            d.Digit(M.Leather,new[]{V(hx-side*.019f,.806f,.038f),V(hx-side*.031f,.789f,.050f),V(hx-side*.045f,.771f,.050f),V(hx-side*.040f,.752f,.043f),V(hx-side*.029f,.744f,.039f)},new[]{.014f,.014f,.012f,.011f,.006f},new[]{.014f,.013f,.012f,.009f,.004f},Weight(hand),8);
            // Curved dorsal reinforcement seams sit on the back of leather,
            // not sticker dots: trim follows the palm through wrist bends.
            foreach(float z in new[]{.031f,.010f,-.010f})d.Ribbon(M.Dark,new[]{V(hx+side*.026f,.813f,z*.72f),V(hx+side*.028f,.793f,z),V(hx+side*.023f,.773f,z)},new[]{.003f,.003f,.002f},Wrist,V(0,0,side));
            // Soft, connected trousers: thigh -> narrowed knee -> calf.
            d.Profile(M.Trousers,new[]{R(.26f,.049f,.052f,lx+side*.008f,.009f),R(.33f,.062f,.068f,lx+side*.009f,.006f),R(.40f,.061f,.063f,lx+side*.009f,.009f),R(.46f,.058f,.065f,lx+side*.008f,.018f),R(.52f,.073f,.078f,lx+side*.005f,.018f),R(.63f,.088f,.087f,lx,.007f),R(.76f,.099f,.095f,lx,.004f),R(.865f,.096f,.089f,lx*.97f,0)},12,Leg,.032f);
            // Shaped leather riding boot with forward toe, arch and welt.
            d.Profile(M.Leather,new[]{R(.035f,.065f,.143f,lx+side*.009f,.057f),R(.055f,.074f,.152f,lx+side*.009f,.061f),R(.100f,.071f,.143f,lx+side*.009f,.052f),R(.145f,.065f,.095f,lx+side*.009f,.030f),R(.19f,.054f,.063f,lx+side*.009f,.008f),R(.27f,.058f,.065f,lx+side*.009f,.006f),R(.36f,.066f,.071f,lx+side*.009f,.006f),R(.385f,.065f,.069f,lx+side*.009f,.006f)},12,Boot,.022f);
            d.Profile(M.Dark,new[]{R(.014f,.064f,.142f,lx+side*.009f,.057f),R(.019f,.075f,.153f,lx+side*.009f,.061f),R(.042f,.075f,.153f,lx+side*.009f,.061f),R(.049f,.069f,.146f,lx+side*.009f,.060f)},10,_=>Weight(foot));
            d.Profile(workshop?M.Leather:M.Gold,new[]{R(.364f,.067f,.072f,lx+side*.009f,.006f),R(.371f,.067f,.072f,lx+side*.009f,.006f)},10,_=>Weight(shin));
            // Only armour has raised shoulder plate; civilian tailoring
            // follows the garment's deforming armhole instead of a ball cap.
            if(armored){
                d.Profile(M.Steel,new[]{R(1.29f,.078f,.077f,sx,0),R(1.325f,.090f,.079f,sx-side*.002f,0),R(1.363f,.091f,.074f,sx-side*.012f,0),R(1.405f,.064f,.056f,sx-side*.026f,0),R(1.43f,.024f,.026f,sx-side*.048f,0)},10,_=>Weight(upper),closeCaps:true);
                d.Profile(M.Gold,new[]{R(1.316f,.090f,.081f,sx,0),R(1.326f,.092f,.082f,sx-side*.003f,0)},10,_=>Weight(upper));
            }else{
                if(!campaign&&!workshop)d.Profile(M.Accent,new[]{R(1.285f,.075f,.073f,sx,0),R(1.305f,.077f,.074f,sx,0),R(1.329f,.077f,.073f,sx-side*.004f,0)},12,Arm,.041f,surfaceWeight:Shoulder);
                if(!campaign&&!workshop)d.Profile(M.Gold,new[]{R(1.296f,.079f,.076f,sx,0),R(1.302f,.078f,.075f,sx,0)},12,Arm,.041f,surfaceWeight:Shoulder);
            }
        }

        /// <param name="stride">Signed foot swing in degrees, typically -32..32.</param>
        /// <param name="attack">Normalized attack envelope/progress, 0 idle, 0..1 swing.</param>
        public void Pose(float stride,float attack,bool guarding,bool flying)
        {
            if(bones==null)return;
            bones[(int)B.Pelvis].localPosition=V(0,.865f,0);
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
            LeftArm.localRotation=Quaternion.Euler(flying?-28:guarding?-53:-s*.42f,0,flying?-24:guarding?-25:-8);
            RightArm.localRotation=Quaternion.Euler(flying?-24:guarding?-62:s*.36f-95*strike,0,flying?24:guarding?21:9+17*strike);
            bones[(int)B.LElbow].localRotation=Quaternion.Euler(guarding?-72:-13-walking*18,0,0);
            bones[(int)B.RElbow].localRotation=Quaternion.Euler(guarding?-69:-11-30*strike-walking*16,0,0);
            LeftHand.localRotation=Quaternion.Euler(guarding?14:0,0,0);
            RightHand.localRotation=Quaternion.Euler(14*strike,0,0);
            bones[(int)B.LTail].localRotation=Quaternion.Euler(flying?-18:Mathf.Min(0,-s)*.34f,0,s*.11f);
            bones[(int)B.RTail].localRotation=Quaternion.Euler(flying?-18:Mathf.Min(0,s)*.34f,0,s*-.11f);
        }
        public void PoseLocomotion(float time,float phase,float walk,bool running,float attack,bool guarding,bool flying,float speed=-1,float localYaw=0,float forwardSign=1)
        {
            if(bones==null)return;
            if(flying){Pose(0,attack,guarding,true);return;}
            walk=Mathf.Clamp01(walk);float cycle=Mathf.Sin(phase),turn=Mathf.Sin(phase+.42f)*walk;
            var gait=new RealmMotion.Gait(speed<0?(running?5.5f:1.5f):speed,walk,running);
            float bob=RealmMotion.GroundBob(phase,gait,time);
            bones[(int)B.Pelvis].localPosition=V(0,.865f+bob,0);
            bones[(int)B.Pelvis].localRotation=Quaternion.Euler(0,turn*4+localYaw,cycle*1.5f*walk);
            Set(B.Spine,guarding?6:-walk*(running?8:3)+Mathf.Sin(time*1.85f)*.9f,-turn*7-localYaw,-cycle*1.4f*walk);
            Set(B.Neck,-walk*1.5f,turn*2,0);Set(B.Head,Mathf.Sin(time*1.85f)*.8f,turn*.9f,0);
            var l=RealmMotion.GroundFoot(phase,gait,bob,forwardSign);var r=RealmMotion.GroundFoot(phase+Mathf.PI,gait,bob,forwardSign);
            Set(B.LHip,l.Hip,0,-1.8f*walk);Set(B.LKnee,l.Knee,0,0);Set(B.LFoot,l.Foot,0,0);
            Set(B.RHip,r.Hip,0,1.8f*walk);Set(B.RKnee,r.Knee,0,0);Set(B.RFoot,r.Foot,0,0);
            float armSwing=cycle*walk*(running?34:23)*forwardSign,strike=0;
            Set(B.LArm,guarding?-53:armSwing-4,guarding?-7:0,guarding?-17:-7);
            Set(B.RArm,guarding?-62:-armSwing-4-95*strike,guarding?9:10*strike,guarding?17:7+12*strike);
            Set(B.LElbow,guarding?-72:-13-walk*(running?30:14)-Mathf.Max(0,armSwing*.28f),0,0);
            Set(B.RElbow,guarding?-69:-13-walk*(running?30:14)-Mathf.Max(0,-armSwing*.28f)-30*strike,0,0);
            Set(B.LHand,guarding?14:cycle*4*walk,0,0);Set(B.RHand,14*strike-cycle*4*walk,0,0);
            float clothLag=Mathf.Sin(phase-.65f)*walk;
            Set(B.LTail,Mathf.Min(0,l.Hip)*.80f-3*walk+clothLag*5,-clothLag*3,clothLag*8);
            Set(B.RTail,Mathf.Min(0,r.Hip)*.80f-3*walk-clothLag*5,clothLag*3,-clothLag*8);
        }
        void Set(B b,float x,float y,float z)=>bones[(int)b].localRotation=Quaternion.Euler(x,y,z);
        void Layer(B b,float x,float y,float z,float weight)
        {
            var t=bones[(int)b];t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(x,y,z),weight);
        }
        public void PoseResident(float time,uint identity,float phase,float walk,RealmMotion.Activity activity,float gesture,float speed=-1)
        {
            PoseLocomotion(time,phase,walk,false,0,false,false,speed);UpdatePortrait(time,identity);
            var pose=RealmMotion.ResidentLayers(time,identity,walk,activity,gesture);
            ApplyGesture(pose.BaseGesture,pose.BaseWeight);
            if(pose.OverlayWeight>0)ApplyGesture(pose.OverlayGesture,pose.OverlayWeight);
            if(pose.IdleFactor>0){float shift=Mathf.Sin(time*.42f+RealmMotion.Offset(identity));Layer(B.Pelvis,0,shift*2.4f,shift*1.7f,pose.IdleFactor);}
        }
        void ApplyGesture(RealmMotion.Gesture g,float w)
        {
            Layer(B.Spine,g.Torso,g.Turn,0,w);Layer(B.Neck,-g.HeadPitch*.25f,g.HeadYaw*.30f,0,w);Layer(B.Head,g.HeadPitch*.75f,g.HeadYaw*.70f,0,w);
            Layer(B.LArm,g.LeftShoulder,g.LeftYaw,g.LeftRoll,w);Layer(B.RArm,g.RightShoulder,g.RightYaw,g.RightRoll,w);
            Layer(B.LElbow,g.LeftElbow,0,0,w);Layer(B.RElbow,g.RightElbow,0,0,w);Layer(B.LHand,g.LeftWrist,0,0,w);Layer(B.RHand,g.RightWrist,0,0,w);
        }
        // A separate blended upper-body pose for each weapon class. At the
        // start and end of an attack the ordinary gait is fully restored.
        public void PoseClassAttack(RealmClass cls,float progress,bool guarding,bool flying){
            if(bones==null||guarding||flying||progress<=0)return;
            var a=RealmMotion.Attack(progress);float w=a.Weight,d=a.Draw,k=a.Impact,f=a.Follow;
            if(cls==RealmClass.Archer){
                Layer(B.LArm,-76,23,-12,w);Layer(B.LElbow,-22,0,0,w);
                Layer(B.RArm,-77,-28-28*d,21,w);Layer(B.RElbow,-56-50*d+32*k,0,0,w);
                Layer(B.RHand,8+20*f,-15*f,0,w);Layer(B.Spine,-2,-18-13*d,0,w);
                Layer(B.Head,0,17+12*d,0,w);
            }else if(cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman){
                Layer(B.RArm,-50-58*d-24*k,18-24*k,13,w);Layer(B.LArm,-35-39*k,-17,-21,w);
                Layer(B.RElbow,-48-36*d+24*k,0,0,w);Layer(B.LElbow,-35-27*d,0,0,w);
                Layer(B.RHand,16*d-22*k,0,9*f,w);Layer(B.Spine,4-7*d+8*k,10*d-12*k,0,w);
            }else if(cls==RealmClass.Tank){
                Layer(B.RArm,-68-79*d+23*f,-10+25*k,25,w);Layer(B.RElbow,-40-60*d+18*k,0,0,w);
                Layer(B.LArm,-55,14,-19,w);Layer(B.LElbow,-74,0,0,w);
                Layer(B.Spine,-8*d+13*k,20*d-24*k,0,w);Layer(B.Head,5*k,-12*d+14*k,0,w);
            }else{
                // Warrior and duelist visibly draw the blade back, cut across
                // the body, finish low, and return to the ordinary gait.
                bool duel=cls==RealmClass.Duelist;
                Layer(B.RArm,-36-54*d-40*k+20*f,38*d-54*k-25*f,15+24*d,w);
                Layer(B.RElbow,-39-51*d+24*k,0,0,w);Layer(B.RHand,12*d-25*k,0,20*k,w);
                Layer(B.LArm,-28-18*k,-10,-18-14*d,w);Layer(B.LElbow,-36-22*d,0,0,w);
                Layer(B.Spine,-3-8*d+(duel?13:8)*k,26*d-37*k-13*f,-4*d+5*k,w);
                Layer(B.Head,3*k,-14*d+19*k,0,w);
            }
        }
    }
}
