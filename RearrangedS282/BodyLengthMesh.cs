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
#if B99_TURBINE_TRIAL
        private const float TurbinePilotRibRearZ = 11.00f;

        private static bool IsTurbinePilotRib(Bounds b)
        {
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            return b.min.x * b.max.x > 0f && inner > .59f && inner < .61f &&
                outer > 1.00f && outer < 1.02f && b.min.y < .10f &&
                b.max.y > 1.02f && b.max.y < 1.05f && b.min.z > 9.80f &&
                b.min.z < 9.82f && b.max.z > 11.35f && b.max.z < 11.38f;
        }

        // Measured B99 islands shared by the split pilot, LOD2 and exterior contacts.
        // Everything is in car metres, before the body is returned to mesh space.
        private static bool IsBakedFrameRail(Bounds b) =>
            b.min.x*b.max.x > 0f && b.min.y > .64f && b.min.y < .66f &&
            b.max.y > .90f && b.max.y < .93f && b.min.z > 3.20f && b.min.z < 3.23f &&
            b.max.z > 11.35f && b.max.z < 11.38f && b.size.x > .20f && b.size.x < .22f;

        private static bool FitTrucklessNose(Mesh mesh, Bounds b, bool mirrored, bool keepDeck = false)
        {
            bool rib = IsTurbinePilotRib(b);
            bool deck = b.min.x < -1.15f && b.max.x > 1.15f && b.min.z > 10.69f && b.min.z < 10.73f &&
                        b.max.z > 11.66f && b.max.z < 11.69f && b.max.y < 1.17f;
            bool saddle = b.min.x < -.69f && b.max.x > .69f && b.min.z > 10.47f && b.max.z < 10.56f &&
                          b.min.y > 1.03f && b.max.y > 1.92f;
            bool brace = b.min.x*b.max.x > 0f && b.min.z > 11f && b.max.z < 11.081f &&
                         b.min.y > .88f && b.max.y < 1.02f && b.size.x > .33f;
            if (keepDeck && !saddle && !rib && !brace) return false;
            if (!(rib || deck || saddle || brace)) return false;
            if (saddle)
            {
                BuildTrucklessGirder(mesh, mirrored, !keepDeck);
                return true;
            }
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float x = Mathf.Abs(v[i].x), z = v[i].z;
                if (brace) v[i].z += .115f;
                else if (rib)
                {
                    // Shorten the long rear return, keeping the lower pilot and
                    // forward beam attachment at their stock positions.
                    if (z < 10f) v[i].z = 11.10f + (z - 9.80f)*.17f;
                    else if (z < 11.095f) v[i].z += .09f;
                    else if (z < 11.18f) v[i].z = 11.19f + (z - 11.10f)*.49f;
                }
                else if (x > .41f)
                {
                    // Retain the rear lip bevel and the landing under the moved steps.
                    if (z < 10.75f) v[i].z += .388f;
                    else if (z < 11.095f) v[i].z += x < .50f ? .05f : .09f;
                }
            }
            mesh.vertices = v;
            mesh.RecalculateBounds();
            return true;
        }

        // Replace the entire saddle island, including its player/item and camera
        // counterparts. Keep the original material slot and sample the plate finish.
        // The two front support legs (car metres): |x| span and z span.
        internal const float LegInner = .54f, LegOuter = .65f, LegRear = 10.47f, LegFront = 10.535f;
        internal static float CentreLegX => ArticulatedPilotFittings.MainLegX;
        // The leaned leg's inner edge (|x|) at height y: from (.48, y1.15) up to (.28, y1.70), as its prism below.
        internal static float LegInnerAt(float y) => .48f + (.28f - .48f) * (y - 1.15f) / (1.70f - 1.15f);
        // single: no leading truck (WheelArrangement.UsesTrucklessGirder): one centre support instead of two legs.
        private static void BuildTrucklessGirder(Mesh mesh, bool mirrored, bool single)
        {
            int slots = mesh.subMeshCount;
            int slot = Enumerable.Range(0,slots).First(s => mesh.GetIndexCount(s)>0);
            var finish = mesh.uv;
            var color = mesh.colors;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var faces = new List<int>();
            // James, 16 Dec 2026: plate steel from the body atlas (S282Atlas), not one texel.
            var atlas = new List<Vector2>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = points.Count;
                var n = Vector3.Cross(b-a,c-a).normalized;
                var t = (b-a).normalized;
                atlas.AddRange(S282Atlas.Steel(new[] { a,b,c,d }, n));
                foreach (var p in new[] { a,b,c,d })
                {
                    points.Add(p);
                    normals.Add(n);
                    tangents.Add(new Vector4(t.x,t.y,t.z,mirrored ? -1f : 1f));
                }
                foreach (int k in mirrored ? new[]{0,2,1,0,3,2} : new[]{0,1,2,0,2,3}) faces.Add(i+k);
            }
            void Section(float left,float right,float rear,float front,float bottom,float top,float fall=0f,float bottomFall=0f)
            {
                var a=new Vector3(left,bottom,rear); var b=new Vector3(right,bottom,rear);
                var c=new Vector3(right,top,rear); var d=new Vector3(left,top,rear);
                var e=new Vector3(left,bottom-bottomFall,front); var f=new Vector3(right,bottom-bottomFall,front);
                var g=new Vector3(right,top-fall,front); var h=new Vector3(left,top-fall,front);
                Face(a,d,c,b); Face(e,f,g,h); Face(a,e,h,d);
                Face(b,c,g,f); Face(a,b,f,e); Face(d,h,g,c);
            }
            // A prism through a quad in x/y (counter-clockwise from +z), from z rear to front.
            void Prism(Vector2[] q, float rear, float front)
            {
                float area = 0f;
                for (int k = 0; k < 4; k++) area += q[k].x*q[(k+1)%4].y - q[(k+1)%4].x*q[k].y;
                if (area < 0f) q = q.Reverse().ToArray();
                Vector3 R(int k) => new Vector3(q[k].x,q[k].y,rear);
                Vector3 F(int k) => new Vector3(q[k].x,q[k].y,front);
                Face(R(0),R(3),R(2),R(1)); Face(F(0),F(1),F(2),F(3)); Face(R(0),F(0),F(3),R(3));
                Face(R(1),R(2),F(2),F(1)); Face(R(0),R(1),F(1),F(0)); Face(R(3),F(3),F(2),R(2));
            }
            // Pick up the sloping end of the existing longitudinal boiler slab.
            // Twin webs straddle the exhaust boss at z9.86. The pump is on +X.
            Section(-.355f,.355f,8.32f,9.57f,1.705f,1.89f);
            Section(-.385f,.385f,8.34f,9.58f,1.675f,1.71f);
            Section(-.355f,-.21f,9.57f,10.16f,1.69f,1.885f);
            Section(.21f,.231f,9.57f,10.16f,1.69f,1.885f);
            // Step behind the door rim while retaining the boiler bearing.
            Section(-.204f,.204f,10.16f,10.545f,1.675f,1.86f);
            Section(-.353f,.23f,10.16f,10.20f,1.68f,1.88f);
            // Preserve the pump seat. The compressors hang from it between the exhaust and the
            // legs, where the twin diagonal stays to the saddle used to run, so they are omitted.
            // James, 15 Dec 2026: the front support is a copy of the boiler bearing between the
            // engines (ArticulatedFrameClipper.FitJoints): two legs under a head beam, standing on a
            // fixed sole bar over wear plates raised on the frame rails (ArticulatedPilotFittings), with the two compressors between them
            // (AirLineJoiner.FitArticulatedPump). The head beam runs into the smokebox seat (the
            // smokebox underside is y1.75 at |x|.35, 1.80 at .47); the legs stand ahead of the
            // pumps (to z10.443) and the inlet run (z10.42), behind the swinging toolbox (z10.543).
            if (single)
            {
                // James, 15 Dec 2026 (no leading truck): one sturdy support instead: a cradle under the
                // smokebox nose (its front ring at z10.55, underside y1.754 on the centreline, 1.82 at
                // |x|.3..45, higher outboard), arms down to a centre leg, and a foot over the wear plate
                // on the pilot (ArticulatedPilotFittings.AppendSoleRisers). All ahead of the pump (z10.443).
                // James, 16 Dec 2026: a single steel casting, not separate blocks.
                CastCradle(Face);
            }
            else
            {
            // James, 15 Dec 2026: a triangular frame. The legs lean in from the sole bar to meet a
            // stepped cradle that follows the smokebox underside (as the single support's does), and
            // the bar they stand on is a deep plate with a raised top and end caps.
            Section(-.30f,.30f,LegRear-.01f,LegFront+.005f,1.62f,1.78f);
            Section(-ArticulatedPilotFittings.SoleX,ArticulatedPilotFittings.SoleX,ArticulatedPilotFittings.SoleRear,
                ArticulatedPilotFittings.SoleFront,ArticulatedPilotFittings.SoleBottom,ArticulatedPilotFittings.SoleTop);
            Section(-ArticulatedPilotFittings.SoleX+.02f,ArticulatedPilotFittings.SoleX-.02f,ArticulatedPilotFittings.SoleRear-.005f,
                ArticulatedPilotFittings.SoleFront+.01f,ArticulatedPilotFittings.SoleTop,ArticulatedPilotFittings.SoleTop+.05f);
            foreach (float side in new[] { -1f, 1f })
            {
                // James, 15 Dec 2026: the cradle stops at the leg heads (|x| .46); its outer steps are gone.
                Section(Mathf.Min(side*.30f,side*.46f),Mathf.Max(side*.30f,side*.46f),LegRear-.01f,LegFront+.005f,1.64f,1.84f);
                // Leg: a slanted prism from a wide foot on the bar up into the cradle, with a gusset block at the foot.
                Prism(new[] { new Vector2(side*.665f,1.15f), new Vector2(side*.48f,1.15f), new Vector2(side*.28f,1.70f), new Vector2(side*.46f,1.70f) },
                    LegRear, LegFront);
                Section(Mathf.Min(side*.48f,side*.665f),Mathf.Max(side*.48f,side*.665f),LegRear-.01f,LegFront+.005f,1.15f,1.24f);
            }
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            if (finish.Length>0) mesh.SetUVs(0,atlas);
            if (color.Length>0) mesh.colors=Enumerable.Repeat(color[0],points.Count).ToArray();
            mesh.subMeshCount=slots;
            mesh.SetTriangles(faces,slot);
            mesh.RecalculateBounds();
        }

        // One closed casting, drawn from the front: columns at |x| stations, four rows in each
        // (underside, the bottom and top of the arm openings, seat), and a leg that flares into the
        // foot. The outline edges are chamfered; the depth tapers from the cradle down to the leg.
        private static void CastCradle(Action<Vector3,Vector3,Vector3,Vector3> face)
        {
            const float chamfer = .008f, leg = ArticulatedPilotFittings.MainLegX;
            float[] xs = { 0f, leg, .14f, .20f, .28f, .34f, .46f, .55f, .62f };
            float[] under = { 1.25f, 1.25f, 1.275f, 1.32f, 1.39f, 1.45f, 1.57f, 1.645f, 1.70f };
            float[] holeLow = { 1.43f, 1.43f, 1.445f, 1.485f, 1.545f, 1.59f, 1.66f, 1.72f, 1.76f };
            float[] holeHigh = { 1.58f, 1.58f, 1.615f, 1.62f, 1.62f, 1.62f, 1.75f, 1.80f, 1.82f };
            float[] seat = { 1.79f, 1.795f, 1.80f, 1.81f, 1.835f, 1.845f, 1.86f, 1.875f, 1.885f };
            int half = xs.Length - 1, columns = 2 * half + 1;
            var node = new Vector2[columns, 5];
            for (int i = 0; i < columns; i++)
            {
                int k = Math.Abs(i - half);
                float x = i < half ? -xs[k] : xs[k];
                // Row 0 exists under the leg only: it spreads to the foot.
                node[i, 0] = new Vector2(k == 1 ? Math.Sign(x) * ArticulatedPilotFittings.FootX : x,
                    ArticulatedPilotFittings.FootBottom);
                node[i, 1] = new Vector2(x, under[k]); node[i, 2] = new Vector2(x, holeLow[k]);
                node[i, 3] = new Vector2(x, holeHigh[k]); node[i, 4] = new Vector2(x, seat[k]);
            }
            var quads = new List<Vector2[]>();
            for (int i = 0; i < columns - 1; i++)
            {
                float inner = Mathf.Min(Mathf.Abs(node[i, 4].x), Mathf.Abs(node[i + 1, 4].x));
                for (int j = 0; j < 4; j++)
                {
                    if (j == 0 && inner >= leg - .001f) continue;
                    if (j == 2 && inner >= leg - .001f && inner < .33f) continue;
                    quads.Add(new[] { node[i, j], node[i + 1, j], node[i + 1, j + 1], node[i, j + 1] });
                }
            }
            // Outline edges (material on their left) are those no neighbouring quad runs back along.
            var edges = new HashSet<(Vector2, Vector2)>(quads.SelectMany(q => Enumerable.Range(0, 4).Select(k => (q[k], q[(k + 1) % 4]))));
            var outline = edges.Where(e => !edges.Contains((e.Item2, e.Item1))).ToList();
            Vector2 Out(Vector2 a, Vector2 b) => new Vector2(b.y - a.y, a.x - b.x).normalized;
            var inset = outline.ToDictionary(e => e.Item1, e =>
            {
                var next = Out(e.Item1, e.Item2);
                var last = Out(outline.First(o => o.Item2 == e.Item1).Item1, e.Item1);
                return e.Item1 - (next + last) * (chamfer / Mathf.Max(1f + Vector2.Dot(next, last), .5f));
            });
            float Depth(float y, float top, float middle, float foot) => y >= 1.62f ? top :
                y >= 1.24f ? Mathf.Lerp(middle, top, (y - 1.24f) / .38f) : Mathf.Lerp(foot, middle, (y - 1.12f) / .12f);
            float Rear(float y) => Depth(y, ArticulatedPilotFittings.CradleRear, ArticulatedPilotFittings.MainLegRear, ArticulatedPilotFittings.FootRear);
            float Front(float y) => Depth(y, ArticulatedPilotFittings.CradleFront, ArticulatedPilotFittings.MainLegFront, ArticulatedPilotFittings.FootFront);
            Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);
            foreach (var q in quads)
            {
                var c = q.Select(p => inset.TryGetValue(p, out var moved) ? moved : p).ToArray();
                face(At(c[0], Rear(q[0].y)), At(c[3], Rear(q[3].y)), At(c[2], Rear(q[2].y)), At(c[1], Rear(q[1].y)));
                face(At(c[0], Front(q[0].y)), At(c[1], Front(q[1].y)), At(c[2], Front(q[2].y)), At(c[3], Front(q[3].y)));
            }
            foreach (var (a, b) in outline)
            {
                float ar = Rear(a.y), br = Rear(b.y), af = Front(a.y), bf = Front(b.y);
                face(At(a, ar + chamfer), At(b, br + chamfer), At(b, bf - chamfer), At(a, af - chamfer));
                face(At(inset[a], ar), At(inset[b], br), At(b, br + chamfer), At(a, ar + chamfer));
                face(At(a, af - chamfer), At(b, bf - chamfer), At(inset[b], bf), At(inset[a], af));
            }
        }

        // The right leading-driver stud, bearing and two stays share a fixed
        // transverse axis. Both split levels have the same assembly in car space.
        private static void Fit0660Stud(Mesh section, Bounds b)
        {
            if (b.min.z < 8.65f || b.max.z > 8.86f || b.min.y < .91f || b.max.y > 1.14f ||
                b.min.x < .20f || b.max.x < .54f || b.max.x > .71f) return;
            var vertices = section.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                // Keep the inner anchorage, draw the stays and bearing in 40 mm,
                // and take another 50 mm out of the exposed shank before the nut.
                if (vertices[i].x > .65f) vertices[i].x -= .09f;
                else if (vertices[i].x > .54f) vertices[i].x -= .04f;
            }
            section.vertices = vertices;
            section.RecalculateBounds();
        }

        private static void SeatTurbineStackHood(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                float rise = vertices[i].y - TurbineBodyFit.StackShoulderY;
                if (rise <= 0f) continue;
                vertices[i].y = TurbineBodyFit.StackShoulderY + rise * TurbineBodyFit.StackHeightScale;
                if (normals.Length != 0)
                {
                    normals[i].y /= TurbineBodyFit.StackHeightScale;
                    normals[i] = normals[i].normalized;
                }
                if (tangents.Length != 0)
                {
                    var direction = new Vector3(tangents[i].x, tangents[i].y * TurbineBodyFit.StackHeightScale, tangents[i].z).normalized;
                    tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangents[i].w);
                }
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.RecalculateBounds();
        }
