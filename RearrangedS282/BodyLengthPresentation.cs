#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS282
{
    // Reuse native MeshFilters, materials and LOD renderer membership. Every
    // selection starts from the retained source, never the previous deformation.
    internal sealed class BodyLengthPresentation : MonoBehaviour
    {
        private readonly List<Action> restore=new List<Action>();
        private readonly List<Mesh> owned=new List<Mesh>();
        private int arrangement=-1;
        private bool complete;
        private static readonly HashSet<string> bodyParts=new HashSet<string>{
            "s282a_body","s282a_running_boards","s282a_frame_left","s282a_frame_right","s282a_frame_box_front",
            "s282a_handrail_l","s282a_handrail_r","s282a_handrail_f","s282a_front_boiler_support",
            "s282a_pilot_frame","s282a_pilot_tubes","s282a_pilot","s282a_toolbox","s282a_steps_l","s282a_steps_r",
            "s282a_stack","s282a_sand_dome","s282a_bell","s282a_bell_air_line"};

        internal static BodyLengthPresentation Begin(TrainCar car,BodyLengthLayout layout)
        {
            var owner=car.GetComponent<BodyLengthPresentation>()??car.gameObject.AddComponent<BodyLengthPresentation>();
            owner.Suspend();owner.arrangement=layout.Arrangement;
            try
            {
                var body=car.transform.Find("LocoS282A_Body");
                foreach(int lod in new[]{0,1})
                {
                    var root=body.Find("Static_LOD"+lod)?.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                    if(root==null)throw new InvalidOperationException("Measured S282 split body LOD is unavailable.");
                    foreach(string name in bodyParts)
                    {
                        if(lod==0&&name=="s282a_pilot")continue;
                        if(lod==1&&(name=="s282a_pilot_frame"||name=="s282a_pilot_tubes"||name=="s282a_frame_left"||name=="s282a_frame_right"||name=="s282a_frame_box_front"))continue;
                        var filter=root.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f=>f.name==name);
                        if(filter==null)throw new InvalidOperationException("Measured S282 body part is missing: LOD"+lod+" "+name);
                        owner.Shape(car,filter,layout,name);
                    }
                }
                foreach(int lod in new[]{2,3})
                {
                    string name="s282_locomotive_body_LOD"+lod;
                    var filter=body.Find("Static_LOD"+lod+"/"+name)?.GetComponent<MeshFilter>();
                    if(filter==null)throw new InvalidOperationException("Measured coarse S282 body is unavailable.");
                    owner.Shape(car,filter,layout,name);
                }
                return owner;
            }
            catch{owner.Suspend();throw;}
        }
        private void Shape(TrainCar car,MeshFilter filter,BodyLengthLayout layout,string part)
        {
            var original=filter.sharedMesh;
            var mesh=BodyLengthMesh.Resize(original,car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix,layout,part);
            owned.Add(mesh);restore.Add(()=>{if(filter!=null)filter.sharedMesh=original;});filter.sharedMesh=mesh;
        }
        internal void Move(TrainCar car,Transform part,float delta)
        {
            if(part==null)throw new InvalidOperationException("Measured body fitting is missing.");
            var original=part.localPosition;restore.Add(()=>{if(part!=null)part.localPosition=original;});
            part.position+=car.transform.TransformVector(Vector3.forward*delta);
        }
        internal void ReservoirPipe(TrainCar car,Transform part,float delta)
        {
            var filter=part.GetComponent<MeshFilter>();var original=filter.sharedMesh;
            var toCar=car.transform.worldToLocalMatrix*part.localToWorldMatrix;
            // Measured native output pipe end rings (nine vertices per ring).
            bool lod1=part.parent.parent.name=="Static_LOD1";
            var start=toCar.MultiplyPoint3x4(lod1?new Vector3(-.79415f,1.82495f,8.93375f-4.885f):new Vector3(-.79477f,1.82674f,8.92875f-4.88f));
            var end=toCar.MultiplyPoint3x4(lod1?new Vector3(-.56703f,1.17111f,10.00764f-4.885f):new Vector3(-.56765f,1.17289f,10.00264f-4.88f))+Vector3.forward*delta;
            // A very short body reverses the longitudinal route. Reuse the
            // existing round-elbow builder instead of a negative pipe scale.
            var asset=SteamPipePresentation.TransferAsset;
            var builder=new SteamDuctMesh.Builder(new SteamDuctMesh.Template(asset.vertices,asset.triangles,asset.uv));
            builder.Tube(new[]{start,new Vector3(start.x,start.y,end.z),new Vector3(end.x,start.y,end.z),end},.012f,.05f);
            var mesh=new Mesh{name="Rearranged reservoir feed "+arrangement};owned.Add(mesh);
            mesh.SetVertices(builder.Vertices);mesh.SetNormals(builder.Normals);
            var uv=original.uv;var paint=uv.Length==0?Vector2.zero:uv[0];
            mesh.SetUVs(0,Enumerable.Repeat(paint,builder.Vertices.Count).ToList());mesh.SetTriangles(builder.Triangles,0);
            BodyLengthMesh.Transform(mesh,toCar.inverse);mesh.RecalculateTangents();
            restore.Add(()=>{if(filter!=null)filter.sharedMesh=original;});filter.sharedMesh=mesh;
        }
        internal void Finish(TrainCar car,BodyLengthLayout layout)
        {
            if(arrangement!=layout.Arrangement)throw new InvalidOperationException("Body presentation recipe changed during conversion.");
            Move(car,car.transform.Find("LocoS282A_Headlights/FrontSide"),layout.Delta);
            Move(car,car.transform.Find("LocoS282A_Particles/SteamSmoke"),layout.Delta);
            foreach(string lod in new[]{"Static_LOD0","Static_LOD1","Static_LOD2","Static_LOD3"})
            {
                var root=car.transform.Find("LocoS282A_Body/"+lod);if(root==null)continue;
                foreach(Transform part in root)
                {
                    if(part.name.StartsWith("s282a_split_smokebox",StringComparison.Ordinal)||
                        part.name.StartsWith("s282_smokebox",StringComparison.Ordinal)||
                        part.name.StartsWith("s282_locomotive_smokebox",StringComparison.Ordinal)||
                        part.name.StartsWith("s282_buffer_stems",StringComparison.Ordinal))Move(car,part,layout.Delta);
                    else if(part.name.StartsWith("s282_bell_hammer",StringComparison.Ordinal)&&layout.BellShift!=0)Move(car,part,layout.BellShift);
                }
            }
            foreach(var lod in car.GetComponentsInChildren<LODGroup>(true))lod.RecalculateBounds();
            complete=true;
        }
        internal static void RequireComplete(TrainCar car,int id)
        {
            var owner=car.GetComponent<BodyLengthPresentation>();
            if(owner==null||!owner.complete||owner.arrangement!=id)
                throw new InvalidOperationException("Measured body presentation did not finish.");
        }
        internal static void Suspend(TrainCar car)=>car?.GetComponent<BodyLengthPresentation>()?.Suspend();
        private void Suspend()
        {
            for(int i=restore.Count-1;i>=0;i--)restore[i]();restore.Clear();
            foreach(var mesh in owned)if(mesh!=null)Object.Destroy(mesh);owned.Clear();
            arrangement=-1;complete=false;
        }
        private void OnDestroy(){Suspend();}
    }
}
#endif
