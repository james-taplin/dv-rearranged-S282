#if B99_ALL_STANDARD
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Measured native air-feed sockets, in the car frame. Same authored route
    // feeds presentation and early contact surfaces without a Mesh Splitter dependency.
    internal static class BodyLengthAir
    {
        internal const float Radius=.02125f, Elbow=.05f;
        internal static Vector3 TankSocket(bool right,float lodOffset=0f) =>
            new Vector3(right ? .795546f : -.795546f,1.828966f,8.928748f+lodOffset);
        internal static Vector3 PumpSocket(float lodOffset=0f) => new Vector3(.568429f,1.175120f,10.002635f+lodOffset);

        internal static Mesh Create(BodyLengthLayout layout,Vector2 paint)
        {
            var right=TankSocket(true)+layout.ReservoirOffset(1f);
            var left=TankSocket(false)+layout.ReservoirOffset(-1f);
            var pump=PumpSocket()+Vector3.forward*(.07f+layout.Delta);
            return Create(right,left,pump,paint);
        }
        internal static Mesh Create(Vector3 right,Vector3 left,Vector3 pump,Vector2 paint)
        {
            var asset=SteamPipePresentation.TransferAsset;
            var builder=new SteamDuctMesh.Builder(new SteamDuctMesh.Template(asset.vertices,asset.triangles,asset.uv));
            // Outside the board edges; cross below the smokebox, ahead of both
            // relocated cylinders and compressor. Original sockets face forward.
            const float crossZ=9.65f, outsideX=1.35f, crossY=1.50f;
            builder.Tube(new[]{right,new Vector3(right.x,right.y,crossZ),new Vector3(outsideX,right.y,crossZ),
                new Vector3(outsideX,crossY,crossZ),new Vector3(-outsideX,crossY,crossZ),
                new Vector3(-outsideX,left.y,crossZ),new Vector3(left.x,left.y,crossZ),left},Radius,Elbow);
            // Leave the native compressor outlet rearward, then pass underneath
            // it. A forward departure would run through the compressor casting.
            builder.Tube(new[]{pump,new Vector3(pump.x,pump.y,8.85f),new Vector3(pump.x,1f,8.85f),
                new Vector3(pump.x,1f,crossZ),new Vector3(pump.x,crossY,crossZ)},Radius,Elbow);
            var mesh=new Mesh{name="Rearranged raised reservoir feeds"};
            mesh.SetVertices(builder.Vertices);mesh.SetNormals(builder.Normals);
            mesh.SetUVs(0,Enumerable.Repeat(paint,builder.Vertices.Count).ToList());mesh.SetTriangles(builder.Triangles,0);
            mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
        }
    }
}
#endif
