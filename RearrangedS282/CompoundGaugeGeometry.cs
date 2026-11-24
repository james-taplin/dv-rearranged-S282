using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Pure geometry for the compound LP receiver dial. The S282 cab draws its
    // small dials (speed, sand, chest, two 0-8 bar brake dials) as one combined
    // mesh, s282_gauges; only the needles are separate. Each dial is one welded
    // piece (face and bezel) plus a small hub piece at the needle pivot.
    //
    // The LP dial is a copy of a native 0-8 bar brake dial, turned into the
    // chest dial's frame (centre at the hub, axes from the face texture's
    // u/v directions) and moved along the chest dial by an offset given in
    // that frame. Everything stays in the combined mesh's own space.
    internal static class CompoundGaugeGeometry
    {
        // First 0-8 bar brake face in the LocoS282A_Gauges atlas (UV bbox
        // u .45-.72, v .36-.63 as measured from the exported s282_gauges mesh).
        internal static readonly Vector2 LowPressureFaceUv = new Vector2(.585f, .495f);
        internal const float FaceUvTolerance = .06f;

        internal sealed class Piece
        {
            internal readonly List<int> Triangles = new List<int>(); // corner indices into the source arrays
            internal readonly List<int> SubMeshes = new List<int>();  // per triangle
            internal Vector3 Centroid, Min, Max;
            internal Vector2 UvMin, UvMax;
            internal Vector2 UvCentre => (UvMin + UvMax) * .5f;
            internal float Extent => Math.Max(Max.x - Min.x, Math.Max(Max.y - Min.y, Max.z - Min.z));
        }

        internal struct Frame
        {
            internal Vector3 Centre, Right, Up, Normal;
            internal Vector3 ToLocal(Vector3 p){var d=p-Centre;return new Vector3(Dot(d,Right),Dot(d,Up),Dot(d,Normal));}
            internal Vector3 ToMesh(Vector3 l)=>Centre+Right*l.x+Up*l.y+Normal*l.z;
            internal Vector3 DirectionToMesh(Vector3 l)=>Right*l.x+Up*l.y+Normal*l.z;
        }

        internal sealed class Dial
        {
            internal Piece Body, Hub;
            internal Frame Frame;
        }

        internal sealed class Copy
        {
            internal Vector3[] Vertices; internal Vector3[] Normals; internal Vector2[] Uv;
            internal int[][] SubMeshTriangles; // indexed by source submesh
            internal Vector3 Centre;           // new dial centre in mesh space
        }

        // triangles[s] are the source submesh index lists.
        internal static List<Piece> Pieces(Vector3[] vertices, Vector2[] uv, int[][] triangles)
        {
            if(vertices==null||uv==null||triangles==null||uv.Length!=vertices.Length)throw new InvalidOperationException("Native gauge mesh is unreadable or has no UVs.");
            var weld=new Dictionary<(int,int,int),int>();var parent=new int[vertices.Length];
            for(int i=0;i<vertices.Length;i++)parent[i]=i;
            int Find(int a){while(parent[a]!=a){parent[a]=parent[parent[a]];a=parent[a];}return a;}
            void Union(int a,int b){a=Find(a);b=Find(b);if(a!=b)parent[a]=b;}
            for(int i=0;i<vertices.Length;i++)
            {
                var v=vertices[i];var key=((int)Math.Round(v.x*1e5),(int)Math.Round(v.y*1e5),(int)Math.Round(v.z*1e5));
                if(weld.TryGetValue(key,out int other))Union(i,other);else weld[key]=i;
            }
            for(int s=0;s<triangles.Length;s++)for(int t=0;t+2<triangles[s].Length;t+=3){Union(triangles[s][t],triangles[s][t+1]);Union(triangles[s][t],triangles[s][t+2]);}
            var pieces=new Dictionary<int,Piece>();
            for(int s=0;s<triangles.Length;s++)for(int t=0;t+2<triangles[s].Length;t+=3)
            {
                int root=Find(triangles[s][t]);
                if(!pieces.TryGetValue(root,out var piece))pieces[root]=piece=new Piece();
                piece.Triangles.Add(triangles[s][t]);piece.Triangles.Add(triangles[s][t+1]);piece.Triangles.Add(triangles[s][t+2]);piece.SubMeshes.Add(s);
            }
            foreach(var piece in pieces.Values)
            {
                var used=piece.Triangles.Distinct().ToArray();
                var sum=Vector3.zero;var min=vertices[used[0]];var max=min;var umin=uv[used[0]];var umax=umin;
                foreach(int i in used)
                {
                    var v=vertices[i];sum=sum+v;
                    min=new Vector3(Math.Min(min.x,v.x),Math.Min(min.y,v.y),Math.Min(min.z,v.z));max=new Vector3(Math.Max(max.x,v.x),Math.Max(max.y,v.y),Math.Max(max.z,v.z));
                    umin=new Vector2(Math.Min(umin.x,uv[i].x),Math.Min(umin.y,uv[i].y));umax=new Vector2(Math.Max(umax.x,uv[i].x),Math.Max(umax.y,uv[i].y));
                }
                piece.Centroid=sum*(1f/used.Length);piece.Min=min;piece.Max=max;piece.UvMin=umin;piece.UvMax=umax;
            }
            return pieces.Values.ToList();
        }

        // A dial body is the larger piece (several centimetres); its hub is the
        // tiny piece whose centre lies on the dial axis near the face.
        internal static Dial DialNear(List<Piece> pieces,Vector3[] vertices,Vector2[] uv,Vector3 point)
        {
            var body=pieces.Where(p=>p.Extent>.04f&&p.Extent<.2f).OrderBy(p=>(p.Centroid-point).magnitude).FirstOrDefault();
            if(body==null||(body.Centroid-point).magnitude>.06f)throw new InvalidOperationException("No native dial was found at the chest gauge needle.");
            return Measure(pieces,vertices,uv,body);
        }
        internal static Dial DialWithFace(List<Piece> pieces,Vector3[] vertices,Vector2[] uv,Vector2 faceUv)
        {
            var body=pieces.Where(p=>p.Extent>.04f&&p.Extent<.2f&&(p.UvCentre-faceUv).magnitude<FaceUvTolerance)
                .OrderBy(p=>(p.UvCentre-faceUv).magnitude).FirstOrDefault();
            if(body==null)throw new InvalidOperationException("The native 0-8 bar dial was not found in the cab gauge mesh.");
            return Measure(pieces,vertices,uv,body);
        }
        private static Dial Measure(List<Piece> pieces,Vector3[] vertices,Vector2[] uv,Piece body)
        {
            var frame=FaceFrame(body,vertices,uv);
            var hub=pieces.Where(p=>p!=body&&p.Extent<.012f).OrderBy(p=>Off(frame,p.Centroid)).FirstOrDefault();
            if(hub==null||Off(frame,hub.Centroid)>.006f)throw new InvalidOperationException("The native dial hub was not found.");
            // The needle pivots on the hub: it is the dial centre.
            var local=frame.ToLocal(hub.Centroid);frame.Centre=frame.ToMesh(new Vector3(local.x,local.y,0));
            return new Dial{Body=body,Hub=hub,Frame=frame};
            float Off(Frame f,Vector3 p){var l=f.ToLocal(p);return (float)Math.Sqrt(l.x*l.x+l.y*l.y);}
        }

        // Axes from the face print: right = direction of increasing u, up = of
        // increasing v. Each native dial body is a flat 32-triangle fan carrying
        // the whole print (bezel included); weight each triangle by its UV area.
        internal static Frame FaceFrame(Piece body,Vector3[] vertices,Vector2[] uv)
        {
            var du=Vector3.zero;var dv=Vector3.zero;var faceSum=Vector3.zero;float weight=0;
            for(int t=0;t+2<body.Triangles.Count;t+=3)
            {
                int a=body.Triangles[t],b=body.Triangles[t+1],c=body.Triangles[t+2];
                var e1=vertices[b]-vertices[a];var e2=vertices[c]-vertices[a];var t1=uv[b]-uv[a];var t2=uv[c]-uv[a];
                float det=t1.x*t2.y-t2.x*t1.y;if(Math.Abs(det)<1e-9f)continue;
                // dP/du, dP/dv scaled by |det| (= UV area weight).
                float sign=det>0?1:-1;
                du=du+(e1*t2.y-e2*t1.y)*sign;dv=dv+(e2*t1.x-e1*t2.x)*sign;
                float w=Math.Abs(det);faceSum=faceSum+(vertices[a]+vertices[b]+vertices[c])*(w/3f);weight+=w;
            }
            if(weight<=0||du.magnitude<1e-9f||dv.magnitude<1e-9f)throw new InvalidOperationException("The native dial face print could not be measured.");
            var right=Unit(du);var normal=Unit(Cross(right,dv));var up=Cross(normal,right);
            return new Frame{Centre=faceSum*(1f/weight),Right=right,Up=up,Normal=normal};
        }

        // Copies source (body and hub) into target's frame, then moves it by
        // offset (target-frame metres). Vertices are duplicated per corner.
        internal static Copy Place(Dial source,Dial target,Vector3 offset,Vector3[] vertices,Vector3[] normals,Vector2[] uv,int subMeshCount)
        {
            var corners=source.Body.Triangles.Concat(source.Hub.Triangles).ToArray();
            var subs=source.Body.SubMeshes.Concat(source.Hub.SubMeshes).ToArray();
            var shift=target.Frame.DirectionToMesh(offset);
            var copy=new Copy{Vertices=new Vector3[corners.Length],Normals=new Vector3[corners.Length],Uv=new Vector2[corners.Length],
                SubMeshTriangles=new int[subMeshCount][],Centre=target.Frame.Centre+shift};
            var lists=Enumerable.Range(0,subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<corners.Length;i++)
            {
                int k=corners[i];
                copy.Vertices[i]=target.Frame.ToMesh(source.Frame.ToLocal(vertices[k]))+shift;
                var n=normals!=null&&normals.Length==vertices.Length?normals[k]:Vector3.zero;
                copy.Normals[i]=target.Frame.DirectionToMesh(new Vector3(Dot(n,source.Frame.Right),Dot(n,source.Frame.Up),Dot(n,source.Frame.Normal)));
                copy.Uv[i]=uv[k];
                lists[subs[i/3]].Add(i);
            }
            for(int s=0;s<subMeshCount;s++)copy.SubMeshTriangles[s]=lists[s].ToArray();
            return copy;
        }

        // The native dials sit in housings drawn by a second cab mesh, s282_glass: one 160-triangle
        // piece per dial (can, rim and glass). The LP dial copies the CHEST dial's piece, moved by
        // the same offset, so it carries the same housing. Vertices must already be in the dial
        // mesh's space; uv may be null (zeros are used).
        internal static Piece HousingNear(List<Piece> pieces,Vector3 dialCentre)
        {
            var piece=pieces.OrderBy(p=>(p.Centroid-dialCentre).magnitude).FirstOrDefault();
            if(piece==null||(piece.Centroid-dialCentre).magnitude>.05f)throw new InvalidOperationException("No native housing was found at the chest dial.");
            return piece;
        }

        internal static Copy PlaceHousing(Piece housing,Vector3 shift,Vector3[] vertices,Vector3[] normals,Vector2[] uv,int subMeshCount)
        {
            var corners=housing.Triangles.ToArray();
            var copy=new Copy{Vertices=new Vector3[corners.Length],Normals=new Vector3[corners.Length],Uv=new Vector2[corners.Length],
                SubMeshTriangles=new int[subMeshCount][],Centre=housing.Centroid+shift};
            var lists=Enumerable.Range(0,subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<corners.Length;i++)
            {
                int k=corners[i];
                copy.Vertices[i]=vertices[k]+shift;
                copy.Normals[i]=normals!=null&&normals.Length==vertices.Length?normals[k]:Vector3.zero;
                copy.Uv[i]=uv!=null&&uv.Length==vertices.Length?uv[k]:new Vector2(0f,0f);
                lists[housing.SubMeshes[i/3]].Add(i);
            }
            for(int s=0;s<subMeshCount;s++)copy.SubMeshTriangles[s]=lists[s].ToArray();
            return copy;
        }

        private static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        private static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        private static Vector3 Unit(Vector3 v){float m=v.magnitude;return m>0?v*(1f/m):v;}
    }
}