#endif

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
#if B99_TURBINE_TRIAL
                bool turbineBody = layout.Arrangement == (int)WheelArrangementType.s686Turbine;
                bool turbinePilot = turbineBody && (part == "s282a_pilot_frame" || part == "s282a_pilot");
                bool turbineCoarse = turbineBody && part == "s282_locomotive_body_LOD2";
                bool turbineComposite = turbineCoarse || turbineBody && part.Contains("collider");
                bool wideBoiler = (turbineBody || WheelArrangement.IsFatFellow(layout.Arrangement)) &&
                    (part == "s282a_body" || part == "s282_locomotive_body_LOD2" ||
                    part == "s282_body_player_collider" || part == "s282_body_item_collider");
                int relievedRibs = 0;
                int coarseStacks = 0;
                int widenedShells = 0;
                bool keepDeck = !WheelArrangement.UsesTrucklessGirder(layout.Arrangement);
                bool girderNose = WheelArrangement.UsesArticulatedGirder(layout.Arrangement) &&
                    (part == "s282a_pilot_frame" || part == "s282a_pilot" || part == "s282a_front_boiler_support" ||
                     part == "s282_locomotive_body_LOD2" || part == "s282_body_player_collider" || part == "s282_body_item_collider");
                islands |= turbinePilot || girderNose;
                if (WheelArrangement.IsFatFellow(layout.Arrangement) && part == "s282a_smokebox_door")
                {
                    WideBoilerBarrel.Widen(input);
                    Transform(input, toCar.inverse);
                    input.name = "Rearranged Fat Fellow smokebox door";
                    owned.Remove(input);
                    return input;
                }
                if (WheelArrangement.IsFatFellow(layout.Arrangement) && part == "s282a_front_boiler_support" && !girderNose)
                {
                    // James, 8 Dec 2026: the plate belongs under the smokebox front. It travels with
                    // the smokebox (BodyAdvance, as the door does) at its native size; the earlier fit
                    // to the cylinder bay left it behind the front casings, clipping them.
                    var saddle = new IslandReader(input).Extract(new HashSet<int>(input.triangles));
                    owned.Add(saddle);
                    Transform(saddle, toCar.inverse * Matrix4x4.Translate(new Vector3(0f, 0f, layout.BodyAdvance)));
                    saddle.name = "Rearranged Fat Fellow smokebox support";
                    owned.Remove(saddle);
                    return saddle;
                }
                if (turbineBody && (part == "s282a_air_tank_r" || part == "s282a_air_tank_l" || part == "s282a_stack"))
                {
                    // Split LODs can share unused body vertices. Use the drawn
                    // triangles so the fitted part bounds cover its own mesh.
                    var fitting = new IslandReader(input).Extract(new HashSet<int>(input.triangles));
                    owned.Add(fitting);
                    if (part == "s282a_stack")
                        SeatTurbineStackHood(fitting);
                    else
                        Transform(fitting, TurbineBodyFit.ReservoirFit(part == "s282a_air_tank_l"));
                    Transform(fitting, toCar.inverse);
                    fitting.name = "Rearranged turbine " + part;
                    owned.Remove(fitting);
                    return fitting;
                }
