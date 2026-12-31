#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private void FitTankEngine(int id)
        {
            if(!Globals.G.Types.TryGetLivery("LocoS060",out var donor) || !donor.prefab || !donor.externalInteractablesPrefab)
                throw new InvalidOperationException("Native S060 body and refill targets required.");
            FitTankBody(donor.prefab.transform,donor.externalInteractablesPrefab.transform,id);
        }

        // The study used the old cab as datum. Production anchors the pilot instead.
        private void FitTankBody(Transform donor,Transform external,int id)
        {
            var root=new GameObject("[Rearranged 264T]");
            inspectionOwned.Add(root);
            root.transform.SetParent(transform,false);
            root.transform.localPosition=Vector3.forward*TankBody.BodyOffset;
            var kit=root.AddComponent<TankBody>();
            var body=transform.Find("LocoS282A_Body");
            var native=body.Find("Static_LOD0").GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="s282a_body");
            var cab=native.GetComponent<Renderer>().sharedMaterial;
            kit.Build(loco,donor,external,cab,id);
            kit.Boards(loco,inspectionRestore);
            kit.FollowPaint(native.GetComponent<Renderer>());
            inspectionOwned.Add(TankBody.Contacts(loco,id));
            foreach(var filter in body.GetComponentsInChildren<MeshFilter>(true))
            {
                if(filter.sharedMesh==null)continue;
                string n=filter.name;
                bool shell=n=="s282a_body" || n=="s282a_body_LOD1";
                bool roof=n=="s282a_cab" || n=="s282a_cab_LOD1";
                if(n.StartsWith("s282a_trailing_suspension_",StringComparison.Ordinal))
                {
                    var t=filter.transform;var original=t.localPosition;
                    // Over the 2-8-2T's one trailing axle; inside the 2-6-4T's truck.
                    t.position-=transform.forward*(id==DriverLayout.MikadoTankId?1.67f:1.10f);
                    inspectionRestore.Add(()=>{if(t)t.localPosition=original;});
                }
                if(!shell&&!roof)continue;
                var old=filter.sharedMesh;
                var matrix=root.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                filter.sharedMesh=kit.Adapt(old,matrix,roof,TankVehicle.Is(loco));
                inspectionRestore.Add(()=>{if(filter)filter.sharedMesh=old;});
            }
            foreach(var obj in inspectionOwned.Where(o=>o && o.name=="[Rearranged Easy Rider bogie frame]"))
            {
                var frame=obj.GetComponent<MeshFilter>();
                if(!frame)continue;
                kit.TrimTruck(frame);
            }
        }
    }

    internal sealed class TankBody : MonoBehaviour
    {
        private readonly List<Mesh> owned=new List<Mesh>();

        private TankSupplies stores;
        private Transform upper, lower;
        private GameObject shovel;
        private float displayed=-1;
        private readonly List<CombineInstance> panels=new List<CombineInstance>();
        private Mesh cube;
        private Material shell;
        private int arrangement;
        private Renderer paint;
        private Renderer[] painted;
        // Tank, pannier and bunker sheets: they wear the tender's paint, or the engine's own where a skin has none.
        private readonly List<(MeshRenderer Renderer,Mesh Mesh,Vector2[] Body,Vector2[] Tender)> sheets=new List<(MeshRenderer,Mesh,Vector2[],Vector2[])>();
        private TrainCar train;
        private Material bodyPaint, tenderPaint;
        private DV.Customization.Paint.PaintTheme theme;
        private bool ownsTender, wearsTender;
        private enum Finish { Steel, Tank, Cab, Handle }
        private Mesh Own(Mesh m){owned.Add(m);return m;}
        private void OnDestroy()
        {
            foreach(var mesh in owned)if(mesh)Destroy(mesh);
            if(ownsTender && tenderPaint)Destroy(tenderPaint);
        }
        private GameObject Part(string label,Mesh mesh,Material mat)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return obj;
        }
        private Transform Copy(MeshFilter donor)
        {
            var t=Part(donor.name,donor.sharedMesh,donor.GetComponent<MeshRenderer>().sharedMaterial).transform;
            t.localPosition=donor.transform.localPosition;
            t.localRotation=donor.transform.localRotation;
            t.localScale=donor.transform.localScale;
            return t;
        }
        private static MeshFilter Find(Transform root,string name) =>
            root.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name==name&&f.sharedMesh);
        // Flat body-coloured areas, clear of lining, crests and lettering in the stock paints and James's skins:
        // the tender's upper side (front up the atlas, height to the right) and the middle of the engine's cab roof.
        private static readonly Rect TenderSheet=Rect.MinMaxRect(.207f,.37f,.241f,.59f), RoofSheet=Rect.MinMaxRect(.625f,.40f,.71f,.47f);
        // A sheet part from its own coordinates: u along or across, w up, both 0 to 1.
        private void SheetPart(string label,Mesh mesh,Vector3 at)
        {
            var own=mesh.uv;
            var body=own.Select(p=>Rect.NormalizedToPoint(RoofSheet,p)).ToArray();
            mesh.uv=body;mesh.RecalculateTangents();
            var part=Part(label,mesh,shell);
            part.transform.localPosition=at;
            sheets.Add((part.GetComponent<MeshRenderer>(),mesh,body,own.Select(p=>Rect.NormalizedToPoint(TenderSheet,new Vector2(p.y,p.x))).ToArray()));
        }
        private void Box(Finish finish,float x0,float x1,float y0,float y1,float z0,float z1)
        {
            Vector3 a=new Vector3(Mathf.Min(x0,x1),y0,z0),b=new Vector3(Mathf.Max(x0,x1),y1,z1);
            var m=Own(Instantiate(cube));
            var uv=m.uv;var v=m.vertices;var n=m.normals;
            for(int i=0;i<v.Length;i++)
            {
                float u=(Mathf.Abs(n[i].z)>.5f?v[i].x:v[i].z)+.5f;
                float w=(Mathf.Abs(n[i].y)>.5f?v[i].x:v[i].y)+.5f;
                switch(finish)
                {
                    case Finish.Tank: uv[i]=new Vector2(u,w);break;
                    // The cab side at the same height, beside the painted number, so lining carries on across the door.
                    case Finish.Cab: uv[i]=new Vector2(.9156f-.076f*(Mathf.Lerp(y0,y1,w)-1.26f),.551f+.015f*u);break;
                    case Finish.Handle: uv[i]=new Vector2(.612f+.014f*u,.943f+.01f*w);break;
                    default: uv[i]=S282Atlas.Plate.min+Vector2.Scale(S282Atlas.Plate.size,new Vector2(u,w));break;
                }
            }
            m.uv=uv;
            panels.Add(new CombineInstance {mesh=m,transform=Matrix4x4.TRS((a+b)*.5f,Quaternion.identity,b-a)});
        }
        private void CabArch()
        {
            // B99 s282a_cab underside, also the edge of Static/Cab. The outer
            // roof ends at kit z -2.270, the interior lining at -2.086.
            var profile=new[]{
                new Vector2(0,3.7348f),new Vector2(.0949f,3.7348f),new Vector2(.2845f,3.7172f),
                new Vector2(.4639f,3.6923f),new Vector2(.6515f,3.6584f),new Vector2(.8352f,3.6095f),
                new Vector2(1.0148f,3.5454f),new Vector2(1.4189f,3.3826f),new Vector2(1.4987f,3.3501f)};
            var eave=new Vector2(1.5849f,3.3147f);
            const float back=-2.265f,front=-2.22f,lining=-2.07f;
            var sheet=new TankShape.Sheet((p,n,centre)=>S282Atlas.Plate.min+Vector2.Scale(S282Atlas.Plate.size,
                new Vector2((p.x+1.5f)/3f,n.y<0?Mathf.InverseLerp(front,lining,p.z):Mathf.InverseLerp(3.35f,3.75f,p.y))));
            foreach(float side in new[]{-1f,1f})
            for(int i=1;i<profile.Length;i++)
            {
                var a=profile[i-1];var b=profile[i];
                Vector3 Edge(Vector2 q,float z,float dy)=>new Vector3(side*q.x,q.y+dy,z);
                Vector3 Base(Vector2 q,float z)=>new Vector3(side*q.x,3.35f,z);
                // Tuck the crown inside the roof skin. Return the underside to
                // the cab ceiling just below it so the two sheets never flicker.
                foreach(float z in new[]{back,front})
                    sheet.Add(z==back?Vector3.back:Vector3.forward,Base(a,z),Base(b,z),Edge(b,z,.008f),Edge(a,z,.008f));
                sheet.Add(Vector3.down,Edge(a,front,-.004f),Edge(b,front,-.004f),
                    Edge(b,lining,-.004f),Edge(a,lining,-.004f));
                sheet.Add(Vector3.down,Base(a,back),Base(b,back),Base(b,front),Base(a,front));
            }
            // The underside of the eaves, outside the cab wall, as far as the outer roof goes.
            foreach(float side in new[]{-1f,1f})
            {
                var wall=profile[profile.Length-1];
                Vector3 Under(Vector2 q,float z)=>new Vector3(side*q.x,q.y-.004f,z);
                sheet.Add(Vector3.down,Under(wall,-2.270f),Under(eave,-2.270f),Under(eave,lining),Under(wall,lining));
            }
            panels.Add(new CombineInstance{mesh=Own(sheet.Mesh("264T cab arch")),transform=Matrix4x4.identity});
        }
        private void Plates()
        {
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
            primitive.SetActive(false);
            cube=primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);
            Box(Finish.Steel,-1.4f,1.4f,1.17f,1.265f,-3.97f,-2.06f);
            // Opening to the shovel target on the cab side of the coal board.
            Box(Finish.Steel,-1.405f,1.405f,1.26f,1.79f,-2.33f,-2.28f);
            Box(Finish.Steel,-1.405f,1.405f,2.32f,2.47f,-2.33f,-2.28f);
            Box(Finish.Steel,-1.22f,1.22f,2.46f,3.355f,-2.33f,-2.255f);
            CabArch();
            Box(Finish.Steel,-.93f,.93f,.245f,.345f,-1.48f,-1.32f);
            foreach(float s in new[]{-1f,1f})
            {
                void P(float x,float xx,float y,float yy,float z,float zz,Finish m=Finish.Steel)=>
                    Box(m,s*x,s*xx,y,yy,z,zz);
                P(.51f,1.405f,1.79f,2.32f,-2.33f,-2.28f);
                // Kick plate below the live door, level with the cab floor's edge.
                P(1.421f,1.463f,1.26f,1.432f,-2.275f,-1.618f,Finish.Cab);
                foreach(float z in new[]{-2.305f,-1.655f})P(1.41f,1.497f,1.25f,3.36f,z,z+.055f);
                // Latch stop overlaps the shut leaf by 25 mm. Keep its inner face
                // 3 mm outside the raised cross rail so the door swings in freely.
                P(1.481f,1.495f,1.432f,3.27f,TankDoors.Panel.Front-.025f,-1.65f);
                // Head, sill and hinge stops close the leaf's other three edges the same way:
                // outside it, 3 mm clear, short of the hinge straps.
                P(1.466f,1.494f,3.237f,3.275f,-2.255f,-1.65f);
                P(1.466f,1.494f,1.405f,1.464f,-2.255f,-1.65f);
                P(1.466f,1.494f,1.464f,3.237f,-2.255f,-2.236f);
                P(1.3f,1.498f,1.174f,1.281f,-2.32f,-1.61f);
                // The header stands between the posts, so no two sheets lie in one plane.
                P(1.4f,1.497f,3.27f,3.36f,-2.25f,-1.655f);
                P(1.03f,1.445f,1.255f,3.358f,-2.324f,-2.252f);
                P(.92f,1.035f,.895f,1.2f,-2.002f,-.46f);
                P(1.12f,1.33f,.945f,1.19f,-3.96f,-2.02f);
                P(.38f,.47f,.86f,1.18f,-3.97f,-2.06f);
                foreach(float y in new[]{1.225f,2.46f})P(1.17f,1.55f,y,y+.045f,-4.165f,-2.325f);
                foreach(float z in new[]{-4.13f,-2.405f})P(1.534f,1.548f,1.265f,2.46f,z,z+.043f);
            }
            var sheet=Merge("264T platework",Vector3.zero);
            Part(sheet.name,sheet,shell);
            // Rear panniers stop at the door jamb, below the rear sight line.
            foreach(float s in new[]{-1f,1f})Box(Finish.Tank,s*1.18f,s*1.535f,1.255f,2.465f,-4.15f,-2.33f);
            SheetPart("264T rear panniers",Merge("264T rear panniers",Vector3.zero),Vector3.zero);
            SideTanks();
        }
        // TankShape works in car metres; this kit's root stands .75 m ahead of the car's origin.
        internal static readonly Vector3 ToRoot=Vector3.back*.75f;
        private void SideTanks()
        {
            var shape=TankShape.Of(arrangement);
            var plate=new TankShape.Sheet(SideUV);
            var edging=new TankShape.Sheet((p,n,centre)=>S282Atlas.Plate.min+Vector2.Scale(S282Atlas.Plate.size,
                new Vector2(Mathf.Repeat(p.z*.31f+p.x*.17f,1f),Mathf.Repeat(p.y*.37f,1f))));
            foreach(float s in new[]{-1f,1f}){TankShape.Body(plate,s,shape);TankShape.Edging(edging,s,shape);}
            SheetPart("264T side tanks",Own(plate.Mesh("264T side tanks")),ToRoot);
            Part("264T tank edging",Own(edging.Mesh("264T tank edging")),shell).transform.localPosition=ToRoot;
        }
        // One sheet of paint between each pair of joints.
        private static Vector2 SideUV(Vector3 p,Vector3 n,Vector3 centre)
        {
            float across=Mathf.InverseLerp(TankShape.Seat,TankShape.Outside,Mathf.Abs(p.x)),high=Mathf.InverseLerp(1.245f,2.81f,p.y);
            if(Mathf.Abs(n.z)>.5f)return new Vector2(across,high);
            float from=TankShape.Rear,to=TankShape.Front;
            foreach(float z in TankShape.Seams)if(z<centre.z)from=z;else{to=z;break;}
            return new Vector2(Mathf.InverseLerp(from,to,p.z),Mathf.Abs(n.y)>.5f?across:high);
        }
        private Mesh Merge(string label,Vector3 origin)
        {
            var move=Matrix4x4.Translate(-origin);
            var sheet=Own(new Mesh{name=label});
            sheet.CombineMeshes(panels.Select(p=>new CombineInstance{mesh=p.mesh,transform=move*p.transform}).ToArray());
            sheet.RecalculateTangents();
            foreach(var panel in panels){owned.Remove(panel.mesh);Destroy(panel.mesh);}
            panels.Clear();
            return sheet;
        }
        private MeshRenderer CabDoor(float s)
        {
            void P(float x,float xx,float y,float yy,float z,float zz,Finish m=Finish.Steel)=>
                Box(m,s*x,s*xx,y,yy,z,zz);
            var origin=TankDoors.Hinge(s);float hinge=origin.z,front=TankDoors.Panel.Front;
            P(1.421f,1.463f,TankDoors.Panel.Bottom,TankDoors.Panel.Top,hinge,front,Finish.Cab);
            P(1.46f,1.478f,2.304f,2.337f,hinge+.005f,front-.005f);
            foreach(float y in new[]{1.47f,2.93f})P(1.463f,1.494f,y,y+.065f,hinge+.005f,hinge+.1f);
            P(1.46f,1.49f,2.09f,2.21f,-1.773f,-1.712f);
            P(1.485f,1.531f,2.153f,2.18f,-1.884f,-1.734f,Finish.Handle);
            // The same latch and handle inside.
            P(1.405f,1.424f,2.09f,2.21f,-1.773f,-1.712f);
            P(1.362f,1.408f,2.153f,2.18f,-1.884f,-1.734f,Finish.Handle);
            var mesh=Merge("264T cab door "+(s<0?"L":"R"),origin);
            var door=Part(mesh.name,mesh,shell);
            door.transform.localPosition=origin;
            return door.GetComponent<MeshRenderer>();
        }
        internal Mesh Adapt(Mesh source,Matrix4x4 matrix,bool roof,bool windows)
        {
            var m=Own(Instantiate(MeshFinder.Instance.ReadableBodyMesh(source)));
            var inv=matrix.inverse;var v=m.vertices;
            var remove=new bool[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                var p=matrix.MultiplyPoint3x4(v[i]);
                if(roof)
                {
                    // The whole rear edge: its lowest points, at the eaves, are 3.315 above the rail.
                    if(p.z< -2 && p.y>3.30f)p.z-=.18f;
                }
                else
                {
                    remove[i]=p.z< -2.12f;
                    if(p.z>=-2.056f && p.z<=-2 && p.y<1.2f && Mathf.Abs(p.x)<1.15f)
                        p.y=.94f+(p.y-.40f)*.3f;
                    if(Mathf.Abs(p.x)<.48f && p.z>-.6f && p.z<1.25f)
                        p.y=TankFirebox.PanY(p.y);
                }
                v[i]=inv.MultiplyPoint3x4(p);
            }
            m.vertices=v;
            // The openings of the S060's front windows (TankWindow), which the vehicle's own prefab carries.
            // An S282 still wearing its own cab (a garage engine, or no Custom Car Loader) keeps its own windows.
            if(roof&&windows)return Own(TankWindow.Cut(m,Matrix4x4.Translate(Vector3.forward*.75f)*matrix,TankWindow.Outer,false));
            Filter(m,(a,b,c)=>!remove[a]&&!remove[b]&&!remove[c]);
            m.RecalculateBounds();
            return m;
        }
        private static void Filter(Mesh m,Func<int,int,int,bool> keep)
        {
            for(int s=0;s<m.subMeshCount;s++)
            {
                var t=m.GetTriangles(s);var result=new List<int>();
                for(int i=0;i<t.Length;i+=3)
                    if(keep(t[i],t[i+1],t[i+2]))
                    {result.Add(t[i]);result.Add(t[i+1]);result.Add(t[i+2]);}
                m.SetTriangles(result,s);
            }
        }
        // Gives the chosen triangles a second side: the same points again, facing the other way.
        private static void Back(Mesh m,Func<int,bool> chosen)
        {
            var points=new List<Vector3>(m.vertices);var normals=new List<Vector3>(m.normals);
            var tangents=new List<Vector4>(m.tangents);var uv=new List<Vector2>(m.uv);
            var twin=new Dictionary<int,int>();
            var faces=Enumerable.Range(0,m.subMeshCount).Select(i=>new List<int>(m.GetTriangles(i))).ToArray();
            int Twin(int i)
            {
                if(twin.TryGetValue(i,out int to))return to;
                twin[i]=to=points.Count;points.Add(points[i]);
                if(normals.Count>0)normals.Add(-normals[i]);
                if(tangents.Count>0)tangents.Add(tangents[i]);
                if(uv.Count>0)uv.Add(uv[i]);
                return to;
            }
            foreach(var set in faces)
                for(int i=0,end=set.Count;i<end;i+=3)
                    if(chosen(set[i])){set.Add(Twin(set[i]));set.Add(Twin(set[i+2]));set.Add(Twin(set[i+1]));}
            m.SetVertices(points);
            if(normals.Count>0)m.SetNormals(normals);
            if(tangents.Count>0)m.SetTangents(tangents);
            if(uv.Count>0)m.SetUVs(0,uv);
            for(int i=0;i<faces.Length;i++)m.SetTriangles(faces[i],i);
        }
        internal void TrimTruck(MeshFilter frame)
        {
            var m=Own(Instantiate(MeshFinder.Instance.ReadableBodyMesh(frame.sharedMesh)));
            var v=m.vertices;var scale=frame.transform.localScale;
            // Preserve the native end castings and axle boxes as the wheelbase grows.
            for(int i=0;i<v.Length;i++)
            {
                float z=v[i].z*.875f/.995f;
                v[i].z=(z+.95f*(Mathf.Clamp01((z+.565f)/1.13f)-.5f))/scale.z;
            }
            m.vertices=v;
            var piece=TankWindow.Pieces(v,Enumerable.Range(0,m.subMeshCount).Select(i=>m.GetTriangles(i)));
            var cut=new HashSet<int>();
            Filter(m,(a,b,c)=>
            {
                bool side=Mathf.Min(v[a].x,v[b].x,v[c].x)*scale.x>.81f || Mathf.Max(v[a].x,v[b].x,v[c].x)*scale.x<-.81f;
                if(!side)cut.Add(piece[a]);
                return side;
            });
            // The crossbeam closed the spring boxes from inside. Without it their plates need backs.
            Back(m,i=>cut.Contains(piece[i]));
            m.RecalculateBounds();frame.sharedMesh=m;
        }
        internal const float BodyOffset=.75f;
        internal const float BunkerWidth=1.1f;
        // Drop the complete lamp just below the lowered bunker rim, including its visor.
        internal const float LampDrop=.10f;

        private void Bunker(Mesh source)
        {
            var m=MeshFinder.Instance.ReadableBodyMesh(source);
            var v=m.vertices;var t=m.triangles;
            var points=new List<Vector3>();var coords=new List<Vector2>();var faces=new List<int>();
            var lamp=new List<Vector3>();
            const float cut=-3.57f;
            void Add(Vector3 p)
            {
                p.x*=BunkerWidth;
                float x=Mathf.Abs(p.x);
                if(p.y>2.38f && x<1.4f)
                    p.x=Mathf.Sign(p.x)*(x<=.79f?x*1.215f/.79f:Mathf.Lerp(1.215f,1.4f,(x-.79f)/.61f));
                if(p.y>2.48f)p.y=2.48f+.89f*(p.y-2.48f);
                p.z+=1.25f*Mathf.Clamp01((p.z+3.96f)/.39f);
                points.Add(p);
            }
            for(int i=0;i<t.Length;i+=3)
            {
                // The hood and reflector are separate islands in s060_body. The rear
                // sheet shares this depth, so require all three corners inside the housing.
                bool High(Vector3 p)=>Mathf.Abs(p.x)<.26f && p.y>2.89f && p.y<3.36f && p.z< -4.10f;
                if(High(v[t[i]])&&High(v[t[i+1]])&&High(v[t[i+2]]))
                {
                    for(int k=0;k<3;k++)lamp.Add(v[t[i+k]]-Vector3.up*LampDrop);
                    continue;
                }
                // S060 footboards and brackets project beyond the bunker side sheet.
                bool Step(Vector3 p)=>Mathf.Abs(p.x)>1.29f && p.y>1.48f && p.y<2.16f;
                if(Step(v[t[i]])||Step(v[t[i+1]])||Step(v[t[i+2]]))continue;
                // The S060's rear-window uprights stand on the cut; stretched, they read as a stray frame.
                bool Upright(Vector3 p)=>Mathf.Abs(p.x)>.70f && Mathf.Abs(p.x)<.78f && p.y>2.59f && p.y<3.34f && p.z>-3.652f && p.z< -3.612f;
                if(Upright(v[t[i]])&&Upright(v[t[i+1]])&&Upright(v[t[i+2]]))continue;
                int start=points.Count;
                for(int k=0;k<3;k++)
                {
                    int a=t[i+k],b=t[i+(k+1)%3];
                    if(v[a].z<=cut)Add(v[a]);
                    if((v[a].z<=cut)==(v[b].z<=cut))continue;
                    float f=(cut-v[a].z)/(v[b].z-v[a].z);
                    Add(Vector3.Lerp(v[a],v[b],f));
                }
                if(points.Count-start<3){points.RemoveRange(start,points.Count-start);continue;}
                var n=Vector3.Cross(points[start+1]-points[start],points[start+2]-points[start]);
                for(int j=start;j<points.Count;j++)
                {
                    var p=points[j];
                    float u=Mathf.Abs(n.x)>Mathf.Abs(n.z)?(p.z+4.25f)/2f:(p.x+1.5f)/3f;
                    float w=Mathf.Abs(n.y)>Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.z))?
                        (p.x+1.5f)/3f:Mathf.InverseLerp(.5f,3.61f,p.y);
                    coords.Add(new Vector2(Mathf.Clamp01(u),w));
                }
                for(int j=start+2;j<points.Count;j++){faces.Add(start);faces.Add(j-1);faces.Add(j);}
            }
            if(faces.Count==0)throw new InvalidOperationException("Empty S060 bunker cut.");
            var result=Own(new Mesh{name="264T bunker",indexFormat=IndexFormat.UInt32});
            result.SetVertices(points);result.SetUVs(0,coords);result.SetTriangles(faces,0);
            result.RecalculateNormals();result.RecalculateTangents();result.RecalculateBounds();
            SheetPart(result.name,result,Vector3.zero);

            if(lamp.Count==0)throw new InvalidOperationException("Missing S060 upper rear lamp.");
            var housing=Own(new Mesh{name="264T upper rear lamp"});
            housing.SetVertices(lamp);
            housing.SetUVs(0,lamp.Select(p=>new Vector2((p.x+1.5f)/3f,Mathf.InverseLerp(.5f,3.61f,p.y))).ToList());
            housing.SetTriangles(Enumerable.Range(0,lamp.Count).ToArray(),0);
            housing.RecalculateNormals();housing.RecalculateTangents();housing.RecalculateBounds();
            SheetPart(housing.name,housing,Vector3.zero);
        }
        private GameObject Target(Transform source,string label,Vector3 pos,Vector3 size)
        {
            var prefab=source.GetComponentsInChildren<BoxCollider>(true).First(c=>c.name==label);
            var obj=Instantiate(prefab.gameObject,transform,false);
            obj.transform.localPosition=pos;
            var box=obj.GetComponent<BoxCollider>();box.center=Vector3.zero;box.size=size;
            return obj;
        }
        internal void Build(TrainCar train,Transform donor,Transform external,Material shell,int id)
        {
            arrangement=id;
            stores=TankSupplies.For(train);
            var src=Find(donor,"s060_body");
            this.shell=shell;
            Plates();
            Bunker(src.sharedMesh);
            var stems=Own(Instantiate(MeshFinder.Instance.ReadableBodyMesh(Find(donor,"s060_buffer_stems").sharedMesh)));
            var p=stems.vertices;
            Filter(stems,(a,b,c)=>p[a].z<0&&p[b].z<0&&p[c].z<0);
            Part("Rear buffer stems",stems,src.GetComponent<Renderer>().sharedMaterial);
            Copy(Find(donor,"HookPlate_R"));
            // Only the transient S282 before the exchange needs stand-in buffers.
            if(!TankVehicle.Is(train))
                foreach(string name in new[]{"Buffer_RL","Buffer_RR"})Copy(Find(donor,name));
            foreach(string side in new[]{"L","R"})
            {
                // Both lids use the same donor. The right prefab carries a mirror
                // higher in the hierarchy that copying the model alone would lose.
                var hatch=external.Find("Interactables/WaterHatchL/C_WaterHatchL/model");
                var mesh=Own(Instantiate(MeshFinder.Instance.ReadableBodyMesh(hatch.GetComponent<MeshFilter>().sharedMesh)));
                mesh.uv=S282Atlas.Steel(mesh.vertices,Vector3.up);
                mesh.RecalculateTangents();
                var lid=Part("Water hatch "+side,mesh,shell).transform;
                lid.localScale=hatch.localScale;
                float sign=side=="L"?-1:1;
                const float filler=4.992f;
                float top=TankShape.Height(TankShape.Top,filler+.75f)+.014f;
                var slope=TankShape.Top[2]-TankShape.Top[1];
                var pitch=Quaternion.Euler(-Mathf.Atan2(slope.y,slope.x)*Mathf.Rad2Deg,0,0);
                var turn=Quaternion.Euler(0,side=="L"?0:180,0)*hatch.parent.localRotation*hatch.localRotation;
                var centre=turn*Vector3.Scale(mesh.bounds.center,lid.localScale);
                lid.localPosition=new Vector3(sign*1.2f,top+.009f,filler)-pitch*new Vector3(centre.x,0,centre.z);
                lid.localRotation=pitch*turn;
                Target(external,"WaterRefillTarget"+side,new Vector3(sign*1.2f,top+.05f,filler),new Vector3(.5f,.13f,.8f));
            }
            Target(external,"CoalRefillTarget",new Vector3(0,3.56f,-3.24f),new Vector3(2.35f,.22f,1.78f));
            var a=Copy(Find(external,"LocoS060_coal1"));
            var b=Copy(Find(external,"LocoS060_coal5"));
            upper=a;lower=b;
            a.localScale=new Vector3(1.67f,.89f,2.84f);
            b.localScale=new Vector3(1.1f,1,2.97f);
            // OnEnable resolves SimController.coalPile. Keep the trigger inactive until
            // the attached tender has been parked and the onboard controller is bound.
            var gate=new GameObject("Coal chute");gate.transform.SetParent(transform,false);
            gate.SetActive(false);
            var srcTrigger=external.GetComponentsInChildren<ShovelCoalPile>(true).First();
            var trigger=Instantiate(srcTrigger.gameObject,gate.transform,false);
            trigger.transform.localPosition=new Vector3(0,1.94f,-2.31f);
            shovel=gate;
            gameObject.AddComponent<TankDoors>().Build(train,external,CabDoor(-1f),CabDoor(1f));
        }
        // DV and SkinManager repaint only the renderers they listed when the car was made. Take whatever
        // material the locomotive's own body wears, including a theme applied after the save has loaded.
        internal void FollowPaint(Renderer source)
        {
            paint=source;
            train=TrainCar.Resolve(source.gameObject);
            painted=GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterial==shell && sheets.All(s=>s.Renderer!=r))
                .Concat(train?.transform.Find("[264T front windows]/264T window frames")?.GetComponents<Renderer>()??new Renderer[0]).ToArray();
            Repaint();
        }
        private void Repaint()
        {
            if(!paint)return;
            var now=paint.sharedMaterial;
            if(!now)return;
            foreach(var r in painted)if(r && !ReferenceEquals(r.sharedMaterial,now))r.sharedMaterial=now;
            var wanted=train?train.PaintExterior?.CurrentTheme:null;
            if(!ReferenceEquals(now,bodyPaint)||!ReferenceEquals(wanted,theme))
            {
                bodyPaint=now;theme=wanted;
                var old=ownsTender?tenderPaint:null;
                tenderPaint=TenderPaint.Panel(train,now,out ownsTender);
                if(old)Destroy(old);
                if(wearsTender!=(bool)tenderPaint)
                {
                    wearsTender=!wearsTender;
                    foreach(var s in sheets){s.Mesh.uv=wearsTender?s.Tender:s.Body;s.Mesh.RecalculateTangents();}
                }
            }
            var sheet=wearsTender?tenderPaint:now;
            foreach(var s in sheets)if(s.Renderer && !ReferenceEquals(s.Renderer.sharedMaterial,sheet))s.Renderer.sharedMaterial=sheet;
        }
        // Player collision. Kept beside [walkable], not in it: that group belongs to the body resizing and to
        // ZCouplers. The cab doors (TankDoors) bring their own, and the coal opening stays open.
        internal static GameObject Contacts(TrainCar train,int arrangement)
        {
            var native=train.interior.Find("[walkable]");
            if(!native)throw new InvalidOperationException("Native walking surfaces are missing.");
            var root=new GameObject("[Rearranged 264T walkable]"){layer=native.gameObject.layer,tag=native.tag};
            root.transform.SetParent(train.interior,false);
            root.transform.localPosition=Vector3.forward*TankBody.BodyOffset;
            var target=root.AddComponent<CharacterReparentTarget>();
            target.target=train.interior;target.isTrain=true;
            void Box(float x0,float x1,float y0,float y1,float z0,float z1)
            {
                var box=root.AddComponent<BoxCollider>();
                box.center=new Vector3(x0+x1,y0+y1,z0+z1)*.5f;
                box.size=new Vector3(Mathf.Abs(x1-x0),y1-y0,z1-z0);
            }
            // Cab back around the coal opening, then the bunker behind it.
            Box(-1.405f,1.405f,1.26f,1.79f,-2.7f,-2.28f);
            Box(-1.405f,1.405f,2.32f,2.47f,-2.7f,-2.28f);
            Box(-1.405f,1.405f,1.17f,2.47f,-4.165f,-2.7f);
            Box(-1.22f,1.22f,2.47f,3.56f,-4.165f,-2.28f);
            foreach(float s in new[]{-1f,1f})
            {
                Box(s*.51f,s*1.405f,1.79f,2.32f,-2.7f,-2.28f);
                Box(s*1.03f,s*1.445f,2.47f,3.36f,-2.33f,-2.25f);
                Box(s*1.17f,s*1.55f,1.225f,2.505f,-4.165f,-2.325f);
            }
            var sides=new TankShape.Sheet((p,n,centre)=>Vector2.zero);
            foreach(float s in new[]{-1f,1f})TankShape.Body(sides,s,TankShape.Of(arrangement));
            var tanks=new GameObject("Side tanks"){layer=root.layer,tag=root.tag};
            tanks.transform.SetParent(root.transform,false);
            tanks.transform.localPosition=ToRoot;
            var solid=sides.Mesh("264T side tank contact");
            tanks.AddComponent<MeshCollider>().sharedMesh=solid;
            tanks.AddComponent<OwnedMesh>().Mesh=solid;
            return root;
        }
        private sealed class OwnedMesh : MonoBehaviour
        {
            internal Mesh Mesh;
            private void OnDestroy(){if(Mesh)Destroy(Mesh);}
        }
        // The tanks stand where the running boards were. Only the short length ahead of them stays: it carries
        // the air tanks, the lubricator and the front steps.
        internal void Boards(TrainCar train,List<Action> restore)
        {
            foreach(int lod in new[]{0,1})
            {
                var level=train.transform.Find("LocoS282A_Body/Static_LOD"+lod);
                if(!level)continue;
                foreach(var filter in level.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="s282a_running_boards"&&f.sharedMesh).ToArray())
                {
                    var renderer=filter.GetComponent<Renderer>();
                    bool shown=renderer.enabled;
                    restore.Add(()=>{if(renderer)renderer.enabled=shown;});
                    renderer.enabled=false;
                    if(lod!=0)continue;
                    var mesh=Own(Instantiate(MeshFinder.Instance.ReadableBodyMesh(filter.sharedMesh)));
                    mesh.name="264T front footplate";
                    TankShape.Ahead(mesh,train.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix,TankShape.Front,p=>true);
                    var front=Part(mesh.name,mesh,renderer.sharedMaterial).transform;
                    front.position=filter.transform.position;front.rotation=filter.transform.rotation;
                    front.localScale=filter.transform.lossyScale;
                }
            }
            foreach(string path in new[]{"[colliders]/[walkable]/MeshCollider","[colliders]/[items]/MeshCollider"})
            {
                var contact=BodyLengthLayout.Resolve(train.transform,path)?.GetComponent<MeshCollider>();
                if(!contact||!contact.sharedMesh)continue;
                var frame=train.interior && contact.transform.IsChildOf(train.interior)?train.interior:train.transform;
                var toCar=frame.worldToLocalMatrix*contact.transform.localToWorldMatrix;
                if(ContactOverlay.Set(contact,source=>
                {
                    if(!source.isReadable)return null;
                    var copy=Instantiate(source);
                    TankShape.Ahead(copy,toCar,TankShape.Front,TankShape.Board);
                    return copy;
                },true))restore.Add(()=>ContactOverlay.Clear(contact));
            }
        }
        private void LateUpdate()
        {
            Repaint();
            if(!stores||!upper||!lower)return;
            if(!shovel.activeSelf && stores.GetComponent<TrainCar>().SimController.coalPile!=null)shovel.SetActive(true);
            float f=stores.Fraction;
            if(Mathf.Abs(f-displayed)<.0001f)return;
            displayed=f;
            upper.gameObject.SetActive(f>.32f);
            lower.gameObject.SetActive(f>0);
            upper.localPosition=new Vector3(0,.273f-1.14f*(1-Mathf.InverseLerp(.32f,1,f)),7.73f);
            lower.localPosition=new Vector3(0,-.39f*(1-Mathf.Clamp01(f/.32f)),8.145f);
        }
    }
}
#endif
