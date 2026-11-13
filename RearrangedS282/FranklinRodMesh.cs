#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;

// Shared Franklin connecting-rod geometry with deliberate bearing and web shading.
// The web meets openings in the outer bearing walls; dimensions are drive-local.
namespace RearrangedS282
{
internal static class FranklinRodMesh
{
    internal static Mesh Create(Vector3 far) => CreateWithSection(far, .125f, .046f, .025f, .0305f, .010f);

    // Same closed bearing/web construction, with explicit section dimensions
    // for a different locomotive. Original Franklin callers retain their sizes.
    internal static Mesh CreateWithSection(Vector3 far, float bigOuter, float smallOuter,
        float webHalfHeight, float bigHalfDepth, float smallHalfDepth)
    {
        if (bigOuter <= .0615f || smallOuter <= .027f || webHalfHeight <= 0f || bigHalfDepth <= 0f || smallHalfDepth <= 0f)
            throw new ArgumentOutOfRangeException(nameof(bigOuter), "Rod section must contain its unchanged bearing bores.");
        const int segments = 48;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        var ringNormals = new Dictionary<int,Vector3>();
        void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }
        void Ring(Vector3 centre, float outer, float inner, float x0, float x1,int openingStart)
        {
            // Separate flat faces and cylindrical walls; duplicate the UV seam
            // but explicitly give both sides the same analytic normal.
            for (int surface=0; surface<4; surface++)
            {
                int start=vertices.Count;
                for (int i=0; i<=segments; i++)
                {
                    float angle=2*Mathf.PI*i/segments;
                    var radial=new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
                    Vector3 p0,p1,normal;
                    if(surface==0){p0=new Vector3(x0,centre.y,centre.z)+radial*outer;p1=new Vector3(x0,centre.y,centre.z)+radial*inner;normal=Vector3.left;}
                    else if(surface==1){p0=new Vector3(x1,centre.y,centre.z)+radial*outer;p1=new Vector3(x1,centre.y,centre.z)+radial*inner;normal=Vector3.right;}
                    else if(surface==2){p0=new Vector3(x0,centre.y,centre.z)+radial*outer;p1=new Vector3(x1,centre.y,centre.z)+radial*outer;normal=radial;}
                    else {p0=new Vector3(x0,centre.y,centre.z)+radial*inner;p1=new Vector3(x1,centre.y,centre.z)+radial*inner;normal=-radial;}
                    int index=vertices.Count;vertices.Add(p0);vertices.Add(p1);
                    uv.Add(new Vector2((float)i/segments,0));uv.Add(new Vector2((float)i/segments,1));
                    ringNormals[index]=normal;ringNormals[index+1]=normal;
                }
                for(int i=0;i<segments;i++)
                {
                    if(surface==2&&i>=openingStart&&i<openingStart+4)continue;
                    int a=start+2*i,b=a+2;
                    if(surface==0||surface==3)Quad(a,a+1,b+1,b);
                    else Quad(a,b,b+1,a+1);
                }
            }
        }
        Ring(Vector3.zero,bigOuter,.0615f,-bigHalfDepth,bigHalfDepth,12);
        Ring(far,smallOuter,.027f,.084f-smallHalfDepth,.084f+smallHalfDepth,36);
        var dir=far.normalized;var side=new Vector3(0,-dir.z,dir.y);float h=webHalfHeight;
        float length=far.magnitude;
        if(length<.35f||Vector3.Distance(dir,Quaternion.Euler(15,0,0)*Vector3.forward)>.0001f)
            throw new ArgumentException("Franklin rod needs the measured 15-degree local bearing axis",nameof(far));
        var lo=new[]{-bigHalfDepth,-bigHalfDepth,.084f-smallHalfDepth,.084f-smallHalfDepth};
        var hi=new[]{bigHalfDepth,bigHalfDepth,.084f+smallHalfDepth,.084f+smallHalfDepth};
        // Five points join exactly to the four-segment opening in each ring.
        // Intermediate cross-sections are straight and preserve the original
        // clearances; a closed skin replaces the old intersecting box pieces.
        Vector3 Point(int section,int across)
        {
            float fraction=across/4f;
            if(section==0){float a=(fraction-.5f)*30f*Mathf.Deg2Rad;return dir*(bigOuter*Mathf.Cos(a))+side*(bigOuter*Mathf.Sin(a));}
            if(section==3){float a=(fraction-.5f)*30f*Mathf.Deg2Rad;return far-dir*(smallOuter*Mathf.Cos(a))+side*(smallOuter*Mathf.Sin(a));}
            return dir*(length*(section==1?.34375f:.75f))+side*((fraction*2-1)*h);
        }
        // The two broad faces are continuous along the web, with intentionally
        // separate vertices at the hard edges of the narrow side faces.
        for(int face=0;face<2;face++)
        {
            int start=vertices.Count;
            for(int section=0;section<4;section++)for(int j=0;j<5;j++)
            {
                var p=Point(section,j);vertices.Add(new Vector3(face==0?lo[section]:hi[section],p.y,p.z));uv.Add(new Vector2(section/3f,j/4f));
            }
            for(int section=0;section<3;section++)for(int j=0;j<4;j++)
            {
                int a=start+section*5+j,b=a+5;
                if(face==0)Quad(a,a+1,b+1,b);else Quad(a,b,b+1,a+1);
            }
        }
        for(int sideFace=0;sideFace<2;sideFace++)
        {
            int start=vertices.Count;int j=sideFace==0?0:4;
            for(int section=0;section<4;section++){var p=Point(section,j);vertices.Add(new Vector3(lo[section],p.y,p.z));vertices.Add(new Vector3(hi[section],p.y,p.z));uv.Add(new Vector2(section/3f,0));uv.Add(new Vector2(section/3f,1));}
            for(int section=0;section<3;section++){int a=start+2*section,b=a+2;if(sideFace==0)Quad(a,b,b+1,a+1);else Quad(a,a+1,b+1,b);}
        }
        var mesh=new Mesh{name="Franklin connecting rod"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();var normals=mesh.normals;foreach(var item in ringNormals)normals[item.Key]=item.Value;mesh.normals=normals;
        mesh.RecalculateTangents();mesh.RecalculateBounds();
        var indices=mesh.triangles;
        var edges=new Dictionary<string,int>();
        string Key(Vector3 p)=>Mathf.RoundToInt(p.x*100000f)+","+Mathf.RoundToInt(p.y*100000f)+","+Mathf.RoundToInt(p.z*100000f);
        void Edge(int a,int b){var x=Key(vertices[a]);var y=Key(vertices[b]);var key=string.CompareOrdinal(x,y)<0?x+"/"+y:y+"/"+x;edges[key]=edges.TryGetValue(key,out var count)?count+1:1;}
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            var geometric=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
            if(geometric.sqrMagnitude<1e-12f || Vector3.Dot(geometric,normals[a]+normals[b]+normals[c])<=0)
                throw new InvalidOperationException("Franklin rod has a degenerate or inward-facing triangle: "+i/3);
            Edge(a,b);Edge(b,c);Edge(c,a);
        }
        foreach(var edge in edges)if(edge.Value!=2)throw new InvalidOperationException("Franklin rod has an open or non-manifold surface at "+edge.Key);
        if(mesh.tangents.Length!=vertices.Count)throw new InvalidOperationException("Trial rod tangents missing");
        return mesh;
    }
}

}
#endif

