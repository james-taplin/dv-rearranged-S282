using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static partial class BodyRestoreProbe
{
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static Assembly core;
    static JObject config;
    static int checks,hookVisits;
    static readonly List<string> observations=new List<string>();
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static void Near(float a,float b,string message)=>Check(Math.Abs(a-b)<1e-4f,message+": "+a+" / "+b);
    static object Get(object target,string name){for(var t=target.GetType();t!=null;t=t.BaseType){var f=t.GetField(name,Flags);if(f!=null)return f.GetValue(target);var p=t.GetProperty(name,Flags);if(p!=null)return p.GetValue(target);}throw new MissingMemberException(name);}
    static void Set(object target,string name,object value){for(var t=target.GetType();t!=null;t=t.BaseType){var f=t.GetField(name,Flags);if(f!=null){f.SetValue(target,value);return;}var p=t.GetProperty(name,Flags);if(p?.GetSetMethod(true)!=null){p.SetValue(target,value);return;}}throw new MissingMemberException(name);}
    static Transform Child(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    static TrainCar Rig(string guid)
    {
        var go=new GameObject("[body restore fixture] "+guid);go.SetActive(false);
        var car=go.AddComponent<TrainCar>();
        car.rb=go.AddComponent<Rigidbody>();car.rb.isKinematic=true;
        var front=Child(go.transform,"[coupler front]");front.localPosition=new Vector3(0,1,12);
        var rear=Child(go.transform,"[coupler rear]");rear.localPosition=new Vector3(0,1,-2);
        rear.localRotation=Quaternion.Euler(0,180,0);
        car.couplers=new[]{front.gameObject.AddComponent<Coupler>(),rear.gameObject.AddComponent<Coupler>()};
        for(int i=0;i<2;i++){car.couplers[i].train=car;car.couplers[i].isFrontCoupler=i==0;}
        var root=Child(go.transform,"[colliders]");var collision=Child(root,"[collision]");
        var box=collision.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,2,5);box.size=new Vector3(3,4,14);
        Child(go.transform,"LocoS282A_Body");
        var logic=(DV.Logic.Job.Car)FormatterServices.GetUninitializedObject(typeof(DV.Logic.Job.Car));
        Set(logic,"length",14f);Set(logic,"ID","rig-"+guid);Set(logic,"carGuid",guid);car.logicCar=logic;
        Set(car,"_interCouplerDistance",14f);Set(car,"_bounds",new Bounds(new Vector3(0,2,5),new Vector3(3,4,14)));
        return car;
    }
    static void RestoreNative(TrainCar car,JObject sim)
    {
        var method=typeof(CarsSaveManager).GetMethod("RestoreCarState",Flags);
        var args=method.GetParameters().Select(p=>p.ParameterType==typeof(TrainCar)?(object)car:
            p.ParameterType==typeof(float)?-1f:p.ParameterType==typeof(bool)?false:
            p.ParameterType.IsEnum?Enum.Parse(p.ParameterType,"None"):p.Name=="simCarState"?sim:null).ToArray();
        try{method.Invoke(null,args);}catch(TargetInvocationException e){throw e.InnerException;}
    }
    static void ObserveHook(TrainCar spawnedCar)
    {
        hookVisits++;
        Check(spawnedCar.logicCar!=null,"Logic identity at actual RestoreCarState hook");
        Check(spawnedCar.couplers?.Length==2&&spawnedCar.couplers.All(c=>c!=null&&!c.IsCoupled()),"Both detached native couplers at actual hook");
        Check(spawnedCar.FrontCouplerAnchor!=null&&spawnedCar.RearCouplerAnchor!=null,"Both native anchors at actual hook");
        Check(spawnedCar.transform.Find("[colliders]/[collision]").GetComponent<BoxCollider>()!=null,"Native collision box at actual hook");
        Check(spawnedCar.SimController==null&&spawnedCar.entity==null&&spawnedCar.GetComponent(Type.GetType("LocoMeshSplitter.MeshLoaders.S282AMeshLoader, LocoMeshSplitter"))==null,
            "Early boundary has no simulation, entity conversion or Mesh Splitter dependency");
    }
    public static IEnumerator Run(string output)
    {
        string directory=Path.GetDirectoryName(typeof(BodyRestoreProbe).Assembly.Location);
        config=JObject.Parse(File.ReadAllText(Path.Combine(directory,"restore-config.json")));
        Assembly.LoadFrom(Path.Combine(directory,"0Harmony.dll"));
        Assembly.LoadFrom(Path.Combine((string)config["managed"],"UnityModManager/UnityModManager.dll"));
        core=Assembly.LoadFrom((string)config["core"]);
        var harmony=new Harmony("s282.body.restore.native.fixture");
        var exchange=core.GetType("RearrangedS282.TankExchange");
        if(exchange!=null)
        {
            exchange.GetMethod("Register",Flags).Invoke(null,new object[]{harmony});
            var choose=exchange.GetMethod("Identify",Flags);
            const string tank="RearrangedS282_TankEngine";
            int stock=(int)DV.ThingTypes.TrainCarType.LocoSteamHeavy;
            foreach(bool available in new[]{true,false})
            foreach(bool wasTank in new[]{true,false})
            foreach(int id in new[]{60,59,58,10})
            foreach(bool unique in new[]{true,false})
            {
                var state=new JObject{["RearrangedS282"]=new JObject{["arrangement"]=id,
                    ["tankSupplies"]=new JObject{["coal"]=1000,["water"]=4980}}};
                var entry=new JObject{["carGuid"]="identity",["type"]=stock,["unique"]=unique,["simCarState"]=state.DeepClone()};
                if(wasTank)entry["customcar"]=tank;
                bool want=available&&id>=59&&!unique;
                Check((bool)choose.Invoke(null,new object[]{entry,available})==want,"CCL exchange selection");
                Check((int)entry["type"]==(want?0:stock)&&(string)entry["customcar"]==(want?tank:null),"CCL/native prefab routing");
                Check((string)entry["carGuid"]=="identity"&&JToken.DeepEquals(state,entry["simCarState"]),"exchange preserves identity and supplies");
            }
            observations.Add("Tank exchange save routing in both directions, including absent loader and unique fallback");
        }
        harmony.Patch(typeof(CarsSaveManager).GetMethod("RestoreCarState",Flags),
            postfix:new HarmonyMethod(typeof(BodyRestoreProbe).GetMethod("ObserveHook",Flags)));
        foreach(int id in new[]{36,0,34,10,39,46})
        {
            var car=Rig(Guid.NewGuid().ToString());RestoreNative(car,null);UnityEngine.Object.Destroy(car.gameObject);
        }
        Check(hookVisits==6,"Availability verified at six actual native hook invocations");
        if((bool?)config["baseline"]!=true)RunRestorationChecks(harmony);
        File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["hookVisits"]=hookVisits,
            ["observations"]=new JArray(observations),["scope"]="Original native RestoreCarState hook and load control flow in private Unity/Mono, candidate DLL via reflection. Inactive constructed physical rigs; native world infrastructure/rail placement/prefab spawning replaced at explicit fixture boundaries. No gameplay/profile or multiplayer ordering acceptance."}.ToString());
        yield break;
    }
    static partial void RunRestorationChecks(Harmony harmony);
}
