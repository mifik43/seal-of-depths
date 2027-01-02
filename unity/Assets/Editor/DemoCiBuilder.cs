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

        // Separate explicit batch-only real-email closed tester package. The normal
        // Build entrypoint remains unchanged and cannot emit this QA permit.
        public static void BuildClosedTester()
        {
            bool success=false;
            try{
                RealmSkyClosedQaBuild.ValidateEnvironment();
                BuildPlayer(true);success=true;
            }catch(Exception ex){Debug.LogException(ex);}
            finally{
                try{RealmSkyClosedQaBuild.Cleanup();}catch(Exception ex){Debug.LogException(ex);success=false;}
                if(Application.isBatchMode)EditorApplication.Exit(success?0:1);
                else if(!success)throw new InvalidOperationException("Closed tester build failed.");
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

        internal static void VerifyChatAppearanceAndOnlineBadge()
        {
            if(RealmCoopMode.ClampChatFont(-1)!=14||RealmCoopMode.ClampChatFont(18)!=18||RealmCoopMode.ClampChatFont(200)!=26||
                RealmCoopMode.ClampChatBackdrop(-1)!=0||RealmCoopMode.ClampChatBackdrop(20)!=2)
                throw new InvalidOperationException("Chat appearance preference bounds.");
            if(RealmCoopMode.FormatWorldBadge(true,true,false,false,1,8)!="Онлайн · 1/8"||
                RealmCoopMode.FormatWorldBadge(true,true,false,false,0,8)!="Онлайн · ожидание состава"||
                RealmCoopMode.FormatWorldBadge(true,true,false,false,9,8)!="Онлайн · ожидание состава"||
                RealmCoopMode.FormatWorldBadge(true,false,false,false,2,8)!="Переключение мира…"||
                RealmCoopMode.FormatWorldBadge(false,false,false,false,8,8)!="Офлайн"||
                RealmCoopMode.FormatWorldBadge(false,false,true,false,0,8)!="Подключение…"||
                RealmCoopMode.FormatWorldBadge(false,false,false,true,0,8)!="Офлайн · переподключение")
                throw new InvalidOperationException("Online badge must not invent a joined world or player count.");
            const string self="aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",peer="bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",mid="cccccccccccccccccccccccccccccccc";
            var chat=new RealmChatModel();
            if(!chat.ApplyRoster(new RealmChatModel.Roster{self=self,players=new[]{
                new RealmChatModel.Peer{id=self,label=RealmChatModel.Label(self),name="Первый",player=1},
                new RealmChatModel.Peer{id=peer,label=RealmChatModel.Label(peer),name="Северный ветер",player=2}},blocked=Array.Empty<string>()}))
                throw new InvalidOperationException("Chat display roster fixture failed.");
            var row=new RealmChatModel.Row{id=mid,sender=peer,label=RealmChatModel.Label(peer),channel="common",target="",text="Привет"};
            if(!chat.ApplyMessage(row)||RealmChatModel.DisplayNick(row)!="Северный ветер"||row.label!=RealmChatModel.Label(peer))
                throw new InvalidOperationException("Chat nickname must derive from validated roster; identity remains unchanged.");
            var forged=new RealmChatModel.Row{id="dddddddddddddddddddddddddddddddd",sender=peer,label="Другой игрок",channel="common",target="",text="Привет"};
            if(chat.ApplyMessage(forged))throw new InvalidOperationException("Chat identity validation weakened.");
        }

        internal static void VerifyRuntimePrimitiveReferences()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var root=new GameObject("CI primitive collider probe");
            try{
                var solid=Geometry.Part("Sphere collider",PrimitiveType.Sphere,root.transform,Vector3.zero,Vector3.one,palette.ivory,true);
                if(!solid.GetComponent<SphereCollider>()||!solid.GetComponent<MeshRenderer>()||!solid.GetComponent<MeshFilter>())
                    throw new InvalidOperationException("Runtime primitive sphere components missing.");
                var decoration=Geometry.Ball("Decoration",root.transform,Vector3.right,Vector3.one,palette.ivory);
                if(decoration.GetComponent<Collider>())throw new InvalidOperationException("Decorative sphere gained collision.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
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
                    bool earthHome=group.name.EndsWith("arch_house_short",StringComparison.Ordinal)||
                        group.name.EndsWith("arch_house_tall",StringComparison.Ordinal);
                    if(earthHome){
                        bool tall=group.name.EndsWith("arch_house_tall",StringComparison.Ordinal);
                        Material expectedWall=tall?palette.earthHomeTeal:palette.earthHomeRose;
                        Material expectedRoof=tall?palette.earthHomeCopper:palette.earthHomeOxide;
                        void VerifyTexture(Material mat,string property,string expected){
                            var map=mat?mat.GetTexture(property):null;
                            if(!map||map.name!=expected||map.width!=512||map.height!=512)
                                throw new InvalidOperationException("Earth home material texture missing: "+expected);
                        }
                        VerifyTexture(expectedWall,"_BaseMap","earth_home_lime_albedo");
                        VerifyTexture(palette.earthHomeTrim,"_BaseMap","earth_home_lime_albedo");
                        VerifyTexture(expectedRoof,"_BaseMap","earth_home_copper_albedo");
                        VerifyTexture(expectedRoof,"_MetallicGlossMap","earth_home_copper_metal");
                        // Both actual LOD renderer sets must mount the material
                        // identities, not merely import unused atlas assets.
                        foreach(var tier in tiers){
                            int matched=0;
                            foreach(var r in tier.renderers){
                                var filter=r.GetComponent<MeshFilter>();
                                string role=r.name.StartsWith("seal_",StringComparison.Ordinal)?r.name:
                                    filter&&filter.sharedMesh?filter.sharedMesh.name:"";
                                Material expected=role.StartsWith("seal_wall",StringComparison.Ordinal)?expectedWall:
                                    role.StartsWith("seal_roof",StringComparison.Ordinal)?expectedRoof:
                                    role.StartsWith("seal_trim",StringComparison.Ordinal)?palette.earthHomeTrim:
                                    role.StartsWith("seal_glass",StringComparison.Ordinal)?palette.earthHomeGlass:null;
                                if(!expected)continue;
                                if(r.sharedMaterial!=expected)throw new InvalidOperationException("Wrong Earth home finish: "+role);
                                matched++;
                            }
                            if(matched!=4)throw new InvalidOperationException("Incomplete Earth residence finish: "+matched);
                        }
                    }else{
                        foreach(var tier in tiers)foreach(var r in tier.renderers){
                            var m=r.sharedMaterial;
                            if(m==palette.earthHomeTeal||m==palette.earthHomeRose||m==palette.earthHomeCopper||
                                m==palette.earthHomeOxide||m==palette.earthHomeTrim||m==palette.earthHomeGlass)
                                throw new InvalidOperationException("Earth residence finish leaked to another building: "+group.name);
                        }
                    }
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

        internal static void VerifyPortraitNeckAlignment()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var root=new GameObject("CI local and remote portrait alignment");
            try{
                foreach(RealmVisualAvatar.Style style in System.Enum.GetValues(typeof(RealmVisualAvatar.Style)))
                foreach(bool armored in new[]{false,true})
                foreach(float yaw in new[]{0f,90f,180f,270f}){
                    var fixture=Geometry.Group("Portrait heading",root.transform,new Vector3(3,0,-2));
                    fixture.transform.localRotation=Quaternion.Euler(0,yaw,0);
                    var avatar=RealmVisualAvatar.Build(fixture.transform,palette,armored,style);
                    var holder=avatar.Head.Find("Detailed imperial portrait");
                    if(!holder)throw new InvalidOperationException("Missing actual portrait "+style);
                    foreach(float phase in new[]{0f,1.3f}){
                        avatar.PoseLocomotion(phase,phase,phase>0?1:0,false,0,false,false,phase>0?2:0);
                        if(!RealmVisualAvatar.TryMeasurePortraitNeck(holder,out var seam,out float height)||
                            seam.magnitude>.005f||Mathf.Abs(height-avatar.PortraitHeight)>.005f)
                            throw new InvalidOperationException("Anatomical neck anchor "+style+" armor="+armored+" yaw="+yaw+" phase="+phase+" seam="+seam+" height="+height);
                    }
                    UnityEngine.Object.DestroyImmediate(fixture);
                }
                Debug.Log("Native portrait neck alignment: 64 actual style/armor/heading/pose cases.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        internal static void VerifyPortraitAssets()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var hairDetail=Resources.Load<Texture2D>("Textures/portrait_hair_detail_albedo");
            if(!hairDetail||hairDetail.width!=512||hairDetail.height!=512)
                throw new InvalidOperationException("Missing shared directional portrait hair texture");
            var irisDetail=Resources.Load<Texture2D>("Textures/portrait_iris_albedo");
            if(!irisDetail||irisDetail.width!=256||irisDetail.height!=256)
                throw new InvalidOperationException("Missing shared radial portrait iris texture");
            var root=new GameObject("CI character detail probe");
            try{
                foreach(RealmVisualAvatar.Style style in System.Enum.GetValues(typeof(RealmVisualAvatar.Style))){
                    var face=Resources.Load<GameObject>("Models/realm_portrait_"+style.ToString().ToLowerInvariant());
                    if(!face)throw new InvalidOperationException("Missing native portrait "+style);
                    var renderers=face.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if(renderers.Length!=1)throw new InvalidOperationException("Portrait renderer budget "+style);
                    foreach(var role in new[]{"Skin","Lip","Hair","Strand","Sclera","Iris","Pupil"}){
                        bool present=false;
                        foreach(var mat in renderers[0].sharedMaterials)if(mat&&mat.name.Contains("Portrait"+role))present=true;
                        if(!present)throw new InvalidOperationException("Portrait material import missing "+style+" "+role);
                    }
                    var actor=RealmVisualAvatar.Build(root.transform,palette,style==RealmVisualAvatar.Style.Veteran,style);
                    if(actor.BodyRenderer.bones.Length!=18||!actor.RightHand||!actor.LeftHand||!actor.Head)
                        throw new InvalidOperationException("Portrait/rig mounting broken "+style);
                    if(!actor.UsesNaturalMotion)
                        throw new InvalidOperationException("Natural motion missing for portrait style "+style);
                    // Locomotion is now natural for every style; the special
                    // .270m campaign head/complexion still belongs to the
                    // unarmored Adventurer model (naturalCivilian).
                    if(style==RealmVisualAvatar.Style.Adventurer){
                        actor.Pose(0,0,false,false);
                        var complexion=Resources.Load<Texture2D>("Textures/portrait_campaign_complexion");
                        if(!complexion||complexion.width!=1024||complexion.height!=1024||!actor.PortraitBlinkRenderer||
                           Mathf.Abs(actor.PortraitHeight-.270f)>.0001f||
                           Mathf.Abs(actor.PortraitBlinkRenderer.bounds.size.y-.270f)>.016f)
                            throw new InvalidOperationException("Natural civilian actual head proportions/legacy complexion import");
                        var normal=Resources.Load<Texture2D>("Textures/portrait_campaign_hair_normal");
                        if(!normal||normal.width!=512||normal.height!=512)throw new InvalidOperationException("Natural original hair normal import");
                        var portraitMesh=actor.PortraitBlinkRenderer.sharedMesh;uint portraitIndices=0;
                        for(int sub=0;sub<portraitMesh.subMeshCount;sub++)portraitIndices+=portraitMesh.GetIndexCount(sub);
                        if(portraitMesh.subMeshCount!=9||portraitIndices/3<5000||portraitIndices/3>6500)
                            throw new InvalidOperationException("Natural civilian detailed mobile portrait budget");
                        int skinRoles=0,hairNormals=0,brows=0;
                        foreach(var material in actor.PortraitBlinkRenderer.sharedMaterials){
                            bool pigment=material.name.Contains("PortraitSkin")||material.name.Contains("PortraitLip")||material.name.Contains("PortraitLid");
                            if((material.GetTexture("_BaseMap")==complexion)!=pigment)throw new InvalidOperationException("Legacy complexion leaked into hair or eyes");
                            if(pigment)skinRoles++;
                            bool hair=material.name.Contains("PortraitHair")||material.name.Contains("PortraitStrand");
                            if((material.GetTexture("_BumpMap")==normal)!=hair)throw new InvalidOperationException("Natural strand normal leaked into face/eyes");
                            if(hair)hairNormals++;
                            if(material.name.Contains("PortraitBrow"))brows++;
                        }
                        if(skinRoles!=3||hairNormals!=2||brows!=1)throw new InvalidOperationException("Natural skin, lip, lid and strand material slots");
                    }
                    else if(Mathf.Abs(actor.PortraitHeight-.306f)>.0001f)
                        throw new InvalidOperationException("Legacy portrait height changed "+style);
                    actor.Pose(28,.4f,true,false);
                    if(!actor.PortraitBlinkRenderer||actor.PortraitBlinkIndex<0)throw new InvalidOperationException("Missing portrait eyelid blendshape "+style);
                    int hairRoles=0,irisRoles=0;
                    foreach(var material in actor.PortraitBlinkRenderer.sharedMaterials){
                        if(!material)throw new InvalidOperationException("Missing portrait material instance "+style);
                        bool hair=material.name.Contains("PortraitHair")||material.name.Contains("PortraitStrand");
                        if(hair){
                            if(material.GetTexture("_BaseMap")!=hairDetail)
                                throw new InvalidOperationException("Portrait hair pigment not bound to native renderer "+style);
                            hairRoles++;
                        }else if(material.GetTexture("_BaseMap")==hairDetail)
                            throw new InvalidOperationException("Hair pigment leaked to facial anatomy "+style);
                        if(material.name.Contains("PortraitIris")){
                            if(material.GetTexture("_BaseMap")!=irisDetail)
                                throw new InvalidOperationException("Iris pigment not bound to native renderer "+style);
                            irisRoles++;
                        }else if(material.GetTexture("_BaseMap")==irisDetail)
                            throw new InvalidOperationException("Iris pigment leaked to other portrait anatomy "+style);
                    }
                    if(hairRoles!=2||irisRoles!=1)throw new InvalidOperationException("Portrait eye/hair material budget "+style);
                    float max=0;
                    for(int i=0;i<600;i++){
                        actor.PoseResident(i*.01f,87,0,0,RealmMotion.Activity.Talk,1);
                        max=Mathf.Max(max,actor.PortraitBlinkRenderer.GetBlendShapeWeight(actor.PortraitBlinkIndex));
                    }
                    if(max<95)throw new InvalidOperationException("Portrait eye closure failed "+style);
                    // A wing is worn on the animated back, not attached to an
                    // unanimated outer holder. Test actual avatar/flying pose
                    // and both normal/heavy hinges, plus the display fallback.
                    foreach(bool powerful in new[]{false,true}){
                        var wings=RealmWings.Create(actor.transform,palette,powerful);
                        if(wings.transform.parent!=actor.UpperBackBone||wings.GetComponentsInChildren<Renderer>(true).Length!=8||wings.GetComponentsInChildren<Collider>(true).Length!=0)
                            throw new InvalidOperationException("Wing skin mount or budget broken "+style);
                        actor.Pose(0,0,false,false);Vector3 rest=wings.transform.position;Vector3 at=actor.WingMountLocal(powerful);
                        actor.Pose(0,0,false,true);
                        if(Vector3.Distance(rest,wings.transform.position)<.035f||Vector3.Distance(wings.transform.position,actor.UpperBackBone.TransformPoint(at))>.001f)
                            throw new InvalidOperationException("Flight wings do not follow the animated torso "+style);
                        actor.PoseResident(2,87,0,0,RealmMotion.Activity.Forge,1);
                        if(Vector3.Distance(wings.transform.position,actor.UpperBackBone.TransformPoint(at))>.001f)
                            throw new InvalidOperationException("Worn wings slipped during work pose "+style);
                        UnityEngine.Object.DestroyImmediate(wings.gameObject);
                    }


                }
                var stand=new GameObject("Wing merchant stand");stand.transform.SetParent(root.transform,false);
                var display=RealmWings.Create(stand.transform,palette,false);
                if(display.transform.parent!=stand.transform||Vector3.Distance(display.transform.localPosition,new Vector3(0,1.35f,-.21f))>.001f)
                    throw new InvalidOperationException("Wing display detached from merchant stand");
                Debug.Log("Native portrait/rig smoke: 4 styles, 18 bones, skin/eye/hair slots, worn wings and combat pose.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        static void VerifySaveAndCreation()
        {
            RealmCharacterSlots.VerifyFileRoundTrip();
            RealmSelectionSmoke.Verify();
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

        static void VerifyTalentCards(float w,float h,float scale)
        {
            var talents=new RealmTalentLayout(w,h);
            bool In(Rect outer,Rect inner)=>inner.xMin>=outer.xMin-.001f&&inner.yMin>=outer.yMin-.001f&&inner.xMax<=outer.xMax+.001f&&inner.yMax<=outer.yMax+.001f;
            var safe=new Rect(0,0,w,h);
            if(!In(safe,talents.Tree)||!In(safe,talents.Detail)||talents.Tree.Overlaps(talents.Detail)||!In(safe,talents.Close)||talents.Learn.height*scale<40||talents.Close.height*scale<40)
                throw new InvalidOperationException("Talent tree / details / primary actions out of safe area.");
            foreach(var field in new[]{talents.Name,talents.Effect,talents.Requirement,talents.Learn})if(!In(talents.Detail,field))
                throw new InvalidOperationException("Talent details clipped.");
            if(talents.Name.Overlaps(talents.Effect)||talents.Effect.Overlaps(talents.Requirement)||talents.Requirement.Overlaps(talents.Learn)||talents.LabelSize*scale<10)
                throw new InvalidOperationException("Talent details/labels unreadable.");
            if(talents.Label(9).width<talents.LabelSize*8.6f&&!talents.LabelText(9,DemoProgress.TalentNames[9]).Contains("\n"))
                throw new InvalidOperationException("Long talent name does not wrap inside a narrow card.");
            for(int i=0;i<DemoProgress.TalentCount;i++){
                var a=talents.Card(i);var icon=talents.Icon(i);var label=talents.Label(i);
                if(a.width*scale<40||a.height*scale<40||!In(talents.Tree,a)||!In(a,icon)||!In(a,label)||icon.Overlaps(label)||talents.Hit(icon.center)!=i||talents.Hit(label.center)!=i)
                    throw new InvalidOperationException("Talent card tap target / visible label mismatch.");
                for(int j=0;j<i;j++)if(a.Overlaps(talents.Card(j)))throw new InvalidOperationException("Talent cells overlap.");
            }
        }

        internal static void VerifyStaminaCapacity()
        {
            if(RealmRules.MaxStamina!=150f||RealmRules.AdvanceGroundStamina(150,1,true)!=131||RealmRules.AdvanceGroundStamina(131,1,false)!=144||RealmRules.AdvanceGroundStamina(144,1,false)!=150||RealmRules.AdvanceGroundStamina(1,1,true)!=0)throw new InvalidOperationException("Ground stamina capacity and rates.");
            var flight=new PlayerCrafting();flight.SyncWing(WingKind.Light);float stamina=100,wear=0;
            if(!flight.AdvanceFlight(Kingdom.Sky,WingKind.Light,4,ref stamina,ref wear)||stamina!=150||wear!=0)throw new InvalidOperationException("Innate flight recovers to raised stamina cap.");
            flight.SyncWing(WingKind.Heavy);stamina=150;wear=0;
            if(!flight.AdvanceFlight(Kingdom.Underground,WingKind.Heavy,10,ref stamina,ref wear)||Mathf.Abs(stamina-70)>0.001f||flight.AdvanceFlight(Kingdom.Underground,WingKind.Heavy,9,ref stamina,ref wear)||stamina!=0||flight.WingGear(WingKind.Heavy).Durability!=99)throw new InvalidOperationException("Equipped artificial flight drains at original rate and exhausts.");
            RealmMobileHudSmoke.VerifyAll();
            Debug.Log("Native stamina capacity=150, ground, flight, level and HUD checked.");
        }

        static void VerifyMobileWorldAndTalents()
        {
            RealmMobileHudSmoke.VerifyAll();
            RealmGatherSmoke.Verify();
            RealmWaterStationSmoke.Verify();
            foreach(var dim in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true),w=dim.x/scale,h=dim.y/scale;
                VerifyTalentCards(w,h,scale);
                RealmInventorySmoke.VerifyLayout(w,h,scale);
            }
            // Narrow notched safe areas and foldable near-square screens:
            // only the talent overlay is exercised, independent of world HUD.
            foreach(var dim in new[]{new Vector2(344,786),new Vector2(760,352),new Vector2(620,730),new Vector2(390,640),new Vector2(400,400),new Vector2(1920,1080)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true);VerifyTalentCards(dim.x/scale,dim.y/scale,scale);
            }
            if(DemoHud.ShowAction(4,false,true)||DemoHud.ShowAction(3,false,true)||!DemoHud.ShowAction(4,true,true)||!DemoHud.ShowAction(1,false,false)||DemoHud.ShowAction(0,true,true)||DemoHud.ShowAction(2,true,false)||!DemoHud.ShowAction(2,false,true))
                throw new InvalidOperationException("Combat-only action visibility failed.");
            if(DemoHud.InteractionTitle(DemoInteraction.Resource,"","Серая руда")!="Собрать: Серая руда"||
                DemoHud.InteractionTitle(DemoInteraction.Guide,"Арина",null)!="Диалог"||DemoHud.InteractionTitle(DemoInteraction.Chest,"",null)!="Открыть сундук")
                throw new InvalidOperationException("Context label is not action-specific.");
            var disk=new Rect(8,8,90,90);
            if(!DemoHud.MapDotFits(disk,disk.center,4)||DemoHud.MapDotFits(disk,new Vector2(disk.xMin,disk.yMin),4)||DemoHud.MapDotFits(disk,new Vector2(disk.xMax,disk.center.y),4))
                throw new InvalidOperationException("Minimap marker crosses circular clipping.");
            // Run the same frame-domain flight update as the hero for a
            // simulated hour, starting with a broken legacy wing and no stamina.
            var flight=new PlayerCrafting();flight.SyncWing(WingKind.Light);flight.WearWings(WingKind.Light,100);
            float flightStamina=0,flightWear=0;
            if(!flight.CanTakeOff(Kingdom.Sky,WingKind.Light,flightStamina))
                throw new InvalidOperationException("Natural flight zero-stamina takeoff failed.");
            for(int frame=0;frame<216000;frame++)
                if(!flight.AdvanceFlight(Kingdom.Sky,WingKind.Light,1f/60,ref flightStamina,ref flightWear))
                    throw new InvalidOperationException("Natural flight prematurely landed.");
            if(flightStamina!=RealmRules.MaxStamina||flightWear!=0||flight.WingGear(WingKind.Light).Durability!=0)
                throw new InvalidOperationException("Natural flight drained stamina or changed saved equipment.");
            flight.SyncWing(WingKind.Heavy);flightStamina=RealmRules.MaxStamina;flightWear=0;
            if(!flight.AdvanceFlight(Kingdom.Underground,WingKind.Heavy,10,ref flightStamina,ref flightWear)||
                flight.AdvanceFlight(Kingdom.Underground,WingKind.Heavy,9,ref flightStamina,ref flightWear)||
                flight.WingGear(WingKind.Heavy).Durability!=99)
                throw new InvalidOperationException("Equipped artificial flight lost exhaustion or wear.");
            Debug.Log("Native flight smoke: innate flight lasts continuously without stamina or gear drain; equipment flight still exhausts and wears.");
            // Contacts lost without a release must not leave the joystick,
            // camera, attack or height owners latched; real release remains
            // visible to the normal touch handler and reused IDs begin anew.
            var touchFrame=new[]{new Touch{fingerId=2,phase=TouchPhase.Moved},
                new Touch{fingerId=3,phase=TouchPhase.Ended},
                new Touch{fingerId=4,phase=TouchPhase.Canceled},
                new Touch{fingerId=5,phase=TouchPhase.Began}};
            if(FirstPersonHero.TouchOwnerPresent(1,touchFrame)||!FirstPersonHero.TouchOwnerPresent(2,touchFrame)||
                !FirstPersonHero.TouchOwnerPresent(3,touchFrame)||!FirstPersonHero.TouchOwnerPresent(4,touchFrame)||
                FirstPersonHero.TouchOwnerPresent(5,touchFrame)||FirstPersonHero.TouchOwnerPresent(-1,touchFrame)||
                FirstPersonHero.TouchOwnerPresent(2,Array.Empty<Touch>()))
                throw new InvalidOperationException("Lost/recycled mobile touch ownership was not reconciled.");
            Debug.Log("Native mobile touch smoke: missing and reused touch IDs released; live and explicit release phases retained.");
            Debug.Log("Native mobile HUD smoke: circular clipped map, four circular illustrated navigation buttons, context labels, combat-only dodge/guard, separate left-side dialogue, 5 screen profiles.");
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
                    if(actual.Length!=1||actual[0].sharedMaterials.Length!=imported[0].sharedMaterials.Length||Mathf.Abs(RealmForgeArt.Extent(RealmForgeArt.ModelBounds(n.transform,actual))-RealmForgeArt.AuthoredExtent(key))>.035f)
                        throw new InvalidOperationException("Forge runtime material binding "+key);
                }
                foreach(var art in new[]{"health","mana","sword","bow","orb","plate","compass","sun","herbs","ore","crystal","jewel","cloth","staff"}){
                    var image=Resources.Load<Texture2D>("Textures/ui_item_"+art);
                    if(!image||image.width<64||image.height<64)throw new InvalidOperationException("Missing UI artwork "+art);
                }
                RealmCloudSmoke.Verify();
                if(RealmLivingAtmosphere.Daylight(0)<.95f||RealmLivingAtmosphere.Daylight(16*60)>.05f||RealmLivingAtmosphere.ClockMinute(0)!=480)
                    throw new InvalidOperationException("World daylight phase mismatch.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native mobile UI smoke: 5 safe area sizes, 6 action buttons, 12 circular talents, inventory grid, 8 forge FBX and 14 native UI sprites, daylight.");
        }

        static void VerifySeamlessProvince()
        {
            var a=RealmSeamlessWorld.TerrainMesh(10,0);var b=RealmSeamlessWorld.TerrainMesh(11,0);
            var av=a.vertices;var bv=b.vertices;var an=a.normals;var bn=b.normals;var au=a.uv;var bu=b.uv;
            var root=new GameObject("CI streamed terrain seam");
            try{
                for(int j=0;j<21;j++){
                    int i=j*21+20,k=j*21;
                    if(Mathf.Abs(av[i].y-bv[k].y)>.0001f||Vector3.Distance(an[i],bn[k])>.0001f||Vector2.Distance(au[i],bu[k])>.0001f)
                        throw new InvalidOperationException("Streamed terrain seam mismatch.");
                }
                // Validate actual collision meshes across the seam with downward
                // rays, not only analytic height. Isolated coordinate avoids scene props.
                var l=new GameObject("Left streamed collision");var r=new GameObject("Right streamed collision");
                l.transform.SetParent(root.transform);r.transform.SetParent(root.transform);
                l.transform.position=new Vector3(10000,0,10000);r.transform.position=new Vector3(10064,0,10000);
                l.AddComponent<MeshCollider>().sharedMesh=a;r.AddComponent<MeshCollider>().sharedMesh=b;
                Physics.SyncTransforms();
                for(int i=-5;i<=5;i++){
                    var at=new Vector3(10032+i*.12f,20,10004);
                    if(!Physics.Raycast(at,Vector3.down,out var hit,40,~0,QueryTriggerInteraction.Ignore)||hit.collider.transform.parent!=root.transform)
                        throw new InvalidOperationException("Seamless terrain collision gap.");
                }
                if(RealmOpenWorldLayout.AreaAt(400,0,DemoArea.EarthWildlands)!=DemoArea.EarthWildlands||RealmOpenWorldLayout.Supports(DemoArea.EarthCapital)||
                    RealmOpenWorldLayout.AreaAt(800,0,DemoArea.EarthCapital)!=DemoArea.EarthWildlands||
                    RealmOpenWorldLayout.AreaAt(900,0,DemoArea.EarthWildlands)!=DemoArea.AshSteppe||
                    RealmOpenWorldLayout.AreaAt(1800,0,DemoArea.EarthWildlands)!=DemoArea.HoneyOutpost||
                    RealmOpenWorldLayout.MaxResidentCells!=25)throw new InvalidOperationException("Province topology invalid.");
            }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
            Debug.Log("Native seamless province smoke: 21 exact height/normal/UV seams, 11 contact rays, stable site ownership, 25 chunk budget and wilderness save.");
        }

        static void VerifyGuardianArt(){
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");var root=new GameObject("CI skinned mythic guardians");
            try{
                foreach(var kind in new[]{"sentinel","moon","ember","tide"}){
                    var prefab=Resources.Load<GameObject>("Models/guardian_"+kind);
                    if(!prefab)throw new InvalidOperationException("Guardian FBX absent "+kind);
                    var skins=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if(skins.Length!=1||skins[0].bones.Length!=(kind=="tide"?20:17)||skins[0].sharedMaterials.Length!=6||skins[0].sharedMesh.vertexCount<1000)
                        throw new InvalidOperationException("Guardian rig or skin import "+kind);
                    foreach(var material in skins[0].sharedMaterials)
                        if(!material||!material.name.Contains("Guardian_"))throw new InvalidOperationException("Guardian semantic material "+kind);
                    var rig=RealmMonsterArt.Build(root.transform,p,kind);
                    if(rig==null)throw new InvalidOperationException("Guardian runtime pose failed "+kind);
                    rig.Pose(1,2,.8f,-75,true,true);
                    if(rig.HasArticulatedTail!=(kind=="tide"))throw new InvalidOperationException("Guardian tail rig assignment "+kind);
                    if(kind=="tide"){
                        var instance=root.transform.GetChild(root.transform.childCount-1).GetComponentInChildren<SkinnedMeshRenderer>(true);
                        var baseBone=Array.Find(instance.bones,node=>node.name=="tail_base");var midBone=Array.Find(instance.bones,node=>node.name=="tail_mid");var tipBone=Array.Find(instance.bones,node=>node.name=="tail_tip");
                        if(!baseBone||!midBone||!tipBone||midBone.parent!=baseBone||tipBone.parent!=midBone)throw new InvalidOperationException("Tide tail chain import");
                        rig.PoseLiving(0,0,0,0,new RealmMotion.Combat(0,0,0,0));var before=tipBone.localRotation;
                        rig.PoseLiving(1.2f,2.1f,.8f,0,new RealmMotion.Combat(.8f,0,0,1));
                        if(Quaternion.Angle(before,tipBone.localRotation)<5)throw new InvalidOperationException("Tide tail did not animate beyond pelvis");
                    }
                }
            }finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native mythic guardian smoke: 17-bone sentinel/moon/ember, 20-bone Tide with exact animated tail chain, six PBR slots and combat pose.");
        }

        static void VerifyNativeDungeonWalls()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            foreach(var realm in new[]{Kingdom.Earth,Kingdom.Water}){
                var root=new GameObject("CI full labyrinth geometry "+realm);root.transform.position=new Vector3(11000+(int)realm*100,0,11000);
                try{
                    var gate=RealmDungeonArt.Build(root.transform,palette,realm);RealmLandscapeSmoke.VerifyDungeonLights(root.transform,realm);var layout=new RealmDungeonLayout(realm);
                    Physics.SyncTransforms();
                    for(int z=0;z<RealmDungeonLayout.Rows;z++)for(int x=0;x<RealmDungeonLayout.Columns;x++){
                        var cell=new Vector2Int(x,z);
                        foreach(var step in new[]{Vector2Int.right,Vector2Int.up}){
                            var next=cell+step;if(next.x>=RealmDungeonLayout.Columns||next.y>=RealmDungeonLayout.Rows)continue;
                            Vector3 from=root.transform.position+RealmDungeonLayout.Center(cell)+Vector3.up*.90f;
                            Vector3 to=root.transform.position+RealmDungeonLayout.Center(next)+Vector3.up*.90f;
                            bool blocked=Physics.Linecast(from,to,~0,QueryTriggerInteraction.Ignore);
                            if(blocked==layout.IsOpen(cell,next))throw new InvalidOperationException("Dungeon geometry differs from route graph: "+realm+" "+cell+" → "+next);
                        }
                    }
                    var near=root.transform.position+new Vector3(0,.9f,22);var far=root.transform.position+new Vector3(0,.9f,26);
                    if(!Physics.Linecast(near,far,~0,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Closed boss gate is passable.");
                    if(realm==Kingdom.Water&&!Physics.Linecast(near+Vector3.up*3.9f,far+Vector3.up*3.9f,~0,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Swimming bypasses closed gate.");
                    gate.SetActive(false);Physics.SyncTransforms();
                    if(Physics.Linecast(near,far,~0,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Opened boss gate still blocks path.");
                }finally{UnityEngine.Object.DestroyImmediate(root);}
            }
            Debug.Log("Native dungeon geometry smoke: 134 adjacent-room collision checks, earth/water gate and swimming bypass.");
        }

        static void VerifyCameraCutaway(){
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="CI occluding wall";
            var boundary=new GameObject("Province frontier");boundary.transform.position=new Vector3(15000,0,15000);
            var col=wall.GetComponent<Collider>();var render=wall.GetComponent<Renderer>();
            wall.transform.position=boundary.transform.position+Vector3.right*10;wall.transform.localScale=new Vector3(.5f,3,7);
            var edge=boundary.AddComponent<BoxCollider>();edge.size=new Vector3(.7f,30,50);render.sharedMaterial=p.wall;
            var view=new RealmTacticalOcclusion();
            try{
                Physics.SyncTransforms();
                var original=render.sharedMaterial;var originalColor=original.GetColor("_BaseColor");
                view.Begin();if(!view.Handle(col)||!view.Handle(edge))throw new InvalidOperationException("Camera wall/boundary classification failed.");
                view.End(.2f);
                if(view.Count!=1||!col.enabled||render.sharedMaterial==original||render.sharedMaterial.GetColor("_BaseColor").a>.20f||
                    original.GetColor("_BaseColor")!=originalColor)throw new InvalidOperationException("Camera cutaway mutated collision/real material.");
                var copy=render.sharedMaterial;var stable=copy.GetColor("_BaseColor");
                for(int frame=0;frame<60;frame++){
                    // RealmDetailDensity's quality changes only Renderer.enabled.
                    if(frame==15)render.enabled=false;if(frame==45)render.enabled=true;
                    view.Begin();if(!view.Handle(col))throw new InvalidOperationException("Steady camera wall lost.");
                    view.End(1f/60);
                    if(render.sharedMaterial!=copy||copy.GetColor("_BaseColor")!=stable||original.GetColor("_BaseColor")!=originalColor||!col.enabled)
                        throw new InvalidOperationException("Steady cutaway color or material changed.");
                }
                view.Begin();view.End(.07f);
                var recovering=copy.GetColor("_BaseColor");
                if(Mathf.Abs(recovering.a-originalColor.a*.51f)>.0001f)throw new InvalidOperationException("Cutaway recovery alpha changed.");
                view.Begin();if(!view.Handle(col))throw new InvalidOperationException("Camera re-entry failed.");
                view.End(.04f);
                if(render.sharedMaterial!=copy||Mathf.Abs(copy.GetColor("_BaseColor").a-stable.a)>.0001f)
                    throw new InvalidOperationException("Camera re-entry did not reverse the fade.");
                view.Begin();view.End(.3f);
                if(view.Count!=0||render.sharedMaterial!=original||render.forceRenderingOff||!col.enabled)throw new InvalidOperationException("Camera failed to restore wall on exit.");
                view.Begin();view.Handle(col);view.End(.1f);view.Reset();
                if(render.sharedMaterial!=original||view.Count!=0)throw new InvalidOperationException("Camera reset left temporary materials.");
            }finally{view.Reset();UnityEngine.Object.DestroyImmediate(wall);UnityEngine.Object.DestroyImmediate(boundary);}
            Debug.Log("Native tactical camera smoke: wall translucency, invisible-boundary exclusion, collider preserved and original material restored.");
        }

        static void VerifyViewSafetyAndWildlife(){
            if(RealmForgeArt.ViewSafe(new Bounds(Vector3.zero,Vector3.one*8),73,2,.055f)||
                RealmForgeArt.ViewSafe(new Bounds(new Vector3(0,0,.2f),new Vector3(2,2,.3f)),73,2,.055f)||
                !RealmForgeArt.ViewSafe(new Bounds(new Vector3(.48f,-.5f,.94f),new Vector3(.18f,.7f,.13f)),73,2,.055f))
                throw new InvalidOperationException("First-person overlay geometry guard failed.");
            var cliff=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{
                cliff.transform.position=new Vector3(25,0,0);cliff.transform.localScale=new Vector3(22,10,14);
                RealmEnvironmentArt.KeepCliffOutside(cliff,0,19,1);
                if(cliff.GetComponent<Renderer>().bounds.min.x<20.59f)throw new InvalidOperationException("Background rock intrudes on district.");
            }finally{UnityEngine.Object.DestroyImmediate(cliff);}
            foreach(RealmLocalWildlife.Habitat h in System.Enum.GetValues(typeof(RealmLocalWildlife.Habitat)))
            for(int q=0;q<3;q++)foreach(bool night in new[]{true,false}){
                int max=RealmLocalWildlife.Budget(h,q,night);if(max<0||max>RealmLocalWildlife.PoolSize)throw new InvalidOperationException("Wildlife exceeds mobile pool budget.");
                for(int i=0;i<max;i++)if((night||h==RealmLocalWildlife.Habitat.Cavern)&&RealmLocalWildlife.Kind(h,night,i)==RealmLocalWildlife.Species.Rabbit)throw new InvalidOperationException("Wildlife habitat mismatch.");
            }
            foreach(RealmLocalWildlife.Species type in System.Enum.GetValues(typeof(RealmLocalWildlife.Species))){
                if(RealmLocalWildlife.Crushable(type,true,.04f,.12f,.10f,1f/60)!=(type==RealmLocalWildlife.Species.Roach)||RealmLocalWildlife.Crushable(type,false,.04f,.12f,.10f,1f/60))throw new InvalidOperationException("Ground insect-only interaction failed.");
            }
            foreach(int fps in new[]{30,60,90,120,240}){
                float elapsed=1f/fps;
                if(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,elapsed,.12f,.1f,elapsed)
                    ||RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.5f*elapsed,.12f,.1f,elapsed))
                    throw new InvalidOperationException("Ground insect footfall depends on display refresh rate.");
            }
            if(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.08f,.12f,.1f,.2f)
                ||RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.1f,.2f)
                ||RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.1f,0)
                ||RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,5f,.12f,.1f,1f/60))
                throw new InvalidOperationException("Ground insect footfall ignored movement timestep or relocation.");
            // Unity's actual vectors/quaternions must preserve the same
            // threat geometry used by the source-linked host Tick probe.
            foreach(float yaw in new[]{0f,47f,180f,271f}){
                var away=Quaternion.Euler(0,yaw,0)*Vector3.forward;var from=away*2;
                for(int attempt=0;attempt<5;attempt++){
                    var to=from+Quaternion.Euler(0,yaw+RealmLocalWildlife.FleeOffset(attempt),0)*Vector3.forward*.25f;
                    if(!RealmLocalWildlife.SafeEscapeStep(from,to,Vector3.zero))throw new InvalidOperationException("Wildlife fallback heads toward threat.");
                }
                if(RealmLocalWildlife.SafeEscapeStep(from,from-away*.25f,Vector3.zero)||RealmLocalWildlife.SafeEscapeStep(from,from+Vector3.up*.25f,Vector3.zero))
                    throw new InvalidOperationException("Wildlife accepts inward or vertical-only escape.");
            }
            Debug.Log("Native view safety and wildlife smoke: oversized mesh guard, district bounds, mobile pool, habitat/footfall and escape direction policy.");
        }

        static void BuildPlayer(bool closedQa=false)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            Directory.SetCurrentDirectory(projectRoot);
            DemoProjectBuilder.GenerateDemo();
            VerifyChatAppearanceAndOnlineBadge();
            VerifyRuntimePrimitiveReferences();
            VerifyEnvironmentAssets();
            VerifyArchitectureAssets();
            RealmRussianArchitectureSmoke.Verify();
            RealmEarthCapitalSmoke.Verify();
            VerifyLandmarkAssets();
            VerifyPortraitAssets();
            VerifyPortraitNeckAlignment();
            RealmLivingMotionSmoke.Verify();
            RealmAuthoredHumanImporter.Configure();
            RealmAuthoredHumanSmoke.Verify();
            RealmCapturedResidentSmoke.Verify();
            RealmEarthNpcRosterSmoke.Verify();
            RealmSkyNpcRosterSmoke.Verify();
            VerifySaveAndCreation();
            VerifyStaminaCapacity();
            VerifyMobileWorldAndTalents();
            RealmInventorySmoke.Verify();
            RealmProfileSmoke.Verify();
            RealmMenuSmoke.Verify();
            RealmHuntBoardSmoke.Verify();
            RealmCombatSmoke.Verify();
            RealmLandscapeSmoke.Verify();
            RealmCrossroadsVisualSmoke.Run();
            RealmAtlasSmoke.Verify();
            RealmStatueSmoke.Verify();
            VerifySeamlessProvince();
            RealmDungeonLayout.VerifyGeneration();
            VerifyNativeDungeonWalls();
            VerifyCameraCutaway();
            RealmCameraCollisionSmoke.Verify();
            VerifyViewSafetyAndWildlife();
            VerifyGuardianArt();
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.Android && target != BuildTarget.WebGL)
                throw new InvalidOperationException("CI demo only supports Android or WebGL.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new InvalidOperationException("Unity build support not installed: " + target);

            string output;
            BuildOptions options = BuildOptions.None;
            if(!closedQa)PlayerSettings.bundleVersion = "0.59.5";
            if (target == BuildTarget.Android)
            {
                // Unique demo app ID: installing this must not overwrite
                // the user's original Godot game. Debug signature for sideload only.
                if(closedQa)RealmSkyClosedQaBuild.Prepare(projectRoot);
                else PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sealofdepths.unitydemo");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                if(!closedQa)PlayerSettings.Android.bundleVersionCode = 64;
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait=false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
                PlayerSettings.allowedAutorotateToLandscapeLeft=true;
                PlayerSettings.allowedAutorotateToLandscapeRight=true;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                PlayerSettings.Android.splitApplicationBinary = false;
                output = closedQa?Path.Combine(projectRoot,"Builds","ClosedTester","SealOfDepths-Unity-0.59.6-closed-tester.apk"):Path.Combine(projectRoot, "Builds", "SealOfDepths-Unity-demo.apk");
                options = closedQa?BuildOptions.Development:BuildOptions.None; // development only in distinct real-email closed tester app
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
            if(closedQa)output=RealmSkyClosedQaBuild.ExactOutput(projectRoot,output);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { DemoProjectBuilder.ScenePath },
                locationPathName = output,
                target = target,
                options = options,
                extraScriptingDefines=closedQa?RealmSkyClosedQaBuild.PlayerDefines:Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Player build failed: " + report.summary.result);
            // An independent success signal for CI; never written if BuildPlayer failed.
            // Generated in the same fresh checkout as the actual player.
            if(closedQa)RealmSkyClosedQaBuild.Complete(projectRoot,output,report);
            else File.WriteAllText(Path.Combine(projectRoot, "Builds", ".unity-" + target + ".success"), target.ToString());
            Debug.Log("Unity demo player successfully built: " + output + " (" + report.summary.totalSize + " bytes)");
        }
    }
}
