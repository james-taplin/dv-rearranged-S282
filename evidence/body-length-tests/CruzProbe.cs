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
        foreach(string id in new[]{"FireboxBelpaire","FireboxBoth","FireboxWide","SquareCabWindows"})
        {
            var car=Rig(template);car.carLivery=ScriptableObject.CreateInstance<DV.ThingTypes.TrainCarLivery>();car.carLivery.id="LocoS282A";
            var nativeLedger=Call("BodyMassPhysics","Measure",car);
            var change=car.gameObject.AddComponent(type);Set(change,"TrainCar",car);
            var config=ScriptableObject.CreateInstance(configType);Set(config,"ModificationId",id);Set(change,"Config",config);
            var body=Child(car.transform,"[native Cruz fixture body]");Set(change,"_body",body.gameObject);
            var replacementMesh=UnityEngine.Object.Instantiate(nativeMeshes.Values.First());replacementMesh.name="mod_s282_belpaire";
            replacementMesh.UploadMeshData(true);body.gameObject.AddComponent<MeshFilter>().sharedMesh=replacementMesh;body.gameObject.AddComponent<MeshRenderer>();
            Refused(()=>Call("BodyMassPhysics","Measure",car),"Active unreadable Cruz replacement reproduces mass initialization refusal");
            string path="LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_body";
            var original=car.transform.Find(path);var modifier=body.gameObject.AddComponent(hideType);Set(modifier,"TransformPaths",new[]{path});
            hideType.GetMethod("Hide",F).Invoke(modifier,new object[]{car.transform});Check(!original.gameObject.activeSelf,"Native Cruz modifier hides original");
            var snapshot=Activator.CreateInstance(core.GetType("RearrangedS282.WheelRearranger+GeometryState",true),F,null,new object[]{car},null);
            Call("CruzBodyCompatibility","Set",car,true);
            Check(original.gameObject.activeSelf,"Cruz suppression restores native body immediately");
            Check(!body.gameObject.activeSelf,"Cruz replacement retires immediately");
            var suspendedLedger=Call("BodyMassPhysics","Measure",car);
            Near((float)Get(nativeLedger,"Mass"),(float)Get(suspendedLedger,"Mass"),"Suspended Cruz capture measures exact native baseline");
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
