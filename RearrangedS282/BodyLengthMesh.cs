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
                bool islands=part=="s282a_body"||part.Contains("body_LOD")||part.Contains("collider");
                if(islands)
                {
                    foreach(var group in Islands(input))
                    {
                        var bounds=group.Item2;float? shift=null;
                        if(FixedChassis(bounds))shift=0f;
                        else if(bounds.min.z>6.3f&&bounds.max.z<8.1f&&bounds.min.y>3f)shift=layout.SandShift;
                        else if(bounds.min.z>5.2f&&bounds.max.z<5.56f&&bounds.min.y>3.4f)shift=layout.BellShift;
                        else if(bounds.min.z>6.45f&&bounds.max.z<7.9f&&bounds.min.y>1.5f&&bounds.max.y<3.07f)shift=layout.SandShift;
                        else if(bounds.min.z>6.9f&&bounds.max.z<9f&&bounds.min.y>1.6f&&bounds.max.y<2.21f)shift=0f;
                        else if(bounds.size.z<.25f)shift=layout.MapZ(bounds.center.z)-bounds.center.z;
                        var section=Select(input,group.Item1);owned.Add(section);
                        // Two narrow native rear frame bars extend to z-2.264,
                        // almost a metre behind the rear coupling. Short bodies
                        // need those bars to end at the coupling, with their
                        // original end caps retained. Rear wheel gear is separate.
                        if(layout.Delta<0f&&bounds.min.z < -2.20f&&bounds.max.z<.90f&&
                            bounds.min.y>.73f&&bounds.max.y<.86f&&Mathf.Max(Mathf.Abs(bounds.min.x),Mathf.Abs(bounds.max.x))<.20f)
                        {
                            float scale=(bounds.max.z+1.365f)/bounds.size.z;
                            Transform(section,Matrix4x4.Translate(Vector3.forward*(bounds.max.z*(1f-scale)))*Matrix4x4.Scale(new Vector3(1,1,scale)));
                        }
                        if (layout.Delta > 0f && part == "s282a_body" && IsCabWhistleCord(bounds))
                        {
                            // Stretch the free run continuously between the cab and
                            // first guide. Mapping it through the barrel cuts would
                            // flatten the sloping cord locally and kink it at each cut.
                            float rear = bounds.min.z;
                            float span = bounds.size.z;
                            float rearShift = layout.MapZ(rear) - rear;
                            float frontShift = layout.MapZ(bounds.max.z) - bounds.max.z;
                            float scale = 1f + (frontShift - rearShift) / span;
                            Transform(section, Matrix4x4.Translate(Vector3.forward * (rearShift + rear * (1f - scale))) *
                                Matrix4x4.Scale(new Vector3(1f, 1f, scale)));
                            pieces.Add(section);
                        }
                        else Add(section,shift);
                    }
                }
                else
                {
                    float? shift=part=="s282a_sand_dome"?(float?)layout.SandShift:
                        part=="s282a_bell"?layout.BellShift:null;
                    // Lengthened: the air line follows the same slices as the
                    // running board it is clamped to, and so ends at the bell.
                    if(part=="s282a_bell_air_line"&&layout.Delta<0f)
                    {
                        float adjustment=layout.BellShift-layout.RearShift;
                        using(var sections=BodySectionResizer.Create(input,new BodySectionMap(.824f,5.356f,adjustment),false))
                            foreach(var mesh in sections.Sections){var copy=Object.Instantiate(mesh);Translate(copy,layout.RearShift);owned.Add(copy);pieces.Add(copy);}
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
                    var mapped=mesh;
                    foreach(var map in layout.StretchMaps)
                    using(var sections=BodySectionResizer.Create(mapped,map,false))
                    {mapped=Merge(sections.Sections.ToList(),source.subMeshCount);owned.Add(mapped);}
                    Translate(mapped,layout.RearShift);pieces.Add(mapped);
                }
            }
            finally{foreach(var mesh in owned)if(mesh!=null)Object.Destroy(mesh);}
        }

        // Welded free run in both split body LODs, from car z .799/.804 to
        // 3.472/3.477. The first guide and the next pieces are separate islands.
        private static bool IsCabWhistleCord(Bounds bounds) =>
            bounds.min.z > .78f && bounds.min.z < .83f && bounds.max.z > 3.45f && bounds.max.z < 3.49f &&
            bounds.min.y > 3.38f && bounds.max.y < 4f && bounds.min.x > .18f && bounds.max.x < .79f;

        // Preserve native cylinder/guide, suspension/brake and connected
        // wheel-side islands inside composite contact/body meshes.
        private static bool FixedChassis(Bounds b) =>
            b.max.y<1.71f&&b.min.y<1.40f&&b.min.z>2.40f ||
            b.max.y<1.71f&&b.min.y<1.40f&&b.min.x*b.max.x>0f&&
                Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))<.85f&&
                Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>.18f&&b.size.z<2.5f ||
            b.min.x*b.max.x>0f&&b.min.y<.60f&&b.max.y<1.95f&&b.min.z>2.40f&&b.max.z<8.80f&&b.size.z>6f;

        private static void Translate(Mesh mesh,float z)
        {var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i].z+=z;mesh.vertices=v;mesh.RecalculateBounds();}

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
