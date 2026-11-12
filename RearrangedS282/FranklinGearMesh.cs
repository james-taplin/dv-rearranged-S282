#if B99_ALL_STANDARD
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    // Native-drive-local mechanical presentation geometry. These parts are
    // separate from the native gearbox, whose internal gears are not modelled.
    internal static class FranklinGearMesh
    {
        private sealed class Builder
        {
            internal readonly List<Vector3> Vertices=new List<Vector3>();
            internal readonly List<Vector3> Normals=new List<Vector3>();
            internal readonly List<Vector2> Uv=new List<Vector2>();
            internal readonly List<int> Triangles=new List<int>();
            internal void Quad(int a,int b,int c,int d){Triangles.Add(a);Triangles.Add(b);Triangles.Add(c);Triangles.Add(a);Triangles.Add(c);Triangles.Add(d);}
            internal void Ring(Vector3 centre,float outer,float inner,float x0,float x1)
            {
                const int count=48;
                for(int face=0;face<4;face++)
                {
                    int start=Vertices.Count;
                    for(int i=0;i<=count;i++)
                    {
                        float a=2*Mathf.PI*i/count;var r=new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
                        Vector3 p,q,n;
                        if(face==0){p=new Vector3(x0,centre.y,centre.z)+r*outer;q=new Vector3(x0,centre.y,centre.z)+r*inner;n=Vector3.left;}
                        else if(face==1){p=new Vector3(x1,centre.y,centre.z)+r*outer;q=new Vector3(x1,centre.y,centre.z)+r*inner;n=Vector3.right;}
                        else if(face==2){p=new Vector3(x0,centre.y,centre.z)+r*outer;q=new Vector3(x1,centre.y,centre.z)+r*outer;n=r;}
                        else{p=new Vector3(x0,centre.y,centre.z)+r*inner;q=new Vector3(x1,centre.y,centre.z)+r*inner;n=-r;}
                        Vertices.Add(p);Vertices.Add(q);Normals.Add(n);Normals.Add(n);Uv.Add(new Vector2((float)i/count,0));Uv.Add(new Vector2((float)i/count,1));
                    }
                    for(int i=0;i<count;i++){int a=start+2*i,b=a+2;if(face==0||face==3)Quad(a,a+1,b+1,b);else Quad(a,b,b+1,a+1);}
                }
            }
            internal void Web(Vector3 a,Vector3 b,float firstRadius,float secondRadius,float half,float x0,float x1)
            {
                var direction=(b-a).normalized;var side=new Vector3(0,-direction.z,direction.y);
                a+=direction*(firstRadius*.8f);b-=direction*(secondRadius*.8f);
                var p=new[]{new Vector3(x0,a.y+side.y*half,a.z+side.z*half),new Vector3(x0,a.y-side.y*half,a.z-side.z*half),
                    new Vector3(x0,b.y-side.y*half,b.z-side.z*half),new Vector3(x0,b.y+side.y*half,b.z+side.z*half),
                    new Vector3(x1,a.y+side.y*half,a.z+side.z*half),new Vector3(x1,a.y-side.y*half,a.z-side.z*half),
                    new Vector3(x1,b.y-side.y*half,b.z-side.z*half),new Vector3(x1,b.y+side.y*half,b.z+side.z*half)};
                foreach(var q in new[]{new[]{0,3,2,1},new[]{4,5,6,7},new[]{0,1,5,4},new[]{1,2,6,5},new[]{2,3,7,6},new[]{3,0,4,7}})
                {
                    int start=Vertices.Count;var n=Vector3.Cross(p[q[1]]-p[q[0]],p[q[2]]-p[q[0]]).normalized;
                    foreach(var i in q){Vertices.Add(p[i]);Normals.Add(n);}Uv.Add(Vector2.zero);Uv.Add(Vector2.right);Uv.Add(Vector2.one);Uv.Add(Vector2.up);Quad(start,start+1,start+2,start+3);
                }
            }
            internal Mesh Finish(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(Vertices);m.SetNormals(Normals);m.SetUVs(0,Uv);m.SetTriangles(Triangles,0);m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        internal static Mesh Crank()
        {
            var b=new Builder();var axle=new Vector3(0,.000048948f,.000427368f);var pin=new Vector3(0,-.335355f,.000977f);
            b.Ring(axle,.075f,.045f,1.125f,1.145f);b.Ring(pin,.079f,.0615f,1.125f,1.145f);b.Web(axle,pin,.075f,.079f,.028f,1.125f,1.145f);return b.Finish("Franklin wheel crank");
        }
        internal static Mesh Sleeve(){var b=new Builder();b.Ring(new Vector3(0,.000048948f,.000427368f),.0465f,.024f,1.140f,1.149f);return b.Finish("Franklin crank hub sleeve");}
        internal static Mesh Collar(Vector3 centre,float x0,float x1){var b=new Builder();b.Ring(centre,.042f,.029f,x0,x1);return b.Finish("Franklin gearbox input collar");}
        internal static Mesh Cylinder(string name,Vector3 centre,float radiusY,float radiusZ,float x0,float x1)
        {
            // Closed axial cylinder with separate hard-edged end caps.
            const int count=48;var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<=count;i++) {float a=2*Mathf.PI*i/count,c=Mathf.Cos(a),s=Mathf.Sin(a);var normal=new Vector3(0,c/radiusY,s/radiusZ).normalized;
                v.Add(new Vector3(x0,centre.y+radiusY*c,centre.z+radiusZ*s));v.Add(new Vector3(x1,centre.y+radiusY*c,centre.z+radiusZ*s));n.Add(normal);n.Add(normal);uv.Add(new Vector2((float)i/count,0));uv.Add(new Vector2((float)i/count,1));}
            for(int i=0;i<count;i++){int a=2*i,b=a+2;t.Add(a);t.Add(b);t.Add(b+1);t.Add(a);t.Add(b+1);t.Add(a+1);}
            for(int side=0;side<2;side++){int start=v.Count;float x=side==0?x0:x1;var normal=side==0?Vector3.left:Vector3.right;v.Add(new Vector3(x,centre.y,centre.z));n.Add(normal);uv.Add(new Vector2(.5f,.5f));
                for(int i=0;i<=count;i++){float a=2*Mathf.PI*i/count,c=Mathf.Cos(a),s=Mathf.Sin(a);v.Add(new Vector3(x,centre.y+radiusY*c,centre.z+radiusZ*s));n.Add(normal);uv.Add(new Vector2(.5f+.5f*c,.5f+.5f*s));}
                for(int i=0;i<count;i++){t.Add(start);if(side==0){t.Add(start+i+2);t.Add(start+i+1);}else{t.Add(start+i+1);t.Add(start+i+2);}}}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
    }
}
#endif
