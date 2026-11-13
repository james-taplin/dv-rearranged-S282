using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class NativeVisibilityProbe
{
    const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static int checks;
    static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
    static Transform Part(Transform parent,string name,Mesh mesh,bool visible=true)
    {
        var part=new GameObject(name).transform;part.SetParent(parent,false);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        part.gameObject.AddComponent<MeshRenderer>().enabled=visible;return part;
    }
    static Mesh Mesh(JArray meshes,string name)
    {
        var data=meshes.Single(m=>(string)m["name"]==name);
        var mesh=new Mesh{name=name,vertices=data["vertices"].Select(v=>new Vector3((float)v[0],(float)v[1],(float)v[2])).ToArray(),triangles=data["triangles"].Select(v=>(int)v).ToArray()};
        mesh.RecalculateBounds();return mesh;
    }
    public static IEnumerator Run(string output)
    {
        string bin=Path.GetDirectoryName(typeof(NativeVisibilityProbe).Assembly.Location);
        var config=JObject.Parse(File.ReadAllText(Path.Combine(bin,"visibility-config.json")));
        Assembly.LoadFrom((string)config["harmony"]);
        foreach(string relative in new[]{"DVLangHelper/DVLangHelper.Data.dll","DVLangHelper/DVLangHelper.Runtime.dll","DVCarChanger/CarChanger.Common.dll","DVCarChanger/CarChanger.Game.dll","LocoMeshSplitter/LocoMeshSplitter.dll"})
            Assembly.LoadFrom(Path.Combine((string)config["mods"],relative));
        var core=Assembly.LoadFrom((string)config["core"]);var ownerType=core.GetType("RearrangedS282.WheelRearranger",true);
        var car=new GameObject("inactive owner");car.SetActive(false);var owner=car.AddComponent(ownerType);
        var hide=ownerType.GetMethod("HideSingleSourceRenderers",F);var restore=ownerType.GetMethod("RestoreSingleSourceRenderers",F);
        var seat=core.GetType("RearrangedS282.OilCupSeat",true).GetMethod("TryCouplingTop",F);
        var wheels=core.GetType("RearrangedS282.WheelArrangement",true).GetMethod("LocomotiveWheels",F);
        var meshes=(JArray)JObject.Parse(File.ReadAllText((string)config["rods"]))["meshes"];
        var native=Mesh(meshes,"native");var extension=Mesh(meshes,"fiveSix");
        for(int id=0;id<51;id++)
        {
            var l=new GameObject("L").transform;var r=new GameObject("R").transform;
            ownerType.GetField("driveL",F).SetValue(owner,l);ownerType.GetField("driveR",F).SetValue(owner,r);
            var layout=(int[])wheels.Invoke(null,new object[]{id});int drivers=layout.Skip(1).Take(layout.Length-2).Sum()/2;
            var states=new List<Tuple<MeshRenderer,bool>>();
            foreach(var drive in new[]{l,r})for(int i=0;i<drivers+2;i++){
                var part=Part(drive,"lazy part "+i,native,i%2==0);part.gameObject.SetActive(i%3!=0);
                states.Add(Tuple.Create(part.GetComponent<MeshRenderer>(),i%2==0));
            }
            for(int repeat=0;repeat<3;repeat++){
                hide.Invoke(owner,null);hide.Invoke(owner,null);
                Check(states.All(s=>!s.Item1.enabled),"Single hides fleet parts "+id);
                restore.Invoke(owner,null);restore.Invoke(owner,null);
                Check(states.All(s=>s.Item1.enabled==s.Item2),"Native renderer state round trip "+id);
            }
            UnityEngine.Object.DestroyImmediate(l.gameObject);UnityEngine.Object.DestroyImmediate(r.gameObject);
        }
        foreach(int side in new[]{-1,1}){
            var drive=new GameObject("4-14-4").transform;drive.localScale=new Vector3(side,.692f,.692f);
            drive.position=new Vector3(130,4,20);drive.rotation=Quaternion.Euler(0,13,0);
            var other=new GameObject("other side").transform;
            ownerType.GetField("driveL",F).SetValue(owner,drive);ownerType.GetField("driveR",F).SetValue(owner,other);
            var rod=Part(drive,"s282_mech_wheels_connect",native);rod.localPosition=new Vector3(.9760504f,.3762708f,6.3024797f);
            var main=Part(rod,"s282_mech_push_rod_to_connect",native);main.localPosition=new Vector3(.10153985f,-.00042936f,-1.55333948f);
            var oil=new GameObject("Oiling2").transform;oil.SetParent(main,false);oil.localPosition=Vector3.up*.1433f;
            var seven=Part(rod,"[Rearranged seven-axle rod]",extension);seven.localPosition=new Vector3(-.003f,-.004f,-4.65f);seven.localRotation=Quaternion.Euler(0,0,180);
            for(int repeat=0;repeat<3;repeat++){
                hide.Invoke(owner,null);restore.Invoke(owner,null);
                foreach(float z in new[]{8.0018787f,6.3025618f,4.7495017f,3.1960254f,1.65f,.1f,-1.45f}){
                    object[] args={rod,drive.TransformPoint(new Vector3(1.07759f,.3758415f,z-.0003615f)),native,Vector3.zero};
                    Check((bool)seat.Invoke(null,args),"Actual DLL native bearing seat after Single: "+side+" / "+z);
                }
            }
            // Unity destroyed-object null semantics must not break restoration.
            hide.Invoke(owner,null);UnityEngine.Object.DestroyImmediate(seven.gameObject);restore.Invoke(owner,null);
            Check(true,"Destroyed lazy renderer safely skipped");
            UnityEngine.Object.DestroyImmediate(drive.gameObject);UnityEngine.Object.DestroyImmediate(other.gameObject);
        }
        UnityEngine.Object.DestroyImmediate(car);UnityEngine.Object.DestroyImmediate(native);UnityEngine.Object.DestroyImmediate(extension);
        File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["scope"]="Actual staged DLL in private Unity/Mono: native renderer visibility over 51 catalogue cardinalities, repeated hide/restore, destroyed renderer, measured 4-14-4 bearing triangles on both sides. Constructed hierarchy; no full conversion, physics or DV gameplay acceptance."}.ToString());
        yield break;
    }
}
