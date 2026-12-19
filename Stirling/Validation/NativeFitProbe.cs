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

// Reuses the established exact-native body fixture. The car stays inactive:
// no TrainCar Awake, simulator, save, radio, or game session is started.
public static class StirlingNativeProbe
{
    public static IEnumerator Run(string output) => BodyRecipeProbe.RunStirling(output);
}
public static partial class BodyRecipeProbe
{
    static readonly Dictionary<string,Material> fitMaterials = new Dictionary<string,Material>();
    static JObject fitMaterialData;
    static Material FitMaterial(string id)
    {
        if(fitMaterials.TryGetValue(id,out var material))return material;
        material=new Material(Shader.Find("Hidden/InternalErrorShader")){name="native:"+id};
        fitMaterials.Add(id,material);return material;
    }
    static void AddNativeVisuals(GameObject template,JObject attributes)
    {
        foreach(JObject node in data["nodes"])
        {
            string path=(string)node["path"];var part=template.transform.Find(path);
            if(part==null)part=template.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==path.Substring(path.LastIndexOf('/')+1));
            if(part==null)continue;
            foreach(var raw in node["parts"].Where(p=>(string)p["type"]=="MeshFilter"))
            {
                string key=(string)raw["mesh"];var mesh=Native(key);var attrs=attributes[key];
                if(attrs["uv"] is JArray uv && uv.Count==mesh.vertexCount)mesh.uv=uv.Select(p=>new Vector2((float)p[0],(float)p[1])).ToArray();
                if(attrs["normals"] is JArray normals && normals.Count==mesh.vertexCount)mesh.normals=normals.Select(V).ToArray();
                var filter=part.GetComponent<MeshFilter>()??part.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=part.GetComponent<MeshRenderer>()??part.gameObject.AddComponent<MeshRenderer>();
                var binding=fitMaterialData["bindings"].FirstOrDefault(p=>(string)p["path"]==path);
                renderer.sharedMaterials=binding!=null?binding["materials"].Select(p=>FitMaterial((string)p)).ToArray():new[]{FitMaterial("380")};
            }
        }
        foreach(var filter in template.GetComponentsInChildren<MeshFilter>(true))
        {
            if(filter.name.StartsWith("s282a_"))filter.GetComponent<Renderer>().sharedMaterial=FitMaterial("380");
            if(filter.name=="s282_locomotive_body"||filter.name=="s282_locomotive_body_LOD1")filter.GetComponent<Renderer>().enabled=false;
        }
    }
    static void SeedExplosion(TrainCar car,Assembly cc)
    {
        var type=cc.GetType("CarChanger.Game.Components.CarChangerExplosionManager",true);
        var manager=car.gameObject.AddComponent(type);type.GetField("_explodeParent",F).SetValue(manager,Child(car.transform,"[car changer explosion stuff]"));
        var handler=car.gameObject.AddComponent<ExplosionModelHandler>();
        var field=typeof(ExplosionModelHandler).GetField("materialSwaps",F);var entryType=field.FieldType.GetElementType();
        var swap=Activator.CreateInstance(entryType);Set(swap,"swapMaterial",FitMaterial("372"));
        Set(swap,"affectedGameObjects",new[]{car.transform.Find("LocoS282A_Body").gameObject});
        var array=Array.CreateInstance(entryType,1);array.SetValue(swap,0);field.SetValue(handler,array);
    }
    // Judges facing as Unity draws it: culling flips under a mirrored transform. Winding alone passed
    // the inside-out casing of 3.2.2 to 3.3.3. Then every native chamber corner must land in the casing.
    static void CheckFirebox(TrainCar car)
    {
        var shape=Call("StirlingFirebox","VisibleShape");
        var expected=((IEnumerable<Vector3>)shape.GetType().GetField("Vertices",F).GetValue(shape)).ToArray();
        var middle=new Vector3(0f,1.85f,3.3f);int lods=0;
        foreach(var filter in car.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="s282a_body"&&f.sharedMesh!=null&&f.sharedMesh.name.StartsWith("Stirling narrow")))
        {
            var mesh=filter.sharedMesh;var toCar=car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var points=mesh.vertices.Select(toCar.MultiplyPoint3x4).ToArray();
            var casing=points.Select(p=>expected.Any(e=>(e-p).sqrMagnitude<1e-8f)).ToArray();var t=mesh.triangles;int faces=0;
            for(int i=0;i<t.Length;i+=3)
            {
                if(!casing[t[i]]||!casing[t[i+1]]||!casing[t[i+2]])continue;
                Vector3 a=points[t[i]],b=points[t[i+1]],c=points[t[i+2]];
                var front=Vector3.Cross(b-a,c-a)*(toCar.determinant<0f?-1f:1f);faces++;
                Check(Vector3.Dot(front,(a+b+c)/3f-middle)>0f,"Stirling casing face is drawn from outside");
            }
            Check(faces==24,"Stirling casing has its 24 faces, found "+faces);lods++;
        }
        Check(lods==2,"Both detailed split bodies carry the Stirling casing");
        // Native chamber corners in car space with the Singles' 2 m interior shift.
        foreach(var n in new[]{new Vector3(.42f,.15548f,3.18f),new Vector3(.42f,.37f,3.71f),new Vector3(.42f,.45f,3.18f),new Vector3(.42f,.67f,3.71f),
            new Vector3(.41f,1.11f,3.98f),new Vector3(.41f,1.33f,2.21f),new Vector3(.50f,1.38f,4.18f),new Vector3(.50f,1.62f,2.21f),
            new Vector3(.52f,2.10f,2.21f),new Vector3(.52f,2.10f,4.74f),new Vector3(.52f,2.10f,5.14f)})
            foreach(float side in new[]{-1f,1f})
            {
                var p=(Vector3)Call("StirlingFirebox","FitChamberPoint",new Vector3(n.x*side,n.y,n.z));
                var level=expected.Where(e=>e.z>3f).GroupBy(e=>e.y).OrderBy(g=>g.Key).Select(g=>new Vector3(g.Max(e=>e.x),g.Key,g.Max(e=>e.z))).ToArray();
                int k=p.y<level[1].y?0:1;float f=Mathf.InverseLerp(level[k].y,level[k+1].y,p.y);var limit=Vector3.Lerp(level[k],level[k+1],f);
                Check(p.y>1.33f&&Mathf.Abs(p.x)<limit.x&&(p.z<limit.z||p.z>5f&&p.y>=2.3f),"Native chamber corner fits inside the casing: "+n+" -> "+p);
            }
    }
    static void ExportFit(TrainCar car,string path)
    {
        var entries=new JArray();
        foreach(var filter in car.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer=filter.GetComponent<Renderer>();
            if(renderer==null||!renderer.enabled||filter.sharedMesh==null)continue;
            bool active=true;for(var t=filter.transform;t!=car.transform&&t!=null;t=t.parent)if(!t.gameObject.activeSelf)active=false;
            if(!active)continue;
            // Render one LOD only; the fixture does not activate native LOD controllers.
            if(Enumerable.Range(1,3).Any(i=>filter.transform.IsChildOf(car.transform.Find("LocoS282A_Body/Static_LOD"+i))))continue;
            if(filter.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.Contains("MovingParts_LOD1")))continue;
            var mesh=filter.sharedMesh;var matrix=car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var vv=mesh.vertices;var uv=mesh.uv;
            entries.Add(new JObject{["name"]=filter.name,["vertices"]=new JArray(vv.Select(v=>{var p=matrix.MultiplyPoint3x4(v);return (JToken)new JArray(p.x,p.y,p.z);})),
                ["uv"]=new JArray(uv.Select(v=>(JToken)new JArray(v.x,v.y))),
                ["normals"]=new JArray(mesh.normals.Select(n=>{var p=matrix.inverse.transpose.MultiplyVector(n).normalized;return (JToken)new JArray(p.x,p.y,p.z);})),
                ["submeshes"]=new JArray(Enumerable.Range(0,mesh.subMeshCount).Select(i=>(JToken)new JArray(mesh.GetTriangles(i)))),
                ["materials"]=new JArray(renderer.sharedMaterials.Select(m=>m!=null?m.name:"missing"))});
        }
        File.WriteAllText(path,new JObject{["scope"]="Actual native S282 mesh hierarchy, actual production body/presentation/motion methods; inactive detached fixture, not gameplay.",["meshes"]=entries}.ToString(Newtonsoft.Json.Formatting.None));
    }
    public static IEnumerator RunStirling(string output)
    {
        string dir=Path.GetDirectoryName(typeof(StirlingNativeProbe).Assembly.Location);
        var config=JObject.Parse(File.ReadAllText(Path.Combine(dir,"recipe-config.json")));
        var inspect=InspectBodyNative.Run(Path.Combine(Path.GetDirectoryName(output),"inspect.json"));while(inspect.MoveNext())yield return inspect.Current;
        foreach(string dependency in new[]{"DVLangHelper.Data.dll","DVLangHelper.Runtime.dll"})Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName((string)config["cc"]),"DVLangHelper",dependency));
        Assembly.LoadFrom(Path.Combine((string)config["cc"],"CarChanger.Common.dll"));
        var cc=Assembly.LoadFrom(Path.Combine((string)config["cc"],"CarChanger.Game.dll"));
        core=Assembly.LoadFrom((string)config["core"]);lms=Assembly.LoadFrom(Path.Combine((string)config["lms"],"LocoMeshSplitter.dll"));
        data=JObject.Parse(File.ReadAllText((string)config["native"]));
        fitMaterialData=JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"],"native-materials.json")));
        T("Main").GetProperty("ModPath",F).GetSetMethod(true).Invoke(null,new object[]{(string)config["mod"]+Path.DirectorySeparatorChar});
        var logger=T("Main").GetProperty("Logger",F);logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"StirlingFitFixture"})});
        var finder=FormatterServices.GetUninitializedObject(T("MeshFinder"));Set(finder,"bodyExports",new Dictionary<string,Mesh>());T("MeshFinder").GetField("_instance",F).SetValue(null,finder);
        var paths=Activator.CreateInstance(T("MeshExportPaths"),F,null,new object[]{(string)config["mod"],Directory.GetParent((string)config["managed"]).FullName},null);T("MeshFinder").GetField("exportPaths",F).SetValue(null,paths);
        new Harmony("s282.stirling.native.fit.fixture").Patch(T("S282Target").GetMethod("IsCanonical",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical",F)));
        var template=Template();AddNativeVisuals(template,JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"],"native-mesh-attributes.json"))));
        // Inert emitters at the exact extracted native transforms. This checks
        // holder-centre fitting/restoration, not native emission or port timing.
        foreach(var path in JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"],"native-particle-paths.json")))["paths"])
        {
            var part=template.transform.Find((string)path);Check(part!=null,"Measured native emitter transform exists: "+path);
            var particle=part.gameObject.AddComponent<ParticleSystem>();var main=particle.main;main.playOnAwake=false;
            var emission=particle.emission;emission.enabled=false;
        }
        Call("BodyLengthRecipe","RegisterNative",template);var car=Rig(template);SeedExplosion(car,cc);
        // Native donor fittings remain GPU-only in game; reconstructed fixture
        // meshes otherwise conceal missing export routes in the production reader.
        var unreadableNames=new[]{"s282_bell_hammer","s282_locomotive_smokebox_door","s282_locomotive_smokebox_door_LOD1","s282_headlight_glass"};
        var unreadableDonors=car.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&unreadableNames.Contains(f.sharedMesh.name)).ToArray();
        Check(unreadableDonors.Length==4,"All four native unsplit fitting donors are covered");
        foreach(var filter in unreadableDonors){var copy=UnityEngine.Object.Instantiate(filter.sharedMesh);copy.name=filter.sharedMesh.name;copy.UploadMeshData(true);filter.sharedMesh=copy;Check(!copy.isReadable,"Donor fixture reproduces GPU-only mesh: "+copy.name);}
        var sourceMeshes=car.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f,f=>f.sharedMesh);
        var contactRestoreChecks=new List<Action>();
        foreach(var collider in car.GetComponentsInChildren<Collider>(true).Concat(car.interior.GetComponentsInChildren<Collider>(true)).Distinct())
        {
            if(collider is MeshCollider mesh){var original=mesh.sharedMesh;contactRestoreChecks.Add(()=>Check(mesh.sharedMesh==original,"Exact native contact mesh reference restored"));}
            else if(collider is BoxCollider box){var centre=box.center;var size=box.size;contactRestoreChecks.Add(()=>Check(box.center==centre&&box.size==size,"Exact native box contact restored"));}
            else if(collider is CapsuleCollider capsule){var centre=capsule.center;float radius=capsule.radius,height=capsule.height;contactRestoreChecks.Add(()=>Check(capsule.center==centre&&capsule.radius==radius&&capsule.height==height,"Exact native capsule contact restored"));}
            else if(collider is SphereCollider sphere){var centre=sphere.center;float radius=sphere.radius;contactRestoreChecks.Add(()=>Check(sphere.center==centre&&sphere.radius==radius,"Exact native sphere contact restored"));}
        }
        var recipe=Call("BodyLengthRecipe","Native",36);var owner=Call("BodyLengthRestoration","RestoreEarly",car,recipe);
        yield return null;
        var layout=Get(recipe,"Layout");var body=Call("BodyLengthPresentation","Begin",car,layout);
        var runner=Gear(car,owner,36);Call(T("WheelRearranger"),"FinishBodyFittings",runner,body,layout);
        var presentation=Call("StirlingPresentation","Attach",car);
        foreach(var filter in unreadableDonors)Check(filter.sharedMesh.isReadable&&filter.sharedMesh!=sourceMeshes[filter]&&filter.sharedMesh.vertexCount==sourceMeshes[filter].vertexCount,"Native fitting exported and reshaped without losing vertices: "+filter.name);
        bool fitted=core.GetType("RearrangedS282.StirlingContactGeometry")!=null;
        var motion=new List<object>();
        var moving=car.transform.Find("LocoS282A_Body/MovingParts_LOD0");
        foreach(string side in new[]{"L","R"})
        {
            var drive=moving.Find("LocoS282A_Drivetrain "+side);var source=drive.Find("s282_wheels_driving_3");
            foreach(var renderer in drive.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            var wheel=Child(drive,"[Stirling fixture driver]");wheel.localPosition=new Vector3(0,(float)T("StirlingLayout").GetField("DriverY",F).GetValue(null),(float)T("StirlingLayout").GetField("DriverZ",F).GetValue(null));
            wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=(Mesh)T("StirlingBodywork").GetProperty("DriverMesh",F).GetValue(null);
            var render=wheel.gameObject.AddComponent<MeshRenderer>();render.sharedMaterial=FitMaterial("380");
            source.localRotation=Quaternion.Euler(side=="L"?35:125,0,0);
            motion.Add(Call("StirlingMotion","Bind",drive,source,wheel,render,side=="R",null));
        }
        foreach(var r in car.GetComponentsInChildren<Renderer>(true))if(r.name.Contains("brake_shoes"))r.enabled=false;
        if(T("StirlingPresentation").GetMethod("BindRunningGear",F)!=null)
        {
            var renderers=motion.SelectMany(m=>(IEnumerable<Renderer>)Get(m,"Renderers")).ToArray();
            Call(T("StirlingPresentation"),"BindRunningGear",presentation,(object)renderers);
        }
        // Existing 222 uses a second small native front wheel/support at the rear.
        var front=car.GetComponentsInChildren<Transform>(true).First(t=>t.name=="axleF_model").parent;
        var rear=UnityEngine.Object.Instantiate(front,car.transform.Find("Axle_R/bogie_car"));rear.name="[222 cloned carrying wheel]";
        if(!fitted)front.position=car.transform.TransformPoint(new Vector3(0,.36f,10.20f));
        rear.position=car.transform.TransformPoint(new Vector3(0,.36f,fitted ? .67f : 3.10f));
        // 24 Nov 2026: the fitted 222 uses the native spoked trailing axle at the rear (and its
        // renderers, cloned, at the front); only the unfitted prototype hides them.
        var trailing=car.GetComponentsInChildren<Transform>(true).First(t=>t.name=="axleR_model").parent;
        foreach(var r in car.GetComponentsInChildren<Renderer>(true))if((!fitted&&r.name.StartsWith("axleR_model"))||r.name.EndsWith("modelLOD1"))r.enabled=false;
        var support=car.transform.Find("LocoS282A_Body/Static_LOD0/s282_wheels_front_support");if(!fitted)support.position+=Vector3.back*.35f;
        var rearSupport=UnityEngine.Object.Instantiate(support,car.transform.Find("LocoS282A_Body/Static_LOD0"));rearSupport.position=new Vector3(0,.38f,3.09f);
        object carrying=null,outlets=null;
        var emitterPoses=car.transform.Find("LocoS282A_Particles").GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>t.localPosition);
        var capsules=car.GetComponentsInChildren<CapsuleCollider>(true).ToDictionary(c=>c,c=>Tuple.Create(c.center,c.radius,c.height));
        if(fitted)
        {
            carrying=Call("StirlingCarryingGeometry","Apply",car,front,trailing,rear,support,
                car.transform.Find("LocoS282A_Body/Static_LOD1/s282_wheels_front_support_LOD1"),rearSupport);
            Near(car.transform.InverseTransformPoint(front.position).z,10.20f,"Production front carrying axle target");
            Near(car.transform.InverseTransformPoint(trailing.position).z,2.90f,"Production rear (spoked trailing) carrying axle target");
            Near(car.transform.InverseTransformPoint(trailing.position).y,.53f,"Rear spoked trailing wheel on the rail");
            Near(car.transform.InverseTransformPoint(front.position).y,.4232f,"Front spoked wheel (80%) on the rail");
            if(rear.gameObject.activeSelf)throw new InvalidOperationException("Small rear carrying copy still shown beside the spoked trailing wheel");
            outlets=Call("StirlingOutlets","Attach",car);
            foreach(var side in new[]{("L",-1f),("R",1f)})foreach(var end in new[]{("F",9.805f),("R",8.995f)})
            {
                var holder=car.transform.Find("LocoS282A_Particles/CylCockSteam/CylCockSteam "+end.Item1+side.Item1);
                var centre=(Vector3)Call("PacificHudsonAffine","EmitterCentreLocal",holder);
                var p=car.transform.InverseTransformPoint(holder.TransformPoint(centre));
                Near(p.x,side.Item2*1.134f,"Fitted native cylinder outlet X");Near(p.y,1.3598739f,"Fitted native cylinder outlet Y");Near(p.z,end.Item2,"Fitted native cylinder outlet Z");
            }
            Call(T("BodyLengthRestoration"),"AssertCommitted",owner);
        }
        if(core.GetType("RearrangedS282.StirlingInnerFirebox")!=null)CheckFirebox(car);
        ExportFit(car,Path.Combine(Path.GetDirectoryName(output),"native-fit.json"));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"contact-geometry.json"),Geometry(car,36).ToString(Newtonsoft.Json.Formatting.None));
        if(fitted)File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"contact-checks.json"),StirlingContactChecks.Check(car).ToString());
        var lease=car.GetComponentsInChildren(T("StirlingBodywork"),true).Single();
        var authored=(Transform)Get(lease,"Root");
        CheckStirlingOil(car,motion,authored,output);
        var suspensionSources=authored.GetComponentsInChildren<MeshFilter>(true)
            .Where(f=>f.name=="chassis_suspension_left"||f.name=="chassis_suspension_right").ToDictionary(f=>f,f=>f.sharedMesh);
        Check(suspensionSources.Count==2,"Both authored lead suspension donors are present");
        // Attach copies the springs before parenting the lease to the car. Exercise
        // that order with a translated, pitched/yawed/rolled car, not just identity.
        var container=((Component)lease).transform;
        var carPosition=car.transform.position;var carRotation=car.transform.rotation;
        car.transform.position=new Vector3(340f,17f,-280f);
        car.transform.rotation=Quaternion.Euler(11f,73f,-7f);
        container.SetParent(null,false);
        Call(lease.GetType(),"CopyBogieSprings",lease);
        container.SetParent(car.transform,false);
        car.transform.position=carPosition;car.transform.rotation=carRotation;
        var springCopies=authored.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("[Stirling second lead suspension ")).ToArray();
        Check(springCopies.Length==2,"Second lead axle gets both copied suspension assemblies");
        foreach(var copy in springCopies)
        {
            var side=copy.name.Contains("left")?"left":"right";
            var donor=suspensionSources.Keys.Single(f=>f.name.EndsWith(side));
            var mesh=copy.sharedMesh;
            Check(mesh.vertexCount>0&&mesh.vertexCount<donor.sharedMesh.vertexCount,"Copies only the front suspension islands: "+side);
            Check(mesh.subMeshCount==donor.sharedMesh.subMeshCount&&mesh.uv.Length==mesh.vertexCount,"Copied suspension retains material sections and UVs: "+side);
            var offset=car.transform.InverseTransformVector(copy.transform.position-donor.transform.position);
            Near(offset.x,0f,"Copied lead suspension has no lateral drift after parenting");
            Near(offset.y,0f,"Copied lead suspension has no vertical drift after parenting");
            Near(offset.z,-1.65f,"Copied lead spring centres on second axle at Z8.55 after parenting");
            Check(mesh.bounds.min.z>9.74f&&mesh.bounds.max.z<10.68f&&mesh.bounds.min.y>.30f&&mesh.bounds.max.y<.98f,"Spring copy excludes long equaliser and other axle suspension: "+side);
            Check(Mathf.Max(Mathf.Abs(mesh.bounds.min.x),Mathf.Abs(mesh.bounds.max.x))<.668f,"Copied suspension stays inboard of the lead wheel faces: "+side);
        }
        foreach(var pair in suspensionSources)Check(pair.Key.sharedMesh==pair.Value,"Existing suspension mesh remains unchanged");
        if(T("StirlingPresentation").GetMethod("BindRunningGear",F)!=null)CheckStirlingMaterials(car,presentation);
        // Current mass is the stock-component formula, covered by PhysicsProbe.
        // The retired mesh-volume Measure API/68-part ledger is not its contract.
        if(fitted)
        {
            Call(T("StirlingOutlets"),"Dispose",outlets);Call(T("StirlingCarryingGeometry"),"Dispose",carrying);
            foreach(var pair in emitterPoses)Check(pair.Key.localPosition==pair.Value,"Exact native emitter holder pose restored");
            foreach(var pair in capsules)Check(pair.Key.center==pair.Value.Item1&&pair.Key.radius==pair.Value.Item2&&pair.Key.height==pair.Value.Item3,"Exact pre-carrying capsule profile restored");
        }
        foreach(var item in motion)Call(T("StirlingMotion"),"Dispose",item);
        foreach(var check in OilRestoreChecks)check();OilRestoreChecks.Clear();
        Call(T("StirlingPresentation"),"Dispose",presentation);Call(T("BodyLengthPresentation"),"Suspend",body);Call(T("BodyLengthRestoration"),"RestoreStock",owner);
        foreach(var copy in springCopies)Check(copy==null||!copy.gameObject.activeInHierarchy,"Copied suspension retires with the existing bodywork lease");
        foreach(var pair in sourceMeshes)Check(pair.Key.sharedMesh==pair.Value,"Exact native donor mesh reference restored: "+pair.Key.name);
        foreach(var check in contactRestoreChecks)check();
        File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["scope"]="Production DLL on native mesh/hierarchy fixture. No full conversion, sim, or gameplay acceptance.", ["core"]= (string)config["core"]}.ToString());
    }
}
