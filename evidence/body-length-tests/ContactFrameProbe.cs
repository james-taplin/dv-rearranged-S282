using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using DV.Customization;
using DV.Customization.Gadgets;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static partial class BodyRecipeProbe
{
    // L-015, 3.0.4 report, first resizing case (ID11), 14 November 2026.
    // Native collider groups are parented to the separate interior. Its pose
    // differs slightly from the root even though the authored geometry is aligned.
    static readonly Vector3 ContactRootPosition=new Vector3(157.853668f,113.301888f,667.7283f);
    static readonly Vector3 ContactInteriorPosition=new Vector3(157.853683f,113.30072f,667.7284f);
    static readonly Quaternion ContactRootRotation=new Quaternion(9.77727759E-05f,-.08500714f,-.00181274163f,-.9963787f);
    static readonly Quaternion ContactInteriorRotation=new Quaternion(.000180265415f,-.085008204f,-.00181884086f,-.9963786f);

    static Vector3[] ContactState(TrainCar car)
    {
        var values=new List<Vector3>();
        foreach(var collider in car.interior.GetComponentsInChildren<Collider>(true))
        {
            values.Add(collider.transform.localPosition);
            if(collider is BoxCollider box){values.Add(box.center);values.Add(box.size);}
            else if(collider is MeshCollider mesh){values.Add(mesh.sharedMesh.bounds.center);values.Add(mesh.sharedMesh.bounds.size);}
            else if(collider is CapsuleCollider capsule){values.Add(capsule.center);values.Add(new Vector3(capsule.radius,capsule.height,capsule.direction));}
            else if(collider is SphereCollider sphere){values.Add(sphere.center);values.Add(Vector3.one*sphere.radius);}
        }
        return values.ToArray();
    }
    static void SameContactState(Vector3[] expected,Vector3[] actual,string label)
    {
        Check(expected.Length==actual.Length,label+" inventory");
        for(int i=0;i<expected.Length;i++)Check((expected[i]-actual[i]).magnitude<.001f,label+" field "+i);
    }
    static IEnumerator RunContactFrameCases(GameObject template)
    {
        var borrowed=RunBorrowedCabContactCases(template);
        while(borrowed.MoveNext())yield return borrowed.Current;
        var native=RunNativeGadgetLifecycle(template);
        while(native.MoveNext())yield return native.Current;
        var replica=RunNetworkBoilerReplica(template);while(replica.MoveNext())yield return replica.Current;
        var lifecycle=RunReviewContactCases(template);
        while(lifecycle.MoveNext())yield return lifecycle.Current;
        foreach(int id in new[]{11,34,39})
        {
            Vector3[] aligned=null;
            foreach(bool recordedPose in new[]{false,true})
            {
                var car=Rig(template);
                if(recordedPose)
                {
                    car.transform.SetPositionAndRotation(ContactRootPosition,ContactRootRotation);
                    car.interior.SetPositionAndRotation(ContactInteriorPosition,ContactInteriorRotation);
                }
                var before=ContactState(car);
                var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
                Mark("contact frame id="+id+" recordedPose="+recordedPose);
                var owner=Call("BodyLengthPhysical","Prepare",car,layout);
                Call(owner.GetType(),"Apply",owner);Call(owner.GetType(),"Assert",owner);
                var after=ContactState(car);
                Check(before.Where((v,i)=>(v-after[i]).magnitude>.001f).Any(),"Contact geometry actually changes: "+id);
                if(aligned==null)aligned=after;else SameContactState(aligned,after,"Body contact shape is independent of recorded native pose: "+id);
                Call(owner.GetType(),"Restore",owner);
                SameContactState(before,ContactState(car),"Contact restoration: "+id);
                ((IDisposable)owner).Dispose();
                if(recordedPose)
                {
                    var box=car.interior.GetComponentsInChildren<BoxCollider>(true).First(b=>b.name=="[fall safety]"&&b.transform.localScale.z>10f);
                    box.transform.localRotation=Quaternion.Euler(10f,0f,0f);
                    bool refused=false;
                    try{var rotated=Call("BodyLengthPhysical","Prepare",car,layout);((IDisposable)rotated).Dispose();}
                    catch(InvalidOperationException ex){refused=ex.Message.Contains("rotated body box");}
                    Check(refused,"Truly rotated collider is still refused: "+id);
                }
                UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
                yield return null;
            }
        }
    }
    static IEnumerator RunBorrowedCabContactCases(GameObject template)
    {
        var car=Rig(template);
        var walkable=car.interior.Find("[walkable]");
        var collider=walkable.Find("MeshCollider").GetComponent<MeshCollider>();
        var original=collider.sharedMesh;
        var body=car.interior.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;
        walkable.gameObject.SetActive(true);
        collider.gameObject.SetActive(true);
        collider.enabled=true;
        var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,
            new object[]{9,(float)Call("BodyPhysicsProfile","Delta",9)},null);
        float rearShift=(float)Get(layout,"RearShift");
        foreach(bool activeAtConversion in new[]{false,true})
        {
            walkable.gameObject.SetActive(true);
            var source=UnityEngine.Object.Instantiate(original);source.name=original.name;
            collider.sharedMesh=source;
            source.UploadMeshData(true);
            Physics.SyncTransforms();
            var stockRay=new Ray(new Vector3(.5f,1.8f,.2f),Vector3.down);
            Check(collider.Raycast(stockRay,out var stockDeck,.5f),"Stock walkable mesh supports the cab deck");
            walkable.gameObject.SetActive(activeAtConversion);
            var physical=Call("BodyLengthPhysical","Prepare",car,layout);
            Call(physical.GetType(),"Apply",physical);Call(physical.GetType(),"Assert",physical);
            var resized=collider.sharedMesh;
            walkable.gameObject.SetActive(true);
            Physics.SyncTransforms();yield return null;
            var convertedRay=new Ray(stockRay.origin+Vector3.forward*rearShift,Vector3.down);
            Check(collider.Raycast(convertedRay,out var convertedDeck,.5f),"Converted walkable mesh supports the shifted cab deck");
            Near(convertedDeck.point.y,stockDeck.point.y,"Cab deck height after 2-8-0 conversion");
            walkable.gameObject.SetActive(activeAtConversion);
            Mark("GPU-only walkable restore: active="+activeAtConversion+" options="+collider.cookingOptions);
            Call(physical.GetType(),"Restore",physical);((IDisposable)physical).Dispose();
            Check(collider.sharedMesh==source&&!source.isReadable,"Stock GPU-only walkable mesh is rebound");
            walkable.gameObject.SetActive(true);Physics.SyncTransforms();
            Check(collider.Raycast(stockRay,out var restoredDeck,.5f),"Stock deck is walkable again after restoration");
            Near(restoredDeck.point.y,stockDeck.point.y,"Restored cab deck height");
            yield return null;
            Check(resized==null,"Converted mesh released after rebinding GPU-only stock contact");
            collider.sharedMesh=original;
            UnityEngine.Object.Destroy(source);
        }
        var retiredStock=UnityEngine.Object.Instantiate(original);retiredStock.name=original.name;
        collider.sharedMesh=retiredStock;
        retiredStock.UploadMeshData(true);
        var recipe=Call("BodyLengthRecipe","Native",9);
        var restoration=Call("BodyLengthRestoration","RestoreEarly",car,recipe);
        var retiredConversion=collider.sharedMesh;
        UnityEngine.Object.Destroy(retiredStock);yield return null;
        Check(retiredStock==null&&collider.sharedMesh==retiredConversion,"Fixture retires the unbound stock walkable source");
        Call(restoration.GetType(),"RestoreStock",restoration);
        Check(collider.sharedMesh!=null&&collider.sharedMesh.name==original.name,"Stock walkable contact recovered after native source retirement");
        Physics.SyncTransforms();
        Check(collider.Raycast(new Ray(new Vector3(.5f,1.8f,.2f),Vector3.down),out _,.5f),"Recovered stock cab deck is walkable");
        yield return null;
        Check(retiredConversion==null,"Converted walkable mesh released after recovering stock");
        restoration=Call("BodyLengthRestoration","RestoreEarly",car,recipe);
        Call(restoration.GetType(),"RestoreStock",restoration);
        Check(collider.sharedMesh!=null&&collider.sharedMesh.name==original.name,"Recovered stock contact supports another full conversion and return");

        var items=car.interior.Find("[items]/MeshCollider").GetComponent<MeshCollider>();
        var originalItems=items.sharedMesh;
        var retiredItems=UnityEngine.Object.Instantiate(originalItems);retiredItems.name=originalItems.name;
        items.sharedMesh=retiredItems;
        retiredItems.UploadMeshData(true);
        var otherRecipe=Call("BodyLengthRecipe","Native",11);
        restoration=Call("BodyLengthRestoration","RestoreEarly",car,otherRecipe);
        var convertedItems=items.sharedMesh;
        Check(convertedItems!=retiredItems,"The second arrangement replaces the native item surface");
        UnityEngine.Object.Destroy(retiredItems);yield return null;
        Call(restoration.GetType(),"RestoreStock",restoration);
        Check(items.sharedMesh!=null&&items.sharedMesh.isReadable&&items.sharedMesh.name==originalItems.name,
            "The same fallback recovers the separate stock item collider");
        yield return null;
        Check(convertedItems==null,"Converted item mesh is released after stock recovery");
        restoration=Call("BodyLengthRestoration","RestoreEarly",car,otherRecipe);
        Call(restoration.GetType(),"RestoreStock",restoration);
        Check(items.sharedMesh!=null&&items.sharedMesh.name==originalItems.name,
            "A recovered item collider supports a repeat switch");
        UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
        yield return null;
    }
    static IEnumerator RunNativeGadgetLifecycle(GameObject template)
    {
        var car=Rig(template);
        var placement=car.gameObject.AddComponent<CustomizationPlacementMeshes>();placement.generateFromTrainInteriorCols=true;
        var patch=new Harmony("s282.native.gadget.lifecycle.fixture");
        var integration=core.GetType("RearrangedS282.BodyLengthNativePlacement");
        if(integration!=null)Call(integration,"Register",null,patch);
        var items=car.interior.Find("[items]");
        Mark("native inactive generation");
        placement.TryGenerateInteriorCols(car,items);yield return null;
        Check(items.Find("[drilling disablers]")==null,"Native inactive authored generation retires source drilling disablers");
        Check(!car.interior.Find("[GadgetMeshColliders]").GetComponentsInChildren<MeshCollider>(true).Any(c=>c.name=="[GadgetCollider][Gauge Glass]"),"Native inactive authored generation creates no gauge clone");
        Call("BodyLengthPhysical","Preflight",car);
        Mark("native inactive retirement preflight passed");
        UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);yield return null;
        car=Rig(template);placement=car.gameObject.AddComponent<CustomizationPlacementMeshes>();placement.generateFromTrainInteriorCols=true;
        items=car.interior.Find("[items]");foreach(var node in items.GetComponentsInChildren<Transform>(true))node.gameObject.SetActive(true);
        Mark("native active generation, source colliders="+items.GetComponentsInChildren<Collider>().Length);
        var gauge=items.Find("[drilling disablers]/Gauge Glass").GetComponent<MeshCollider>();var gaugeSource=gauge.sharedMesh;
        placement.TryGenerateInteriorCols(car,items);yield return null;
        Mark("native active generation complete");
        Check(items.Find("[drilling disablers]")==null,"Native generation removed its original drilling disablers");
        var holder=car.interior.Find("[GadgetMeshColliders]");
        var glass=holder.GetComponentsInChildren<MeshCollider>(true).Single(c=>c.name=="[GadgetCollider][Gauge Glass]");
        var stockGlass=glass.transform.localPosition;
        Check(glass.sharedMesh==gaugeSource&&!glass.gameObject.activeInHierarchy,"Native generated gauge contact retains source under inactive holder");
        Call("BodyLengthPhysical","Preflight",car);
        foreach(int id in new[]{10,11,12,13,36,39,10})
        {
            Mark("native generated contact conversion "+id);
            var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
            var physical=Call("BodyLengthPhysical","Prepare",car,layout);Call(physical.GetType(),"Apply",physical);Call(physical.GetType(),"Assert",physical);
            Near(glass.transform.localPosition.z,stockGlass.z+(float)Get(layout,"RearShift"),"Generated glass follows cab "+id);
            Check(glass.sharedMesh==gaugeSource,"Generated gauge glass uses the borrowed rigid mesh");
            Call(physical.GetType(),"Restore",physical);((IDisposable)physical).Dispose();yield return null;
            Check(glass.sharedMesh==gaugeSource&&glass.transform.localPosition==stockGlass,"Generated gauge contact survives stock restoration "+id);
        }
        var custom=car.gameObject.AddComponent<TrainCarCustomization>();
        Mark("native fitted gadget setup");
        patch.Patch(AccessTools.Method(typeof(VRManager),"IsVREnabled"),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        AccessTools.Method(typeof(Customization),"Awake").Invoke(custom,null);
        AccessTools.Property(typeof(TrainCarCustomization),"TrainCar").SetValue(custom,car,null);
        var list=(List<Customization.CustomizerBase>)AccessTools.Field(typeof(Customization),"customizerList").GetValue(custom);
        GadgetBase AddGadget(string name,Vector3 position)
        {
            var root=Child(car.interior,name);root.gameObject.SetActive(false);root.localPosition=position;
            var gadget=root.gameObject.AddComponent<GadgetBase>();
            AccessTools.Method(typeof(GadgetBase),"Awake").Invoke(gadget,null);
            AccessTools.Field(typeof(GadgetBase),"nestedInteractables").SetValue(gadget,Array.Empty<DV.CabControls.ControlImplBase>());
            custom.Add(gadget);return gadget;
        }
        var mountGadget=AddGadget("[fixture cab mount]",new Vector3(1,2,2));
        var mounted=AddGadget("[fixture mounted instrument]",new Vector3(1.1f,2.3f,2.1f));
        var mount=mountGadget.gameObject.AddComponent<Mount>();AccessTools.Method(typeof(Mount),"Awake").Invoke(mount,null);
        AccessTools.Field(typeof(GadgetBase),"components").SetValue(mountGadget,mountGadget.GetComponents<GadgetComponent>());mount.MountGadget(mounted);
        var barrel=AddGadget("[fixture barrel gadget]",new Vector3(0,3,7.2f));
        var sloped=AddGadget("[fixture sloped mount]",new Vector3(0,3,6.1f));
        var slopedChild=AddGadget("[fixture sloped instrument]",new Vector3(.2f,3.2f,6.3f));
        var slopeNormal=new Vector3(.8f,.1f,.6f).normalized;sloped.transform.localRotation=Quaternion.LookRotation(-slopeNormal);
        slopedChild.transform.localRotation=sloped.transform.localRotation;
        var slopeMount=sloped.gameObject.AddComponent<Mount>();AccessTools.Method(typeof(Mount),"Awake").Invoke(slopeMount,null);
        AccessTools.Field(typeof(GadgetBase),"components").SetValue(sloped,sloped.GetComponents<GadgetComponent>());slopeMount.MountGadget(slopedChild);
        var slopeOffset=Quaternion.Inverse(sloped.transform.localRotation)*(slopedChild.transform.localPosition-sloped.transform.localPosition);
        Check(slopeMount.GetComponent<GadgetBase>()==sloped,"Native Mount RequireComponent identifies its exact gadget root");
        Mark("sloped native mount inactive parent lookup="+(slopeMount.GetComponentInParent<GadgetBase>()==sloped));
        var cabScale=mounted.transform.localScale;var cabRotation=mounted.transform.localRotation;
        var offset=mounted.transform.localPosition-mountGadget.transform.localPosition;
        var holePrefab=Child(null,"[fixture drilled hole prefab]");holePrefab.gameObject.SetActive(false);holePrefab.gameObject.AddComponent<BoxCollider>();
        AccessTools.Field(typeof(Customization),"holePrefab").SetValue(custom,holePrefab.gameObject);
        var hole=custom.AddHole(new Vector3(1,2,2),Vector3.right);
        var slopeHole=custom.AddHole(new Vector3(0,3,6.1f),slopeNormal);
        foreach(int id in new[]{11,39,36,10})
        {
            Mark("native fitted gadget/hole conversion "+id);
            var layout=id==10?null:Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
            Call("BodyLengthGadgets","Set",car,layout,false);
            float shift=layout==null?0:(float)Get(layout,"RearShift");
            Near(mountGadget.transform.localPosition.z,2+shift,"Native fitted cab mount follows selected body "+id);
            Near(hole.transform.localPosition.z,2+shift,"Native drilled hole follows selected body "+id);
            Check((mounted.transform.localPosition-mountGadget.transform.localPosition-offset).magnitude<.0001f,"Native mount chain remains rigid "+id);
            Check(mounted.MountedOn==mount&&mount.MountedGadget==mounted,"Native mount object links survive "+id);
            Check(mounted.transform.localScale==cabScale&&mounted.transform.localRotation==cabRotation,"Fitted gadget size and orientation remain native "+id);
            float wanted=layout==null?7.2f:(float)Call(layout.GetType(),"MapZ",layout,7.2f);
            Near(barrel.transform.localPosition.z,wanted,"Barrel gadget follows the body surface map "+id);
            var contactNormal=slopeHole.transform.localRotation*Vector3.forward;
            Check(Vector3.Dot(contactNormal,-sloped.transform.forward)>.99999f,"Sloped mount and native drilled-hole normals remain aligned "+id);
            var actualSlopeOffset=Quaternion.Inverse(sloped.transform.localRotation)*(slopedChild.transform.localPosition-sloped.transform.localPosition);
            Check((actualSlopeOffset-slopeOffset).magnitude<.0001f,"Sloped mounted instrument remains rigid "+id+" expected="+slopeOffset.ToString("F6")+" actual="+actualSlopeOffset.ToString("F6"));
            var saved=custom.Serialize();custom.Deserialize((JObject)saved.DeepClone());hole=custom.Holes.Single(h=>Mathf.Abs(h.transform.localPosition.y-2)<.001f);slopeHole=custom.Holes.Single(h=>Mathf.Abs(h.transform.localPosition.y-3)<.001f);
            Near(hole.transform.localPosition.z,2+shift,"Actual native hole serialization round trip "+id);
        }
        Mark("native replica customization transfer");
        int mountUid=mountGadget.UID,mountedUid=mounted.UID;var nativeMountPosition=mountGadget.transform.localPosition;
        var snapshot=Call("ReplicaCustomization","Capture",car);
        Check(custom.Customizers.Count==0&&mounted.MountedOn==null,"Native unlink detaches retained roots and clears old mount references");
        Call(snapshot.GetType(),"Restore",snapshot,car);
        Check(custom.Customizers.Count==5&&mountGadget.UID==mountUid&&mounted.UID==mountedUid,"Native replica transfer preserves all original UIDs");
        Check(mounted.MountedOn==mount&&mount.MountedGadget==mounted,"Native replica transfer restores mount UID links");
        Check(mountGadget.transform.localPosition==nativeMountPosition&&mounted.transform.localScale==cabScale,"Native replica transfer retains local poses and scale");
        var prefab=Child(null,"[fixture native interior prefab]");prefab.gameObject.SetActive(false);
        var nativePlacement=prefab.gameObject.AddComponent<CustomizationPlacementMeshes>();
        var cabMesh=Child(prefab,"[fixture native cab placement]").gameObject.AddComponent<MeshFilter>();cabMesh.sharedMesh=car.interior.Find("[camera dampening]/Interior").GetComponent<MeshCollider>().sharedMesh;
        nativePlacement.collisionMeshes=new[]{cabMesh};nativePlacement.drillDisableMeshes=Array.Empty<MeshFilter>();
        car.carLivery.interiorPrefab=prefab.gameObject;
        nativePlacement.GenerateCustomizationMeshes(car);
        var cabContact=holder.GetComponentsInChildren<MeshCollider>(true).Single(c=>c.name=="[GadgetMeshCollider]["+cabMesh.name+"]");
        var stockContact=cabContact.transform.localPosition;
        // Native generation after an early physical restore must clone stock
        // contacts once, then rebind every generated contact to the active layout.
        Mark("native contacts regenerate after early physical restore");
        var recipe=Call("BodyLengthRecipe","Native",11);var owner=Call("BodyLengthRestoration","RestoreEarly",car,recipe);
        Near(cabContact.transform.localPosition.z,stockContact.z-(float)Call("BodyPhysicsProfile","Delta",11),"Native unloaded-prefab cab placement follows early restored body");
        Near((float)Call("LocoOwnershipCompatibility","CurrentRequestSpacing",new RequestIterator {loco=car}),1.4f+(float)Call("BodyPhysicsProfile","Delta",11),"LO native Request uses current rear anchor spacing");
        placement.TryGenerateInteriorCols(car,items);yield return null;Call(owner.GetType(),"AssertCommitted",owner);
        Call(owner.GetType(),"RestoreStock",owner);yield return null;Call("BodyLengthPhysical","Preflight",car);
        Check(glass.sharedMesh==gaugeSource,"Late native generation retains the original gauge source through restore");
        Check(cabContact.transform.localPosition==stockContact&&cabContact.sharedMesh==cabMesh.sharedMesh,"Native prefab placement restores borrowed mesh and pose");
        patch.UnpatchAll(patch.Id);
        // This controlled customization list intentionally avoids unrelated
        // gadget UI/power/VR setup. Native parenting/mount/hole APIs execute.
        list.Clear();UnityEngine.Object.Destroy(prefab.gameObject);UnityEngine.Object.Destroy(holePrefab.gameObject);UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);yield return null;
    }
    sealed class RequestIterator {public TrainCar loco;}
    static IEnumerator RunNetworkBoilerReplica(GameObject template)
    {
        Mark("native MP boiler profile and vessel materialization");
        var host=Rig(template);var hostBoiler=AddSimulation(host);
        hostBoiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=.72f,["crownSheetTemperature"]=260f});
        var change=Call("BodyBoilerPhysics","Prepare",host,39);Call(change.GetType(),"Apply",change);
        string boilerJson=(string)Call("BodyBoilerPhysics","CaptureReplicaState",host);
        var car=Rig(template);var boiler=AddSimulation(car);var oldVessel=Get(boiler,"vessel");
        var recipe=Call("BodyLengthRecipe","Native",39);
        var physical=new JObject{["version"]=1,["arrangement"]=39,["bodyLength"]=(JToken)Call(recipe.GetType(),"Save",recipe),
            ["bodyBoiler"]=new JObject{["revision"]=(int)T("BodyPhysicsProfile").GetField("Revision",F).GetValue(null),["arrangement"]=39}};
        var state=Activator.CreateInstance(T("NetworkArrangement"));
        Set(state,"CarGuid",car.CarGUID);Set(state,"Epoch",100L);Set(state,"Revision",1L);Set(state,"Arrangement",39);
        Set(state,"SettingsJson",Newtonsoft.Json.JsonConvert.SerializeObject(Activator.CreateInstance(T("Settings"))));
        Set(state,"PhysicalJson",physical.ToString(Newtonsoft.Json.Formatting.None));Set(state,"BoilerJson",boilerJson);
        var sync=T("MultiplayerSync");var role=sync.GetField("role",F);
        role.SetValue(null,Enum.Parse(role.FieldType,"Client"));sync.GetField("accepted",F).SetValue(null,true);sync.GetField("sessionEpoch",F).SetValue(null,100L);
        var json=Newtonsoft.Json.JsonConvert.SerializeObject(state);Call("MultiplayerSync","ReceiveState",json);
        Check((bool)Call("MultiplayerSync","CanMaterialize",json,car.CarGUID),"Native boiler replica descriptor accepted before materialization");
        Call("MultiplayerSync","Materialize",car,json);
        var vessel=Get(boiler,"vessel");
        Check(!ReferenceEquals(oldVessel,vessel),"Native replica restoration reconstructs its pressure vessel");
        Near((float)Get(vessel,"volume"),(float)Get(boiler,"totalVolume"),"Replica native vessel uses restored boiler capacity");
        Near((float)Get(vessel,"volume"),(float)Get(hostBoiler,"totalVolume"),"Replica native capacity matches host");
        var native=boiler.GetSaveStateData();var expected=JObject.Parse(boilerJson);
        foreach(string key in new[]{"pressure","waterLevelNormalized","crownSheetTemperature"})Near((float)native[key],(float)expected[key],"Native replicated boiler save field "+key);
        Near(boiler.pressureReadOut.Value,hostBoiler.pressureReadOut.Value,"Native replica pressure readout");
        Near(boiler.waterLevelReadOut.Value,hostBoiler.waterLevelReadOut.Value,"Native replica water-level readout");
        Near(boiler.normalizedCrownSheetTemperatureReadOut.Value,hostBoiler.normalizedCrownSheetTemperatureReadOut.Value,"Native replica crown-sheet readout");
        var bad=(JObject)expected.DeepClone();bad.Remove("pressure");
        Refuse(()=>Call("BodyBoilerPhysics","ValidateReplicaState",bad),"Incomplete native boiler replica state refuses");
        Call("MultiplayerSync","EndSession");
        Call("BodyBoilerPhysics","ResetForPool",host);Call("BodyBoilerPhysics","ResetForPool",car);
        Call("BodyLengthRestoration","ResetForPool",car);
        UnityEngine.Object.Destroy(host.interior.gameObject);UnityEngine.Object.Destroy(host.gameObject);
        UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);yield return null;
    }

    static IEnumerator RunReviewContactCases(GameObject template)
    {
        var car=Rig(template);
        var contacts=new[]{car.interior.Find("[walkable]/MeshCollider"),car.interior.Find("[items]/MeshCollider"),
            car.interior.Find("[camera dampening]/Exterior")}.Select(t=>t.GetComponent<MeshCollider>()).ToArray();
        var sources=contacts.Select(c=>c.sharedMesh).ToArray();var ids=contacts.Select(c=>c.GetInstanceID()).ToArray();
        var optional=Child(car.interior.Find("[walkable]"),"[optional empty contact]").gameObject.AddComponent<MeshCollider>();
        foreach(int id in new[]{10,11,12,13,10,11,12,13,10})
        {
            var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
            Mark("required contacts with optional empty mesh, id="+id);
            var owner=Call("BodyLengthPhysical","Prepare",car,layout);
            Call(owner.GetType(),"Apply",owner);Call(owner.GetType(),"Assert",owner);
            var generated=contacts.Select(c=>c.sharedMesh).ToArray();
            if(generated.Where((mesh,i)=>mesh!=sources[i]).Any())
            {
                bool refused=false;try{((IDisposable)owner).Dispose();}catch(InvalidOperationException ex){refused=ex.Message.Contains("still bound");}
                Check(refused,"Cannot release a generated mesh while native contacts borrow it");
            }
            Call(owner.GetType(),"Restore",owner);((IDisposable)owner).Dispose();yield return null;
            for(int i=0;i<contacts.Length;i++)
            {
                Check(contacts[i].GetInstanceID()==ids[i]&&sources[i]!=null&&contacts[i].sharedMesh==sources[i],"Native identity/source survives deferred release: "+id+"/"+i);
                if(generated[i]!=sources[i])Check(generated[i]==null,"Generated contact mesh destroyed after rebinding: "+id+"/"+i);
            }
        }
        for(int i=0;i<contacts.Length;i++)
        {
            // Unity 2019's inactive MeshCollider retains its previous getter
            // value after assigning null. Inject a genuinely destroyed borrowed
            // mesh at the deferred-destruction boundary instead.
            var missing=UnityEngine.Object.Instantiate(sources[i]);contacts[i].sharedMesh=missing;
            UnityEngine.Object.Destroy(missing);yield return null;
            Check(contacts[i].sharedMesh==null,"Fixture removed required mesh: "+i);
            bool refused=false;try{Call("BodyLengthPhysical","Preflight",car);}catch(InvalidOperationException ex){Mark("required refusal: "+ex.Message);refused=ex.Message.Contains("preflight")&&ex.Message.Contains("colliderID=")&&ex.Message.Contains("null/destroyed");}
            Check(refused,"Missing required role is identified before conversion: "+i);
            Check(contacts.Where((c,n)=>n!=i).All(c=>c.sharedMesh!=null),"Refusal leaves other native roles untouched");
            contacts[i].sharedMesh=sources[i];
        }
        UnityEngine.Object.Destroy(optional.gameObject);

        // Execute the installed LMS mesh/transform refresh methods. Only its
        // constructor's world lookup is replaced with this explicit fixture holder.
        var cpmType=lms.GetType("LocoMeshSplitter.MeshLoaders.LMSCustomizationPlacementMeshes",true);
        var harmony=new Harmony("s282.review.gadget.bindings");
        harmony.Patch(AccessTools.Constructor(cpmType),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var cpm=car.gameObject.AddComponent(cpmType);var holder=Child(null,"[review gadget holder]");
        Set(cpm,"gadgetColliderHolder",holder);
        var gadgetBindings=new Dictionary<MeshFilter,MeshCollider>();Set(cpm,"gadgetMeshes",gadgetBindings);
        var filter=car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_body").GetComponent<MeshFilter>();
        var gadget=Child(holder,"[review gadget collider]").gameObject.AddComponent<MeshCollider>();
        var original=filter.sharedMesh;gadget.sharedMesh=original;gadgetBindings.Add(filter,gadget);
        var bodyLayout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{11,(float)Call("BodyPhysicsProfile","Delta",11)},null);
        var presentation=Call("BodyLengthPresentation","Begin",car,bodyLayout);
        Call("BodyLengthPresentation","RefreshGadgetContacts",car);
        var resized=filter.sharedMesh;
        Check(resized!=original&&gadget.sharedMesh==resized,"LMS gadget contact borrows current resized visible mesh");
        Call("BodyLengthPresentation","Suspend",car);yield return null;
        Check(filter.sharedMesh==original&&gadget.sharedMesh==original&&original!=null&&resized==null,"Visible and gadget bindings restore before deferred mesh destruction");
        presentation=Call("BodyLengthPresentation","Begin",car,bodyLayout);
        Call("BodyLengthPresentation","RefreshGadgetContacts",car);
        resized=filter.sharedMesh;
        UnityEngine.Object.Destroy(gadget);yield return null;
        Check(gadget==null,"Teardown fixture retires the LMS collider before presentation");
        Call(presentation.GetType(),"OnDestroy",presentation);yield return null;
        Check(filter.sharedMesh==original&&original!=null&&resized==null,"Presentation teardown restores filters and frees meshes without refreshing dead LMS contacts");
        harmony.UnpatchAll(harmony.Id);

        // ModelTweaks adds matching-name paint descendants under each native
        // wheel. The real group discovery must count only the native roots.
        var runner=car.gameObject.AddComponent(T("WheelRearranger"));
        var drive=Child(car.transform,"[review drive L]");Set(runner,"driveL",drive);
        var wa=T("WheelArrangementType");Set(runner,"currentWA",Enum.ToObject(wa,11));
        var wheels=new List<Transform>();
        for(int i=0;i<4;i++)
        {
            var wheel=Child(drive,"s282_wheels_driving_"+(i+1));wheels.Add(wheel);
            wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=original;
            Child(wheel,"s282_wheels_driving_paint");Child(wheel,"s282_wheels_driving_replacement");
        }
        foreach(int expected in new[]{4,3})
        {
            wheels[3].gameObject.SetActive(expected==4);
            // The rig itself remains inactive to avoid DV Start/simulation.
            // Temporarily isolate the drive so activeInHierarchy is meaningful.
            drive.SetParent(null,false);drive.gameObject.SetActive(true);
            var groups=((IEnumerable)Call(runner.GetType(),"DescribeDriverGroups",runner)).Cast<object>().ToArray();
            Check(groups.Length==1&&((Array)Get(groups[0],"Wheels")).Length==expected,"Cosmetic descendants do not multiply "+expected+" driven axles");
            drive.SetParent(car.transform,false);
        }
        // Do not invoke unrelated WheelRearranger teardown with this minimal rig.
        Set(runner,"loco",null);
        UnityEngine.Object.Destroy(holder.gameObject);UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
        yield return null;
    }
}
