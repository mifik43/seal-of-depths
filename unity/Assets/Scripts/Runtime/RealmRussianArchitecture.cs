using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Reviewed original Russian-imperial-fantasy pilot. Native imported FBX
    // visuals, independent small primitive colliders; never change actor IDs,
    // stations, quest gates, map ownership, saved positions or hero control.
    public static class RealmRussianArchitecture
    {
        public const string DistrictName="Russian imperial architecture pilot";
        public const string MansionName="Russian green merchant mansion residence";
        public const string HotelName="Russian brick corner hotel";
        public const string CollisionPrefix="Russian architecture collision | ";
        public static readonly string[] Kinds={"house","market","smithy","mansion","hotel"};
        public static readonly Vector3[] Centers={new Vector3(-13,0,-9.5f),new Vector3(-18.2f,0,9.5f),new Vector3(13.5f,0,-9.5f),new Vector3(12,0,11),new Vector3(23,0,22)};
        static readonly float[] Yaws={-90,0,90,0,90};
        static readonly float[] Scales={1,.8f,1,.9f,.9f};
        static readonly float[] Thresholds={.22f,.095f,.012f};

        [Serializable] sealed class MaterialDef
        {public string key="",texture="";public float[] color=null,emission=null;public float roughness=1,metallic=0,emissionStrength=1;public bool doubleSided=false,transparent=false;public float opacity=1;}
        [Serializable] sealed class LevelDef
        {public string name="";public int triangles=0,materialGroups=0;}
        [Serializable] sealed class Manifest
        {public MaterialDef[] materials=null;public LevelDef[] levels=null;}
        static readonly Dictionary<string,Material> shared=new Dictionary<string,Material>();
        static Manifest manifest;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException("Russian architecture: "+why);}
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static float Channel(float c)=>c<=.0031308f?12.92f*c:1.055f*Mathf.Pow(c,1/2.4f)-.055f;
        static Color LinearToSrgb(float[] v)
        {Require(v!=null&&v.Length==3&&Finite(v[0])&&Finite(v[1])&&Finite(v[2]),"finite material RGB");return new Color(Channel(v[0]),Channel(v[1]),Channel(v[2]),1);}
        static void LoadManifest()
        {
            if(manifest!=null)return;
            var text=Resources.Load<TextAsset>("Models/ru_building_materials");
            Require(text,"native material manifest");
            var read=JsonUtility.FromJson<Manifest>(text.text);
            Require(read!=null&&read.materials!=null&&read.levels!=null&&((read.materials.Length==40&&read.levels.Length==9)||(read.materials.Length==53&&read.levels.Length==12)||(read.materials.Length==66&&read.levels.Length==15)||(read.materials.Length==102&&read.levels.Length==30)||(read.materials.Length==113&&read.levels.Length==48)||(read.materials.Length==128&&read.levels.Length==51)||(read.materials.Length==142&&read.levels.Length==54)||(read.materials.Length==155&&read.levels.Length==57)||(read.materials.Length==170&&read.levels.Length==60)||(read.materials.Length==184&&read.levels.Length==63)||(read.materials.Length==196&&read.levels.Length==66)||(read.materials.Length==208&&read.levels.Length==69)||(read.materials.Length==231&&read.levels.Length==75)||(read.materials.Length==243&&read.levels.Length==81)||(read.materials.Length==281&&read.levels.Length==90)||(read.materials.Length==320&&read.levels.Length==99)||(read.materials.Length==359&&read.levels.Length==108)||(read.materials.Length==410&&read.levels.Length==120)||(read.materials.Length==449&&read.levels.Length==129)||(read.materials.Length==499&&read.levels.Length==141)||(read.materials.Length==552&&read.levels.Length==153)||(read.materials.Length==593&&read.levels.Length==162)||(read.materials.Length==627&&read.levels.Length==171)||(read.materials.Length==664&&read.levels.Length==180)||(read.materials.Length==692&&read.levels.Length==186)||(read.materials.Length==743&&read.levels.Length==198)||(read.materials.Length==842&&read.levels.Length==219)),"complete original or extended native tier manifest");
            manifest=read;
        }
        static Material MaterialOf(string key,DemoPalette palette)
        {
            if(shared.TryGetValue(key,out var old)&&old)return old;
            MaterialDef def=null;
            foreach(var d in manifest.materials)if(d.key==key){def=d;break;}
            Require(def!=null&&!string.IsNullOrEmpty(def.key)&&Finite(def.roughness)&&Finite(def.metallic)&&Finite(def.emissionStrength),"reviewed material "+key);
            var shader=palette.uniformBlue.shader;Require(shader&&shader.name.Contains("Universal Render Pipeline/Lit"),"existing URP Lit");
            var mat=new Material(shader){name="Russian architecture "+key,enableInstancing=true};
            // Preserve explicit glTF source's backface setting for actual
            // cloth/trim underside fidelity. Geometry remains real, not a card.
            mat.SetFloat("_Cull",def.doubleSided?0:2);
            var baseColor=LinearToSrgb(def.color);
            if(def.transparent){
                Require(Finite(def.opacity)&&def.opacity>0&&def.opacity<1,"valid original transparent opacity "+key);
                baseColor.a=def.opacity;
                mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);
                mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);mat.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0);mat.SetOverrideTag("RenderType","Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue=(int)RenderQueue.Transparent;
            }
            mat.SetColor("_BaseColor",baseColor);mat.SetFloat("_Smoothness",1-Mathf.Clamp01(def.roughness));mat.SetFloat("_Metallic",Mathf.Clamp01(def.metallic));
            if(!string.IsNullOrEmpty(def.texture)){
                Require(def.texture.StartsWith("ru_albedo_",StringComparison.Ordinal)&&def.texture.IndexOf('/')<0,"safe texture key");
                var tex=Resources.Load<Texture2D>("Textures/"+def.texture);
                bool palaceAtlas=def.texture=="ru_albedo_c51d041d6a2309";
                Require(tex&&tex.width>0&&tex.width<=512&&tex.height>0&&tex.height<=(palaceAtlas?1024:512),"authored material albedo "+def.texture);
                mat.SetTexture("_BaseMap",tex);
            }
            if(def.emission!=null&&def.emission.Length==3&&(def.emission[0]+def.emission[1]+def.emission[2])>.001f){
                mat.SetColor("_EmissionColor",LinearToSrgb(def.emission)*Mathf.Clamp(def.emissionStrength,0,12));
                mat.EnableKeyword("_EMISSION");
            }
            shared[key]=mat;return mat;
        }
        static LevelDef FindLevel(string name){foreach(var def in manifest.levels)if(def.name==name)return def;throw new InvalidOperationException("Unknown architectural tier "+name);}
        static Transform Marker(GameObject model,string name)
        {
            foreach(var t in model.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            throw new InvalidOperationException("Missing native FBX orientation marker "+name);
        }
        static Vector3 Local(Transform root,Transform marker)=>root.InverseTransformPoint(marker.position);
        static Bounds BoundsLocal(Transform root,GameObject model,float minimum=.5f)
        {
            bool found=false;Bounds result=new Bounds();
            foreach(var mf in model.GetComponentsInChildren<MeshFilter>(true)){
                Require(mf.sharedMesh,"native MeshFilter");var b=mf.sharedMesh.bounds;
                foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                    var point=root.InverseTransformPoint(mf.transform.TransformPoint(b.center+Vector3.Scale(b.extents,V(sx,sy,sz))));
                    if(!found){result=new Bounds(point,Vector3.zero);found=true;}else result.Encapsulate(point);
                }
            }
            Require(found&&result.size.x>minimum&&result.size.y>minimum&&result.size.z>minimum,"nonempty model bounds");return result;
        }
        // Conversion tests import both Blender FBX and native Unity. Measure
        // four actual non-rendering metre markers instead of assuming axis or
        // FBX importer unit conventions; all three LODs must agree.
        internal sealed class Frame
        {
            public Vector3 Origin,X,Back,Up;
            public Vector3 Point(float x,float y,float z)=>Origin+X*x+Back*y+Up*z;
            public Vector3 Direction(float x,float y,float z)=>X*x+Back*y+Up*z;
        }
        static Frame ReadFrame(Transform parent,GameObject model)
        {
            Vector3 o=Local(parent,Marker(model,"ru_axis_origin"));
            var x=Local(parent,Marker(model,"ru_axis_x"))-o;
            var back=o-Local(parent,Marker(model,"ru_axis_front"));
            var up=Local(parent,Marker(model,"ru_axis_up"))-o;
            Require(x.magnitude>.0001f&&back.magnitude>.0001f&&up.magnitude>.0001f,"nonzero source axis");
            Require(Mathf.Abs(x.magnitude/up.magnitude-1)<.015f&&Mathf.Abs(back.magnitude/up.magnitude-1)<.015f,"uniform source metre");
            Require(Mathf.Abs(Vector3.Dot(x.normalized,back.normalized))<.015f&&Mathf.Abs(Vector3.Dot(x.normalized,up.normalized))<.015f&&Mathf.Abs(Vector3.Dot(up.normalized,back.normalized))<.015f,"orthogonal source axes");
            return new Frame{Origin=o,X=x,Back=back,Up=up};
        }
        static Frame Normalize(Transform parent,GameObject model)
        {
            var f=ReadFrame(parent,model);
            var align=Quaternion.LookRotation(Vector3.back,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(-f.Back,f.Up));
            model.transform.localRotation=align*model.transform.localRotation;
            model.transform.localScale*=1/f.Up.magnitude;
            f=ReadFrame(parent,model);model.transform.localPosition-=f.Origin;
            f=ReadFrame(parent,model);
            Require(f.Origin.sqrMagnitude<.0001f&&Vector3.Distance(f.Up,Vector3.up)<.012f&&Vector3.Distance(f.Back,Vector3.forward)<.012f,"native unit/front alignment");
            return f;
        }
        public sealed class Building
        {
            public readonly string Kind;public readonly GameObject Root;public readonly LODGroup Lod;
            readonly Frame frame;public readonly Bounds LocalBounds;
            internal Building(string kind,GameObject root,LODGroup lod,Frame source,Bounds bounds){Kind=kind;Root=root;Lod=lod;frame=source;LocalBounds=bounds;}
            public Vector3 SourcePoint(float x,float y,float z)=>Root.transform.TransformPoint(frame.Point(x,y,z));
            public Vector3 SourceUp=>Root.transform.TransformDirection(frame.Up).normalized;
            public float Scale=>Root.transform.lossyScale.y;
            // Colliders use measured FBX source axes (including imported
            // handedness), so their center and dimensions stay correct for all
            // LOD and orientation conventions.
            public void Solid(string name,float x,float y,float z,float width,float depth,float height,float angle=0,Vector3? offset=null)
            {SolidCore(name,x,y,z,width,depth,height,angle,offset,false,null);}
            public void Step(string name,float x,float y,float z,float width,float depth,float height,Material material)
            {SolidCore(name,x,y,z,width,depth,height,0,null,true,material);}
            void SolidCore(string name,float x,float y,float z,float width,float depth,float height,float angle,Vector3? offset,bool visible,Material material)
            {
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);var add=offset??Vector3.zero;
                var point=frame.Point(c*x-s*y+add.x,s*x+c*y+add.y,z+add.z);
                var along=frame.Direction(-s,c,0);
                var rot=Quaternion.LookRotation(along,frame.Up);
                var n=visible?Geometry.Box(name,Root.transform,point,V(width,height,depth),material,true):
                    Geometry.Group(CollisionPrefix+name,Root.transform,point);
                n.transform.localRotation=rot;
                if(!visible)n.AddComponent<BoxCollider>().size=V(width,height,depth);
            }
        }
        static Building Mount(Transform district,int index,GameObject[] prefabs,DemoPalette palette)
        {
            var building=MountAt(district,Kinds[index],Centers[index],Yaws[index],Scales[index],prefabs,palette);
            string kind=building.Kind;
            if(kind=="house")HouseColliders(building);else if(kind=="market")MarketColliders(building);else if(kind=="smithy")SmithyColliders(building,palette);else if(kind=="mansion")MansionColliders(building);else HotelColliders(building);
            return building;
        }
        static Building MountAt(Transform district,string kind,Vector3 position,float yaw,float scale,GameObject[] prefabs,DemoPalette palette,bool preservePivot=false){
            var holder=Geometry.Group("Russian "+kind,district,position);
            holder.transform.localRotation=Quaternion.Euler(0,yaw,0);
            holder.transform.localScale=Vector3.one*scale;
            var lods=new LOD[3];Frame first=null;Bounds bounds=new Bounds();Vector3 centerShift=Vector3.zero;
            for(int tier=0;tier<3;tier++){
                var model=UnityEngine.Object.Instantiate(prefabs[tier],holder.transform,false);
                model.name="Native "+kind+" LOD "+tier;
                var f=Normalize(holder.transform,model);
                var b=BoundsLocal(holder.transform,model,kind=="lamp"||kind=="palacecourt"?.05f:.5f);
                if(tier==0){centerShift=preservePivot?Vector3.zero:-V(b.center.x,b.min.y,b.center.z);bounds=b;}
                else{
                    Require(Vector3.Distance(b.size,bounds.size)<.35f,"aligned LOD bounds "+kind);
                    Require(Vector3.Distance(f.X,first.X)<.02f&&Vector3.Distance(f.Back,first.Back)<.02f&&Vector3.Distance(f.Up,first.Up)<.02f,"common axis "+kind);
                }
                model.transform.localPosition+=centerShift;
                f=ReadFrame(holder.transform,model);if(tier==0)first=f;
                var renderers=model.GetComponentsInChildren<MeshRenderer>(true);var expected=FindLevel(kind+"_"+tier);
                int groupBudget=kind=="postmill"?17:kind=="saltshed"||kind=="villagebakery"?16:15;
                Require(renderers.Length==expected.materialGroups&&renderers.Length<=groupBudget,"native material groups "+kind);
                long tris=0;
                foreach(var r in renderers){
                    var mf=r.GetComponent<MeshFilter>();Require(mf&&mf.sharedMesh,"native renderer mesh");
                    string role=r.name.StartsWith("seal_ru_",StringComparison.Ordinal)?r.name:mf.sharedMesh.name;
                    Require(role.StartsWith("seal_ru_"+(kind.StartsWith("palace",StringComparison.Ordinal)?"palace":kind)+"_",StringComparison.Ordinal),"authored material role "+role);
                    var mat=MaterialOf(role.Substring("seal_ru_".Length),palette);
                    var slots=r.sharedMaterials;if(slots.Length==0)slots=new Material[1];
                    Require(slots.Length==1&&mf.sharedMesh.subMeshCount==1,"one native mesh per PBR material");
                    slots[0]=mat;r.sharedMaterials=slots;
                    r.shadowCastingMode=tier==2||mat.renderQueue>=(int)RenderQueue.Transparent?ShadowCastingMode.Off:ShadowCastingMode.On;r.receiveShadows=true;
                    tris+=(long)mf.sharedMesh.GetIndexCount(0)/3;
                }
                // Native import may discard microscopic degenerate bevel-tip
                // triangles; all other source geometry must remain within 1%.
                Require(tris>=expected.triangles*.99f&&tris<=expected.triangles&&tris<=60000,"native triangle budget "+kind+"/"+tier+" "+tris);
                Require(model.GetComponentsInChildren<Collider>(true).Length==0,"no hidden imported collider");
                lods[tier]=new LOD(Thresholds[tier],renderers);
            }
            var lod=holder.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.None;lod.SetLODs(lods);lod.RecalculateBounds();
            return new Building(kind,holder,lod,first,new Bounds(bounds.center+centerShift,bounds.size));
        }
        internal static bool TryBuildUrbanAsset(Transform parent,string name,string kind,Vector3 position,float yaw,DemoPalette palette,Action<Building> colliders,out Building building,bool preservePivot=false){
            building=null;GameObject section=null;
            try{
                LoadManifest();var models=new GameObject[3];
                for(int tier=0;tier<3;tier++){models[tier]=Resources.Load<GameObject>("Models/ru_"+kind+"_"+tier);Require(models[tier],"native urban asset "+kind+"/"+tier);}
                section=Geometry.Group(name,parent,position);
                building=MountAt(section.transform,kind,Vector3.zero,yaw,1,models,palette,preservePivot);
                colliders(building);return true;
            }catch(Exception e){
                if(section){section.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(section);else UnityEngine.Object.DestroyImmediate(section);}
                building=null;Debug.LogWarning("Optional urban asset unavailable "+name+": "+e.Message);return false;
            }
        }
        static void HouseColliders(Building b)
        {
            // The original closed residence remains closed; collision aligns
            // with both wings and the visibly projected stone porch steps.
            b.Solid("Residence left enclosed wing",-1.875f,-.025f,2.725f,5.25f,6.05f,5.45f);
            b.Solid("Residence right enclosed wing",2.475f,-.33f,2.725f,3.45f,6.66f,5.45f);
            for(int i=0;i<3;i++)b.Solid("Residence visible stair",-.215f,-4.43f+i*.19f,.07f+i*.077f,1.82f,1-i*.13f,.14f+i*.155f);
            b.Solid("Residence porch floor",-.215f,-3.53f,.47f,1.67f,1.17f,.13f);
            foreach(float x in new[]{-1.05f,.62f})b.Solid("Residence porch post",x,-4.09f,1.53f,.17f,.17f,2.08f);
        }
        static void Arcade(Building b,int n,float angle,Vector3 offset,bool skipEnd)
        {
            const float spacing=2.55f;float a0=-n*spacing/2,a1=-a0;
            void B(string name,float x,float y,float z,float w,float d,float h)=>b.Solid(name,x,y,z,w,d,h,angle,offset);
            B("Market traversable stone slab",0,0,.115f,n*spacing,5.25f,.23f);
            B("Market solid rear masonry",0,2.52f,2.1f,n*spacing,.31f,3.98f);
            B("Market roof collision above open gallery",0,0,4.0f,n*spacing,5.25f,.20f);
            if(!skipEnd)B("Market closed return wall",a0,0,2.06f,.28f,5.20f,3.95f);
            B("Market closed return wall",a1,0,2.06f,.28f,5.20f,3.95f);
            for(int i=0;i<=n;i++){
                float x=a0+i*spacing;
                B("Market limestone pier",x,-2.62f,1.99f,.53f,.65f,3.98f);
                B("Market pier base",x,-2.62f,.26f,.72f,.80f,.36f);
            }
            for(int i=0;i<n;i++)if(i%3!=2){
                float x=a0+(i+.5f)*spacing;
                B("Market stall counter",x,-3.57f,.55f,1.60f,.79f,1.10f);
                foreach(float sign in new[]{-1f,1f})B("Market awning post",x+sign*.91f,-4.04f,1.14f,.104f,.104f,1.82f);
            }
        }
        static void MarketColliders(Building b)
        {
            Arcade(b,6,0,Vector3.zero,false);
            Arcade(b,4,-Mathf.PI/2,V(10.07f,-7.60f,0),true);
        }
        static void SmithyColliders(Building b,DemoPalette palette)
        {
            const float x0=-3.6f,x1=3f,door=-.45f,w=2.55f;
            b.Solid("Smithy walkable foundation",-.3f,0,.24f,6.6f,5.8f,.48f);
            foreach(float x in new[]{x0,x1})b.Solid("Smithy brick side wall",x,0,1.98f,.32f,5.8f,3.52f);
            b.Solid("Smithy brick rear wall",-.3f,2.9f,1.98f,6.6f,.32f,3.52f);
            b.Solid("Smithy arch left pier",(x0+door-w/2)/2,-2.9f,1.98f,door-w/2-x0,.36f,3.52f);
            b.Solid("Smithy arch right pier",(x1+door+w/2)/2,-2.9f,1.98f,x1-door-w/2,.36f,3.52f);
            b.Solid("Smithy lintel over open doorway",door,-2.9f,3.35f,w,.36f,.78f);
            b.Solid("Smithy overhead roof",-.3f,0,3.5f,6.6f,5.8f,.25f);
            // Real visible split threshold steps; no invisible ramp blocking
            // the doorway or physics-only 48cm ledge above a hero's step.
            var stone=MaterialOf("smithy_quarry",palette);
            b.Step("Smithy first visible threshold step",door,-3.72f,.10f,w,.52f,.20f,stone);
            b.Step("Smithy second visible threshold step",door,-3.18f,.20f,w,.56f,.40f,stone);
            b.Solid("Smithy furnace pedestal",-.45f,.25f,.59f,1.48f,1.10f,1.18f);
            b.Solid("Smithy anvil station",-.95f,-1.62f,.52f,.82f,.60f,1.04f);
            b.Solid("Smithy timber workshop floor",4.25f,-1.06f,.115f,2.8f,4.32f,.23f);
            b.Solid("Smithy side shed wall",5.65f,-1.06f,1.19f,.115f,4.32f,2.38f);
            b.Solid("Smithy rear shed wall",4.25f,1.1f,1.27f,2.8f,.13f,2.54f);
            foreach(float x in new[]{2.85f,5.65f})b.Solid("Smithy shed post",x,-3.22f,1.23f,.19f,.19f,2.46f);
            b.Solid("Smithy workbench",4.2f,-1.55f,.58f,1.54f,.66f,1.16f);
            var light=Geometry.Group("Smithy warm firelight",b.Root.transform,b.Root.transform.InverseTransformPoint(b.SourcePoint(-.45f,.10f,1.75f))).AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(1,.38f,.09f);light.intensity=2.1f;light.range=3.4f;light.shadows=LightShadows.None;
        }
        static void MansionColliders(Building b)
        {
            // Exact source metres from the reviewed editable model, using
            // marker axes, not a guessed FBX transform. Residence remains
            // closed; the three physical treads lead to its existing closed door.
            b.Solid("Green mansion closed masonry",0,0,3.575f,8.65f,6.90f,5.85f);
            b.Solid("Green mansion stone foundation",0,0,.325f,8.75f,7f,.65f);
            b.Solid("Green mansion outer first tread",-2.9f,-4.22f,.095f,2,1.20f,.19f);
            b.Solid("Green mansion middle tread",-2.9f,-4.00f,.19f,2,.91f,.38f);
            b.Solid("Green mansion top tread",-2.9f,-3.78f,.285f,2,.62f,.57f);
            foreach(float x in new[]{-3.98f,-1.82f})b.Solid("Green mansion planter",x,-4.35f,.215f,.64f,.62f,.43f);
            b.Solid("Green mansion upper balcony deck",1.025f,-3.86f,3.48f,5.25f,1.12f,.18f);
            // Conservative internal roof volumes permit flight outside the
            // visible roof, without a solid box extending through the eaves.
            b.Solid("Green mansion lower roof",0,0,6.87f,7.50f,5.90f,.44f);
            b.Solid("Green mansion upper roof",0,0,7.40f,4.90f,3.50f,.53f);
        }
        // The approved fifth structure is a closed decorative hotel, not
        // a new NPC or interaction. Exact source footprint is a chamfered
        // polygon: (-4.6,-3.65),(2.98,-3.65),(4.6,-2.03),(4.6,3.65),(-4.6,3.65).
        // Two touching masonry volumes plus the angled closed facade preserve
        // the recessed corner and its actual three-tread, open porch.
        static void HotelColliders(Building b)
        {
            b.Solid("Hotel closed main masonry",-.81f,0,3.43f,7.58f,7.30f,6.86f);
            b.Solid("Hotel joined rear side masonry",3.79f,.81f,3.43f,1.62f,5.68f,6.86f);
            var corner=V(3.79f,-2.84f,0);
            void Corner(string name,float x,float y,float z,float w,float d,float h)
                =>b.Solid(name,x,y,z,w,d,h,Mathf.PI/4,corner);
            Corner("Hotel angled closed door and masonry",0,.14f,3.43f,2.32f,.32f,6.86f);
            Corner("Hotel outer natural stone tread",0,-.83f,.095f,2.06f,1.22f,.19f);
            Corner("Hotel middle natural stone tread",0,-.63f,.19f,2.06f,.95f,.38f);
            Corner("Hotel top natural stone tread",0,-.43f,.285f,2.06f,.68f,.57f);
            foreach(float sign in new[]{-1f,1f}){
                Corner("Hotel solid timber porch post",sign*.96f,-1.14f,1.5f,.17f,.18f,2.77f);
                Corner("Hotel stone porch post footing",sign*.96f,-1.14f,.25f,.27f,.29f,.45f);
                Corner("Hotel porch planter",sign*1.34f,-1.12f,.36f,.56f,.58f,.72f);
            }
            // Only solid, visible furnishings at the ground are collidable.
            // Overhead awnings remain clear below the drawn entrance.
            b.Solid("Hotel visible oak bench",-.81f,-4.42f,.55f,1.60f,.52f,1.10f);
            b.Solid("Hotel front planter",2.41f,-4.39f,.36f,.56f,.58f,.72f);
            b.Solid("Hotel side planter",5.31f,3.10f,.36f,.58f,.56f,.72f);
            // Bounded interior roof collision for flight; no invisible box
            // projects beyond the actual sloping roof silhouette.
            b.Solid("Hotel concealed lower roof mass",-.30f,.15f,7.05f,7.30f,5.65f,.30f);
            b.Solid("Hotel concealed raised roof mass",0,.05f,7.54f,3f,2.40f,.38f);
        }
        public static bool TryBuildHotel(Transform capital,DemoPalette palette,out Building building)
        {
            building=null;GameObject section=null;
            try{
                LoadManifest();var models=new GameObject[3];
                for(int tier=0;tier<3;tier++){
                    models[tier]=Resources.Load<GameObject>("Models/ru_hotel_"+tier);
                    Require(models[tier],"native FBX hotel/"+tier);
                }
                // Independent optional new structure in the previously empty
                // north-east capital quadrant. Failure leaves all four
                // existing author-made buildings and former scenery intact.
                section=Geometry.Group(HotelName,capital,Vector3.zero);
                building=Mount(section.transform,4,models,palette);return true;
            }catch(Exception e){
                if(section){section.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(section);else UnityEngine.Object.DestroyImmediate(section);}
                Debug.LogWarning("Brick corner hotel unavailable; existing capital preserved. "+e.Message);return false;
            }
        }
        // Actual native hotel visual footprint (center 23,22; rotated 90°,
        // scale .9) plus 0.22m blade jitter. Only use when section mounted.
        public static bool ReserveHotelGround(float x,float z)=>x>=18.65f&&x<=27.35f&&z>=16.80f&&z<=27.20f;
        public static bool TryBuildMansion(Transform capital,DemoPalette palette,out Building building)
        {
            building=null;GameObject section=null;
            try{
                LoadManifest();var models=new GameObject[3];
                for(int tier=0;tier<3;tier++){
                    models[tier]=Resources.Load<GameObject>("Models/ru_mansion_"+tier);
                    Require(models[tier],"native FBX mansion/"+tier);
                }
                // The fourth residence is independently optional; a missing
                // new asset never removes the already shipped district.
                section=Geometry.Group(MansionName,capital,Vector3.zero);
                building=Mount(section.transform,3,models,palette);return true;
            }catch(Exception e){
                if(section){section.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(section);else UnityEngine.Object.DestroyImmediate(section);}
                Debug.LogWarning("Green merchant mansion unavailable; previous residence preserved. "+e.Message);return false;
            }
        }
        public static bool TryBuildCapital(Transform parent,DemoPalette palette,out Building[] buildings)
        {
            buildings=null;GameObject district=null;
            try{
                LoadManifest();var models=new GameObject[3][];
                // Preflight all 9 exact native imports before replacing even
                // one old structure. Missing assets leave original town intact.
                for(int i=0;i<3;i++){
                    models[i]=new GameObject[3];for(int j=0;j<3;j++){
                        models[i][j]=Resources.Load<GameObject>("Models/ru_"+Kinds[i]+"_"+j);
                        Require(models[i][j],"native FBX "+Kinds[i]+"/"+j);
                    }
                }
                district=Geometry.Group(DistrictName,parent,Vector3.zero);var result=new Building[3];
                for(int i=0;i<3;i++)result[i]=Mount(district.transform,i,models[i],palette);
                buildings=result;return true;
            }catch(Exception e){
                if(district){district.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(district);else UnityEngine.Object.DestroyImmediate(district);}
                Debug.LogWarning("Russian architecture pilot unavailable; legacy buildings preserved. "+e.Message);return false;
            }
        }
        // A single site beside the corner stall: clear of its low awning and posts.
        // Calibrated against the real three imported source LOD meshes.
        // Keep this independent of the economic slot order and never guess a
        // reflected FBX axis. On fallback geometry, the usual street slot stays.
        public static bool TryMarketMerchantStall(Transform capital,out Vector3 position,out Quaternion facing)
        {
            position=Vector3.zero;facing=Quaternion.identity;
            if(!capital)return false;
            var district=capital.Find(DistrictName);if(!district||!district.gameObject.activeSelf)return false;
            var market=district.Find("Russian market");
            if(!market||!market.gameObject.activeSelf)return false;
            var lod=market.Find("Native market LOD 0");if(!lod)return false;
            try{
                var f=ReadFrame(market,lod.gameObject);
                var home=market.TransformPoint(f.Point(5.25f,-4.75f,0));
                var front=market.TransformPoint(f.Point(4.25f,-4.75f,0));
                position=capital.InverseTransformPoint(home);
                var localForward=capital.InverseTransformPoint(front)-position;localForward.y=0;
                if(localForward.sqrMagnitude<.01f)return false;
                facing=Quaternion.LookRotation(localForward,Vector3.up);return true;
            }catch(InvalidOperationException){return false;}
        }
        // Scenic herb patches previously decorated the market's lawn. Preserve
        // the deterministic road/NPC layout and skip only the new footprint.
        public static bool ReserveGround(float x,float z)=>x>=-26.95f&&x<=-9.5f&&z>=2.8f&&z<=16.2f;
    }
}
