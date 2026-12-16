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