#endif
                if(islands)
                {
                    // Read the composite mesh once; every island is cut from these arrays.
                    var reader=new IslandReader(input);
                    foreach(var group in Islands(input))
                    {
                        var bounds=group.Item2;float? shift=null;
                        // Rear under-boiler structure (ash-pan plates, frame rails, brackets; native z -0.05..1.39,
                        // every piece wholly behind the first driver) belongs to the firebox. It travels rigidly with
                        // the cab whether the body is stretched or squashed; the Turbine authors its own rear end.
                        bool followsRear=RearUnderframe(bounds);
#if B99_TURBINE_TRIAL
                        // Remove baked pedestals and LOD1 copies of the bar frames.
                        // The separate driven springs and moving frame meshes stay.
                        if (WheelArrangement.UsesArticulatedGirder(layout.Arrangement) &&
                            (part == "s282a_body" || part == "s282_locomotive_body_LOD2") &&
                            (TurbineBodyFit.IsInboardDriverSuspension(bounds) ||
                             IsBakedFrameRail(bounds))) continue;
#endif
#if B99_TURBINE_TRIAL
                        followsRear&=!turbineBody;
                        // James, 9 Dec 2026: the Fat Fellow's 6.4 m stretch sheared the firebox cradle, its low bars
                        // and its bolt heads through three strips (steep, rigid, steep) under the cab front. Their part
                        // under the cab stays with it; ahead of the first strip they take one even stretch to the same
                        // front station, so the cradle still fills the space under the boiler (made rigid, it left a gap).
                        int cabUnderframe=WheelArrangement.IsFatFellow(layout.Arrangement)?FatFellowCabUnderframe(bounds):0;
#endif
#if B99_TURBINE_TRIAL
                        if ((turbineComposite || turbineBody && part == "s282a_body") && TurbineBodyFit.IsNativeFrameBox(bounds) ||
                            turbineComposite && TurbineBodyFit.IsRetiredCompositeFitting(bounds))
                            continue;
                        if ((turbinePilot || turbineCoarse) && TurbineBodyFit.IsSlattedPilot(bounds) ||
                            turbineCoarse && TurbineBodyFit.IsFrontStep(bounds))
                            continue;
                        if ((turbineComposite || girderNose && keepDeck) && ThreeCylinderFrontSteps.IsToolboxIsland(bounds.min, bounds.max))
                            continue;
                        if (turbineBody && part == "s282a_body" &&
                            (TurbineBodyFit.IsSupersededRearRigging(bounds) || TurbineBodyFit.IsOrphanedFrontLinkage(bounds)))
                            continue;
#endif
                        if(followsRear)shift=layout.MapBodyZ(bounds.center.z)-bounds.center.z;
                        else if(FixedChassis(bounds))shift=layout.BodyAdvance;
                        else if(bounds.min.z>6.3f&&bounds.max.z<8.1f&&bounds.min.y>3f)shift=layout.SandShift;
                        else if(bounds.min.z>5.2f&&bounds.max.z<5.56f&&bounds.min.y>3.4f)shift=layout.BellShift;
                        else if(bounds.min.z>6.45f&&bounds.max.z<7.9f&&bounds.min.y>1.5f&&bounds.max.y<3.07f)shift=layout.SandShift;
                        else if(bounds.min.z>6.9f&&bounds.max.z<9f&&bounds.min.y>1.6f&&bounds.max.y<2.21f)shift=layout.BodyAdvance;
                        else if(bounds.size.z<.25f)shift=layout.MapBodyZ(bounds.center.z)-bounds.center.z;
                        var section=reader.Extract(group.Item1);owned.Add(section);
#if B99_TURBINE_TRIAL
                        if (layout.Arrangement == (int)WheelArrangementType.s0660 && part == "s282a_body")
                            Fit0660Stud(section, bounds);
                        if (girderNose && FitTrucklessNose(section, bounds, toCar.determinant < 0f, keepDeck))
                        {
                            // The girder, its plate and the pilot brace are built at the stock
                            // stations; on the Fat Fellow they go forward with the smokebox. Its
                            // pilot stretch starts ahead of the sole's rear (PilotStretch).
                            if (layout.BodyAdvance != 0f) Translate(section, layout.BodyAdvance);
                            pieces.Add(section);
                            continue;
                        }
                        if(cabUnderframe==CabUnderframeBolt)
                            shift=EvenCabStretch(layout,CradleFrontZ,bounds.center.z)-bounds.center.z;
                        else if(cabUnderframe!=0)
                        {
                            float front=bounds.max.z;
                            section=ArticulatedFrameClipper.SubdivideAtZ(section,new[]{CabStretchRearZ});owned.Add(section);
                            var v=section.vertices;
                            for(int i=0;i<v.Length;i++)v[i].z=EvenCabStretch(layout,front,v[i].z);
                            section.vertices=v;section.RecalculateBounds();
                            pieces.Add(section);
                            continue;
                        }
                        if (wideBoiler && WideBoilerBarrel.IsShell(bounds))
                        {
                            section = ArticulatedFrameClipper.SubdivideAtZ(section, WideBoilerBarrel.TaperStations);
                            owned.Add(section);
                            WideBoilerBarrel.Widen(section);
                            widenedShells++;
                        }
                        if (wideBoiler && WideBoilerBarrel.IsSidePipework(bounds))
                        {
                            // The side pipe and its clamps sit on the barrel surface: grow them with it,
                            // cut at the taper stations so the long pipe follows the taper smoothly.
                            section = ArticulatedFrameClipper.SubdivideAtZ(section, WideBoilerBarrel.TaperStations);
                            owned.Add(section);
                            WideBoilerBarrel.Widen(section);
                        }
                        if (wideBoiler && !FixedChassis(bounds) && bounds.min.z > 6.3f && bounds.max.z < 8.1f && bounds.min.y > 3f)
                        {
                            // Dome islands above the shell (the same test that shifts them with the sand dome)
                            // take the shell's growth so their bases stay seated in its footprint.
                            WideBoilerBarrel.Widen(section);
                        }
                        if (turbineCoarse && TurbineBodyFit.IsCoarseStack(bounds))
                        {
                            SeatTurbineStackHood(section);
                            pieces.Add(section);
                            coarseStacks++;
                            continue;
                        }
                        if (turbineComposite && TurbineBodyFit.IsReservoir(bounds))
                        {
                            Transform(section, TurbineBodyFit.ReservoirFit(bounds.center.x < 0f));
                            pieces.Add(section);
                            continue;
                        }
                        if (turbinePilot || turbineComposite && IsTurbinePilotRib(bounds))
                        {
                            // Keep the front ends of the native pilot ribs at their
                            // beam seats. Draw their rear ends clear of the truck.
                            if (IsTurbinePilotRib(bounds))
                            {
                                float scale = (bounds.max.z - TurbinePilotRibRearZ) / bounds.size.z;
                                Transform(section, Matrix4x4.Translate(Vector3.forward * (bounds.max.z * (1f - scale))) *
                                    Matrix4x4.Scale(new Vector3(1f, 1f, scale)));
                                relievedRibs++;
                            }
                            pieces.Add(section);
                            continue;
                        }
                        // Match the setback already applied to the separate native
                        // suspension meshes. The baked inner supports must follow too.
                        if ((turbineComposite && TurbineBodyFit.FollowsDriverBank(bounds)) ||
                            (turbineBody && part == "s282a_body" && TurbineBodyFit.IsInboardDriverSuspension(bounds)))
                        {
                            shift = -TurbineBodyFit.DriverSetback;
                            if (TurbineBodyFit.IsLeadAxleIsland(bounds)) shift -= TurbineBodyFit.LeadAxleBack;
                        }
                        if (turbineBody && bounds.min.x < -.52f && bounds.min.x > -.55f && bounds.max.x > .52f && bounds.max.x < .55f &&
                            bounds.min.y > .14f && bounds.min.y < .17f && bounds.min.z > .20f && bounds.min.z < .27f &&
                            bounds.max.z > 2.7f && bounds.max.z < 2.85f)
                        {
                            float scale = (bounds.max.y - 1.15f) / bounds.size.y;
                            Transform(section, Matrix4x4.Translate(Vector3.up * (1.15f - bounds.min.y * scale)) *
                                Matrix4x4.Scale(new Vector3(1, scale, 1)));
                            shift = null;
                        }
#endif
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
                        else
                        {
#if B99_TURBINE_TRIAL
                            Add(section, shift, turbineComposite);
#else
                            Add(section, shift);
#endif
                        }
                    }
#if B99_TURBINE_TRIAL
                    if (turbinePilot && relievedRibs != 2)
                        throw new InvalidOperationException("Expected two measured native ribs behind the turbine pilot.");
                    if (turbineCoarse && coarseStacks != 1)
                        throw new InvalidOperationException("Expected one measured native stack in the turbine coarse body.");
                    if (wideBoiler && widenedShells != 1)
                        throw new InvalidOperationException("Expected one measured native boiler shell in " + part + ".");
#endif
                }
                else
                {
#if B99_TURBINE_TRIAL
                    // The sand and steam domes share their footprint vertices with the boiler shell, so they
                    // take the shell's radial growth; left at native size they open a ring gap at each base.
                    if (part == "s282a_sand_dome" &&
                        (turbineBody || WheelArrangement.IsFatFellow(layout.Arrangement)))
                        WideBoilerBarrel.Widen(input);
#endif
                    float? shift=part=="s282a_sand_dome"?(float?)layout.SandShift:
                        part=="s282a_bell"?layout.BellShift:null;
                    // Shortened: the air line keeps the old two-bay squash. Lengthened
                    // (else branch): it follows the same slices as the running board
                    // it is clamped to, and so ends at the bell.
                    if(part=="s282a_bell_air_line"&&layout.Delta<0f)
                    {
                        float adjustment=layout.BellShift-layout.RearShift;
                        using(var sections=BodySectionResizer.Create(input,new BodySectionMap(.824f,5.356f,adjustment),false))
                            foreach(var mesh in sections.Sections){var copy=Object.Instantiate(mesh);Translate(copy,layout.RearShift);owned.Add(copy);pieces.Add(copy);}
                    }
                    else
                    {
#if B99_TURBINE_TRIAL
                        Add(input, shift, turbineBody && part == "s282a_running_boards");
#else
                        Add(input, shift);
#endif
                    }
                }
                var result=Merge(pieces,source.subMeshCount);owned.Add(result);
                if (layout.PilotStretch != null && result.bounds.max.z > layout.PilotStretch.RearZ)
                {
                    using var sections = BodySectionResizer.Create(result, layout.PilotStretch, false);
                    result = Merge(sections.Sections.ToList(), source.subMeshCount);
                    owned.Add(result);
                }
                Transform(result,toCar.inverse);result.name="Rearranged body "+layout.Arrangement+" "+part;
                owned.Remove(result);return result;

