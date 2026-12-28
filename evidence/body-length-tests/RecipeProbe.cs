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

public static partial class BodyRecipeProbe
{
    const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static Assembly core,lms;
    static int checks;
    static JObject data;
    static string progressPath;
    static void Mark(string phase)
    {
        if(progressPath!=null)File.AppendAllText(progressPath,DateTime.UtcNow.ToString("O")+" "+phase+" managed="+GC.GetTotalMemory(false)+" unity="+UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()+" gc="+UnityEngine.Scripting.GarbageCollector.GCMode+Environment.NewLine);
    }
    static readonly Dictionary<string,Mesh> nativeMeshes=new Dictionary<string,Mesh>();
    static Type T(string name)=>core.GetType("RearrangedS282."+name,true);
    static object Get(object o,string name)=>o.GetType().GetField(name,F)?.GetValue(o)??o.GetType().GetProperty(name,F)?.GetValue(o);
    static void Set(object o,string name,object value)
    {var field=o.GetType().GetField(name,F);if(field!=null)field.SetValue(o,value);else o.GetType().GetProperty(name,F).GetSetMethod(true).Invoke(o,new[]{value});}
    static object Call(Type type,string name,object instance,params object[] args)
    {try{return type.GetMethods(F).Single(m=>m.Name==name&&m.IsStatic==(instance==null)&&m.GetParameters().Length==args.Length).Invoke(instance,args);}catch(TargetInvocationException ex){System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();throw;}}
    static object Call(string type,string name,params object[] args)=>Call(T(type),name,null,args);
    static void Check(bool value,string label){if(!value){Mark("FAILED "+label);throw new Exception(label);}checks++;}
    static void Near(float a,float b,string label)=>Check(Math.Abs(a-b)<.001f,label+": "+a+" / "+b);
    static Vector3 V(JToken t)=>new Vector3((float)t[0],(float)t[1],(float)t[2]);
    static Bounds UsedBounds(Mesh mesh,Transform part,Transform car,float minHeight=float.NegativeInfinity)
    {
        var matrix=car.worldToLocalMatrix*part.localToWorldMatrix;var vertices=mesh.vertices;
        var used=mesh.triangles.Distinct().Where(i=>matrix.MultiplyPoint3x4(vertices[i]).y>=minHeight).ToArray();var bounds=new Bounds(matrix.MultiplyPoint3x4(vertices[used[0]]),Vector3.zero);
        foreach(int i in used)bounds.Encapsulate(matrix.MultiplyPoint3x4(vertices[i]));return bounds;
    }
    static bool Canonical(TrainCar car,ref bool __result){__result=car!=null;return false;}
    static Transform Child(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
    static Mesh Native(string key)
    {
        if(nativeMeshes.TryGetValue(key,out var found))return found;
        var raw=data["meshes"][key];var mesh=new Mesh{name=(string)raw["name"],indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.vertices=raw["vertices"].Select(V).ToArray();mesh.triangles=raw["triangles"].SelectMany(t=>t.Select(i=>(int)i)).ToArray();
        mesh.RecalculateNormals();mesh.RecalculateBounds();nativeMeshes.Add(key,mesh);return mesh;
    }
    static GameObject Template()
    {
        var go=new GameObject("[body recipe native template]");go.SetActive(false);
        var nodes=new Dictionary<string,List<Tuple<Transform,JObject>>>();
        foreach(JObject n in data["nodes"])
        {
            string path=(string)n["path"];int slash=path.LastIndexOf('/');
            var parent=slash<0?go.transform:nodes[path.Substring(0,slash)].Last().Item1;
            var t=Child(parent,slash<0?path:path.Substring(slash+1));t.localPosition=V(n["position"]);t.localScale=V(n["scale"]);
            var q=n["rotation"];t.localRotation=new Quaternion((float)q[0],(float)q[1],(float)q[2],(float)q[3]);
            t.gameObject.SetActive((bool)n["active"]);
            if(!nodes.TryGetValue(path,out var list))nodes.Add(path,list=new List<Tuple<Transform,JObject>>());list.Add(Tuple.Create(t,n));
            foreach(var p in n["parts"].Where(p=>(string)p["type"]=="MeshFilter"))
            {
                string meshName=(string)data["meshes"][(string)p["mesh"]]["name"];
                if(!path.Contains("Static_LOD")&&!path.StartsWith("[buffers]")&&
                    path!="LocoS282A_Headlights/FrontSide/ext headlights_glass_F"&&
                    !path.EndsWith("/s282_mech_cutoff_rail",StringComparison.Ordinal)&&
                    !path.EndsWith("/s282_mech_cutoff_rail_LOD1",StringComparison.Ordinal)&&
                    !path.Contains("/s282_wheels_driving_"))continue;
                var filter=t.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=Native((string)p["mesh"]);
                t.gameObject.AddComponent<MeshRenderer>();
            }
        }
        foreach(JObject c in data["colliders"])
        {
            string path=(string)c["path"];
            if(!path.StartsWith("[colliders]/")||path.Contains("/[old]/")&&!(includeLegacyWalkable&&path.StartsWith("[colliders]/[walkable]/[old]/")))continue;
            var entry=nodes[path].First(n=>JToken.DeepEquals(n.Item2["matrix"],c["matrix"]));var t=entry.Item1;
            Collider collider;
            switch((string)c["type"])
            {
                case "BoxCollider":var box=t.gameObject.AddComponent<BoxCollider>();box.center=V(c["center"]);box.size=V(c["size"]);collider=box;break;
                case "MeshCollider":var mesh=t.gameObject.AddComponent<MeshCollider>();mesh.sharedMesh=Native((string)c["mesh"]);mesh.convex=(bool)c["convex"];collider=mesh;break;
                case "CapsuleCollider":var capsule=t.gameObject.AddComponent<CapsuleCollider>();capsule.center=V(c["center"]);capsule.radius=(float)c["radius"];capsule.height=(float)c["height"];capsule.direction=(int)c["direction"];collider=capsule;break;
                case "SphereCollider":var sphere=t.gameObject.AddComponent<SphereCollider>();sphere.center=V(c["center"]);sphere.radius=(float)c["radius"];collider=sphere;break;
                default:throw new Exception("Unexpected native collider");
            }
            collider.enabled=(bool)c["enabled"];
        }
        var doorSplitter=lms.GetType("LocoMeshSplitter.MeshSplitters.S282A.S282ASmokeboxDoorMeshSplitter",true);
        doorSplitter.GetMethod("Init",F).Invoke(null,null);
        foreach(int lod in new[]{0,1})
        {
            var splitter=lms.GetType("LocoMeshSplitter.MeshSplitters.S282A.S282ALOD"+lod+"MeshSplitter",true);
            var source=(GameObject)splitter.GetProperty("SplitLocoBodyLOD"+lod,F).GetValue(null);
            var clone=UnityEngine.Object.Instantiate(source,go.transform.Find("LocoS282A_Body/Static_LOD"+lod));
            clone.name="s282a_split_body(Clone)";clone.transform.localPosition=Vector3.forward*(lod==0?4.88f:4.885f);clone.SetActive(true);
            var doorSource=(GameObject)doorSplitter.GetProperty("SplitSmokeboxDoorBodyLOD"+lod,F).GetValue(null);
            var door=UnityEngine.Object.Instantiate(doorSource,clone.transform.parent);
            door.transform.localPosition=Vector3.forward*4.88f;
            door.SetActive(true);
            clone.transform.parent.Find(lod==0?"s282_locomotive_smokebox_door":"s282_locomotive_smokebox_door_LOD1").gameObject.SetActive(false);
        }
        return go;
    }
    static TrainCar Rig(GameObject template)
    {
        var go=UnityEngine.Object.Instantiate(template);go.SetActive(false);
        var car=go.AddComponent<TrainCar>();car.rb=go.AddComponent<Rigidbody>();car.rb.isKinematic=true;
        car.carLivery=ScriptableObject.CreateInstance<DV.ThingTypes.TrainCarLivery>();
        var logic=(DV.Logic.Job.Car)FormatterServices.GetUninitializedObject(typeof(DV.Logic.Job.Car));
        typeof(DV.Logic.Job.Car).GetField("carGuid",F).SetValue(logic,Guid.NewGuid().ToString());
        typeof(DV.Logic.Job.Car).GetField("length",F).SetValue(logic,13.56f);car.logicCar=logic;
        var front=go.transform.Find("[coupler front]").gameObject.AddComponent<Coupler>();
        var rear=go.transform.Find("[coupler rear]").gameObject.AddComponent<Coupler>();
        car.couplers=new[]{front,rear};front.train=rear.train=car;front.isFrontCoupler=true;
        var visual=go.transform.Find("[buffers]/BuffersAndChainRig").gameObject.AddComponent<VisualCouplerInit>();
        visual.chain=visual.transform.Find("ChainCoupler");visual.hoses=visual.transform.Find("hoses");front.visualCoupler=visual;
        // Native Bounds is initially cached before native Awake reparents groups.
        Set(car,"_bounds",TrainCarColliders.GetCollisionBounds(car));Set(car,"_interCouplerDistance",13.56f);
        var interior=Child(null,"[body recipe separate native interior]");Set(car,"interior",interior);
        foreach(string path in new[]{"[walkable]","[items]","[camera dampening]"})go.transform.Find("[colliders]/"+path).SetParent(interior,true);
        go.transform.Find("[colliders]/[collision]").SetParent(go.transform,true);
        visual.chain.SetParent(interior,true);visual.hoses.SetParent(interior,true);
        return car;
    }
    // 3.0.7.6 structural run (18 Nov 2026): 2-2-2-2-2 -> 2-6-6-2 and its rollback
    // were refused with "Native collision transform differs from its template:
    // [colliders]/[collision]/front" while no code had moved the box. The loco
    // stood at the recorded world pose below. Production must accept unchanged
    // boxes at any world pose and still refuse a real box move or rotation.
    internal static JObject farOriginEvidence;
    static void RunFarFromOriginValidation(GameObject template)
    {
        var recipe=Call("BodyLengthRecipe","Native",38);
        Check(recipe!=null,"2-2-2-2-2 body recipe is registered");
        // Local composition relies on native Awake's reparenting of [collision]
        // preserving its pose; the measured prefab has both groups at identity.
        foreach(string group in new[]{"[colliders]","[colliders]/[collision]"})
        {
            var g=template.transform.Find(group);
            Check(g!=null&&g.localPosition==Vector3.zero&&g.localRotation==Quaternion.identity&&g.localScale==Vector3.one,
                "Measured prefab "+group+" has the identity local pose: "+(g==null?"missing":g.localPosition+" "+g.localRotation+" "+g.localScale));
        }
        var car=Rig(template);var root=car.transform;
        var box=root.Find("[collision]/front");Check(box!=null,"Live front collision box is under the car");
        var stock=template.transform.Find("[colliders]/[collision]/front");
        var expected=template.transform.worldToLocalMatrix*stock.localToWorldMatrix;
        var recorded=new Vector3(157.846619f,113.307983f,667.684f);
        var recordedRotation=new Quaternion(-0.000388974731f,-0.08492138f,-0.00185570435f,-0.9963859f);
        var random=new System.Random(76);float Jitter(double scale)=>(float)((random.NextDouble()*2-1)*scale);
        var bands=new JArray();
        foreach(float scale in new[]{0f,1f,4f,8f})
        {
            int poses=0,worldFormulaOver=0;float worldFormulaMax=0f;
            for(int i=0;i<(scale==0f?1:1500);i++)
            {
                var position=scale==0f?Vector3.zero:recorded*scale+new Vector3(Jitter(.5),Jitter(.05),Jitter(.5));
                var rotation=scale==0f?Quaternion.identity:(recordedRotation*Quaternion.Euler(Jitter(.3),Jitter(180),Jitter(.3))).normalized;
                if(i==0&&scale==1f){position=recorded;rotation=recordedRotation;}
                root.SetPositionAndRotation(position,rotation);
                var world=root.worldToLocalMatrix*box.localToWorldMatrix;float error=0f;
                for(int e=0;e<16;e++)error=Math.Max(error,Math.Abs(world[e]-expected[e]));
                worldFormulaMax=Math.Max(worldFormulaMax,error);if(error>.0001f)worldFormulaOver++;
                Exception refused=null;try{Call(T("BodyLengthRecipe"),"Validate",recipe,root);}catch(Exception ex){refused=ex;}
                Check(refused==null,"Unchanged collision boxes validate at world pose "+position.ToString("F3")+" "+rotation.eulerAngles.ToString("F2")+
                    " (world-space formula error "+error.ToString("E2")+"): "+refused?.Message);
                poses++;
            }
            bands.Add(new JObject{["distanceM"]=(recorded*scale).magnitude,["poses"]=poses,["worldFormulaMaxError"]=worldFormulaMax,["worldFormulaOverTolerance"]=worldFormulaOver});
        }
        root.SetPositionAndRotation(recorded,recordedRotation);
        var position0=box.localPosition;var rotation0=box.localRotation;
        foreach(var move in new Action[]{
            ()=>box.localPosition=position0+Vector3.up*.001f,
            ()=>box.localPosition=position0+Vector3.forward*.001f,
            ()=>box.localRotation=rotation0*Quaternion.Euler(0f,.1f,0f),
            ()=>box.parent.localPosition+=Vector3.forward*.001f})
        {
            var parent0=box.parent.localPosition;move();
            Exception refused=null;try{Call(T("BodyLengthRecipe"),"Validate",recipe,root);}catch(Exception ex){refused=ex;}
            Check(refused is InvalidOperationException&&refused.Message.Contains("differs from its template"),"A moved or rotated collision box is still refused: "+refused?.Message);
            box.localPosition=position0;box.localRotation=rotation0;box.parent.localPosition=parent0;
        }
        Call(T("BodyLengthRecipe"),"Validate",recipe,root);checks++;
        farOriginEvidence=new JObject{["recordedPose"]=new JArray(recorded.x,recorded.y,recorded.z),["bands"]=bands};
        Mark("far-origin validation "+farOriginEvidence.ToString(Newtonsoft.Json.Formatting.None));
        UnityEngine.Object.DestroyImmediate(car.gameObject);
    }
    static Component Gear(TrainCar car,object owner,int id)
    {
        var runner=car.gameObject.AddComponent(T("WheelRearranger"));Set(runner,"loco",car);
        if(id==36||id==0||id==34)
        {
            if(id==0||id==34)
            {
                // Existing Show4Drivers/Show6Drivers geometry (delivery pipe fitted as FitAirPumpOutputPipe), before the new
                // short-body delta. This lift was missing in the first fixture.
                float lift=id==0 ? .30f : .21f;
                foreach(int lod in new[]{0,1})
                {
                    var root=car.transform.Find("LocoS282A_Body/Static_LOD"+lod+"/s282a_split_body(Clone)");
                    foreach(string name in new[]{"s282a_cylinder_l","s282a_cylinder_r","s282a_cylinder_cocks"})root.Find(name).localPosition=Vector3.up*lift;
                    if(lod==0)
                    {
                        foreach(string name in new[]{"s282a_air_tank_l","s282a_air_tank_r"})root.Find(name).localPosition=Vector3.back*.1f;
                        foreach(string name in new[]{"s282a_air_pump","s282a_air_pump_input_pipe"})root.Find(name).localPosition=Vector3.forward*.07f;
                        var pipe=root.Find("s282a_air_pump_output_pipe");float PipeRear(out float front){var b=pipe.GetComponent<MeshFilter>().sharedMesh.bounds;float r=float.MaxValue;front=float.MinValue;for(int i=0;i<8;i++){var c=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);float z=car.transform.InverseTransformPoint(pipe.TransformPoint(c)).z;r=Mathf.Min(r,z);front=Mathf.Max(front,z);}return r;}float rear=PipeRear(out float tip);pipe.localScale=new Vector3(1,1,(tip-rear+.17f)/(tip-rear));pipe.position+=car.transform.TransformVector(Vector3.forward*(rear-.1f-PipeRear(out _)));
                        foreach(string name in new[]{"s282a_crosshead_guide_l","s282a_crosshead_guide_r"})
                        {var guide=root.Find(name);guide.localPosition=new Vector3(0,lift,id==0?-1:0);if(id==0)guide.localScale=new Vector3(-1,1,1.25f);}
                    }
                }
            }
            return runner;
        }
        var body=car.transform.Find("LocoS282A_Body/MovingParts_LOD0");
        Set(runner,"articulatedFrontFrame",Child(body,"[recipe layout frame]"));
        Set(runner,"rearBogie",car.transform.Find("Axle_R/bogie_car"));
        Set(runner,"lfCylinder",car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_cylinder_l"));
        string[] names={"firstLeftDriveWheel","secondLeftDriveWheel","thirdLeftDriveWheel","fourthLeftDriveWheel","fifthLeftDriveWheel","sixthLeftDriveWheel"};
        var drive=body.Find("LocoS282A_Drivetrain L");
        for(int i=0;i<names.Length;i++)
        {
            var wheel=i<4?drive.Find("s282_wheels_driving_"+(i+1)):Child(drive,"[fixture prepared extra driver "+i+"]");
            if(i>=4)wheel.localPosition=new Vector3(0,.71f,i==4?1.65f:.1f);Set(runner,names[i],wheel);
        }
        string measure=id==39?"Measure4144":"MeasureBigMallet";
        object[] args=id==39?Array.Empty<object>():new[]{Enum.ToObject(T("WheelArrangementType"),id),(object)false};
        var layout=Call(T("WheelRearranger"),measure,runner,args);float extended=(float)Get(layout,"Scale");
        var appliedField=owner.GetType().GetField("applied",F);var saved=appliedField.GetValue(owner);appliedField.SetValue(owner,null);
        var stock=Call(T("WheelRearranger"),measure,runner,args);appliedField.SetValue(owner,saved);
        Near(extended,(float)Get(stock,"Scale"),"Body length does not change engine scale: "+id);
        foreach(var field in layout.GetType().GetFields(F).Where(f=>f.FieldType==typeof(float)))
            Near((float)field.GetValue(layout),(float)field.GetValue(stock),"Body length retains engine layout "+field.Name);
        Check(extended<1&&extended>.4f,"Extended engine scale remains in its native supported range");
        return runner;
    }
    static JObject Geometry(TrainCar car,int id)
    {
        var meshes=new JArray();
        var names=new HashSet<string>{"s282a_body","s282a_air_tank_l","s282a_air_tank_r","s282a_cylinder_l","s282a_cylinder_r",
            "s282a_cylinder_cocks","s282a_crosshead_guide_l","s282a_crosshead_guide_r","s282a_dry_pipe_l","s282a_dry_pipe_r",
            "s282a_running_boards","s282a_front_boiler_support","s282a_pilot_frame","s282a_pilot_tubes","s282a_pilot","s282a_toolbox",
            "s282a_air_pump","s282a_air_pump_input_pipe","s282a_air_pump_output_pipe","s282a_air_pump_to_air_tank_l_pipe",
            "s282a_frame_left","s282a_frame_right","s282a_frame_box_front","s282a_handrail_f","s282a_handrail_l","s282a_handrail_r"};
        void Add(Mesh mesh,Transform part,int lod,string name,bool active)
        {
            var matrix=car.transform.worldToLocalMatrix*part.localToWorldMatrix;var v=mesh.vertices;var tri=mesh.triangles;
            var used=tri.Distinct().ToArray();var ids=used.Select((old,i)=>new{old,i}).ToDictionary(p=>p.old,p=>p.i);
            meshes.Add(new JObject{["lod"]=lod,["part"]=name,["active"]=active,
                ["vertices"]=new JArray(used.Select(i=>{var p=matrix.MultiplyPoint3x4(v[i]);return (JToken)new JArray(p.x,p.y,p.z);})),
                ["triangles"]=new JArray(tri.Select(i=>ids[i]))});
        }
        foreach(int lod in new[]{0,1})
        {
            var root=car.transform.Find("LocoS282A_Body/Static_LOD"+lod+"/s282a_split_body(Clone)");
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))if(names.Contains(f.name)&&f.sharedMesh!=null)Add(f.sharedMesh,f.transform,lod,f.name,f.gameObject.activeSelf);
        }
        foreach(int lod in new[]{2,3})
        {var f=car.transform.Find("LocoS282A_Body/Static_LOD"+lod+"/s282_locomotive_body_LOD"+lod).GetComponent<MeshFilter>();Add(f.sharedMesh,f.transform,lod,f.name,true);}
        foreach(string group in new[]{"[walkable]","[items]","[camera dampening]"})
        {
            var root=(Transform)Call("BodyLengthLayout","Resolve",car.transform,"[colliders]/"+group);
            foreach(var c in root.GetComponentsInChildren<MeshCollider>(true).Where(c=>c.name=="MeshCollider"||c.name=="Exterior"))Add(c.sharedMesh,c.transform,-1,group,true);
        }
        return new JObject{["id"]=id,["meshes"]=meshes};
    }
    public static IEnumerator Run(string output)
    {
        progressPath=Path.Combine(Path.GetDirectoryName(output),"progress.txt");Mark("start");
        string bin=Path.GetDirectoryName(typeof(BodyRecipeProbe).Assembly.Location);
        var config=JObject.Parse(File.ReadAllText(Path.Combine(bin,"recipe-config.json")));
        var inspect=InspectBodyNative.Run(Path.Combine(Path.GetDirectoryName(output),"inspect.json"));while(inspect.MoveNext())yield return inspect.Current;
        if(config["cc"]!=null)
        {
            foreach(string dependency in new[]{"DVLangHelper.Data.dll","DVLangHelper.Runtime.dll"})Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName((string)config["cc"]),"DVLangHelper",dependency));
            foreach(string dependency in new[]{"CarChanger.Common.dll","CarChanger.Game.dll"})Assembly.LoadFrom(Path.Combine((string)config["cc"],dependency));
        }
        core=Assembly.LoadFrom((string)config["core"]);lms=Assembly.LoadFrom(Path.Combine((string)config["lms"],"LocoMeshSplitter.dll"));
        data=JObject.Parse(File.ReadAllText((string)config["native"]));
        T("Main").GetProperty("ModPath",F).GetSetMethod(true).Invoke(null,new object[]{(string)config["mod"]+Path.DirectorySeparatorChar});
        var logger=T("Main").GetProperty("Logger",F);logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"BodyRecipeFixture"})});
        var finder=FormatterServices.GetUninitializedObject(T("MeshFinder"));
        Set(finder,"bodyExports",new Dictionary<string,Mesh>());T("MeshFinder").GetField("_instance",F).SetValue(null,finder);
        var paths=Activator.CreateInstance(T("MeshExportPaths"),F,null,new object[]{(string)config["mod"],Directory.GetParent((string)config["managed"]).FullName},null);
        T("MeshFinder").GetField("exportPaths",F).SetValue(null,paths);
        var harmony=new Harmony("s282.body.measured.recipes.fixture");
        harmony.Patch(T("S282Target").GetMethod("IsCanonical",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical",F)));
        includeLegacyWalkable=(bool?)config["legacyWalkableOnly"]==true;
        var template=Template();Call("BodyLengthRecipe","RegisterNative",template);Mark("template ready");
        if (!string.IsNullOrEmpty((string)config["pilotLab"]))
        {
            var pilot = RunPilotCases(template, (string)config["pilotLab"], output);
            while (pilot.MoveNext()) yield return pilot.Current;
            yield break;
        }
        if(includeLegacyWalkable)
        {
            var legacy=RunLegacyWalkableCases(template);while(legacy.MoveNext())yield return legacy.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,
                ["scope"]="Actual candidate prepare/apply/assert/restore of measured native [walkable]/[old] colliders for every body arrangement in Unity, aligned and recorded 3.0.4 poses. Does not run ZCouplers or DV gameplay."}.ToString());
            yield break;
        }
        if((bool?)config["longMapOnly"]==true)
        {
            var longMap=RunLongMapCases(template);while(longMap.MoveNext())yield return longMap.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["longMap"]=longMapEvidence,
                ["scope"]="Actual candidate dimension transaction and early body restoration on measured native rigs in Unity at raw long-map coordinates. No DV world load or gameplay acceptance."}.ToString());yield break;
        }
        RunFarFromOriginValidation(template);
        if((bool?)config["tenderOnly"]==true)
        {
            var tenders=RunTenderCases(template);while(tenders.MoveNext())yield return tenders.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,
                ["scope"]="Actual candidate tender readiness, placement, native joint and hose preservation, rollback and refusal checks on measured native rigs in Unity. No DV gameplay or live settling acceptance."}.ToString());yield break;
        }
        if((bool?)config["contactFramesOnly"]==true)
        {
            var frames=RunContactFrameCases(template);while(frames.MoveNext())yield return frames.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,
                ["scope"]="Actual body contact preparation/apply/restore on measured native colliders in Unity. Aligned and recorded 3.0.4 root/interior poses; true rotated-box rejection retained. No gameplay acceptance."}.ToString());
            yield break;
        }
        if((bool?)config["transitionsOnly"]==true)
        {
            var transitions=RunBodyTransitionCases(template,harmony);while(transitions.MoveNext())yield return transitions.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,
                ["scope"]="Actual body ownership/presentation/tender lifecycle in native Unity with measured geometry; repeated transitions in production order. Constructed track and simulation boundaries; no DV gameplay acceptance."}.ToString());
            yield break;
        }
        if((bool?)config["physicsOnly"]==true||(bool?)config["massOnly"]==true)
        {
            if((bool?)config["massOnly"]!=true)CheckInspectionPivots();
            var fleet=new JArray();var physicsRun=RunFleetPhysicsCases(template,harmony,fleet,(bool?)config["massOnly"]==true);
            while(physicsRun.MoveNext())yield return physicsRun.Current;
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["fleetPhysics"]=fleet,
                ["scope"]=(bool?)config["massOnly"]==true?"Actual candidate stock component formula and native mass controller; constructed simulation/bogie boundaries. Mass section only; no full-conversion/gameplay acceptance.":"Actual candidate component formula, native boiler vessel and mass controller; constructed simulation/bogie boundaries. Fleet body/capacity profiles; no full conversion, animation or gameplay acceptance."}.ToString());
            yield break;
        }
        if((bool?)config["compatibilityOnly"]==true)
        {
            RunCruzCases(template,Directory.GetParent((string)config["managed"]).Parent.FullName);
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["scope"]="Actual candidate and installed Car Changer lifecycle; constructed config/replacement rigs; reapply queue counted at explicit fixture boundary. Compatibility section only."}.ToString());
            yield break;
        }
        foreach(string name in new[]{"s282_body_player_collider","s282_body_item_collider","s282_locomotive_body_LOD3"})
        {
            var source=nativeMeshes.Values.Single(m=>m.name==name);
            var gpu=UnityEngine.Object.Instantiate(source);gpu.name=name;gpu.UploadMeshData(true);
            Check(!gpu.isReadable,"Private fixture input is GPU-only: "+name);
            var readable=(Mesh)Call(T("MeshFinder"),"ReadableBodyMesh",finder,gpu);
            Check(readable.isReadable&&readable.vertexCount>0,"Existing exporter supplies readable native body geometry");
            Check((readable.bounds.min-source.bounds.min).magnitude<.001f&&(readable.bounds.max-source.bounds.max).magnitude<.001f,"Native body export retains measured bounds: "+name);
            UnityEngine.Object.Destroy(gpu);
        }
        var observations=new JArray();
        foreach(int id in new[]{36,0,34,10,39,46})
        {
            Mark("body "+id);
            var car=Rig(template);float delta=id==10?0:(float)Call("BodyPhysicsProfile","Delta",id); // production value (34 is -2.276 since 6ff56545 shortened the Mogul)
            Mark("body rig ready "+id);
            var anchors=car.FrontCouplerAnchor.localPosition;var rear=car.RearCouplerAnchor.localPosition;
            var sourceMeshes=car.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f,f=>f.sharedMesh);
            var recipe=Call("BodyLengthRecipe","Native",id);
            if(id==10){Check(recipe==null,"Stock has no deforming physical recipe");Near(car.InterCouplerDistance,13.56f,"Stock distance");}
            else
            {
                Check(recipe!=null,"Measured shipping recipe exists: "+id);
                var preserved=car.GetComponentsInChildren<Transform>(true).Where(t=>t.IsChildOf(car.transform.Find("Axle_F"))||t.IsChildOf(car.transform.Find("Axle_R"))||t.name.Contains("Drivetrain")).ToDictionary(t=>t,t=>Tuple.Create(t.localPosition,t.localScale));
                var cab=Child(car.interior,"[fixture loaded cab]");Set(car,"loadedInterior",cab.gameObject);
                // The rig has no ECS entity for the native UnloadInterior; block the native
                // reload here and test the in-place build (LoadingInterior) directly below.
                car.blockInteriorLoading=true;
                var ext=Child(car.interior,"[fixture external]");Set(car,"loadedExternalInteractables",ext.gameObject);
                var controls=Child(ext,"Interactables");var window=Child(controls,"WindowL");window.localPosition=new Vector3(1,2,.809f);
                var interiorBody=car.interior.gameObject.AddComponent<Rigidbody>();interiorBody.isKinematic=true;
                var windowBody=Child(window,"C_WindowL").gameObject.AddComponent<Rigidbody>();windowBody.useGravity=false;
                var hinge=windowBody.gameObject.AddComponent<HingeJoint>();hinge.connectedBody=interiorBody;
                var hingeAnchor=hinge.connectedAnchor;
                var compressor=Child(controls,"C_BrakeCompressor");compressor.localPosition=new Vector3(1,2,9.919f);
                var chainPosition=car.frontCoupler.visualCoupler.chain.position;var interiorPosition=car.interior.position;
                var audio=Child(car.interior,"LocoS282A_Audio(Clone)");var engineAudio=Child(audio,"[sim] Engine");
                var fireAudio=Child(engineAudio,"Fire");var layeredFire=Child(Child(fireAudio,"Fire_Layered"),"fireWeakSource");
                var bellAudio=Child(engineAudio,"Bell_Layered");var fixedAudio=Child(engineAudio,"Wheels");
                var whistleAudio=Child(engineAudio,"Whistle");
                var safetyAudio=Child(engineAudio,"SteamSafetyRelease");
                var owner=Call("BodyLengthRestoration","RestoreEarly",car,recipe);
                Mark("body physical ready "+id);
                Near(cab.localPosition.z,0,"Loaded cab is never slid: it is rebuilt in place");Near(window.localPosition.z,.809f-delta,"Rear external control follows cab");
                Near(hinge.connectedAnchor.z,hingeAnchor.z-delta,"Existing native window hinge follows cab");
                Near(windowBody.position.z,.809f-delta,"Window rigidbody follows coherent root exactly once");
                Near(compressor.localPosition.z,9.919f,"Front compressor control stays fixed");
                Near(fireAudio.localPosition.z,-delta,"Coherent fire audio follows cab");Near(layeredFire.localPosition.z,0,"Layered fire source retains parent-relative pose");
                // Independent mirror of the measured extension strips.
                var slices = new[] { (2.160f, 2.300f), (2.500f, 2.790f), (3.045f, 3.100f),
                    (4.907f, 5.017f), (5.660f, 5.720f), (5.928f, 6.096f),
                    (8.220f, 8.610f), (9.092f, 9.159f), (9.245f, 9.285f) };
                float width=slices.Sum(s=>s.Item2-s.Item1);
                float Extended(float z)=>z-delta+delta*slices.Sum(s=>Mathf.Clamp(z-s.Item1,0f,s.Item2-s.Item1))/width;
                // Shortening sets the bell back another 0.3 m beyond 1.5 m.
                float bellShift=delta>0f?Extended(5.39f)-5.39f:-delta+(delta<-1.5f?-.3f:0);
                float whistleShift = delta > 0f ? Extended(4.49f) - 4.49f : -delta;
                Near(bellAudio.localPosition.z,bellShift,"Bell audio follows fitting");Near(fixedAudio.localPosition.z,0,"Wheel audio stays fixed");
                Near(whistleAudio.localPosition.z, whistleShift, "Whistle audio follows fitting");
                Near(safetyAudio.localPosition.z, whistleShift, "Safety valve audio follows the same rigid boiler span");
                Check(car.interior.position==interiorPosition&&car.frontCoupler.visualCoupler.chain.position==chainPosition,"Interior parent and front coupling mounts stay fixed");
                Near(car.InterCouplerDistance,13.56f+delta,"Measured physical coupling distance");Near(car.logicCar.length,car.InterCouplerDistance,"Native logic length follows anchors");
                Check(car.FrontCouplerAnchor.localPosition==anchors,"Front anchor fixed");Near(car.RearCouplerAnchor.localPosition.z,rear.z-delta,"Rear anchor follows body");
                var front=car.FrontCouplerAnchor.localPosition;
                // Resize uses Unity's deferred Destroy for scratch meshes.
                // Let the player finish that frame before the next resize.
                yield return null;Mark("body physical cleanup "+id);

                var layout=Get(recipe,"Layout");var presentation=Call("BodyLengthPresentation","Begin",car,layout);
                Mark("body presentation ready "+id);
                foreach(var filter in car.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.sharedMesh.name.StartsWith("Rearranged body")))
                {
                    var mesh=filter.sharedMesh;Check(mesh.vertexCount>0,"Native resized mesh nonempty");
                    foreach(var v in mesh.vertices)Check(!float.IsNaN(v.z)&&!float.IsInfinity(v.z),"Finite native body output");
                    Check(mesh.normals.Length==mesh.vertexCount,"Native body normal stream retained");
                    Check(mesh.subMeshCount==sourceMeshes[filter].subMeshCount,"Native material slots retained");
                    // Coarse bodies also contain fixed suspension/chassis. Their
                    // low rear bracket can set the whole-mesh minimum after
                    // shortening; measure the roof/barrel band for body extent.
                    float minHeight=filter.name.Contains("body_LOD")?2.5f:float.NegativeInfinity;
                    var original=sourceMeshes[filter];var before=UsedBounds(original,filter.transform,car.transform,minHeight);var after=UsedBounds(mesh,filter.transform,car.transform,minHeight);
                    float Expected(float z)=>delta>0f?Extended(z):(z<=5.65f?z:z>=8.55f?z+delta:5.65f+(z-5.65f)*(2.9f+delta)/2.9f)-delta;
                    float lo=Expected(before.min.z),hi=Expected(before.max.z);
                    // The sand dome sits within a rigid stretch of the barrel.
                    // Shortening: 5.65..6.20 and 6.32..8.55 shrink in proportion to their lengths.
                    float DomeShift()
                    {
                        if(delta>0f)return Extended(7.1785125f)-7.1785125f;
                        float rs=delta*(.55f/(.55f+2.23f)),z=7.1785125f+rs;
                        return 6.32f+rs+(z-6.32f-rs)*(2.23f+delta-rs)/2.23f-7.1785125f-delta;
                    }
                    if(filter.name=="s282a_sand_dome"){float shift=DomeShift();lo=before.min.z+shift;hi=before.max.z+shift;}
                    if(filter.name=="s282a_bell"){lo=before.min.z+bellShift;hi=before.max.z+bellShift;}
                    if(filter.name=="s282a_bell_air_line"&&delta<0f){lo=before.min.z-delta;hi=before.max.z-delta+(delta<-1.5f?-.3f:0);}
                    // Since 17b26450 (14 Dec 2026) every articulated layout replaces the native saddle plate
                    // with the built front girder (BodyLengthMesh.BuildTrucklessGirder). Independent mirror of
                    // its authored extent: the top girder from 8.32 m, the sole cap to 10.55 m, moved with
                    // the smokebox by BodyAdvance. PilotProbe checks the girder's fit to the swinging pilot.
                    bool girderSupport=filter.name=="s282a_front_boiler_support"&&(bool)Call("WheelArrangement","UsesArticulatedGirder",id);
                    if(girderSupport){float advance=(float)Get(layout,"BodyAdvance");lo=8.32f+advance;hi=10.55f+advance;}
                    if(filter.name=="s282a_body"&&delta<0)
                    {
                        // Fixed rear wheel/suspension islands can still set the
                        // whole-body minimum. Measure the narrow frame bars,
                        // rather than declaring the wheel support an overhang.
                        var toCar=car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                        var vv=mesh.vertices;var bars=mesh.triangles.Distinct().Select(i=>toCar.MultiplyPoint3x4(vv[i]))
                            .Where(v=>Mathf.Abs(v.x)>.09f&&Mathf.Abs(v.x)<.20f&&v.y>.73f&&v.y<.86f).ToArray();
                        Check(bars.Length>0&&bars.Min(v=>v.z)>=-1.37f-delta,"Short rear frame bars end at rear coupling");
                    }
                    // Girder layouts shorten the pilot rib's long rear return (BodyLengthMesh.FitTrucklessNose), so
                    // the pilot's rear is the deck's; PilotProbe checks the pilot against the swinging front engine.
                    else if(!(filter.name.StartsWith("s282a_pilot")&&(bool)Call("WheelArrangement","UsesArticulatedGirder",id)))
                        Near(after.min.z,lo,"Native body part rear envelope: "+filter.name);
                    Near(after.max.z,hi,"Native body part front envelope: "+filter.name);
                    var fullBefore=UsedBounds(original,filter.transform,car.transform);var fullAfter=UsedBounds(mesh,filter.transform,car.transform);
                    if(girderSupport)
                    {
                        // The girder's own section: sole 2 x 0.67 m wide, from the sole underside (1.095 m) to the top girder (1.89 m).
                        Near(fullAfter.size.x,1.34f,"Front girder width");Near(fullAfter.min.y,1.095f,"Front girder sole underside");Near(fullAfter.max.y,1.89f,"Front girder top");
                    }
                    else{Near(fullAfter.size.x,fullBefore.size.x,"Native body width retained");Near(fullAfter.size.y,fullBefore.size.y,"Native body height retained");}
                    if(delta>0&&filter.name=="s282a_body")
                    {
                        var matrix=car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                        var outputPoints=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
                        var cells=outputPoints.GroupBy(v=>((int)Math.Floor(v.x*10000),(int)Math.Floor(v.y*10000),(int)Math.Floor(v.z*10000)))
                            .ToDictionary(g=>g.Key,g=>g.ToArray());
                        var sourcePoints=original.vertices;
                        var opening=original.triangles.Distinct().Select(i=>matrix.MultiplyPoint3x4(sourcePoints[i]))
                            .Where(v=>v.z>=6.42f&&v.z<=7.94f&&v.y>3f).ToArray();
                        Check(opening.Length>0,"Measured native dome opening vertices present");
                        foreach(var point in opening)
                        {
                            var wanted=point+Vector3.forward*(float)Get(layout,"SandShift");
                            int x=(int)Math.Floor(wanted.x*10000),y=(int)Math.Floor(wanted.y*10000),z=(int)Math.Floor(wanted.z*10000);bool found=false;
                            for(int a=-1;a<=1&&!found;a++)for(int b=-1;b<=1&&!found;b++)for(int c=-1;c<=1&&!found;c++)
                                if(cells.TryGetValue((x+a,y+b,z+c),out var candidates))found=candidates.Any(v=>(v-wanted).sqrMagnitude<1e-8f);
                            Check(found,"Extended boiler opening retains native rigid footprint under dome");
                        }
                    }
                    for(int channel=0;channel<8;channel++)
                    {var oldUV=new List<Vector4>();var newUV=new List<Vector4>();original.GetUVs(channel,oldUV);mesh.GetUVs(channel,newUV);if(oldUV.Count!=0)Check(newUV.Count==mesh.vertexCount,"Native body UV channel retained");}
                }
                var runner=Gear(car,owner,id);
                Mark("body meshes verified "+id);
                yield return null;Mark("body presentation cleanup "+id);
                foreach(var pose in preserved)Check(pose.Key.localPosition==pose.Value.Item1&&pose.Key.localScale==pose.Value.Item2,"Body change retains native bogie/drive placement and scale");

                var split=car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)");
                var fittingPoses=new Dictionary<Transform,Vector3>();
                var cabPoses=new Dictionary<Transform,Vector3>();
                var whistlePoses = new Dictionary<Transform, Vector3>();
                foreach(int lod in new[]{0,1})foreach(string name in new[]{"s282a_air_tank_l","s282a_air_tank_r","s282a_air_pump","s282a_air_pump_input_pipe"})
                {var part=car.transform.Find("LocoS282A_Body/Static_LOD"+lod+"/s282a_split_body(Clone)/"+name);fittingPoses.Add(part,part.localPosition);}
                foreach(int lod in new[]{0,1})
                {
                    var body = car.transform.Find("LocoS282A_Body/Static_LOD" + lod + "/s282a_split_body(Clone)");
                    var part = body.Find("s282a_cab");
                    cabPoses.Add(part, part.position);
                    var whistle = body.Find("s282a_whistle");
                    whistlePoses.Add(whistle, whistle.position);
                }
                foreach (string name in new[] { "Whistle", "SteamSafetyRelease" })
                {
                    var steam = car.transform.Find("LocoS282A_Particles/" + name);
                    if (steam != null) whistlePoses.Add(steam, steam.position);
                }
                Call(T("WheelRearranger"),"FinishBodyFittings",runner,presentation,layout);
                foreach(var pose in fittingPoses)Check((pose.Key.localPosition-pose.Value).sqrMagnitude<1e-8f,"Body length retains front reservoir/compressor poses");
                foreach(var pose in cabPoses)Check((pose.Key.position-(pose.Value-car.transform.TransformVector(Vector3.forward*delta))).sqrMagnitude<1e-8f,"Cab overhang follows body delta with unchanged bogies");
                foreach (var pose in whistlePoses)
                    Near(car.transform.InverseTransformVector(pose.Key.position - pose.Value).z, whistleShift, "Whistle fitting or steam follows the barrel");
                Mark("body export start "+id);
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"arranged-"+id+".json"),Geometry(car,id).ToString(Newtonsoft.Json.Formatting.None));
                Mark("body export complete "+id);
                Call("BodyLengthRestoration","CompletePresentation",car,id);Call("BodyLengthRestoration","CompletePresentation",car,id);
                Check(car.FrontCouplerAnchor.localPosition==front,"Presentation does not reapply length");
                Call(T("BodyLengthRestoration"),"AssertCommitted",owner);
                var replacement=Child(car.interior,"[fixture reloaded cab]");Set(car,"loadedInterior",replacement.gameObject);
                Call("BodyLengthCab","Refresh",car);Call("BodyLengthCab","Refresh",car);
                Near(replacement.localPosition.z,0,"Reloaded cab is never slid by the scan");
                var lateBody=Child(replacement,"[fixture late native control]").gameObject.AddComponent<Rigidbody>();lateBody.useGravity=false;
                lateBody.transform.localPosition=Vector3.forward*.25f;
                var lateJoint=lateBody.gameObject.AddComponent<HingeJoint>();lateJoint.connectedBody=interiorBody;
                Call("BodyLengthCab","Refresh",car);
                Near(lateJoint.connectedAnchor.z,.25f,"Cab interior joint keeps its native anchor");
                Check(lateJoint.autoConfigureConnectedAnchor&&!(bool)Call("BodyLengthCab","OwnsJoint",car,lateJoint),"Cab interior joint is never edited or owned");
                // In-place build: the native LoadInterior instantiates the prefab at the cab's
                // moved place, and the shared prefab is put back afterwards.
                {
                    var patch=T("BodyLengthCab").GetNestedType("LoadingInterior",BindingFlags.NonPublic);
                    var prefab=new GameObject("[fixture interior prefab]");prefab.transform.localPosition=new Vector3(.1f,.2f,.3f);
                    car.carLivery.interiorPrefab=prefab;Set(car,"loadedInterior",null);car.blockInteriorLoading=false;
                    var args=new object[]{car,null};patch.GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
                    float rearShift=(float)Get(layout,"RearShift");
                    Near(prefab.transform.localPosition.z,.3f+rearShift,"Interior prefab is instantiated at the cab's moved place");
                    Near((float)Get(car.GetComponent(T("BodyLengthCab")),"interiorShift"),rearShift,"Loaded interior records the shift it was built at");
                    patch.GetMethod("Finalizer",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{args[1],null});
                    Check(prefab.transform.localPosition==new Vector3(.1f,.2f,.3f),"Shared interior prefab is put back after the build");
                    Set(car,"loadedInterior",replacement.gameObject);car.blockInteriorLoading=true;car.carLivery.interiorPrefab=null;
                    UnityEngine.Object.Destroy(prefab);
                }
                var dummy=Child(car.interior,"[fixture dummy]");Set(car,"loadedDummyExternalInteractables",dummy.gameObject);
                var dummyControls=Child(dummy,"Interactables");var dummyWindow=Child(dummyControls,"WindowR");dummyWindow.localPosition=Vector3.forward*.809f;
                Call("BodyLengthCab","Refresh",car);Near(dummyWindow.localPosition.z,.809f-delta,"Dummy cab control receives rear offset");
                var payload=(JObject)Call("BodyLengthRestoration","SaveApplied",car,new JObject{["version"]=1,["arrangement"]=id});
                Check(ReferenceEquals(recipe,Call("BodyLengthRecipe","Read",payload)),"Real recipe save/read identity");
                Call(T("BodyLengthPresentation"),"Suspend",presentation);
                foreach(var pose in fittingPoses)Check((pose.Key.localPosition-pose.Value).sqrMagnitude<1e-8f,"Fitting owner restores its pre-application pose");
                Call(T("BodyLengthRestoration"),"RestoreStock",owner);
                Near(replacement.localPosition.z,0,"Loaded cab restores original pose");Near(dummyWindow.localPosition.z,.809f,"Dummy restores original pose");
                Near(hinge.connectedAnchor.z,hingeAnchor.z,"Native window hinge anchor restores");
                Near(lateJoint.connectedAnchor.z,.25f,"Late native joint restores stock anchor");
                Near(fireAudio.localPosition.z,0,"Cab audio restores original pose");Near(bellAudio.localPosition.z,0,"Bell audio restores original pose");
                Near(whistleAudio.localPosition.z, 0, "Whistle audio restores original pose");
                Near(safetyAudio.localPosition.z, 0, "Safety valve audio restores original pose");
                Near(car.logicCar.length,13.56f,"Exact original stock length restored");
                Check(car.FrontCouplerAnchor.localPosition==anchors,"Original front anchor restored");
                Check(car.RearCouplerAnchor.localPosition==rear,"Original rear anchor restored");
                foreach(var pair in sourceMeshes)Check(pair.Key.sharedMesh==pair.Value,"Original native mesh reference restored");
                var again=Call("BodyLengthRestoration","RestoreEarly",car,recipe);Call(T("BodyLengthRestoration"),"AssertCommitted",again);
                var audioPool=Child(null,"[fixture audio pool]");audio.SetParent(audioPool,false);
                car.Fire_OnCarAboutToBeDestroyed();Near(fireAudio.localPosition.z,0,"Native deletion restores pooled audio child poses");
                Near(bellAudio.localPosition.z,0,"Native deletion restores pooled bell poses");
                Call("BodyLengthRestoration","ResetForPool",car);Near(car.logicCar.length,13.56f,"Pool restore uses real recipe baseline");
                UnityEngine.Object.Destroy(audioPool.gameObject);
            }
            observations.Add(new JObject{["id"]=id,["deltaM"]=delta,["couplingDistanceM"]=13.56f+delta});
            UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
            yield return null;Mark("body complete "+id);
        }
        Mark("tender start");var tenderRun=RunTenderCases(template);while(tenderRun.MoveNext())yield return tenderRun.Current;Mark("tender complete");
        Mark("seating start");var seatRun=RunLoadSeatingCases(template);while(seatRun.MoveNext())yield return seatRun.Current;Mark("seating complete");
        Mark("Cruz start");RunCruzCases(template,Directory.GetParent((string)config["managed"]).Parent.FullName);yield return null;Mark("Cruz complete");
        var physics=new JArray();Mark("fleet start");var fleetRun=RunFleetPhysicsCases(template,harmony,physics);
        while(fleetRun.MoveNext())yield return fleetRun.Current;Mark("fleet complete");
        File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["recipes"]=observations,["fleetPhysics"]=physics,
            ["scope"]="Actual production DLL; original locally measured B99 hierarchy/mesh geometry and LMS runtime splits in private Unity/Mono. Modern groups explicitly reparented as native Awake does. Native shape, dimension, lifecycle, save and extended engine-solver checks. No sim/animator/full-conversion or DV gameplay acceptance."}.ToString());
    }
}
