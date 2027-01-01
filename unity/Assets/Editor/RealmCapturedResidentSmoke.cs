using System;using System.Linq;using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmCapturedResidentSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Captured resident native actor smoke: "+what);}
        static void VerifyNativeMaterials(RealmVisualAvatar a,int expectedBlend)
        {
            foreach(var skin in a.AuthoredRenderers){
                int cut=0,blend=0;foreach(var m in skin.sharedMaterials){
                    Check(m&&m.shader.name.Contains("Universal Render Pipeline/Lit"),"real native URP material");
                    if(m.GetFloat("_AlphaClip")>.5f){cut++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_ALPHATEST_ON"),"actual hair/eye alpha cutout");}
                    else if(m.GetFloat("_Surface")>.5f){blend++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),"actual fine hair/lash opacity");}
                    else Check(m.GetFloat("_Cull")==2,"native opaque backface culling, no double-sided workaround");
                }
                Check(cut==2&&blend==expectedBlend,"exact alpha material counts on each LOD");
            }
        }
        public static void Verify()
        {
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(palette,"existing palette");
            string motion=RealmCapturedResidentMotionSmoke.Verify(palette);
            var root=new GameObject("Native captured resident route fixture");root.SetActive(false);
            try{
                var game=root.AddComponent<DemoBootstrap>();var economy=new RealmEconomy();typeof(DemoBootstrap).GetProperty("Economy").SetValue(game,economy);
                var capital=Geometry.Group("Златовенец",root.transform,Vector3.zero);var npc=economy.GetNpc("gurt");Check(npc!=null&&npc.Profession==RealmProfession.Smith&&npc.Location==Kingdom.Earth,"same existing Gurt economy entry");
                RealmMarketActor.Build(game,palette,capital.transform,Kingdom.Earth,npc,new Vector3(4.3f,0,-14));
                var smith=capital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();Check(smith.AuthoredVariant==RealmAuthoredHuman.Variant.Smith&&smith.UsesCapturedWalk,"actual market Build selects new smith");
                Check(capital.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="gurt")==2,"shop and absence notice retain identity");
                Check(capital.GetComponentsInChildren<RealmTownActor>(true).Length==1&&capital.GetComponentsInChildren<CapsuleCollider>(true).Any(c=>Mathf.Abs(c.radius-.30f)<1e-5f&&Mathf.Abs(c.height-1.8f)<1e-5f),"unchanged actor controller and capsule");
                Check(smith.HammerGripSocket&&smith.HammerGripSocket.parent==smith.RightHand&&smith.HammerGripSocket.Find("Imperial equipment · hammer"),"existing native hammer now mounted in actual grasp");VerifyNativeMaterials(smith,3);
                var steppe=Geometry.Group("Пепельная степь",root.transform,Vector3.zero);RealmTownActor.AddRoadWorkers(steppe.transform,game,palette,Kingdom.Earth);
                var guards=steppe.GetComponentsInChildren<RealmVisualAvatar>(true);Check(guards.Length==2&&guards.Count(x=>x.AuthoredVariant==RealmAuthoredHuman.Variant.Guard&&x.UsesCapturedWalk)==1&&guards.Count(x=>!x.UsesAuthoredHuman)==1,"actual first Earth patrol only; courier unchanged");
                VerifyNativeMaterials(guards.Single(x=>x.AuthoredVariant==RealmAuthoredHuman.Variant.Guard),2);
                Check(steppe.GetComponentsInChildren<RealmTownActor>(true).Length==2&&steppe.GetComponentsInChildren<CapsuleCollider>(true).Length==2,"both existing road actor identities and capsules");
                foreach(var realm in new[]{Kingdom.Sky,Kingdom.Water,Kingdom.Underground})Check(RealmAuthoredHuman.RoadPilot(realm,0)==RealmAuthoredHuman.Variant.Legacy,"other kingdoms unchanged");
                var woodMaster=economy.GetNpc("ivor");Check(woodMaster!=null&&woodMaster.Profession==RealmProfession.Smith&&woodMaster.Specialty=="wood"&&woodMaster.Location==Kingdom.Earth,"existing Ivor trade identity");
                var home=RealmEarthCapitalLayout.MerchantHome("ivor",new RealmEarthCapitalLayout.Point(0,0));var lot=RealmEarthCapitalLayout.Get("Л3");
                Check(home.X==24&&home.Z==-64&&lot.Contains(home.X,home.Z)&&!RealmEarthCapitalLayout.OnRoad(home.X,home.Z),"existing approved Ivor market slot");
                var workshop=Geometry.Group("Ivor test capital",root.transform,Vector3.zero);
                RealmMarketActor.Build(game,palette,workshop.transform,Kingdom.Earth,woodMaster,new Vector3(home.X,0,home.Z));
                var woodActor=workshop.GetComponentsInChildren<RealmVisualAvatar>(true).Single();
                Check(woodActor.UsesCapturedWalk&&woodActor.AuthoredVariant==RealmAuthoredHuman.Variant.Ivor&&!woodActor.HammerGripSocket&&!woodActor.EnableSmithHammerGrip(),"existing Ivor gets unique authored body and no held hammer");
                Check(workshop.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="ivor")==2&&workshop.GetComponentsInChildren<RealmTownActor>(true).Length==1,"one actor and original shop / absence identity");
                var holder=workshop.transform.Find("Market actor ivor");Check(holder&&Vector3.Distance(holder.localPosition,new Vector3(home.X,0,home.Z))<.00001f,"unchanged actor slot");
                var station=holder.Find("Stationary workplace");Check(station&&station.Find("Ivor woodworking bench")&&station.Find("Ivor wooden blank")&&!station.Find("Imperial equipment · anvil")&&!woodActor.RightHand.Find("Imperial equipment · hammer"),"no inappropriate forge prop");
                Check(woodActor.gameObject.GetComponentsInChildren<LODGroup>().Length==1,"real Ivor LOD attachment");VerifyNativeMaterials(woodActor,3);
                var townActor=workshop.GetComponentsInChildren<RealmTownActor>(true).Single();
                var work=typeof(RealmTownActor).GetMethod("WorkGesture",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                Check(work!=null&&(RealmMotion.Activity)work.Invoke(townActor,null)==RealmMotion.Activity.Inspect,"actual wood specialist gesture does not mimic hammer forge");
                Check(RealmAuthoredHuman.MarketPilot("ivor")==RealmAuthoredHuman.Variant.Ivor&&RealmAuthoredHuman.MarketPilot("gurt")==RealmAuthoredHuman.Variant.Smith,"distinct existing artisans");
                // Exact existing carpenter economy entry, route and stall.
                var carpenter=economy.GetNpc("yaromir");Check(carpenter!=null&&carpenter.Profession==RealmProfession.Carpenter&&carpenter.Specialty=="wood"&&carpenter.Location==Kingdom.Earth,"original carpenter economy id");
                var carpHome=RealmEarthCapitalLayout.MerchantHome("yaromir",new RealmEarthCapitalLayout.Point(0,0));var carpLot=RealmEarthCapitalLayout.Get("Л4");
                Check(carpHome.X==36&&carpHome.Z==-64&&carpLot.Contains(carpHome.X,carpHome.Z),"existing approved L4 carpenter site");
                var carpCapital=Geometry.Group("Yaromir fixture",root.transform,Vector3.zero);
                RealmMarketActor.Build(game,palette,carpCapital.transform,Kingdom.Earth,carpenter,new Vector3(carpHome.X,0,carpHome.Z));
                var carpActor=carpCapital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();
                Check(carpActor.AuthoredVariant==RealmAuthoredHuman.Variant.Yaromir&&carpActor.UsesCapturedWalk&&!carpActor.HammerGripSocket&&!carpActor.EnableSmithHammerGrip(),"unique carpenter and no held tool");
                VerifyNativeMaterials(carpActor,3);
                Check(carpCapital.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="yaromir")==2&&carpCapital.GetComponentsInChildren<RealmTownActor>(true).Length==1,"one actual carpenter with exact shop and absence identities");
                var carpHolder=carpCapital.transform.Find("Market actor yaromir");
                var carpStation=carpHolder.Find("Stationary workplace");Check(carpStation&&carpStation.Find("Yaromir carpenter bench top")&&carpStation.Find("Yaromir timber stock"),"individual practical market stall");
                var carpTown=carpCapital.GetComponentsInChildren<RealmTownActor>(true).Single();
                Check(work!=null&&(RealmMotion.Activity)work.Invoke(carpTown,null)==RealmMotion.Activity.Craft,"carpenter retains craft not forge gesture");
                var radiusField=typeof(RealmTownActor).GetField("radius",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                float carpRadius=(float)radiusField.GetValue(carpTown);Check(Mathf.Abs(carpRadius-2.4f)<1e-5f,"market artisan has a longer local foot route");
                // All minutes of real routine use a clear central corridor.
                // Keep 38cm capsule/collision envelope within L4 and away
                // from the stationary workspace, neighbors, road and water.
                var seen=new System.Collections.Generic.HashSet<float>();
                var workspaceSolids=carpStation.GetComponentsInChildren<BoxCollider>(true);Check(workspaceSolids.Length==10,"real solid bench and timber stock colliders");
                for(int minute=0;minute<1440;minute++){
                    var plan=RealmTownRoutine.At(minute,RealmTownRoutine.StableId("yaromir"),true);float x=carpHome.X,z=carpHome.Z+plan.Forward*carpRadius;
                    seen.Add(z);Check(carpLot.Contains(x-.38f,z-.38f)&&carpLot.Contains(x+.38f,z+.38f)&&!RealmEarthCapitalLayout.OnRoad(x,z),"actual calendar route stays within approved parcel");
                    foreach(var solid in workspaceSolids){
                        var center=solid.transform.TransformPoint(solid.center);var size=solid.transform.lossyScale;var extent=Vector3.Scale(solid.size,size)*.5f;
                        if(center.y+extent.y<=.1f||center.y-extent.y>=1.8f)continue;
                        float dx=Mathf.Max(0,Mathf.Abs(x-center.x)-extent.x);
                        float dz=Mathf.Max(0,Mathf.Abs(z-center.z)-extent.z);
                        Check(dx*dx+dz*dz>.38f*.38f,"hourly carpenter target clears workstation collider");
                    }
                }
                Check(seen.Count>=5,"varied work, delivery, social, inspect and rest stops");
                // Exact existing leatherworker economy entry, route and stall.
                var tanner=economy.GetNpc("ruta");Check(tanner!=null&&tanner.Profession==RealmProfession.Leatherworker&&tanner.Specialty=="hide"&&tanner.Location==Kingdom.Earth,"original leatherworker economy id");
                var tanHome=RealmEarthCapitalLayout.MerchantHome("ruta",new RealmEarthCapitalLayout.Point(0,0));var tanLot=RealmEarthCapitalLayout.Get("Л1");
                Check(tanHome.X==0&&tanHome.Z==-64&&tanLot.Contains(tanHome.X,tanHome.Z),"existing approved L1 leatherworker site");
                var tanCapital=Geometry.Group("Ruta fixture",root.transform,Vector3.zero);
                RealmMarketActor.Build(game,palette,tanCapital.transform,Kingdom.Earth,tanner,new Vector3(tanHome.X,0,tanHome.Z));
                var tanActor=tanCapital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();
                Check(tanActor.AuthoredVariant==RealmAuthoredHuman.Variant.Ruta&&tanActor.UsesCapturedWalk&&RealmAuthoredHuman.FemaleVariant(tanActor.AuthoredVariant)&&!tanActor.HammerGripSocket&&!tanActor.EnableSmithHammerGrip(),"unique female leatherworker and no held tool");
                VerifyNativeMaterials(tanActor,2);
                Check(tanCapital.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="ruta")==2&&tanCapital.GetComponentsInChildren<RealmTownActor>(true).Length==1,"one actual leatherworker with exact shop and absence identities");
                var tanStation=tanCapital.transform.Find("Market actor ruta").Find("Stationary workplace");Check(tanStation&&tanStation.Find("Ruta leatherworker bench top")&&tanStation.Find("Ruta leather stock"),"individual practical market stall");
                var tanTown=tanCapital.GetComponentsInChildren<RealmTownActor>(true).Single();
                Check(work!=null&&(RealmMotion.Activity)work.Invoke(tanTown,null)==RealmMotion.Activity.Craft,"leatherworker retains craft not forge gesture");
                float tanRadius=(float)radiusField.GetValue(tanTown);Check(Mathf.Abs(tanRadius-2f)<1e-5f,"bounded local leatherwork movement");
                var tanStops=new System.Collections.Generic.HashSet<float>();
                var tanSolids=tanStation.GetComponentsInChildren<BoxCollider>(true);Check(tanSolids.Length==9,"solid bench and leather stock collider count");
                for(int minute=0;minute<1440;minute++){
                    var plan=RealmTownRoutine.At(minute,RealmTownRoutine.StableId("ruta"),true);float x=tanHome.X,z=tanHome.Z+plan.Forward*tanRadius;
                    tanStops.Add(z);Check(tanLot.Contains(x-.38f,z-.38f)&&tanLot.Contains(x+.38f,z+.38f)&&!RealmEarthCapitalLayout.OnRoad(x,z),"actual calendar route stays within approved parcel");
                    foreach(var solid in tanSolids){
                        var center=solid.transform.TransformPoint(solid.center);var size=solid.transform.lossyScale;var extent=Vector3.Scale(solid.size,size)*.5f;
                        if(center.y+extent.y<=.1f||center.y-extent.y>=1.8f)continue;
                        float dx=Mathf.Max(0,Mathf.Abs(x-center.x)-extent.x);
                        float dz=Mathf.Max(0,Mathf.Abs(z-center.z)-extent.z);
                        Check(dx*dx+dz*dz>.38f*.38f,"hourly leatherworker target clears workspace collider");
                    }
                }
                Check(tanStops.Count>=5,"varied work, delivery, social, inspect and rest stops");
                // Exact existing baker entry, unique body and authentic workday.
                var baker=economy.GetNpc("marta");Check(baker!=null&&baker.Profession==RealmProfession.Baker&&baker.Specialty=="grain"&&baker.Location==Kingdom.Earth,"original baker economy id");
                var bakerHome=RealmEarthCapitalLayout.MerchantHome("marta",new RealmEarthCapitalLayout.Point(0,0));var bakerLot=RealmEarthCapitalLayout.Get("Л5");
                Check(bakerHome.X==6&&bakerHome.Z==-82&&bakerLot.Contains(bakerHome.X,bakerHome.Z),"existing approved L5 baker site");
                var bakerCapital=Geometry.Group("Marta fixture",root.transform,Vector3.zero);
                RealmMarketActor.Build(game,palette,bakerCapital.transform,Kingdom.Earth,baker,new Vector3(bakerHome.X,0,bakerHome.Z));
                var bakerActor=bakerCapital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();
                Check(bakerActor.AuthoredVariant==RealmAuthoredHuman.Variant.Marta&&bakerActor.UsesCapturedWalk&&RealmAuthoredHuman.FemaleVariant(bakerActor.AuthoredVariant)&&!bakerActor.HammerGripSocket&&!bakerActor.EnableSmithHammerGrip(),"unique female baker and no held tool");
                VerifyNativeMaterials(bakerActor,2);
                Check(bakerCapital.GetComponentsInChildren<DemoInteractable>(true).Count(x=>x.npcId=="marta")==2&&bakerCapital.GetComponentsInChildren<RealmTownActor>(true).Length==1,"one actual baker with original shop and absence ids");
                var bakerStation=bakerCapital.transform.Find("Market actor marta").Find("Stationary workplace");
                Check(bakerStation&&bakerStation.Find("Marta bakery bench top")&&bakerStation.Find("Marta bakery basket")&&bakerStation.Find("Marta fresh loaf"),"individual bakery work station");
                var bakerTown=bakerCapital.GetComponentsInChildren<RealmTownActor>(true).Single();
                Check(work!=null&&(RealmMotion.Activity)work.Invoke(bakerTown,null)==RealmMotion.Activity.Craft,"baker retains craft gesture");
                var bakerSchedule=typeof(RealmTownActor).GetField("bakerSchedule",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                Check((bool)bakerSchedule.GetValue(bakerTown),"actual local actor uses early baker routine");
                float bakerRadius=(float)radiusField.GetValue(bakerTown);Check(Mathf.Abs(bakerRadius-1.8f)<1e-5f,"bounded bakery movement");
                var bakerStops=new System.Collections.Generic.HashSet<float>();
                var bakerSolids=bakerStation.GetComponentsInChildren<BoxCollider>(true);Check(bakerSolids.Length==9,"solid bench and stock collider count");
                int dawnWork=0,dawnRest=0,eveningWork=0;
                for(int minute=0;minute<1440;minute++){
                    var plan=RealmTownRoutine.AtBaker(minute,RealmTownRoutine.StableId("marta"));float x=bakerHome.X,z=bakerHome.Z+plan.Forward*bakerRadius;
                    if(minute>=240&&minute<600){if(plan.Activity==TownActivity.Work)dawnWork++;if(plan.Activity==TownActivity.Rest)dawnRest++;}
                    if(minute>=1260&&plan.Activity==TownActivity.Work)eveningWork++;
                    bakerStops.Add(z);Check(bakerLot.Contains(x-.38f,z-.38f)&&bakerLot.Contains(x+.38f,z+.38f)&&!RealmEarthCapitalLayout.OnRoad(x,z),"actual calendar route stays within approved parcel");
                    foreach(var solid in bakerSolids){
                        var center=solid.transform.TransformPoint(solid.center);var size=solid.transform.lossyScale;var extent=Vector3.Scale(solid.size,size)*.5f;
                        if(center.y+extent.y<=.1f||center.y-extent.y>=1.8f)continue;
                        float dx=Mathf.Max(0,Mathf.Abs(x-center.x)-extent.x);
                        float dz=Mathf.Max(0,Mathf.Abs(z-center.z)-extent.z);
                        Check(dx*dx+dz*dz>.38f*.38f,"hourly baker target clears workspace collider");
                    }
                }
                Check(bakerStops.Count>=6&&dawnWork>150&&dawnRest==0&&eveningWork==0,"distinct early baking, delivery, social, inspect and rest workday");
                // The independent named civilian lives at the approved L2
                // reservation, not the existing economy merchant station.
                var fishCapital=Geometry.Group("Fish row fixture",root.transform,Vector3.zero);
                Geometry.Group(RealmEarthCapitalArt.PlanRoot,fishCapital.transform,Vector3.zero);
                int roster=economy.Npcs.Count;
                RealmEarthFishmonger.Build(game,palette,fishCapital.transform);
                RealmEarthFishmonger.Build(game,palette,fishCapital.transform);
                var fish=fishCapital.GetComponentsInChildren<RealmVisualAvatar>(true).Single();
                Check(fish.AuthoredVariant==RealmAuthoredHuman.Variant.Fisherwoman&&fish.UsesCapturedWalk,"named fishmonger real R16 asset and female gait");
                VerifyNativeMaterials(fish,2);
                var citizen=fishCapital.GetComponentsInChildren<DemoInteractable>(true).Single();
                Check(citizen.npcId==RealmEarthFishmonger.Id&&citizen.action==DemoInteraction.CitizenTalk&&citizen.caption.Contains(RealmEarthFishmonger.Name),"single idempotent named fish row civilian interaction");
                var q=RealmEarthCapitalLayout.Get("Л2");var site=RealmEarthFishmonger.Home;var relative=fishCapital.transform.InverseTransformPoint(citizen.transform.position);
                Check(q.Contains(site.X,site.Z)&&!RealmEarthCapitalLayout.OnRoad(site.X,site.Z)&&Mathf.Abs(relative.x-site.X)<.001f&&Mathf.Abs(relative.z-site.Z)<.001f,"fishmonger exact approved L2 not on road");
                Check(economy.Npcs.Count==roster&&economy.GetNpc(RealmEarthFishmonger.Id)==null&&!fishCapital.GetComponentsInChildren<DemoInteractable>(true).Any(x=>x.action==DemoInteraction.Craftsman),"no phantom trading or economy save identity");
                Check(fishCapital.GetComponentsInChildren<RealmTownActor>(true).Length==1&&citizen.GetComponent<CapsuleCollider>()&&RealmDialogueHud.Handles(DemoInteraction.CitizenTalk),"local animated resident, capsule and dialogue");
                RealmDialogueHud.Describe(new DemoProgress(),new RealmCampaign(),new TownErrands(),DemoArea.EarthCapital,citizen,out string speaker,out string words,out string reply);
                Check(speaker==RealmEarthFishmonger.Name&&words==RealmEarthFishmonger.Greeting,"local honest civilian conversation");
                var booth=fishCapital.transform.Find(RealmEarthFishmonger.StallRoot);
                var display=booth.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Market fish display (decoration)").ToArray();
                Check(display.Length==6&&display.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0&&t.GetComponentsInChildren<MeshFilter>(true).Count(m=>m.sharedMesh&&m.sharedMesh.vertexCount>0)>=4),"six real noninteractive fish meshes");
                var residentsCapital=Geometry.Group("Two new civilian residences",root.transform,Vector3.zero);
                RealmEarthNewResidents.Build(game,palette,residentsCapital.transform);
                Check(!residentsCapital.GetComponentsInChildren<RealmTownActor>(true).Any(),"no detached civilian when intended building absent");
                Check(RealmEarthNewCivicsArt.TryBuildPackhouse(residentsCapital.transform,palette,out _)&&RealmEarthNewCivicsArt.TryBuildStable(residentsCapital.transform,palette,out _)&&RealmEarthNewCivicsArt.TryBuildPharmacy(residentsCapital.transform,palette,out _)&&RealmEarthNewCivicsArt.TryBuildBath(residentsCapital.transform,palette,out _),"actual four native buildings for resident fixture");
                RealmEarthNewResidents.Build(game,palette,residentsCapital.transform);
                RealmEarthNewResidents.Build(game,palette,residentsCapital.transform);
                var people=residentsCapital.GetComponentsInChildren<RealmTownActor>(true);
                Check(people.Length==4&&economy.Npcs.Count==roster,"four unique civilian actors and unchanged economy roster");
                foreach(var (id,variant,residentHome,name,greeting) in new[]{
                    (RealmEarthNewResidents.PortId,RealmAuthoredHuman.Variant.PortWorker,RealmEarthNewResidents.PortHome,RealmEarthNewResidents.PortName,RealmEarthNewResidents.PortGreeting),
                    (RealmEarthNewResidents.StableId,RealmAuthoredHuman.Variant.Stablekeeper,RealmEarthNewResidents.StableHome,RealmEarthNewResidents.StableName,RealmEarthNewResidents.StableGreeting),
                    (RealmEarthNewResidents.PharmacyId,RealmAuthoredHuman.Variant.Pharmacist,RealmEarthNewResidents.PharmacyHome,RealmEarthNewResidents.PharmacyName,RealmEarthNewResidents.PharmacyGreeting),
                    (RealmEarthNewResidents.BathId,RealmAuthoredHuman.Variant.Bathkeeper,RealmEarthNewResidents.BathHome,RealmEarthNewResidents.BathName,RealmEarthNewResidents.BathGreeting)})
                {
                    var person=residentsCapital.transform.Find(id);Check(person&&Vector3.Distance(person.localPosition,residentHome)<.001f&&person.GetComponent<CapsuleCollider>(),"named native citizen exact clear home and capsule");
                    var a=person.GetComponentInChildren<RealmVisualAvatar>(true);Check(a&&a.AuthoredVariant==variant&&a.UsesCapturedWalk&&a.AuthoredRenderers.Length==3,"distinct new actual native geometry and captured movement");
                    VerifyNativeMaterials(a,2);
                    var talk=person.GetComponent<DemoInteractable>();Check(talk&&talk.action==DemoInteraction.CitizenTalk&&talk.npcId==id&&economy.GetNpc(id)==null,"no phantom economy action");
                    RealmDialogueHud.Describe(new DemoProgress(),new RealmCampaign(),new TownErrands(),DemoArea.EarthCapital,talk,out string who,out string what,out string _);
                    Check(who==name&&what==greeting,"distinct truthful dialogue");
                    foreach(float dx in new[]{-1.10f,0f,1.10f})foreach(float dz in new[]{-1.10f,0f,1.10f}){
                        var at=residentHome+new Vector3(dx,0,dz);Check(!RealmEarthCapitalLayout.OnRoad(at.x,at.z),"resident short walk avoids road");
                        foreach(var box in residentsCapital.GetComponentsInChildren<BoxCollider>(true)){
                            if(box.isTrigger||box.transform.IsChildOf(person))continue;
                            var pos=box.transform.InverseTransformPoint(residentsCapital.transform.TransformPoint(at+Vector3.up*.90f))-box.center;var half=box.size*.5f;
                            Check(Mathf.Abs(pos.x)>half.x+.37f||Mathf.Abs(pos.z)>half.z+.37f||Mathf.Abs(pos.y)>half.y+.40f,"resident routine clears actual building collider");
                        }
                    }
                }



            }finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native captured residents: "+motion+"; actual market and Earth patrol creation gates passed.");
        }
    }
}
