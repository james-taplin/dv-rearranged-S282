#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS282
{
    internal static class BodyLengthMesh
    {
        internal static Mesh Resize(Mesh source,Matrix4x4 toCar,BodyLengthLayout layout,string part)
        {
            if(layout.Delta==0)return source;
            source=MeshFinder.Instance.ReadableBodyMesh(source);
            var input=Object.Instantiate(source);var owned=new List<Mesh>{input};
            try
            {
                Transform(input,toCar);
                var pieces=new List<Mesh>();
                bool tank=layout.RaisedReservoirs&&part.StartsWith("s282a_air_tank_",StringComparison.Ordinal);
                bool islands=tank||part=="s282a_body"||part.Contains("body_LOD")||part.Contains("collider");
                if(islands)
                {
                    foreach(var group in Islands(input))
                    {
                        var bounds=group.Item2;float? shift=null;
                        if(layout.RaisedReservoirs&&OldAirFeed(bounds))continue;
                        if(tank||layout.RaisedReservoirs&&Reservoir(bounds))
                        {
                            var reservoir=Select(input,group.Item1);owned.Add(reservoir);
                            MoveReservoir(reservoir,bounds,layout,tank);pieces.Add(reservoir);continue;
                        }
                        if(bounds.min.z>6.3f&&bounds.max.z<8.1f&&bounds.min.y>3f)shift=layout.SandShift;
                        else if(bounds.min.z>5.2f&&bounds.max.z<5.56f&&bounds.min.y>3.4f)shift=layout.BellShift;
                        else if(bounds.min.z>6.45f&&bounds.max.z<7.9f&&bounds.min.y>1.5f&&bounds.max.y<3.07f)shift=layout.SandShift;
                        else if(bounds.min.z>6.9f&&bounds.max.z<9f&&bounds.min.y>1.6f&&bounds.max.y<2.21f)shift=0f; // reservoirs retained
                        else if(bounds.size.z<.25f)shift=layout.Map.MapZ(bounds.center.z)-bounds.center.z;
                        var section=Select(input,group.Item1);owned.Add(section);
                        Add(section,shift);
                    }
                    if(layout.RaisedReservoirs&&(part=="s282_body_player_collider"||part=="s282_body_item_collider"))
                    {
                        var air=BodyLengthAir.Create(layout,Vector2.zero);owned.Add(air);
                        air.subMeshCount=source.subMeshCount;pieces.Add(air);
                    }
                }
                else
                {
                    float? shift=part=="s282a_sand_dome"?(float?)layout.SandShift:
                        part=="s282a_bell"?layout.BellShift:null;
                    if(part=="s282a_bell_air_line")
                    {
                        using(var sections=BodySectionResizer.Create(input,new BodySectionMap(.824f,5.356f,layout.BellShift),false))
                            foreach(var mesh in sections.Sections){var copy=Object.Instantiate(mesh);owned.Add(copy);pieces.Add(copy);}
                    }
                    else Add(input,shift);
                }
                var result=Merge(pieces,source.subMeshCount);owned.Add(result);
                Transform(result,toCar.inverse);result.name="Rearranged body "+layout.Arrangement+" "+part;
                owned.Remove(result);return result;

                void Add(Mesh mesh,float? shift)
                {
                    if(shift.HasValue)
                    {
                        var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i].z+=shift.Value;mesh.vertices=v;mesh.RecalculateBounds();
                        pieces.Add(mesh);return;
                    }
                    using(var sections=BodySectionResizer.Create(mesh,layout.Map,false))
                        foreach(var section in sections.Sections)
                            if(section.vertexCount!=0){var copy=Object.Instantiate(section);owned.Add(copy);pieces.Add(copy);}
                }
            }
            finally{foreach(var mesh in owned)if(mesh!=null)Object.Destroy(mesh);}
        }

        private static bool Reservoir(Bounds b)
        {
            float inner=Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),outer=Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x));
            if(b.min.x*b.max.x<=0||inner<.55f||outer>1.11f||b.min.z<6.90f||b.max.z>8.97f||b.min.y<1.60f||b.max.y>2.21f)return false;
            return b.size.z>1.8f&&b.size.x>.35f&&b.size.y>.35f||
                b.size.z<.12f&&(b.min.y>1.99f||b.min.y>1.79f&&b.max.y<1.87f);
        }
        private static bool OldAirFeed(Bounds b) =>
            b.min.z>8.85f&&b.max.z<9.10f&&b.min.y>1.70f&&b.max.y<1.92f&&b.size.x>.25f&&
                Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))<.85f||
            b.min.z>8.85f&&b.max.z<10.10f&&b.min.y>1.10f&&b.max.y<1.90f&&b.size.z>.90f&&b.size.y>.50f&&
                Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>.50f&&Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))<.85f;

        private static void MoveReservoir(Mesh mesh,Bounds bounds,BodyLengthLayout layout,bool alreadyMoved=false)
        {
            float rise=alreadyMoved?BodyLengthLayout.ReservoirRise:0f;
            var v=mesh.vertices;bool support=bounds.min.y-rise>1.99f&&bounds.max.y-rise>2.10f&&bounds.size.z<.12f;
            float centreX=Mathf.Sign(bounds.center.x)*(BodyLengthLayout.ReservoirCentreX+(alreadyMoved?BodyLengthLayout.ReservoirOut:0f));
            var shift=alreadyMoved?Vector3.zero:layout.ReservoirOffset(bounds.center.x);
            for(int i=0;i<v.Length;i++)
            {
                if(support)v[i]=new Vector3(2f*centreX-v[i].x,2f*(BodyLengthLayout.ReservoirCentreY+rise)-v[i].y,v[i].z);
                v[i]+=shift;
            }
            mesh.vertices=v;
            if(support)
            {
                // Rotate the retained top straps 180 degrees about the vessel's
                // longitudinal axis to form saddles seated on the running boards.
                var n=mesh.normals;for(int i=0;i<n.Length;i++)n[i]=new Vector3(-n[i].x,-n[i].y,n[i].z);mesh.normals=n;
                var t=mesh.tangents;for(int i=0;i<t.Length;i++)t[i]=new Vector4(-t[i].x,-t[i].y,t[i].z,t[i].w);mesh.tangents=t;
            }
            mesh.RecalculateBounds();
        }

        internal static Mesh AddCoarseReservoirs(Mesh body,Matrix4x4 bodyToCar,Mesh native,Matrix4x4 nativeToCar,BodyLengthLayout layout)
        {
            var input=Object.Instantiate(MeshFinder.Instance.ReadableBodyMesh(native));var target=Object.Instantiate(body);
            var owned=new List<Mesh>{input,target};
            try
            {
                Transform(input,nativeToCar);Transform(target,bodyToCar);var pieces=new List<Mesh>{target};int count=0;
                foreach(var group in Islands(input))if(Reservoir(group.Item2))
                {var tank=Select(input,group.Item1);owned.Add(tank);MoveReservoir(tank,group.Item2,layout);pieces.Add(tank);count++;}
                if(count!=2)throw new InvalidOperationException("Measured coarse reservoir pair is unavailable.");
                var result=Merge(pieces,body.subMeshCount);owned.Add(result);Transform(result,bodyToCar.inverse);result.name=body.name;owned.Remove(result);return result;
            }
            finally{foreach(var mesh in owned)Object.Destroy(mesh);}
        }

        internal static void Transform(Mesh mesh,Matrix4x4 matrix)
        {
            var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);mesh.vertices=v;
            var n=mesh.normals;var normal=matrix.inverse.transpose;
            for(int i=0;i<n.Length;i++)n[i]=normal.MultiplyVector(n[i]).normalized;mesh.normals=n;
            var t=mesh.tangents;for(int i=0;i<t.Length;i++)
            {var d=matrix.MultiplyVector(new Vector3(t[i].x,t[i].y,t[i].z)).normalized;t[i]=new Vector4(d.x,d.y,d.z,t[i].w);}mesh.tangents=t;
            mesh.RecalculateBounds();
        }

        // Weld only for connected-component classification, preserving every
        // original hard edge/UV seam in the actual output vertex attributes.
        private static IEnumerable<Tuple<HashSet<int>,Bounds>> Islands(Mesh source)
        {
            var v=source.vertices;var parent=Enumerable.Range(0,v.Length).ToArray();
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            void Join(int a,int b){parent[Root(a)]=Root(b);}
            var weld=new Dictionary<(int,int,int),int>();
            for(int i=0;i<v.Length;i++)
            {
                var key=(Mathf.RoundToInt(v[i].x*100000),Mathf.RoundToInt(v[i].y*100000),Mathf.RoundToInt(v[i].z*100000));
                if(weld.TryGetValue(key,out int other))Join(i,other);else weld.Add(key,i);
            }
            var triangles=source.triangles;
            for(int i=0;i<triangles.Length;i+=3){Join(triangles[i],triangles[i+1]);Join(triangles[i],triangles[i+2]);}
            var groups=new Dictionary<int,HashSet<int>>();
            foreach(int i in triangles){int r=Root(i);if(!groups.TryGetValue(r,out var set))groups.Add(r,set=new HashSet<int>());set.Add(i);}
            foreach(var set in groups.Values)
            {var bounds=new Bounds(v[set.First()],Vector3.zero);foreach(int i in set)bounds.Encapsulate(v[i]);yield return Tuple.Create(set,bounds);}
        }

        private static Mesh Select(Mesh source,HashSet<int> vertices)
        {
            var selection=Object.Instantiate(source);
            for(int s=0;s<source.subMeshCount;s++)
            {
                var triangles=source.GetTriangles(s);var kept=new List<int>();
                for(int i=0;i<triangles.Length;i+=3)if(vertices.Contains(triangles[i])){kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);}
                selection.SetTriangles(kept,s);
            }
            // The existing plane clipper copies only referenced vertices. This
            // avoids LMS frame/subframe meshes' unused stored-vertex bounds.
            try{return ArticulatedFrameClipper.Clip(selection,new Vector3(0,0,-1000),Vector3.forward,true);}
            finally{Object.Destroy(selection);}
        }

        private static Mesh Merge(List<Mesh> pieces,int materials)
        {
            var slots=new List<Mesh>();var result=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            try
            {
                for(int s=0;s<materials;s++)
                {
                    var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};slots.Add(mesh);
                    mesh.CombineMeshes(pieces.Where(m=>m.GetIndexCount(s)>0).Select(m=>new CombineInstance{mesh=m,subMeshIndex=s,transform=Matrix4x4.identity}).ToArray(),true,false);
                }
                result.CombineMeshes(slots.Select(m=>new CombineInstance{mesh=m,transform=Matrix4x4.identity}).ToArray(),false,false);
                result.RecalculateBounds();return result;
            }
            catch{Object.Destroy(result);throw;}
            finally{foreach(var mesh in slots)Object.Destroy(mesh);}
        }
    }
}
#endif
