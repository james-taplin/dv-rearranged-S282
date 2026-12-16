using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static partial class BodyRecipeProbe
{
    static int nativeReapplies;
    static bool CountReapply(){nativeReapplies++;return false;}
    static void RunCruzCases(GameObject template,string game)
    {
        Assembly.LoadFrom(Path.Combine(game,"Mods/DVLangHelper/DVLangHelper.Data.dll"));
        Assembly.LoadFrom(Path.Combine(game,"Mods/DVLangHelper/DVLangHelper.Runtime.dll"));
        var common=Assembly.LoadFrom(Path.Combine(game,"Mods/DVCarChanger/CarChanger.Common.dll"));
        var changer=Assembly.LoadFrom(Path.Combine(game,"Mods/DVCarChanger/CarChanger.Game.dll"));
        var type=changer.GetType("CarChanger.Game.Components.AppliedChange",true);
        var configType=common.GetType("CarChanger.Common.Configs.LocoS282730AConfig",true);
        var hideType=common.GetType("CarChanger.Common.Components.HideTransformsOnChange",true);
        var h=new Harmony("s282.cruz.native.fixture");
        foreach(var method in changer.GetType("CarChanger.Game.CarChangerMod",true).GetMethods(F))
            if(method.Name=="LogVerbose"||method.Name=="Log")h.Patch(method,prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        h.Patch(type.GetMethod("ForceApplyChange",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(CountReapply),F)));
        Call("CruzBodyCompatibility","Register",h);
        var tweaksPath=Path.Combine(game,"Mods/S282ModelTweaks/S282ModelTweaks.dll");
        if(File.Exists(tweaksPath))
        {
            // Invoke the installed Nitro postfix through the same Harmony hook as production.
            // The fixture supplies a distinct mesh and the measured B99 animated hierarchy.
            var tweaks=Assembly.LoadFrom(tweaksPath);
            var apply=tweaks.GetType("S282ModelTweaks.PatchAppliedChange",true).GetMethod("ApplyS282730A",F);
            Call("DeltaTrailingTruckCompatibility","Register",h);
            const string rail="s282_mech_cutoff_rail";
            var car=Rig(template);
            var change=car.gameObject.AddComponent(type);
            var config=ScriptableObject.CreateInstance(configType);
            Set(config,"ModificationId","ExpansionLinkDrivetrain");
            var body=Child(car.transform,"expansion link template");
            var source=Child(Child(body,"Drivetrain"),rail);
            var replacement=new Mesh { name="fixture replacement" };
            source.gameObject.AddComponent<MeshFilter>().sharedMesh=replacement;
            source.gameObject.AddComponent<MeshRenderer>();
            Set(change,"TrainCar",car);Set(change,"Config",config);Set(change,"_body",body.gameObject);
            foreach(string id in new[]{"S060WheelsetDrivetrain","ExpansionLinkDrivetrain"})
            {
                Set(config,"ModificationId",id);
                var parts=(IEnumerable)Call("CruzBodyCompatibility","CarriedParts",car);
                Check(!parts.Cast<object>().Any(),"Ignore drivetrain before Model Tweaks hides the template "+id);
            }
            var moving=car.transform.Find("LocoS282A_Body/MovingParts_LOD0");
            var left=moving.Find("LocoS282A_Drivetrain L/"+rail);
            var right=moving.Find("LocoS282A_Drivetrain R/"+rail);
            var low=left.Find(rail+"_LOD1").GetComponent<MeshFilter>();
            var lf=left.GetComponent<MeshFilter>();var rf=right.GetComponent<MeshFilter>();
            var highMesh=lf.sharedMesh;var lowMesh=low.sharedMesh;
            Check(highMesh!=null&&lowMesh!=null,"Measured expansion link meshes");
            var rear=UnityEngine.Object.Instantiate(left.parent.gameObject,moving.transform).transform;
            var rearRail=rear.Find(rail).GetComponent<MeshFilter>();
            var tender=Child(car.transform,"detached tender frame");
            var tenderRail=UnityEngine.Object.Instantiate(left.parent.gameObject,tender).transform.Find(rail).GetComponent<MeshFilter>();
            var proxy=Child(right,"[Rearranged retarget] "+rail).gameObject.AddComponent<MeshFilter>();
            proxy.sharedMesh=rf.sharedMesh;rf.sharedMesh=null;
            low.gameObject.SetActive(false);
            apply.Invoke(null,new object[]{change,config});
            var visuals=car.GetComponent(T("ExpansionLinkVisuals"));
            Check(visuals!=null&&!source.parent.gameObject.activeSelf,"Model Tweaks callback consumed and source hidden");
            Check(lf.sharedMesh==replacement&&low.sharedMesh==replacement&&!low.gameObject.activeSelf,"Both link LODs retain visibility");
            Check(proxy.sharedMesh==replacement&&rf.sharedMesh==null,"Retarget proxy owns replacement");
            Check(rearRail.sharedMesh==replacement&&tenderRail.sharedMesh==highMesh,"Extra engine fitted independently");
            Call("ExpansionLinkVisuals","SetTender",car,tender);
            Check(tenderRail.sharedMesh==replacement,"Powered tender attached late");
            Call("ExpansionLinkVisuals","SetTender",car,null);
            Check(tenderRail.sharedMesh==highMesh,"Tender detach restores link");
            Call(visuals.GetType(),"Suspend",visuals);
            Check(lf.sharedMesh==highMesh&&low.sharedMesh==lowMesh&&proxy.sharedMesh==highMesh,"No kit meshes in arrangement snapshot");
            left.gameObject.SetActive(false);
            Call(visuals.GetType(),"Refresh",visuals);
            Check(lf.sharedMesh==highMesh&&!left.gameObject.activeSelf&&rearRail.sharedMesh==replacement,"Hidden gear remains hidden");
            left.gameObject.SetActive(true);
            apply.Invoke(null,new object[]{change,config});
            Check(lf.sharedMesh==replacement&&left.Find(rail+"(Clone)")==null,"Reapply without a second renderer");
            Call("DeltaTrailingTruckCompatibility","RemoveDelta",change);
            Check(lf.sharedMesh==highMesh&&rearRail.sharedMesh==highMesh&&proxy.sharedMesh==highMesh&&low.sharedMesh==lowMesh,"Removal restores all links");
            const string wheel="s282_wheels_driving_",overlay="[Rearranged S060 wheel]";
            var wheelChange=car.gameObject.AddComponent(type);
            var wheelConfig=ScriptableObject.CreateInstance(configType);
            Set(wheelConfig,"ModificationId","S060WheelsetDrivetrain");
            var wheelBody=Child(car.transform,"wheel kit");
            Set(wheelChange,"TrainCar",car);Set(wheelChange,"Config",wheelConfig);Set(wheelChange,"_body",wheelBody.gameObject);
            var bundle=AssetBundle.LoadFromFile(Path.Combine(Path.GetDirectoryName(tweaksPath),"change_bundle"));
            Check(bundle!=null,"Installed Model Tweaks wheel bundle");
            var pack=bundle.LoadAllAssets<ScriptableObject>().Single(p=>p.GetType().Name=="CarChangePack");
            var selected=((IEnumerable)Get(pack,"PackConfigs")).Cast<object>().Single(c=>(string)Get(c,"ModificationId")=="S060WheelsetDrivetrain");
            var bank=UnityEngine.Object.Instantiate(((GameObject)Get(selected,"BodyPrefab")).transform.Find("Drivetrain"),wheelBody,false);
            bank.name="Drivetrain";
            var meshes=bank.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToDictionary(m=>m.name);
            Check(meshes.Count==8,"Four original S060 wheel and paintable mesh pairs");
            var drive=left.parent;
            var outer=drive.Find(wheel+1);
            var main=drive.Find(wheel+3);
            Transform Duplicate(string name)
            {
                var copy=UnityEngine.Object.Instantiate(outer.gameObject,drive).transform;
                copy.name=name;
                return copy;
            }
            var five=Duplicate(wheel+5);
            var six=Duplicate(wheel+6);
            var seven=Duplicate(wheel+7);
            five.GetComponent<MeshFilter>().sharedMesh=drive.Find(wheel+2).GetComponent<MeshFilter>().sharedMesh;
            var pitched=Duplicate("[Rearranged pitched wheel L "+wheel+"2]");
            drive.Find(wheel+2).GetComponent<MeshFilter>().sharedMesh=null;
            var special=Duplicate(wheel+8);
            special.GetComponent<MeshFilter>().sharedMesh=replacement;
            var dormant=Duplicate(wheel+9);dormant.gameObject.SetActive(false);
            bool Has(Transform target,int number)
            {
                var model=target.Find(overlay+"/"+wheel+number);
                var paint=model!=null?model.Find(wheel+number+"_paintable"):null;
                return paint!=null&&target.GetComponent<MeshRenderer>().forceRenderingOff&&
                    model.GetComponent<MeshFilter>().sharedMesh==meshes[wheel+number+".001"]&&
                    paint.GetComponent<MeshFilter>().sharedMesh==meshes[wheel+number+".001_paintable"];
            }
            void ApplyWheels()=>apply.Invoke(null,new object[]{wheelChange,wheelConfig});
            ApplyWheels();
            var set=car.GetComponent(T("S060WheelVisuals"));
            Check(set!=null&&!bank.gameObject.activeSelf,"S060 callback hides template");
            Check(Has(outer,1)&&Has(main,3)&&Has(right.parent.Find(wheel+4),4),"Outer wheels and long pin assigned on both sides");
            Check(Has(five,2)&&Has(six,1)&&Has(seven,1),"S060 role follows assigned meshes through seventh driver");
            Check(Has(pitched,1)&&drive.Find(wheel+2).Find(overlay)==null,"Pitched wheel replaces empty source once");
            Check(Has(rear.Find(wheel+3),3)&&dormant.Find(overlay)==null&&special.Find(overlay)==null,"Extra engine, dormant and custom drivers");
            Check(outer.Find(wheel+"1_LOD1").GetComponent<MeshRenderer>().forceRenderingOff,"Native coarse wheel suppressed");
            Call("ExpansionLinkVisuals","SetTender",car,tender);
            Check(Has(tenderRail.transform.parent.Find(wheel+3),3),"Powered tender receives wheelset");
            Call("ExpansionLinkVisuals","SetTender",car,null);
            Check(tenderRail.transform.parent.Find(wheel+3).Find(overlay)==null,"Detach clears tender wheelset");
            Call(set.GetType(),"Suspend",set);
            Check(outer.Find(overlay)==null&&!outer.GetComponent<MeshRenderer>().forceRenderingOff,"Suspend before snapshots");
            Call(set.GetType(),"Refresh",set);
            ApplyWheels();
            Check(outer.Cast<Transform>().Count(t=>t.name==overlay)==1,"Repeated application adds one wheel");
            Call("DeltaTrailingTruckCompatibility","RemoveDelta",wheelChange);
            Check(outer.Find(overlay)==null&&!outer.GetComponent<MeshRenderer>().forceRenderingOff&&
                !outer.Find(wheel+"1_LOD1").GetComponent<MeshRenderer>().forceRenderingOff,"Remove restores both native details");
            UnityEngine.Object.Destroy(car.gameObject);
            UnityEngine.Object.Destroy(replacement);
            bundle.Unload(true);
        }
        {
            var car=Rig(template);
            var doors=new[]{0,1}.Select(i=>car.transform.Find("LocoS282A_Body/Static_LOD"+i)
                .Cast<Transform>().Single(t=>t.name.StartsWith("s282a_split_smokebox_door",StringComparison.Ordinal))).ToArray();
            const string glassPath="LocoS282A_Headlights/FrontSide/ext headlights_glass_F";
            var glass=car.transform.Find(glassPath).GetComponent<MeshFilter>();
            var original=glass.sharedMesh;
            var moved=doors.Select(d=>d.Find("s282a_headlight")).Concat(new[]{glass.transform}).ToArray();
            var initial=moved.Select(t=>t.localPosition).ToArray();
            var state=T("WheelRearranger+GeometryState");
            object Snapshot()=>Activator.CreateInstance(state,F,null,new object[]{car},null);
            var stock=Snapshot();
            var moveType=common.GetType("CarChanger.Common.Components.MoveTransformsOnChange",true);
            var modifier=Child(car.transform,"CentreLamp").gameObject.AddComponent(moveType);
            var delta=new Vector3(0,-.97f,.075f);
            Set(modifier,"Position",delta);Set(modifier,"Relative",true);
            Set(modifier,"TransformPaths",doors.Select(d=>"LocoS282A_Body/"+d.parent.name+"/"+d.name+"/s282a_headlight").Concat(new[]{glassPath}).ToArray());
            moveType.GetMethod("Apply",F).Invoke(modifier,new object[]{car.transform});
            Call(state,"Restore",stock);
            for(int i=0;i<moved.Length;i++)Check((moved[i].localPosition-initial[i]-delta).magnitude<.0001f,"CentreLamp retains native offset "+i);
            var centre=Snapshot();
            moveType.GetMethod("OnDestroy",F).Invoke(modifier,null);
            Call(state,"Restore",centre);
            for(int i=0;i<moved.Length;i++)Check(moved[i].localPosition==initial[i],"CentreLamp removal survives conversion "+i);
            var replacement=new Mesh();
            glass.sharedMesh=replacement;
            foreach(var door in doors)door.gameObject.SetActive(false);
            var s118=Snapshot();
            Call(state,"Restore",stock);
            Check(glass.sharedMesh==replacement&&doors.All(d=>!d.gameObject.activeSelf),"S118 glass and hidden doors survive conversion");
            glass.sharedMesh=original;
            foreach(var door in doors)door.gameObject.SetActive(true);
            Call(state,"Restore",s118);
            Check(glass.sharedMesh==original&&doors.All(d=>d.gameObject.activeSelf),"S118 removal survives conversion");
            UnityEngine.Object.Destroy(replacement);
            UnityEngine.Object.Destroy(car.gameObject);
        }
        // The three 1.0.0 kits share both lower stations. Use measured centres,
        // synthetic lens triangles and two housing LODs, with the real B99 glass transform.
        foreach(int id in new[]{31,57})
        foreach(var variant in new[]{("TripleLampClassic",3.5791f,6.0669f),("TripleLampCentre",2.6091f,6.1419f),("TripleLampLow",3.1591f,6.1169f)})
        {
            var car=Rig(template);
            var presentation=car.gameObject.AddComponent(T("BodyLengthPresentation"));
            var layout=Get(Call("BodyLengthRecipe","Native",id),"Layout");
            Set(presentation,"fitted",layout);
            var kit=new GameObject("Body A");
            var shells=new[]{Child(kit.transform,"s282_bottom_lights"),Child(kit.transform,"s282_bottom_lights_LOD1")};
            var housing=new Mesh();
            housing.vertices=new[]{new Vector3(-1.03f,1.036f,6.212f),new Vector3(1.03f,1.49f,6.504f),new Vector3(0,1.4f,6.4f)};
            housing.triangles=new[]{0,1,2};
            foreach(var shell in shells)
            {
                shell.localPosition=Vector3.forward*4.880929f;
                shell.gameObject.AddComponent<MeshFilter>().sharedMesh=housing;
                shell.gameObject.AddComponent<MeshRenderer>().enabled=shell==shells[0];
            }
            var change=car.gameObject.AddComponent(type);
            var config=ScriptableObject.CreateInstance(configType);
            Set(change,"TrainCar",car);Set(change,"Config",config);Set(change,"_body",kit);
            Set(config,"ModificationId",variant.Item1);Set(config,"UseCustomHeadlights",true);
            var box=new GameObject("Colliders A");
            var contact=Child(box.transform,"R");
            contact.localPosition=new Vector3(.87f,1.26f,11.26f);
            contact.gameObject.AddComponent<BoxCollider>();
            var holder=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(changer.GetType("CarChanger.Game.ColliderHolder",true));
            Set(holder,"_itemsInstance",box);Set(change,"_colliderHolder",holder);
            var filter=car.transform.Find("LocoS282A_Headlights/FrontSide/ext headlights_glass_F").GetComponent<MeshFilter>();
            var lift=id==57?new Vector3(0,.075f,2.03f):Vector3.zero;
            filter.transform.parent.localPosition+=lift;
            Set(presentation,"headlightMove",lift);
            var source=new Mesh();
            var points=new[]{new Vector3(-.8715f,1.3291f,6.5169f),new Vector3(.8685f,1.3291f,6.5169f),new Vector3(-.0015f,variant.Item2,variant.Item3)};
            source.vertices=points.SelectMany(p=>new[]{p,p+Vector3.up*.01f,p+Vector3.right*.01f}).ToArray();
            source.triangles=Enumerable.Range(0,9).ToArray();source.RecalculateNormals();
            filter.sharedMesh=source;Set(config,"Mesh",source);
            Call(presentation.GetType(),"CarryAddOns",presentation,car);
            Check(filter.sharedMesh!=source,"Articulated lamp needs owned glass "+id);
            var rest=filter.sharedMesh.vertices;
            var anchors=shells.Select(t=>t.position).ToArray();
            var boxStart=contact.position;
            var lowerShift=filter.transform.TransformPoint(rest[0])-(points[0]+Vector3.forward*4.880929f);
            Check((lowerShift-(anchors[0]-Vector3.forward*4.880929f)).magnitude<.0001f,"Lower lens shifts with housing "+variant.Item1);
            Check((rest[6]-points[2]).magnitude<.0001f,"Upper lens stays relative to FrontSide "+variant.Item1);
            foreach(float angle in new[]{3f,-3f,0f})
            {
                var rotation=Quaternion.Euler(0,angle,0);
                var shift=Vector3.right*angle*.02f;
                Call(presentation.GetType(),"PosePilotLamps",presentation,shift,rotation);
                for(int i=0;i<2;i++)Check((shells[i].position-shift-rotation*anchors[i]).magnitude<.0001f,"Housing follows pilot "+id);
                Check((contact.position-shift-rotation*boxStart).magnitude<.0001f,"Item contact follows pilot "+id);
                var posed=filter.sharedMesh.vertices;
                for(int i=0;i<9;i++)
                {
                    var start=filter.transform.TransformPoint(rest[i]);
                    var expected=i<6?shift+rotation*start:start;
                    Check((filter.transform.TransformPoint(posed[i])-expected).magnitude<.0001f,"Lens follows own frame "+id+" vertex "+i);
                }
            }
            Call(presentation.GetType(),"PosePilotLamps",presentation,Vector3.right*.1f,Quaternion.Euler(0,3,0));
            Call(presentation.GetType(),"RestorePresentation",presentation,false);
            Check((contact.position-new Vector3(.87f,1.26f,11.26f)).magnitude<.0001f&&
                (shells[0].position-Vector3.forward*4.880929f).magnitude<.0001f,"Removal on curve restores contacts and housing");
            Check(filter.sharedMesh==source&&source.vertices[0]==points[0],"Restore unmodified kit lens "+id);
            foreach(UnityEngine.Object o in new UnityEngine.Object[]{car.gameObject,kit,source,housing,box})UnityEngine.Object.Destroy(o);
        }
        // Detached active meshes let the train itself stay inactive in the native rig.
        {
            var car=Rig(template);
            var presentation=car.gameObject.AddComponent(T("BodyLengthPresentation"));
            Set(presentation,"fitted",Get(Call("BodyLengthRecipe","Native",57),"Layout"));
            var centre=new Vector3(0,1.26f,11.24f);
            GameObject Unit(Vector3 point)
            {
                var go=new GameObject("kit");
                var mesh=new Mesh();
                mesh.vertices=new[]{point-Vector3.one*.1f,point+Vector3.one*.1f,point+Vector3.up*.1f};
                mesh.triangles=new[]{0,1,2};
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>();
                return go;
            }
            Component Change(string id,GameObject body)
            {
                var change=car.gameObject.AddComponent(type);
                var config=ScriptableObject.CreateInstance(configType);
                Set(config,"ModificationId",id);Set(change,"Config",config);
                Set(change,"TrainCar",car);Set(change,"_body",body);
                return change;
            }
            var first=Unit(centre);
            var lamp=Change("TripleLampClassic",first);
            var second=Unit(centre+Vector3.left);
            var steps=Change("FrontSteps",second);
            void Fit()=>Call(presentation.GetType(),"CarryAddOns",presentation,car);
            bool Matches(Component owner,Vector3 point)
            {
                object[] args={owner,new Bounds(point,Vector3.zero),true,true,false};
                Call(presentation.GetType(),"CarDelta",presentation,args);
                return (bool)args[4];
            }
            Fit();
            Check(Matches(lamp,centre)&&!Matches(steps,centre),"A lamp cannot lend its fit to front steps");
            Check(Matches(steps,centre+Vector3.left)&&!Matches(lamp,centre+Vector3.left),"Lamp glass ignores unrelated step bounds");
            var next=Unit(centre+Vector3.right);
            Set(lamp,"_body",next);
            Fit();Fit();
            Check(!Matches(lamp,centre)&&Matches(lamp,centre+Vector3.right),"Reapply retires old bounds before deferred destruction");
            Check(((IList)Get(presentation,"unitFits")).Count==2,"Repeated callbacks keep only live fits");
            Call(presentation.GetType(),"RestorePresentation",presentation,false);
            Check(((IList)Get(presentation,"unitFits")).Count==0,"Restoration clears all add-on fits");
            foreach(var go in new[]{first,second,next})
            {
                UnityEngine.Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh);
                UnityEngine.Object.Destroy(go);
            }
            UnityEngine.Object.Destroy(car.gameObject);
        }
        foreach(string id in new[]{"FireboxBelpaire","FireboxBoth","FireboxWide","SquareCabWindows"})
        {
            var car=Rig(template);car.carLivery=ScriptableObject.CreateInstance<DV.ThingTypes.TrainCarLivery>();car.carLivery.id="LocoS282A";

            var change=car.gameObject.AddComponent(type);Set(change,"TrainCar",car);
            var config=ScriptableObject.CreateInstance(configType);Set(config,"ModificationId",id);Set(change,"Config",config);
            var body=Child(car.transform,"[native Cruz fixture body]");Set(change,"_body",body.gameObject);
            var replacementMesh=UnityEngine.Object.Instantiate(nativeMeshes.Values.First());replacementMesh.name="mod_s282_belpaire";
            replacementMesh.UploadMeshData(true);body.gameObject.AddComponent<MeshFilter>().sharedMesh=replacementMesh;body.gameObject.AddComponent<MeshRenderer>();
            Check(core.GetType("RearrangedS282.BodyMassPhysics").GetMethod("Measure",F)==null,"Runtime mass does not expose a mesh weighing path");
            string path="LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_body";
            var original=car.transform.Find(path);var modifier=body.gameObject.AddComponent(hideType);Set(modifier,"TransformPaths",new[]{path});
            hideType.GetMethod("Hide",F).Invoke(modifier,new object[]{car.transform});Check(!original.gameObject.activeSelf,"Native Cruz modifier hides original");
            var snapshot=Activator.CreateInstance(core.GetType("RearrangedS282.WheelRearranger+GeometryState",true),F,null,new object[]{car},null);
            Call("CruzBodyCompatibility","Set",car,true);
            Check(original.gameObject.activeSelf,"Cruz suppression restores native body immediately");
            Check(!body.gameObject.activeSelf,"Cruz replacement retires immediately");

            Check(((IList)Get(modifier,"_transforms")).Count==0,"Deferred native cleanup cannot overwrite recipe");
            Call(snapshot.GetType(),"Restore",snapshot);
            Check(original.gameObject.activeSelf,"Prepared snapshot cannot re-hide suspended native body");
            Check(ReferenceEquals(Get(change,"Config"),config),"Cruz config selection retained");
            Check(!(bool)Call("CruzBodyCompatibility","AllowApply",change),"Resized S282 refuses conflicting native apply");
            type.GetMethod("ApplyS282730A",F).Invoke(change,new object[]{config});
            Check(Get(change,"_body")==null,"Actual native apply prefix prevents replacement creation");
            var routine=(IEnumerator)type.GetMethod("ApplyChangeRoutine",F).Invoke(change,new object[]{0});
            Check(!routine.MoveNext()&&!(bool)Get(change,"_changeApplied"),"Whole native reapply routine stays suspended, including reset/callback/prefab reload");
            int before=nativeReapplies;Call("CruzBodyCompatibility","Set",car,false);
            Check(nativeReapplies==before+1,"Stock resume queues native reapply once");
            Check((bool)Call("CruzBodyCompatibility","AllowApply",change),"Stock S282 permits original config again");
            Set(change,"TrainCar",null);UnityEngine.Object.DestroyImmediate(change);
            UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);UnityEngine.Object.Destroy(config);
            UnityEngine.Object.Destroy(replacementMesh);
        }
    }
}
