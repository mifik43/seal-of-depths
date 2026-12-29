using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SealUnity.Editor
{
    // One entry point for licensed CI or a locally activated editor.
    // No signing keys, credentials, network permissions or services added.
    public static class DemoCiBuilder
    {
        public static void Build()
        {
            try
            {
                BuildPlayer();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static string ResolveOutput(string projectRoot, string fallback, BuildTarget target)
        {
            string[] args = Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length;i++){
                if(args[i]!="-customBuildPath")continue;
                if(i+1>=args.Length || string.IsNullOrWhiteSpace(args[i+1]))
                    throw new InvalidOperationException("Missing GameCI custom build path.");
                string path=Path.GetFullPath(args[i+1], projectRoot);
                string safeRoot=Path.GetFullPath(Path.Combine(projectRoot,"Builds"))+Path.DirectorySeparatorChar;
                if(!path.StartsWith(safeRoot,StringComparison.Ordinal))
                    throw new InvalidOperationException("Build output must be inside the project's Builds directory.");
                if(target==BuildTarget.Android && !path.EndsWith(".apk",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("GameCI Android output must be an APK.");
                return path;
            }
            return fallback;
        }

        static void VerifyEnvironmentAssets()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            if(!palette||!palette.fernPrefab||!palette.cliffPrefab||!palette.firePitPrefab||
               !palette.natureDetail||!palette.waterSurface||!palette.causticOverlay)
                throw new InvalidOperationException("Environment material or imported model missing.");
            var probe=new GameObject("CI environment geometry probe");
            try{
                RealmEnvironmentArt.Decorate(probe.transform,palette,0,66,62,1000,true);
                if(probe.GetComponentsInChildren<Collider>().Length!=0)
                    throw new InvalidOperationException("Scenic geometry must never create gameplay collision.");
                int vertices=0;
                foreach(var f in probe.GetComponentsInChildren<MeshFilter>(true)){
                    if(!f.sharedMesh)throw new InvalidOperationException("Missing environment mesh.");
                    vertices+=f.sharedMesh.vertexCount;
                }
                if(vertices<1000||vertices>350000)throw new InvalidOperationException("Environment mobile geometry budget exceeded or empty: "+vertices);
                Debug.Log("Environment asset and geometry smoke passed; batched and imported vertices: "+vertices);
            }finally{UnityEngine.Object.DestroyImmediate(probe);}
        }

        static void VerifyArchitectureAssets()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var root=new GameObject("CI native architecture probe");
            try{
                for(int type=0;type<4;type++){
                    ImperialArchitecture.Residence(root.transform,new Vector3(type*10,0,0),false,type,palette);
                    ImperialArchitecture.Residence(root.transform,new Vector3(type*10,0,10),true,type,palette);
                }
                ImperialArchitecture.Palace(root.transform,new Vector3(0,0,24),palette,palette.imperialTeal,palette.roofTeal);
                if(root.GetComponentsInChildren<LODGroup>(true).Length!=9)throw new InvalidOperationException("Missing architectural LODs.");
                foreach(var group in root.GetComponentsInChildren<LODGroup>(true)){
                    var tiers=group.GetLODs();if(tiers.Length!=2||tiers[0].renderers.Length<4||tiers[1].renderers.Length<4)
                        throw new InvalidOperationException("Missing architectural detail tiers.");
                    long Triangles(Renderer[] renderers){
                        long total=0;foreach(var renderer in renderers){
                            var mf=renderer.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
                            for(int sub=0;sub<mf.sharedMesh.subMeshCount;sub++)total+=mf.sharedMesh.GetIndexCount(sub)/3;
                        }
                        return total;
                    }
                    long near=Triangles(tiers[0].renderers),far=Triangles(tiers[1].renderers);
                    if(near<2000||near>42000||far<=0||far>near*.65)
                        throw new InvalidOperationException("Invalid architectural mobile LOD budget: "+near+" -> "+far);
                    Debug.Log("Architecture LOD triangles "+near+" -> "+far);
                }
                Debug.Log("Native architecture smoke: 9 buildings, 18 detail tiers, material groups and independent colliders");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        static void VerifyLandmarkAssets()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var root=new GameObject("CI native landmark geometry probe");
            try{
                ImperialArchitecture.Pavilion(root.transform,Vector3.zero,palette,3.0f,palette.roofTeal,palette.ivory);
                ImperialArchitecture.Belfry(root.transform,new Vector3(12,0,0),palette);
                ImperialArchitecture.FortressTower(root.transform,new Vector3(24,0,0),palette,2.1f,6.6f);
                ImperialArchitecture.Citadel(root.transform,new Vector3(36,0,0),palette);
                ImperialArchitecture.Portal(root.transform,new Vector3(48,0,0),palette,8.68f,4.4f,palette.wall,palette.ivory);
                ImperialArchitecture.Waystone(root.transform,new Vector3(60,0,0),palette,1.5f,1.64f);
                var chest=Geometry.Group("Hinged native chest fixture",root.transform,new Vector3(70,0,0));
                var lid=ImperialArchitecture.Chest(chest,palette,1.12f,.72f,.72f);
                if(!lid||lid.localPosition.y<.71f||lid.localPosition.z<.35f)throw new InvalidOperationException("Native chest hinge lost.");
                lid.localRotation=Quaternion.Euler(108,0,0);
                var groups=root.GetComponentsInChildren<LODGroup>(true);
                if(groups.Length!=8)throw new InvalidOperationException("Missing detailed landmark and prop LODs.");
                foreach(var group in groups){
                    var tiers=group.GetLODs();
                    if(tiers.Length!=2||tiers[0].renderers.Length<4||tiers[1].renderers.Length<4)
                        throw new InvalidOperationException("Incomplete landmark material groups.");
                }
                Debug.Log("Native landmark smoke: 8 extra models, 16 detail tiers and independent chest hinge.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        static void VerifyPortraitAssets()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var root=new GameObject("CI character detail probe");
            try{
                foreach(RealmVisualAvatar.Style style in System.Enum.GetValues(typeof(RealmVisualAvatar.Style))){
                    var face=Resources.Load<GameObject>("Models/realm_portrait_"+style.ToString().ToLowerInvariant());
                    if(!face)throw new InvalidOperationException("Missing native portrait "+style);
                    var renderers=face.GetComponentsInChildren<MeshRenderer>(true);
                    if(renderers.Length!=1)throw new InvalidOperationException("Portrait renderer budget "+style);
                    foreach(var role in new[]{"Skin","Lip","Hair","Strand","Sclera","Iris","Pupil"}){
                        bool present=false;
                        foreach(var mat in renderers[0].sharedMaterials)if(mat&&mat.name.Contains("Portrait"+role))present=true;
                        if(!present)throw new InvalidOperationException("Portrait material import missing "+style+" "+role);
                    }
                    var actor=RealmVisualAvatar.Build(root.transform,palette,style==RealmVisualAvatar.Style.Veteran,style);
                    if(actor.BodyRenderer.bones.Length!=18||!actor.RightHand||!actor.LeftHand||!actor.Head)
                        throw new InvalidOperationException("Portrait/rig mounting broken "+style);
                    actor.Pose(28,.4f,true,false);
                }
                Debug.Log("Native portrait/rig smoke: 4 styles, 18 bones, skin/eye/hair slots, wrists and combat pose.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        static void VerifySaveAndCreation()
        {
            RealmCharacterSlots.VerifyFileRoundTrip();
            foreach(var dim in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true),w=dim.x/scale,h=dim.y/scale;
                for(int i=0;i<7;i++){
                    var card=RealmCreationHud.ClassCard(w,h,i);
                    if(card.width*scale<40||card.height*scale<40||card.xMin<0||card.yMin<40||card.xMax>w||card.yMax>h-65)
                        throw new InvalidOperationException("Character selection touch layout out of bounds.");
                    for(int j=0;j<i;j++)if(card.Overlaps(RealmCreationHud.ClassCard(w,h,j)))
                        throw new InvalidOperationException("Character class buttons overlap.");
                }
            }
            Debug.Log("Character save smoke: 4 local slots, JSON domain restore, backup recovery, all 7 mobile class cards.");
        }

        static void VerifyMobileWorldAndTalents()
        {
            foreach(var dim in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true),w=dim.x/scale,h=dim.y/scale;
                var stats=DemoHud.StatsRect(w,h);
                for(int i=0;i<6;i++){
                    var a=DemoHud.ActionRect(w,h,i);
                    if(a.width*scale<40||a.xMin<0||a.yMin<0||a.xMax>w||a.yMax>h||a.Overlaps(stats))
                        throw new InvalidOperationException("Mobile combat target or status overlaps.");
                    for(int j=0;j<i;j++)if(a.Overlaps(DemoHud.ActionRect(w,h,j)))throw new InvalidOperationException("Combat buttons overlap.");
                }
                for(int i=0;i<DemoProgress.TalentCount;i++){
                    var a=DemoHud.TalentNodeRect(w,h,i);
                    if(a.width*scale<30||a.xMin<0||a.yMin<54||a.xMax>w*.70f||a.yMax>h-35)throw new InvalidOperationException("Circular talent layout failed.");
                    for(int j=0;j<i;j++)if(a.Overlaps(DemoHud.TalentNodeRect(w,h,j)))throw new InvalidOperationException("Circular talent overlap.");
                }
                for(int i=0;i<(w>=760?5:4)*2;i++){
                    var a=RealmTradeHud.InventoryCell(w,h,i);
                    if(a.width*scale<38||a.xMax>w*.58f||a.yMax>h-53)throw new InvalidOperationException("Inventory cell outside safe area.");
                }
            }
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");var root=new GameObject("Forge-native validation");
            try{
                foreach(var key in new[]{"saber","bow","hammer","staff","shield","helmet","anvil","glove"}){
                    var prefab=Resources.Load<GameObject>("Models/forge_"+key);
                    if(!prefab)throw new InvalidOperationException("Forge FBX missing "+key);
                    var imported=prefab.GetComponentsInChildren<MeshRenderer>();
                    if(imported.Length!=1||imported[0].sharedMaterials.Length<2)
                        throw new InvalidOperationException("Forge mesh/material slot import "+key);
                    foreach(var material in imported[0].sharedMaterials)
                        if(!material||!material.name.Contains("Forge_"))throw new InvalidOperationException("Forge semantic material import "+key);
                    var n=RealmForgeArt.Build(key,root.transform,Vector3.zero,p);
                    var actual=n.GetComponentsInChildren<MeshRenderer>();
                    if(actual.Length!=1||actual[0].sharedMaterials.Length!=imported[0].sharedMaterials.Length)
                        throw new InvalidOperationException("Forge runtime material binding "+key);
                }
                foreach(var art in new[]{"health","mana","sword","bow","orb","plate","compass","sun","herbs","ore","crystal","jewel","cloth","staff"}){
                    var image=Resources.Load<Texture2D>("Textures/ui_item_"+art);
                    if(!image||image.width<64||image.height<64)throw new InvalidOperationException("Missing UI artwork "+art);
                }
                if(RealmLivingAtmosphere.Daylight(0)<.95f||RealmLivingAtmosphere.Daylight(16*60)>.05f||RealmLivingAtmosphere.ClockMinute(0)!=480)
                    throw new InvalidOperationException("World daylight phase mismatch.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native mobile UI smoke: 5 safe area sizes, 6 action buttons, 12 circular talents, inventory grid, 8 forge FBX and 14 native UI sprites, daylight.");
        }

        static void BuildPlayer()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            Directory.SetCurrentDirectory(projectRoot);
            DemoProjectBuilder.GenerateDemo();
            VerifyEnvironmentAssets();
            VerifyArchitectureAssets();
            VerifyLandmarkAssets();
            VerifyPortraitAssets();
            VerifySaveAndCreation();
            VerifyMobileWorldAndTalents();
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.Android && target != BuildTarget.WebGL)
                throw new InvalidOperationException("CI demo only supports Android or WebGL.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new InvalidOperationException("Unity build support not installed: " + target);

            string output;
            BuildOptions options = BuildOptions.None;
            PlayerSettings.bundleVersion = "0.13.0";
            if (target == BuildTarget.Android)
            {
                // Unique demo app ID: installing this must not overwrite
                // the user's original Godot game. Debug signature for sideload only.
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sealofdepths.unitydemo");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                PlayerSettings.Android.bundleVersionCode = 13;
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait=false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
                PlayerSettings.allowedAutorotateToLandscapeLeft=true;
                PlayerSettings.allowedAutorotateToLandscapeRight=true;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                PlayerSettings.Android.splitApplicationBinary = false;
                output = Path.Combine(projectRoot, "Builds", "SealOfDepths-Unity-demo.apk");
                options = BuildOptions.None; // no debuggable public APK
            }
            else
            {
                // Keep standard WebGL files directly servable by any ordinary
                // static HTTPS host without custom gzip/Brotli response headers.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                output = Path.Combine(projectRoot, "Builds", "Web");
            }
            // GameCI validates the exact output path it passes on the command line.
            // Local batch builds (without that flag) keep their documented paths.
            output = ResolveOutput(projectRoot, output, target);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { DemoProjectBuilder.ScenePath },
                locationPathName = output,
                target = target,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Player build failed: " + report.summary.result);
            // An independent success signal for CI; never written if BuildPlayer failed.
            // Generated in the same fresh checkout as the actual player.
            File.WriteAllText(Path.Combine(projectRoot, "Builds", ".unity-" + target + ".success"), target.ToString());
            Debug.Log("Unity demo player successfully built: " + output + " (" + report.summary.totalSize + " bytes)");
        }
    }
}
