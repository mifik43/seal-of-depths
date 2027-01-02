using System;
using System.IO;
using SealUnity;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SealUnity.Editor
{
    /// <summary>Creates native scene and URP assets using supported Unity Editor APIs.</summary>
    public static class DemoProjectBuilder
    {
        public const string ScenePath="Assets/Scenes/SealOfDepths.unity";
        const string Generated="Assets/Resources/Generated";
        const string Tex="Assets/Resources/Textures";
        const string Models="Assets/Resources/Models";
        internal const string HuntArtPath="Assets/Resources/QuestArt/imperial_hunt.png";
        internal const string HuntArtResource="QuestArt/imperial_hunt";
        internal const int HuntArtWidth=640,HuntArtHeight=420;

        [MenuItem("Seal of Depths/Create or open Unity demo")]
        public static void GenerateDemo()
        {
            Directory.CreateDirectory(Generated);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureProject();
            PrepareTextureImports();
            RealmRussianArchitectureImporter.Configure();
            CreatePipeline();
            // Changing the active render pipeline can invalidate texture imports.
            // Complete the refresh before assigning any material references.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            PrepareHuntArtImport();
            PrepareImperialUiImports();
            BuildPalette();
            BuildVolume();
            // Idempotent: opening an existing demo never overwrites user scene edits.
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
            {
                if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var bootstrap=new GameObject("Seal of Depths | Unity vertical slice");
                bootstrap.AddComponent<DemoBootstrap>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            else if(SceneManager.GetActiveScene().path!=ScenePath)
            {
                if(Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("Seal of Depths Unity demo ready. Open "+ScenePath+" and press Play.");
        }
        static void ConfigureProject()
        {
            PlayerSettings.productName="Печать глубин — Unity Demo";
            PlayerSettings.companyName="Seal of Depths";
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.runInBackground=false;
            // Keep the initial legacy desktop + touch input supported. The project
            // supplies the Mouse X/Y InputManager axes for this small demo.
            var settings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if(settings.Length>0){
                var so=new SerializedObject(settings[0]);
                var prop=so.FindProperty("activeInputHandler");
                if(prop!=null&&prop.intValue==1){prop.intValue=2;so.ApplyModifiedProperties();}
            }
        }
        static void PrepareTextureImports()
        {
            foreach(var path in Directory.GetFiles(Tex,"*.png")){
                var assetPath=path.Replace('\\','/');
                var importer=AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Texture did not import: "+assetPath);
                bool normal=assetPath.EndsWith("_normal.png");
                bool data=assetPath.EndsWith("_metal.png")||assetPath.EndsWith("_ao.png");
                bool ui=assetPath.Contains("/ui_item_");
                bool changed=false;
                var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(importer.textureType!=type){importer.textureType=type;changed=true;}
                if(importer.textureShape!=TextureImporterShape.Texture2D){importer.textureShape=TextureImporterShape.Texture2D;changed=true;}
                if(importer.sRGBTexture== (normal||data)){importer.sRGBTexture=!(normal||data);changed=true;}
                if(importer.mipmapEnabled==ui){importer.mipmapEnabled=!ui;changed=true;}
                if(ui&&!importer.alphaIsTransparency){importer.alphaIsTransparency=true;changed=true;}
                var wrap=ui?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                if(importer.wrapMode!=wrap){importer.wrapMode=wrap;changed=true;}
                if(importer.filterMode!=FilterMode.Trilinear){importer.filterMode=FilterMode.Trilinear;changed=true;}
                if(importer.anisoLevel!=4){importer.anisoLevel=4;changed=true;}
                int max=ui?128:assetPath.StartsWith("Assets/Resources/Textures/ru_albedo_",StringComparison.Ordinal)?512:assetPath.EndsWith("sky_day.png")?2048:1024;
                if(importer.maxTextureSize!=max){importer.maxTextureSize=max;changed=true;}
                if(importer.textureCompression!=TextureImporterCompression.CompressedHQ){importer.textureCompression=TextureImporterCompression.CompressedHQ;changed=true;}
                if(assetPath=="Assets/Resources/Textures/earth_imperial_paving_albedo.png"||
                   assetPath=="Assets/Resources/Textures/earth_imperial_paving_normal.png"||
                   assetPath=="Assets/Resources/Textures/earth_imperial_paving_metal.png"){
                    if(data&&importer.alphaSource!=TextureImporterAlphaSource.FromInput){importer.alphaSource=TextureImporterAlphaSource.FromInput;changed=true;}
                    if(importer.alphaIsTransparency){importer.alphaIsTransparency=false;changed=true;}
                    var android=importer.GetPlatformTextureSettings("Android");
                    if(!android.overridden||android.maxTextureSize!=1024||android.format!=TextureImporterFormat.ASTC_6x6||android.allowsAlphaSplitting){
                        android.name="Android";android.overridden=true;android.maxTextureSize=1024;android.format=TextureImporterFormat.ASTC_6x6;
                        android.textureCompression=TextureImporterCompression.CompressedHQ;android.allowsAlphaSplitting=false;
                        importer.SetPlatformTextureSettings(android);changed=true;
                    }
                }

                if(changed){
                    AssetDatabase.WriteImportSettingsIfDirty(assetPath);
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                }
            }
            foreach(var path in Directory.GetFiles(Models,"*.fbx")){
                var assetPath=path.Replace('\\','/');
                var imp=AssetImporter.GetAtPath(assetPath) as ModelImporter;
                // Keep semantic FBX material slot names for portraits and
                // forged equipment (polished steel, bronze, leather, etc.).
                // Architecture and scans instead map mesh names to materials.
                string filename=Path.GetFileName(assetPath);
                var mode=filename.StartsWith("realm_portrait_")||filename.StartsWith("forge_")||filename.StartsWith("guardian_")?
                    ModelImporterMaterialImportMode.ImportStandard:ModelImporterMaterialImportMode.None;
                if(imp!=null){
                    bool changed=imp.materialImportMode!=mode;imp.materialImportMode=mode;
                    if(filename.StartsWith("realm_portrait_")){
                        if(!imp.importBlendShapes){imp.importBlendShapes=true;changed=true;}
                        // Only the five small heads need CPU-readable geometry
                        // for the cached anatomical neck reference.
                        if(!imp.isReadable){imp.isReadable=true;changed=true;}
                    }
                    if(changed)imp.SaveAndReimport();
                }
            }
        }
        // Preserve the artist's original UI pixels: 192px icons must not
        // be rescaled to a power of two by the Android texture importer.
        // Match the explicit exact-size import used for the hunt illustration.
        internal static void PrepareImperialUiImports()
        {
            const string assetRoot="Assets/Resources/ImperialUI/";
            var names=new[]{"panel","button","button_primary","backdrop","dialogue_medallion"};
            for(int i=0;i<names.Length+RealmImperialUiArt.IconNames.Length;i++){
                string name=i<names.Length?names[i]:"icon_"+RealmImperialUiArt.IconNames[i-names.Length];
                int size=i>=names.Length?192:(name=="button"||name=="button_primary"?256:512);
                string path=assetRoot+name+".png",resource="ImperialUI/"+name;
                if(!File.Exists(path))throw new FileNotFoundException("Missing original Imperial UI texture",path);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new InvalidOperationException("Missing Imperial UI TextureImporter: "+path);
                RealmImperialUiImporter.ConfigureTexture(importer);
                var android=importer.GetPlatformTextureSettings("Android");
                AssetDatabase.WriteImportSettingsIfDirty(path);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUncompressedImport);
                var asset=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var loaded=Resources.Load<Texture2D>(resource);
                if(!asset||!loaded||asset.width!=size||asset.height!=size||loaded.width!=size||loaded.height!=size){
                    string Describe(Texture2D t)=>t?t.width+"×"+t.height+"/"+t.format:"null";
                    throw new InvalidOperationException("Original Imperial UI texture failed exact-size import: "+path+" expected "+size+"×"+size+
                        " · AssetDatabase="+Describe(asset)+" · Resources="+Describe(loaded)+" · target="+EditorUserBuildSettings.activeBuildTarget+
                        " · NPOT="+importer.npotScale+" · Android="+android.maxTextureSize+"/"+android.format);
                }
            }
            const string fontPath=assetRoot+"title-serif.ttf";
            if(!File.Exists(fontPath))throw new FileNotFoundException("Missing original Imperial UI font",fontPath);
            var fontImporter=AssetImporter.GetAtPath(fontPath) as TrueTypeFontImporter;
            if(fontImporter==null)throw new InvalidOperationException("Missing Imperial UI TrueTypeFontImporter: "+fontPath);
            fontImporter.fontTextureCase=FontTextureCase.Dynamic;
            fontImporter.includeFontData=true;
            AssetDatabase.WriteImportSettingsIfDirty(fontPath);
            AssetDatabase.ImportAsset(fontPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            var font=AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            var resourceFont=Resources.Load<Font>("ImperialUI/title-serif");
            if(!font||!resourceFont||!font.dynamic||!resourceFont.dynamic)
                throw new InvalidOperationException("Original Imperial UI embedded dynamic serif failed import: "+fontPath);
            Debug.Log("Native Imperial UI import verified: fourteen original exact-size textures and embedded dynamic serif.");
        }

        // The original illustration is NPOT (640×420) and lives outside the
        // generated Resources/Textures folder. Its GUID-only meta otherwise
        // leaves type, rescaling and platform compression up to import defaults.
        // Explicitly preserve this one small UI image and never depend on an
        // Android/GPU compressor in headless CI. No other textures are changed.
        static void PrepareHuntArtImport()
        {
            if(!File.Exists(HuntArtPath))throw new FileNotFoundException("Missing original hunt board illustration",HuntArtPath);
            var importer=AssetImporter.GetAtPath(HuntArtPath) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Missing hunt board TextureImporter: "+HuntArtPath);
            importer.textureType=TextureImporterType.Default;
            importer.textureShape=TextureImporterShape.Texture2D;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.sRGBTexture=true;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency=false;
            importer.mipmapEnabled=false;
            importer.streamingMipmaps=false;
            importer.isReadable=false;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;
            importer.maxTextureSize=1024;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            var defaults=importer.GetDefaultPlatformTextureSettings();
            defaults.maxTextureSize=1024;defaults.format=TextureImporterFormat.RGBA32;defaults.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(defaults);
            var android=importer.GetPlatformTextureSettings("Android");
            android.name="Android";android.overridden=true;android.maxTextureSize=1024;android.format=TextureImporterFormat.RGBA32;android.textureCompression=TextureImporterCompression.Uncompressed;
            android.allowsAlphaSplitting=false;
            importer.SetPlatformTextureSettings(android);
            AssetDatabase.WriteImportSettingsIfDirty(HuntArtPath);
            AssetDatabase.ImportAsset(HuntArtPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUncompressedImport);
            var texture=ImportedTexture(HuntArtPath);
            if(!texture||texture.width!=HuntArtWidth||texture.height!=HuntArtHeight)
                throw new InvalidOperationException("Original hunt art failed exact-size import: "+HuntArtDiagnostics());
        }
        internal static string HuntArtDiagnostics(){
            var importer=AssetImporter.GetAtPath(HuntArtPath) as TextureImporter;
            var asset=AssetDatabase.LoadAssetAtPath<Texture2D>(HuntArtPath);
            var resource=Resources.Load<Texture2D>(HuntArtResource);
            var main=AssetDatabase.GetMainAssetTypeAtPath(HuntArtPath);
            string Describe(Texture2D t)=>t?t.width+"×"+t.height+"/"+t.format+" @ "+AssetDatabase.GetAssetPath(t):"null";
            string platform="none";
            if(importer!=null){
                var d=importer.GetDefaultPlatformTextureSettings();var a=importer.GetPlatformTextureSettings("Android");
                platform="default "+d.maxTextureSize+"/"+d.format+"/"+d.textureCompression+", Android "+a.overridden+"/"+a.maxTextureSize+"/"+a.format+"/"+a.textureCompression;
            }
            return HuntArtPath+" · target="+EditorUserBuildSettings.activeBuildTarget+" · main="+(main!=null?main.Name:"none")+" · importer="+(importer!=null?importer.textureType+"/"+importer.npotScale+"/"+importer.maxTextureSize+"/"+importer.textureCompression:"none")+" · "+platform+" · AssetDatabase="+Describe(asset)+" · Resources="+Describe(resource);
        }
        static void CreatePipeline()
        {
            var rendererPath=Generated+"/SealForwardRenderer.asset";
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if(!renderer){
                renderer=ScriptableObject.CreateInstance<UniversalRendererData>();renderer.name="Seal Forward Renderer";
                AssetDatabase.CreateAsset(renderer,rendererPath);
            }
            var assetPath=Generated+"/SealURP.asset";
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if(!pipeline){
                // Public API in URP 17.3. See official API reference in README.
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name="Seal URP Forward";
                AssetDatabase.CreateAsset(pipeline,assetPath);
            }
            pipeline.renderScale=1f;pipeline.msaaSampleCount=4;pipeline.shadowDistance=65f;
            // Keep Forward, not Forward+ or HDRP. Properties that changed across
            // URP versions are optional serialized settings, not hard-coded calls.
            SetBool(pipeline,"m_MainLightShadowsSupported",true);
            SetBool(pipeline,"m_AdditionalLightShadowsSupported",false);
            SetBool(pipeline,"m_SoftShadowsSupported",true);
            SetBool(pipeline,"m_UseSRPBatcher",true);
            SetInt(pipeline,"m_MainLightShadowmapResolution",4096);
            SetInt(pipeline,"m_AdditionalLightsPerObjectLimit",4);
            SetInt(pipeline,"m_ShadowCascadeCount",4);
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
        }
        static void SetBool(UnityEngine.Object asset,string field,bool value)
        {
            var so=new SerializedObject(asset);var prop=so.FindProperty(field);
            if(prop!=null && prop.propertyType==SerializedPropertyType.Boolean){prop.boolValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        }
        static void SetInt(UnityEngine.Object asset,string field,int value)
        {
            var so=new SerializedObject(asset);var prop=so.FindProperty(field);
            if(prop!=null && (prop.propertyType==SerializedPropertyType.Integer||prop.propertyType==SerializedPropertyType.Enum)){prop.intValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        }
        static Color C(string hex){if(!ColorUtility.TryParseHtmlString(hex,out var color))throw new ArgumentException(hex);return color;}
        static Texture2D ImportedTexture(string path)
        {
            var visible=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(visible)return visible;
            // Imported textures may be hidden sub-assets, not the visible main asset.
            var main=AssetDatabase.LoadMainAssetAtPath(path) as Texture2D;
            if(main)return main;
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if(asset is Texture2D texture && texture)return texture;
            return null;
        }
        static Texture2D Texture(string name)
        {
            string path=Tex+"/"+name+".png";
            if(!File.Exists(path))throw new FileNotFoundException("Missing source texture",path);
            var result=ImportedTexture(path);
            if(!result){
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                result=ImportedTexture(path);
            }
            if(!result){
                // Some platform compression/import combinations cannot produce a
                // usable editor texture. Preserve the real pixels, normal map
                // semantics, and material references; only relax compression.
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer!=null){
                    importer.textureShape=TextureImporterShape.Texture2D;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUncompressedImport);
                    result=ImportedTexture(path);
                    if(result)Debug.LogWarning("Texture import recovered without compression: "+path);
                }
            }
            if(!result){
                var importer=AssetImporter.GetAtPath(path);
                var mainType=AssetDatabase.GetMainAssetTypeAtPath(path);
                throw new InvalidOperationException("Texture source exists but Unity import failed: "+path+
                    "; GUID="+AssetDatabase.AssetPathToGUID(path)+"; importer="+(importer!=null?importer.GetType().Name:"none")+
                    "; main type="+(mainType!=null?mainType.Name:"none")+"; target="+EditorUserBuildSettings.activeBuildTarget);
            }
            return result;
        }
        static Material MaterialAsset(string key,string shaderName)
        {
            var shader=Shader.Find(shaderName);
            if(!shader)throw new InvalidOperationException("Shader missing: "+shaderName);
            var path=Generated+"/"+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(shader){name=key};AssetDatabase.CreateAsset(m,path);}
            else m.shader=shader;
            return m;
        }
        static Material Pbr(string key,string tint,string variant=null)
        {
            var m=MaterialAsset(variant??key,"Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap",Texture(key+"_albedo"));
            m.SetColor("_BaseColor",C(tint));m.SetTexture("_BumpMap",Texture(key+"_normal"));
            m.SetFloat("_BumpScale",.8f);m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",Texture(key+"_metal"));m.SetFloat("_Metallic",1f);
            m.SetFloat("_Smoothness",1f);m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_OcclusionMap",Texture(key+"_ao"));m.SetFloat("_OcclusionStrength",.78f);m.EnableKeyword("_OCCLUSIONMAP");
            m.enableInstancing=true;EditorUtility.SetDirty(m);
            return m;
        }
        // Original CC0 plaster grain remains visible at mobile scale, but
        // a controlled hand-painted value range replaces the dark photo tint.
        static Material EarthHomeFinish(string name,string albedo,string tint,float bump,string metal=null)
        {
            var m=Pbr("plaster",tint,name);
            m.SetTexture("_BaseMap",Texture(albedo));m.SetFloat("_BumpScale",bump);
            if(metal!=null)m.SetTexture("_MetallicGlossMap",Texture(metal));
            // Avoid adding a new shader/pass or material group per building.
            EditorUtility.SetDirty(m);return m;
        }
        static Material Flat(string key,string tint,float metallic=0,float smooth=.2f)
        {
            var m=MaterialAsset(key,"Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor",C(tint));m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);
            m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
        }
        static Material Painted(string key,string tint)
        {
            var m=MaterialAsset(key,"Seal of Depths/Imperial Cel");
            m.SetColor("_BaseColor",C(tint));EditorUtility.SetDirty(m);
            return m;
        }
        static Material Foliage(string key,string texture,string tint)
        {
            var m=Flat(key,tint,0,.2f);
            m.SetTexture("_BaseMap",Texture(texture));m.SetFloat("_Cutoff",.42f);
            m.SetFloat("_AlphaClip",1f);m.SetFloat("_Cull",0f);
            m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=(int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType","TransparentCutout");EditorUtility.SetDirty(m);
            return m;
        }
        static GameObject Model(string key)
        {
            string path=Models+"/"+key+".fbx";
            var g=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!g && File.Exists(path)){
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                g=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            if(!g)throw new InvalidOperationException("Missing native FBX "+key);
            return g;
        }
        static GameObject FaunaModel(string key)
        {
            string path=Models+"/"+key+".fbx";
            if(AssetImporter.GetAtPath(path) is ModelImporter importer){
                importer.animationType=ModelImporterAnimationType.Generic;
                importer.optimizeGameObjects=false;importer.importAnimation=false;
                importer.addCollider=false;importer.SaveAndReimport();
            }
            return Model(key);
        }
        static void BuildPalette()
        {
            var path=Generated+"/DemoPalette.asset";
            var p=AssetDatabase.LoadAssetAtPath<DemoPalette>(path);
            if(!p){p=ScriptableObject.CreateInstance<DemoPalette>();AssetDatabase.CreateAsset(p,path);}
            p.wall=Pbr("wall","#c0c6c2");p.plaster=Pbr("plaster","#d3c7ac");p.oak=Pbr("oak","#b9a17f");
            p.cobble=Pbr("cobble","#c1c0ae");p.forest=Pbr("forest","#bdc9a1");p.trail=Pbr("trail","#a8a38b");
            p.bark=Pbr("bark","#b3a38b");p.tile=Pbr("tile","#c09a79");p.slate=Pbr("slate","#bcc2c4");
            p.rockScan=Pbr("rock_07","#ffffff");p.barrelScan=Pbr("wine_barrel_01","#ffffff");
            p.crateScan=Pbr("wooden_crate_01","#ffffff");p.statueScan=Pbr("gothic_statue","#ffffff");
            p.stumpScan=Pbr("tree_stump_01","#ffffff");p.doorScan=Pbr("large_castle_door","#ffffff");
            p.architectureHigh=new GameObject[ImperialArchitecture.Names.Length];
            p.architectureLow=new GameObject[ImperialArchitecture.Names.Length];
            for(int i=0;i<ImperialArchitecture.Names.Length;i++){
                p.architectureHigh[i]=Model(ImperialArchitecture.Names[i]);
                p.architectureLow[i]=Model(ImperialArchitecture.Names[i]+"_lod");
            }
            p.cliffScan=Pbr("rock_face_01","#ffffff");p.firePitScan=Pbr("stone_fire_pit","#ffffff");p.fernScan=Pbr("fern_02","#ffffff");
            p.fernScan.SetFloat("_Cutoff",.42f);p.fernScan.SetFloat("_AlphaClip",1);p.fernScan.SetFloat("_Cull",0);
            p.fernScan.EnableKeyword("_ALPHATEST_ON");p.fernScan.renderQueue=(int)RenderQueue.AlphaTest;p.fernScan.SetOverrideTag("RenderType","TransparentCutout");
            p.cliffPrefab=Model("rock_face_01");p.firePitPrefab=Model("stone_fire_pit");p.fernPrefab=Model("fern_02");
            p.natureDetail=MaterialAsset("Living ground cover","Seal of Depths/Living Nature");
            p.waterSurface=MaterialAsset("Flowing fountain water","Seal of Depths/Flowing Water");
            p.causticOverlay=MaterialAsset("Underwater refracted light","Seal of Depths/Seafloor Caustics");
            p.wolfSkin=Pbr("fauna_wolf","#ffffff");p.ramSkin=Pbr("fauna_ram","#ffffff");p.dragonSkin=Pbr("fauna_dragon","#ffffff");
            p.wolfPrefab=FaunaModel("fauna_wolf");p.ramPrefab=FaunaModel("fauna_ram");p.dragonPrefab=FaunaModel("fauna_dragon");
            foreach(string kind in new[]{"sentinel","moon","ember","tide"})FaunaModel("guardian_"+kind);
            p.stumpPrefab=Model("tree_stump_01");p.doorPrefab=Model("large_castle_door");p.headPrefab=Model("character_head");
            p.rockPrefab=Model("rock_07");p.barrelPrefab=Model("wine_barrel_01");p.cratePrefab=Model("wooden_crate_01");p.statuePrefab=Model("gothic_statue");
            p.steel=Flat("Steel","#aab8c2",.82f,.62f);p.brass=Flat("Bronze","#ae914f",.67f,.42f);
            p.leather=Flat("Leather","#5e4d3d",.04f,.22f);p.cloth=Flat("Cloth","#97645a",0,.18f);
            p.skin=Painted("Skin","#d4a78e");p.pine=Foliage("Pine","foliage-pine","#b8c5a5");p.leaf=Foliage("Leaf","foliage-broadleaf","#c0cbaa");
            p.pale=Flat("Pale ceramic","#cdc1a1",.10f,.42f);p.dark=Flat("Dark iron","#333838",.13f,.24f);
            p.imperialTeal=Pbr("plaster","#77b9b1","Imperial pastel turquoise");
            p.imperialRose=Pbr("plaster","#ce9a88","Imperial rose stucco");
            p.ivory=Pbr("plaster","#f0e2c6","Ivory carved stucco");
            p.roofTeal=Pbr("slate","#579c91","Painted copper roof");
            p.roofRed=Pbr("tile","#c47c6d","Oxblood roof");
            p.imperialGold=Flat("Worked gold","#e0b766",.48f,.52f);
            p.uniformBlue=Pbr("fabric","#496891","Midnight blue wool");
            p.imperialRed=Pbr("fabric","#aa5268","Crimson velvet");
            p.windowBlue=Flat("Blue glass","#4b7797",.19f,.64f);
            p.earthHomeTeal=EarthHomeFinish("Earth home lime sage","earth_home_lime_albedo","#a2c6b7",.34f);
            p.earthHomeRose=EarthHomeFinish("Earth home lime rose","earth_home_lime_albedo","#d4ab99",.34f);
            p.earthHomeTrim=EarthHomeFinish("Earth home carved limestone","earth_home_lime_albedo","#f6ead3",.17f);
            p.earthHomeCopper=EarthHomeFinish("Earth home verdigris roof","earth_home_copper_albedo","#70a39b",.055f,"earth_home_copper_metal");
            p.earthHomeOxide=EarthHomeFinish("Earth home oxide roof","earth_home_copper_albedo","#ae7465",.055f,"earth_home_copper_metal");
            p.earthHomeGlass=Flat("Earth home shadowed glass","#303f48",.16f,.56f);
            p.glow=Flat("Warm glow","#f0bf79",.0f,.35f);
            p.glow.SetColor("_EmissionColor",C("#e9a754")*1.30f);
            // URP 17.3 validates material keywords from AnyEmissive during
            // asset import. A keyword alone is not durable; a fresh material
            // is marked EmissiveIsBlack. BakedEmissive keeps the intended
            // surface emission variant without enabling realtime GI/baking.
            p.glow.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            p.glow.EnableKeyword("_EMISSION");EditorUtility.SetDirty(p.glow);
            p.sky=MaterialAsset("Day panorama","Skybox/Panoramic");
            p.sky.SetTexture("_MainTex",Texture("sky_day"));p.sky.SetColor("_Tint",Color.white);
            p.sky.SetFloat("_Exposure",.88f);p.sky.SetFloat("_Rotation",25);EditorUtility.SetDirty(p.sky);
            EditorUtility.SetDirty(p);
        }
        static void BuildVolume()
        {
            var path=Generated+"/DemoVolume.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(profile)return; // preserve any later artist edits
            profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.16f);bloom.threshold.Override(1.05f);bloom.scatter.Override(.63f);
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            var grade=profile.Add<ColorAdjustments>(true);grade.contrast.Override(12);grade.saturation.Override(7);grade.postExposure.Override(-.05f);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.13f);vignette.smoothness.Override(.35f);
            foreach(var c in profile.components)AssetDatabase.AddObjectToAsset(c,profile);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        }
        [MenuItem("Seal of Depths/Build current platform")]
        public static void BuildCurrent()
        {
            GenerateDemo();
            var target=EditorUserBuildSettings.activeBuildTarget;
            string output=target==BuildTarget.WebGL?"Builds/Web":target==BuildTarget.Android?"Builds/SealOfDepths.apk":
                target==BuildTarget.StandaloneWindows64?"Builds/Windows/SealOfDepths.exe":
                target==BuildTarget.StandaloneLinux64?"Builds/Linux/SealOfDepths.x86_64":null;
            if(output==null)throw new InvalidOperationException("Select Web, Android, Windows or Linux platform first.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
                throw new InvalidOperationException("Install Unity Hub build support for "+target);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=target,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Build failed: "+report.summary.result);
            Debug.Log("Build succeeded: "+output+" ("+report.summary.totalSize+" bytes)");
        }
    }
}
