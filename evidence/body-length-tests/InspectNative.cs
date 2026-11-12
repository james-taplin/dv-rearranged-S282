using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Read-only reconstruction of the installed splitter in the existing private
// Unity player. No game, save, identity registration or live locomotive is run.
public static class InspectBodyNative
{
    const BindingFlags Static = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    static bool MaterialFallback(ref Material __result)
    { __result=new Material(Shader.Find("Hidden/InternalErrorShader"));return false; }
    public static IEnumerator Run(string outputPath)
    {
        string directory=Path.GetDirectoryName(typeof(InspectBodyNative).Assembly.Location);
        var config=JObject.Parse(File.ReadAllText(Path.Combine(directory,"inspect-config.json")));
        string managed=(string)config["managed"],lms=(string)config["lms"];
        Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/UnityModManager.dll"));
        var assembly=Assembly.LoadFrom(Path.Combine(lms,"LocoMeshSplitter.dll"));
        var harmony=new Harmony("s282.offline.body.inspect");
        harmony.Patch(assembly.GetType("Dummiesman.OBJLoaderHelper",true).GetMethod("CreateNullMaterial",Static),
            prefix:new HarmonyMethod(typeof(InspectBodyNative).GetMethod("MaterialFallback",Static)));
        var main=assembly.GetType("LocoMeshSplitter.Main",true);
        main.GetProperty("ModPath",Static).GetSetMethod(true).Invoke(null,new object[]{lms+Path.DirectorySeparatorChar});
        var logger=main.GetProperty("Logger",Static);
        logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"BodyInspect"})});
        assembly.GetType("LocoMeshSplitter.MeshFinder",true).GetField("isMeshFindingNecessary",Static).SetValue(null,(bool?)false);
        var parts=new JArray();
        foreach(int lod in new[]{0,1})
        {
            var splitter=assembly.GetType("LocoMeshSplitter.MeshSplitters.S282A.S282ALOD"+lod+"MeshSplitter",true);
            splitter.GetMethod("Init",Static).Invoke(null,null);
            var template=(GameObject)splitter.GetProperty("SplitLocoBodyLOD"+lod,Static).GetValue(null);
            template.SetActive(false);
            var geometry=new JArray();
            foreach(var filter in template.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=filter.sharedMesh;var all=mesh.vertices;
                var vv=Enumerable.Range(0,mesh.subMeshCount).SelectMany(mesh.GetTriangles).Distinct().Select(i=>all[i]).ToArray();
                parts.Add(new JObject{["lod"]=lod,["part"]=filter.name,["mesh"]=mesh.name,
                    ["path"]=PathOf(filter.transform,template.transform),
                    ["vertices"]=vv.Length,["storedVertices"]=all.Length,["submeshes"]=mesh.subMeshCount,
                    ["min"]=new JArray(vv.Min(v=>v.x),vv.Min(v=>v.y),vv.Min(v=>v.z)),
                    ["max"]=new JArray(vv.Max(v=>v.x),vv.Max(v=>v.y),vv.Max(v=>v.z))});
                geometry.Add(new JObject{["part"]=filter.name,
                    ["vertices"]=new JArray(all.Select(v=>(JToken)new JArray(v.x,v.y,v.z+(lod==0?4.88f:4.885f)))),
                    ["carVertices"]=new JArray(all.Select(v=>{var p=template.transform.InverseTransformPoint(filter.transform.TransformPoint(v));return (JToken)new JArray(p.x,p.y,p.z+(lod==0?4.88f:4.885f));})),
                    ["triangles"]=new JArray(Enumerable.Range(0,mesh.subMeshCount).SelectMany(mesh.GetTriangles))});
                if(lod==0 && filter.name=="s282a_body")
                    File.WriteAllText(Path.Combine(Path.GetDirectoryName(outputPath),"body-mesh.json"),new JObject{
                        ["vertices"]=new JArray(all.Select(v=>(JToken)new JArray(v.x,v.y,v.z+4.88f))),
                        ["triangles"]=new JArray(Enumerable.Range(0,mesh.subMeshCount).SelectMany(mesh.GetTriangles))}.ToString());
            }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(outputPath),"lms-lod"+lod+".json"),geometry.ToString(Newtonsoft.Json.Formatting.None));
        }
        File.WriteAllText(outputPath,new JObject{["passed"]=true,["parts"]=parts,["scope"]="Installed LMS runtime, original locally cached exported meshes; part-local bounds, before loader offset +4.88/+4.885."}.ToString());
        yield break;
    }
    static string PathOf(Transform part,Transform root)
    {var names=new System.Collections.Generic.List<string>();for(var t=part;t!=null&&t!=root;t=t.parent)names.Add(t.name);names.Reverse();return string.Join("/",names);}
}