#if B99_TURBINE_TRIAL
                void Add(Mesh mesh, float? shift, bool openRisers)
#else
                void Add(Mesh mesh,float? shift)
#endif
                {
                    var mapped=mesh;
                    if(shift.HasValue)
                        Translate(mapped, shift.Value);
                    else
                    {
                        foreach(var map in layout.StretchMaps)
                        using(var sections=BodySectionResizer.Create(mapped,map,false))
                        {mapped=Merge(sections.Sections.ToList(),source.subMeshCount);owned.Add(mapped);}
                        Translate(mapped,layout.RearShift);
                    }
#if B99_TURBINE_TRIAL
                    if (openRisers && TurbineBodyFit.ReachesBoardOpening(mapped.bounds))
                    {
                        mapped = ArticulatedFrameClipper.OpenBoardRisers(mapped, TurbineBodyFit.BoardOpenings);
                        owned.Add(mapped);
                    }
#endif
                    pieces.Add(mapped);
                }
            }
            // Free working copies now: a save load restores every body in one frame,
            // so deferred Destroy let thousands of full mesh copies pile up until it ended.
            finally{foreach(var mesh in owned)if(mesh!=null)Object.DestroyImmediate(mesh);}
        }

        // Welded free run in both split body LODs, from car z .799/.804 to
        // 3.472/3.477. The first guide and the next pieces are separate islands.
        private static bool IsCabWhistleCord(Bounds bounds) =>
            bounds.min.z > .78f && bounds.min.z < .83f && bounds.max.z > 3.45f && bounds.max.z < 3.49f &&
            bounds.min.y > 3.38f && bounds.max.y < 4f && bounds.min.x > .18f && bounds.max.x < .79f;

        // Preserve native cylinder/guide, suspension/brake and connected
        // wheel-side islands inside composite contact/body meshes.
        private static bool RearUnderframe(Bounds b) =>
            b.max.z<2.40f&&b.max.y<1.71f&&b.min.y<1.40f&&b.min.x*b.max.x>0f&&
                Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))<.85f&&
                Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>.18f&&b.size.z<2.5f ||
            // The stepped firebox-side skirt is one piece spanning both sides (native z .82..2.30,
            // y 1.28..1.50). It stays native, so the stretch strips never smear its steps.
            b.max.z<2.40f&&b.min.z>.5f&&b.min.y>1.20f&&b.max.y<1.60f&&b.min.x<-.5f&&b.max.x>.5f&&
                Mathf.Max(-b.min.x,b.max.x)<.85f;

        // Native trailing cradle (x +-.54, y .15..2.08, z .24..2.76; LOD0/1/2 and both contact shells)
        // and its two low side bars (|x| .43..54, y .53..1.09, z .59..3.28; LOD0 and LOD2).
        internal const int CabUnderframeCradle=1,CabUnderframeBar=2,CabUnderframeBolt=3;
        internal const float CabStretchRearZ=2.16f,CradleFrontZ=2.76f;
        internal static int FatFellowCabUnderframe(Bounds b)
        {
            if(b.min.x<-.50f&&b.min.x>-.58f&&b.max.x>.50f&&b.max.x<.58f&&b.min.y>.12f&&b.min.y<.18f&&
                b.max.y>2.0f&&b.max.y<2.15f&&b.min.z>.20f&&b.min.z<.28f&&b.max.z>2.7f&&b.max.z<2.82f)return CabUnderframeCradle;
            float inner=Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),outer=Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x));
            if(b.min.x*b.max.x<=0f)return 0;
            if(inner>.40f&&outer<.57f&&b.min.y>.50f&&b.max.y<1.12f&&b.min.z>.55f&&b.min.z<.63f&&b.max.z>3.2f&&b.max.z<3.35f)
                return CabUnderframeBar;
            // The hex bolt heads on the cradle's sloping sides (LOD0: |x| .529..569, y 1.51..1.94, z 2.07..2.63).
            if(b.size.z<.1f&&inner>.52f&&outer<.58f&&b.min.y>1.5f&&b.max.y<1.95f&&b.min.z>2.0f&&b.max.z<2.7f)
                return CabUnderframeBolt;
            return 0;
        }
        // Rigid with the cab behind the first strip; from there one even scale to the body map's front station.
        internal static float EvenCabStretch(BodyLengthLayout layout,float front,float z)
        {
            float rear=CabStretchRearZ+layout.RearShift;
            if(z<=CabStretchRearZ)return z+layout.RearShift;
            return rear+(z-CabStretchRearZ)*(layout.MapBodyZ(front)-rear)/(front-CabStretchRearZ);
        }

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

        // Reuse the exact island reader for copies of authored suspension parts.
        internal static Mesh SelectIslands(Mesh source,Func<Bounds,bool> select)
        {
            var vertices=new HashSet<int>();
            foreach(var island in Islands(source))if(select(island.Item2))vertices.UnionWith(island.Item1);
            if(vertices.Count==0)throw new InvalidOperationException("No authored mesh islands matched the requested fitting.");
            return new IslandReader(source).Extract(vertices);
        }

        // Weld only for connected-component classification, preserving every
        // original hard edge/UV seam in the actual output vertex attributes.
        internal static IEnumerable<Tuple<HashSet<int>,Bounds>> Islands(Mesh source)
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

        // One island as its own mesh, copying only the vertices its triangles use.
        // Output is identical to the former per-island path (clone the whole mesh,
        // keep the island's triangles, then ArticulatedFrameClipper.Clip with a plane
        // at z -1000 that keeps everything): each kept triangle emits its three
        // vertices in order with every channel, degenerate triangles are dropped and
        // submeshes keep their order. That path cloned and re-read the full mesh for
        // every island, exhausting memory when a save reload restored long bodies.
        private sealed class IslandReader
        {
            private readonly Vector3[] positions,normals;
            private readonly Vector4[] tangents;
            private readonly Color[] colors;
            private readonly List<Vector4>[] uvs=new List<Vector4>[8];
            private readonly int[][] triangles;
            private readonly string name;
            internal IslandReader(Mesh source)
            {
                if(source==null||!source.isReadable)throw new InvalidOperationException("Body mesh is not CPU readable.");
                name=source.name;
                positions=source.vertices;normals=source.normals;tangents=source.tangents;colors=source.colors;
                if((normals.Length!=0&&normals.Length!=positions.Length)||(tangents.Length!=0&&tangents.Length!=positions.Length)||
                    (colors.Length!=0&&colors.Length!=positions.Length)||source.blendShapeCount!=0||source.boneWeights.Length!=0)
                    throw new InvalidOperationException("Unsupported body mesh vertex attributes.");
                for(int channel=0;channel<8;channel++)
                {
                    var list=new List<Vector4>();source.GetUVs(channel,list);
                    if(list.Count!=0&&list.Count!=positions.Length)throw new InvalidOperationException("Body mesh UV channel has an invalid vertex count.");
                    if(list.Count!=0)uvs[channel]=list;
                }
                triangles=new int[source.subMeshCount][];
                for(int s=0;s<triangles.Length;s++)
                {
                    if(source.GetTopology(s)!=MeshTopology.Triangles)throw new InvalidOperationException("Body submesh does not contain triangles.");
                    triangles[s]=source.GetTriangles(s);
                    if(triangles[s].Length%3!=0)throw new InvalidOperationException("Body triangle data is incomplete.");
                }
            }
            internal Mesh Extract(HashSet<int> island)
            {
                bool hasNormals=normals.Length!=0,hasTangents=tangents.Length!=0,hasColors=colors.Length!=0;
                var p=new List<Vector3>();var n=new List<Vector3>();var t=new List<Vector4>();var c=new List<Color>();
                var u=new List<Vector4>[8];for(int channel=0;channel<8;channel++)if(uvs[channel]!=null)u[channel]=new List<Vector4>();
                var kept=new List<int>[triangles.Length];
                void Emit(int index,List<int> indices)
                {
                    if(index<0||index>=positions.Length)throw new InvalidOperationException("Body triangle index is invalid.");
                    indices.Add(p.Count);p.Add(positions[index]);
                    if(hasNormals)n.Add(normals[index]);
                    if(hasTangents)t.Add(tangents[index]);
                    if(hasColors)c.Add(colors[index]);
                    for(int channel=0;channel<8;channel++)if(u[channel]!=null)u[channel].Add(uvs[channel][index]);
                }
                for(int s=0;s<triangles.Length;s++)
                {
                    var source=triangles[s];var indices=kept[s]=new List<int>();
                    for(int i=0;i<source.Length;i+=3)
                    {
                        int a=source[i],b=source[i+1],d=source[i+2];
                        if(!island.Contains(a))continue;
                        if(a<0||a>=positions.Length||b<0||b>=positions.Length||d<0||d>=positions.Length)throw new InvalidOperationException("Body triangle index is invalid.");
                        if(Vector3.Cross(positions[b]-positions[a],positions[d]-positions[a]).sqrMagnitude<=1e-12f)continue;
                        Emit(a,indices);Emit(b,indices);Emit(d,indices);
                    }
                }
                var result=new Mesh{name=name+" articulated front"};
                try
                {
                    if(p.Count>65535)result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                    result.SetVertices(p);
                    if(hasNormals)result.SetNormals(n);
                    if(hasTangents)result.SetTangents(t);
                    if(hasColors)result.SetColors(c);
                    for(int channel=0;channel<8;channel++)if(u[channel]!=null)result.SetUVs(channel,u[channel]);
                    result.subMeshCount=triangles.Length;
                    for(int s=0;s<kept.Length;s++)result.SetTriangles(kept[s],s);
                    if(!hasNormals&&p.Count>0)result.RecalculateNormals();
                    result.RecalculateBounds();
                    return result;
                }
                catch{Object.DestroyImmediate(result);throw;}
            }
        }

        internal static Mesh Merge(List<Mesh> pieces,int materials)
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
            finally{foreach(var mesh in slots)Object.DestroyImmediate(mesh);}
        }
    }
}
#endif
