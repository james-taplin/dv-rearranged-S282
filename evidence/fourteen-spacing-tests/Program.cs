using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using RearrangedS282;
using UnityEngine;

namespace SpacingFixture
{
    internal sealed class Snapshot
    {
        internal float Scale,CylinderScale,Offset,DriveOffset,Radius,Lead1,Lead2,Trail1,Trail2;
        internal float[] Drivers;
    }
    internal class RigBase
    {
        internal readonly Transform root=new GameObject("car").transform,body,rearBogie;
        protected Transform firstLeftDriveWheel,secondLeftDriveWheel,thirdLeftDriveWheel,fourthLeftDriveWheel,fifthLeftDriveWheel,sixthLeftDriveWheel;
        protected Transform MalletBody=>body;
        protected const float MalletTrailingRadius=.355f,MalletEngineGap=.1f;
        protected static readonly Vector3 TriplexTrailingLimit=new(0,.36f,-3.1f);
        readonly float cylinderFront;
        protected RigBase(JsonElement data,JsonElement animation)
        {
            body=Program.Child(root,"body");rearBogie=Program.Child(root,"rear");rearBogie.localPosition=Program.V(data.GetProperty("rearBogiePosition"));
            cylinderFront=data.GetProperty("cylinderFront").GetSingle();
            Transform Wheel(int n)
            {
                var t=Program.Child(body,"wheel"+n);
                t.localPosition=n>4?new Vector3(0,.71f,n==5?1.65f:.1f):Program.V(animation.GetProperty("transforms").EnumerateArray().Single(x=>x.GetProperty("path").GetString().EndsWith("/s282_wheels_driving_"+n)).GetProperty("position"));
                return t;
            }
            firstLeftDriveWheel=Wheel(1);secondLeftDriveWheel=Wheel(2);thirdLeftDriveWheel=Wheel(3);fourthLeftDriveWheel=Wheel(4);fifthLeftDriveWheel=Wheel(5);sixthLeftDriveWheel=Wheel(6);
        }
        protected float MeasureNativeCylinderFront()=>cylinderFront;
    }
    internal static class Program
    {
        static int checks,poses;
        internal static void Check(bool ok,string text){checks++;if(!ok)throw new InvalidOperationException(text);}
        internal static Vector3 V(JsonElement x)=>new(x[0].GetSingle(),x[1].GetSingle(),x[2].GetSingle());
        static Quaternion Q(JsonElement x)=>new(x[0].GetSingle(),x[1].GetSingle(),x[2].GetSingle(),x[3].GetSingle());
        internal static Transform Child(Transform p,string name){var t=new GameObject(name).transform;t.SetParent(p,false);return t;}
        static Transform Path(Transform p,string path){foreach(string s in path.Split('/'))p=p.Find(s)??Child(p,s);return p;}
        static void Near(float a,float b,string text,float tolerance=3e-5f)=>Check(Math.Abs(a-b)<tolerance,text+": "+a+" vs "+b);
        static void Near(Vector3 a,Vector3 b,string text)=>Check((a-b).magnitude<.0006f,text+": error "+(a-b).magnitude);
        sealed class AnimatedRig
        {
            internal readonly Transform root=new GameObject("car").transform,drive;
            internal readonly Dictionary<string,Mesh> originals=new();
            internal readonly Dictionary<string,float> lengths=new();
            internal readonly LODGroup lod;
            internal readonly Renderer[] renderers;
            internal readonly float shift;
            internal AnimatedRig(JsonElement data,JsonElement animation,Snapshot layout,bool left)
            {
                shift=layout.Offset-layout.DriveOffset;
                drive=Child(root,"drive");drive.localPosition=new(0,0,layout.DriveOffset);drive.localScale=new(left?-1:1,layout.Scale,layout.Scale);
                foreach(var t in animation.GetProperty("transforms").EnumerateArray())
                {
                    string path=t.GetProperty("path").GetString().Split("/LocoS282A_Drivetrain R/").Last();
                    if(!path.Contains("/")&&path.EndsWith("LocoS282A_Drivetrain R"))continue;
                    var part=Path(drive,path);part.localPosition=V(t.GetProperty("position"));part.localRotation=Q(t.GetProperty("rotation"));part.localScale=V(t.GetProperty("scale"));
                }
                var meshes=data.GetProperty("meshes");
                foreach(string path in new[]{"s282_mech_push_rod","s282_mech_cutoff_rod_hinge","s282_mech_cylinder_rod",
                    "s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base","s282_mech_cutoff_rod_hinge/s282_mech_push_rod_to_cutoff_rod",
                    "s282_mech_wheels_connect/s282_mech_push_rod_to_connect","s282_mech_wheels_connect/s282_mech_push_rod_to_connect/s282_mech_push_rod_to_connect_LOD1",
                    "s282_mech_cutoff_boomerang_high/s282_mech_cutoff_rail_connection/s282_mech_cutoff_to_cylinder_rod",
                    "s282_mech_cutoff_boomerang_high/s282_mech_cutoff_rail_connection/s282_mech_cutoff_to_cylinder_rod/s282_mech_cutoff_to_cylinder_rod_LOD1"})
                {
                    var part=Path(drive,path);Mesh mesh;
                    if(meshes.TryGetProperty(part.name,out var m))
                        mesh=new Mesh{name=part.name,vertices=m.GetProperty("vertices").EnumerateArray().Select(V).ToArray(),bounds=new Bounds{min=V(m.GetProperty("boundsMin")),max=V(m.GetProperty("boundsMax"))}};
                    else {mesh=new Mesh{name=part.name,vertices=new[]{Vector3.zero,new Vector3(.02f,.02f,.1f)}};mesh.RecalculateBounds();}
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>();originals.Add(path,mesh);
                    if(path.Contains("to_connect")||path.Contains("to_cylinder_rod"))lengths[path]=mesh.bounds.max.z+Math.Min(0,mesh.bounds.min.z);
                }
                renderers=drive.GetComponentsInChildren<MeshRenderer>(true).Cast<Renderer>().ToArray();lod=root.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.5f,renderers)});
            }
            internal void Pose(JsonElement clip,JsonElement frame)
            {
                var values=frame.GetProperty("values");
                foreach(var b in clip.GetProperty("bindings").EnumerateArray())
                {
                    var p=drive.Find(b.GetProperty("path").GetString());if(p==null)continue;
                    var ids=b.GetProperty("indices").EnumerateArray().Select(x=>x.GetInt32()).ToArray();var defaults=b.GetProperty("first").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
                    var v=ids.Select((id,i)=>values.TryGetProperty(id.ToString(),out var x)?x.GetSingle():defaults[i]).ToArray();
                    switch(b.GetProperty("attribute").GetInt32()) {case 1:p.localPosition=new(v[0],v[1],v[2]);break;case 2:p.localRotation=new(v[0],v[1],v[2],v[3]);break;case 3:p.localScale=new(v[0],v[1],v[2]);break;}
                }
            }
            internal Transform Proxy(string path)=>drive.Find(path).children.Single(t=>t.name.StartsWith("[Rearranged retarget]"));
        }
        static void CheckAnchoredCylinderFrame(JsonElement data, JsonElement animation)
        {
            const string crosshead = "s282_mech_push_rod";
            const string mainRod = "s282_mech_wheels_connect/s282_mech_push_rod_to_connect";
            foreach (bool left in new[] { false, true })
            {
                var rig = new AnimatedRig(data, animation, new Snapshot { Scale = 1.2879f, DriveOffset = -2.1f }, left);
                var drive = rig.drive;
                rig.root.localRotation = Quaternion.AngleAxis(37f, Vector3.up);
                var oldFrame = drive.localToWorldMatrix * Matrix4x4.TRS(new Vector3(0f, 0f, -.337f), Quaternion.identity, Vector3.one);
                drive.localScale = new Vector3(left ? -1f : 1f, 1.2879f * 1.07f, 1.2879f * 1.07f);
                drive.localPosition -= Vector3.forward * .5682f;
                // This fixture's LOD stub guards the legacy bounds policy. Test
                // the precision path's pose and mesh ownership independently.
                rig.lod.SetLODs(Array.Empty<LOD>());
                const float pivot = -1.5535f;
                var retarget = DriveRetarget.BindCylinderFrame(drive, drive.worldToLocalMatrix * oldFrame, rig.root, pivot, null);
                var update = typeof(DriveRetarget).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (var clip in animation.GetProperty("clips").EnumerateArray())
                foreach (var frame in clip.GetProperty("frames").EnumerateArray().Where((_, i) => i % 4 == 0))
                {
                    rig.Pose(clip, frame);
                    update.Invoke(retarget, null);
                    var head = drive.Find(crosshead);
                    Near(rig.Proxy(crosshead).position, oldFrame.MultiplyPoint3x4(drive.InverseTransformPoint(head.position)), "Crosshead stays in the prior cylinder frame");
                    var source = drive.Find(mainRod);
                    var proxy = rig.Proxy(mainRod);
                    var far = oldFrame.MultiplyPoint3x4(drive.InverseTransformPoint(source.TransformPoint(Vector3.forward * 3.15f)));
                    Near(proxy.position, source.position + drive.TransformVector(Vector3.forward * pivot), "Main rod follows its rear axle pivot");
                    float length = (source.InverseTransformPoint(far) - proxy.localPosition).magnitude;
                    Near(proxy.TransformPoint(Vector3.forward * length), far, "Main rod reaches its previous cylinder-side position");
                }
                DriveRetarget.Unbind(drive);
                foreach (var part in rig.originals)
                    Check(ReferenceEquals(drive.Find(part.Key).GetComponent<MeshFilter>().sharedMesh, part.Value),
                        "Anchored cylinder retarget restores the native mesh");
            }
        }

        static void Main(string[] args)
        {
            using var native = JsonDocument.Parse(File.ReadAllText(args[0]));
            using var animation = JsonDocument.Parse(File.ReadAllText(args[1]));
            var data = native.RootElement;
            var anim = animation.RootElement;
            CheckAnchoredCylinderFrame(data, anim);
            var oldRig = new Baseline.WheelRearranger(data, anim);
            var newRig = new Candidate.WheelRearranger(data, anim);
            oldRig.root.localPosition = newRig.root.localPosition = new(213, 4, -321);
            oldRig.root.localRotation = newRig.root.localRotation = Quaternion.AngleAxis(37, Vector3.up);
            foreach (float yaw in new[] { -5f, 0f, 5f })
            {
                oldRig.rearBogie.localRotation = newRig.rearBogie.localRotation = Quaternion.AngleAxis(yaw, Vector3.up);
                var old = oldRig.Capture();
                var now = newRig.Capture();
                Near(now.Scale, old.Scale * 1.07f, "Driver scale grows by 7 percent");
                Near(now.Radius, old.Radius * 1.07f, "Driver radius grows by 7 percent");
                // James, 23 Nov 2026: the cylinders' middle (scale .75 about the origin) is midway between the two lead axles.
                Near(now.Offset, (now.Lead1 + now.Lead2) * .5f - .75f * (8.803f + 10.22f) * .5f, "Cylinder middle is midway between the lead axles", .001f);
                Near(now.CylinderScale, old.CylinderScale, "Cylinder physical scale stays fixed");
                Near(now.Lead1, old.Lead1, "Front leading axle stays fixed");
                Near(now.Lead2, old.Lead2, "Rear leading axle stays fixed");
                Near(now.Trail1, old.Trail1, "Front trailing axle stays fixed");
                Near(now.Trail2, old.Trail2, "Rear trailing axle stays fixed");
                Near(now.Drivers[0], old.Drivers[0], "First driver retains its longitudinal centre");
                for (int i = 1; i < 7; i++)
                    Near(now.Drivers[i - 1] - now.Drivers[i], (old.Drivers[i - 1] - old.Drivers[i]) * 1.07f, "Driver pitch scales");
            }
            oldRig.rearBogie.localRotation = newRig.rearBogie.localRotation = Quaternion.identity;
            var baseline = oldRig.Capture();
            var candidate = newRig.Capture();
            float flange = .758579f * candidate.Scale;
            float frontGap = candidate.Lead2 - .355f - (candidate.Drivers[0] + flange);
            float rearGap = candidate.Drivers[6] - flange - (candidate.Trail1 + .355f);
            Check(frontGap > .15f, "Leading truck clears the front driver flange");
            Check(rearGap > .40f, "Trailing truck clears the rear driver flange by over 40 cm");
            Check(candidate.Drivers[5] - candidate.Drivers[6] > 2f * flange, "Adjacent flanged rear drivers remain clear");
            Near((candidate.Trail1 + candidate.Trail2) * .5f, .9558f - 3.77f, "Unchanged cab front stays midway between trailing axles", .001f);
            var update = typeof(DriveRetarget).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
            float worstEndpoint = 0;
            foreach (bool left in new[] { false, true })
            {
                var old = new AnimatedRig(data, anim, baseline, left);
                var now = new AnimatedRig(data, anim, candidate, left);
                old.root.localPosition = now.root.localPosition = new(250, 6, -410);
                old.root.localRotation = now.root.localRotation = Quaternion.AngleAxis(-71, Vector3.up);
                // The cylinders also moved forward to the middle of the lead axles (23 Nov 2026): candidate.Offset - baseline.Offset.
                var cylinderShift = old.root.TransformVector(Vector3.forward * (old.shift + candidate.Offset - baseline.Offset));
                var originalVertices = now.originals.ToDictionary(x => x.Key, x => x.Value.vertices.ToArray());
                var cup = now.drive.Find("s282_mech_push_rod/Oiling1");
                var cupLocal = cup.localPosition;
                now.lod.AllowPrecisionBounds = true;
                newRig.BindMotion(now.drive, now.root);
                var retarget = now.drive.GetComponent<DriveRetarget>();
                Near(cup.position, old.drive.Find("s282_mech_push_rod/Oiling1").position + cylinderShift, "Crosshead cup binds at the previous cylinder position");
                var provider = cup.gameObject.AddComponent<DV.Util.PositionSyncProvider>();
                var consumer = new GameObject("fixture cup").AddComponent<DV.Util.PositionSyncConsumer>();
                consumer.SetProviderTransform(provider);
                retarget.BindOilCup(cup, cupLocal, consumer);
                Check(now.lod.GetLODs()[0].renderers.All(r => r.name.StartsWith("[Rearranged retarget]")), "LOD uses retargeted renderers");
                foreach (var clip in anim.GetProperty("clips").EnumerateArray())
                foreach (var frame in clip.GetProperty("frames").EnumerateArray())
                {
                    old.Pose(clip, frame);
                    now.Pose(clip, frame);
                    update.Invoke(retarget, null);
                    poses++;
                    foreach (string path in now.originals.Keys)
                    {
                        var source = now.drive.Find(path);
                        var proxy = now.Proxy(path);
                        var oldSource = old.drive.Find(path);
                        if (!now.lengths.ContainsKey(path))
                        {
                            Near(proxy.position, oldSource.position + cylinderShift, "Rendered cylinder-side pivot stays fixed");
                            continue;
                        }
                        bool mainRod = path.StartsWith("s282_mech_wheels_connect/s282_mech_push_rod_to_connect", StringComparison.Ordinal);
                        float pin = mainRod ? 3.15f : 1.56f;
                        var original = originalVertices[path];
                        var edited = proxy.GetComponent<MeshFilter>().sharedMesh.vertices;
                        int boss = Enumerable.Range(0, original.Length).First(i => Math.Abs(original[i].z - pin) < .14f);
                        float newPin = pin + edited[boss].z - original[boss].z;
                        var end = proxy.TransformPoint(Vector3.forward * newPin);
                        var oldEnd = oldSource.TransformPoint(Vector3.forward * pin) + cylinderShift;
                        worstEndpoint = Math.Max(worstEndpoint, (end - oldEnd).magnitude);
                        Near(end, oldEnd, "Rod reaches the previous cylinder-side endpoint");
                        var pivot = mainRod ? now.drive.TransformVector(Vector3.forward * -1.5535f) : Vector3.zero;
                        Near(proxy.position, source.position + pivot, "Rod stays on its driving pivot");
                        Near(proxy.localScale, Vector3.one, "Rod remesh keeps bearing scale");
                    }
                    Near(cup.position, now.Proxy("s282_mech_push_rod").TransformPoint(cupLocal), "Crosshead cup follows the visible crosshead");
                    Near(consumer.transform.position, cup.position, "Crosshead cup consumer follows the provider");
                }
                DriveRetarget.Unbind(now.drive);
                foreach (var part in now.originals)
                {
                    Check(ReferenceEquals(now.drive.Find(part.Key).GetComponent<MeshFilter>().sharedMesh, part.Value), "Retarget restores the source mesh");
                    Check(part.Value.vertices.SequenceEqual(originalVertices[part.Key]), "Shared rod source vertices stay immutable");
                }
                Check(now.lod.GetLODs()[0].renderers.SequenceEqual(now.renderers), "Retarget restores the LOD renderer list");
                for (int repeat = 0; repeat < 3; repeat++)
                {
                    cup.localPosition = cupLocal;
                    newRig.BindMotion(now.drive, now.root);
                    DriveRetarget.Unbind(now.drive);
                }
                Check(now.drive.GetComponents<DriveRetarget>().Length == 0, "Repeated retarget cleanup removes the component");
            }
            var report = new
            {
                passed = true, checks, nativePoseScenarios = poses, driverSizeIncreasePercent = 7,
                frontFlangeClearanceM = frontGap, rearFlangeClearanceM = rearGap, worstEndpointDifferenceM = worstEndpoint,
                limitations = "Managed transforms and sampled native animation. The LOD stand-in checks membership and restoration. In-game shoe/frame clearance and appearance need testing."
            };
            File.WriteAllText(args[2], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine(JsonSerializer.Serialize(report));
        }
    }
}
