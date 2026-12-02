#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Three-cylinder layouts, detailed parts (27 Nov 2026). Original procedural
    // meshes for the inside cylinder and the Gresley conjugated gear, sized from
    // the layout in car metres. Plain vertex lists only (managed Vector3/Vector2
    // maths, no engine calls), so the shapes, UV patches and clearances can be
    // checked outside the game; ThreeCylinderInsideMotion makes the Unity meshes.
    //
    // UVs: each part is mapped into one measured native patch, so it takes the
    // native texture instead of an untextured, shiny default:
    //   Rod   - the native connecting-rod face (FranklinUnitPresentation's
    //           measured patch on the s282_mech_push_rod_to_connect material).
    //   Casing - the outside cylinder barrel's own island on the body material
    //           (LMS s282_locomotive_body.obj, s282a_cylinder barrel faces:
    //           u .001-.082, v .636-.817; this patch is inside it).
    internal static class ThreeCylinderParts
    {
        internal enum Finish { Rod, Casing, Frame }

        internal readonly struct Patch
        {
            internal readonly float U, V, W, H;
            internal Patch(float u, float v, float w, float h) { U = u; V = v; W = w; H = h; }
            internal Vector2 Map(Vector2 uv) => new Vector2(U + Clamp01(uv.x) * W, V + Clamp01(uv.y) * H);
        }

        internal static readonly Patch RodPatch = new Patch(.775f, .8374f, .010f, .0006f);
        internal static readonly Patch CasingPatch = new Patch(.010f, .645f, .040f, .050f);
        // Frame: the native inside frame box's own strip on the body material (LMS s282a_body box
        // island, long bottom faces: u .590-.854, v .776-.790), as ThreeCylinderBodyCut's plates take.
        internal static readonly Patch FramePatch = new Patch(.62f, .778f, .20f, .010f);
        internal static Patch For(Finish finish) => finish == Finish.Rod ? RodPatch : finish == Finish.Casing ? CasingPatch : FramePatch;

        internal sealed class Part
        {
            internal readonly List<Vector3> Vertices = new List<Vector3>();
            internal readonly List<Vector2> Uv = new List<Vector2>();
            internal readonly List<int> Triangles = new List<int>();
            internal Finish Finish;
            internal Part(Finish finish) { Finish = finish; }

            // Raw 0..1 UVs; the finish patch is applied once, when the mesh is shown.
            internal int Add(Vector3 p, Vector2 uv) { Vertices.Add(p); Uv.Add(uv); return Vertices.Count - 1; }
            internal void Tri(int a, int b, int c) { Triangles.Add(a); Triangles.Add(b); Triangles.Add(c); }
            internal void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

            internal void Append(Part other, Func<Vector3, Vector3> map = null)
            {
                int start = Vertices.Count;
                for (int i = 0; i < other.Vertices.Count; i++)
                {
                    Vertices.Add(map == null ? other.Vertices[i] : map(other.Vertices[i]));
                    Uv.Add(other.Uv[i]);
                }
                foreach (int t in other.Triangles) Triangles.Add(start + t);
            }

            // Closed solids face outward: positive signed volume, else every triangle is reversed.
            internal Part Outward()
            {
                double volume = 0;
                for (int i = 0; i < Triangles.Count; i += 3)
                {
                    Vector3 a = Vertices[Triangles[i]], b = Vertices[Triangles[i + 1]], c = Vertices[Triangles[i + 2]];
                    volume += Vector3.Dot(a, Vector3.Cross(b, c));
                }
                if (volume < 0)
                    for (int i = 0; i < Triangles.Count; i += 3) { int t = Triangles[i + 1]; Triangles[i + 1] = Triangles[i + 2]; Triangles[i + 2] = t; }
                return this;
            }

            internal Vector3 Min { get { var m = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); foreach (var v in Vertices) m = Vector3.Min(m, v); return m; } }
            internal Vector3 Max { get { var m = new Vector3(float.MinValue, float.MinValue, float.MinValue); foreach (var v in Vertices) m = Vector3.Max(m, v); return m; } }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private const int Segments = 32;

        // ---- primitives ----------------------------------------------------

        // Solid of revolution about the local x axis. profile: (x, radius) pairs
        // from one end to the other; both ends are capped.
        internal static Part Lathe(Finish finish, IList<Vector2> profile, int segments = Segments)
        {
            if (profile == null || profile.Count < 2) throw new ArgumentException("Lathe needs a profile.");
            // James, 2 Dec 2026: lever pins, nuts and bosses were invisible from some angles. The
            // sides were wound inward and the caps outward, so Outward() flipped whichever lost on
            // area (flat washers and nuts lost their sides, long rods their end caps). Trace the
            // profile towards +x so the start cap faces -x and the end cap +x, and wind the sides
            // outward to match.
            if (profile[profile.Count - 1].x < profile[0].x) profile = profile.Reverse().ToList();
            var part = new Part(finish);
            int rows = profile.Count;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i <= segments; i++)
                {
                    double a = 2 * Math.PI * i / segments;
                    part.Add(new Vector3(profile[j].x, profile[j].y * (float)Math.Cos(a), profile[j].y * (float)Math.Sin(a)),
                        new Vector2((float)i / segments, (float)j / (rows - 1)));
                }
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < segments; i++)
                {
                    int a = j * (segments + 1) + i, b = a + 1, c = a + segments + 1, d = c + 1;
                    // A row on the axis (radius 0) collapses its quads to one real triangle.
                    bool here = profile[j].y > 0f, next = profile[j + 1].y > 0f;
                    if (here && next) part.Quad(a, b, d, c);
                    else if (next) part.Tri(a, d, c);
                    else if (here) part.Tri(a, b, d);
                }
            Cap(part, profile[0].x, profile[0].y, segments, false);
            Cap(part, profile[rows - 1].x, profile[rows - 1].y, segments, true);
            return part.Outward();
        }

        private static void Cap(Part part, float x, float r, int segments, bool positive)
        {
            if (r <= 0f) return;
            int centre = part.Add(new Vector3(x, 0f, 0f), new Vector2(.5f, .5f));
            int first = part.Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                double a = 2 * Math.PI * i / segments;
                part.Add(new Vector3(x, r * (float)Math.Cos(a), r * (float)Math.Sin(a)), new Vector2(.5f + .5f * (float)Math.Cos(a), .5f + .5f * (float)Math.Sin(a)));
            }
            for (int i = 0; i < segments; i++)
                if (positive) part.Tri(centre, first + i, first + i + 1); else part.Tri(centre, first + i + 1, first + i);
        }

        internal static Part Rod(Finish finish, float radius, float x0, float x1, int segments = 16) =>
            Lathe(finish, new[] { new Vector2(x0, radius), new Vector2(x1, radius) }, segments);

        internal static Part Box(Finish finish, Vector3 size, Vector3 centre = default)
        {
            var part = new Part(finish);
            var h = size * .5f;
            var c = new[] {
                new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(-h.x,h.y,-h.z),
                new Vector3(-h.x,-h.y,h.z),new Vector3(h.x,-h.y,h.z),new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z) };
            foreach (var f in new[] { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 3, 7, 6, 2 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 } })
            {
                int a = part.Add(centre + c[f[0]], new Vector2(0, 0)), b = part.Add(centre + c[f[1]], new Vector2(1, 0));
                int d = part.Add(centre + c[f[2]], new Vector2(1, 1)), e = part.Add(centre + c[f[3]], new Vector2(0, 1));
                part.Quad(a, b, d, e);
            }
            return part.Outward();
        }

        // Flat plate in the x-z plane, thickness along y, from a closed outline (convex).
        internal static Part Plate(Finish finish, IList<Vector2> outline, float halfThickness)
        {
            var part = new Part(finish);
            int n = outline.Count;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var p in outline) { minX = Math.Min(minX, p.x); maxX = Math.Max(maxX, p.x); minZ = Math.Min(minZ, p.y); maxZ = Math.Max(maxZ, p.y); }
            Vector2 UV(Vector2 p) => new Vector2((p.x - minX) / Math.Max(1e-6f, maxX - minX), (p.y - minZ) / Math.Max(1e-6f, maxZ - minZ));
            var cx = 0f; var cz = 0f; foreach (var p in outline) { cx += p.x / n; cz += p.y / n; }
            foreach (float y in new[] { halfThickness, -halfThickness })
            {
                int centre = part.Add(new Vector3(cx, y, cz), UV(new Vector2(cx, cz)));
                int first = part.Vertices.Count;
                foreach (var p in outline) part.Add(new Vector3(p.x, y, p.y), UV(p));
                for (int i = 0; i < n; i++)
                {
                    int a = first + i, b = first + (i + 1) % n;
                    if (y > 0) part.Tri(centre, b, a); else part.Tri(centre, a, b);
                }
            }
            for (int i = 0; i < n; i++)
            {
                var p = outline[i]; var q = outline[(i + 1) % n];
                int a = part.Add(new Vector3(p.x, halfThickness, p.y), new Vector2((float)i / n, 1));
                int b = part.Add(new Vector3(q.x, halfThickness, q.y), new Vector2((float)(i + 1) / n, 1));
                int c = part.Add(new Vector3(q.x, -halfThickness, q.y), new Vector2((float)(i + 1) / n, 0));
                int d = part.Add(new Vector3(p.x, -halfThickness, p.y), new Vector2((float)i / n, 0));
                part.Quad(a, b, c, d);
            }
            return part.Outward();
        }

        // Rotate about the x axis by angle (radians) in the y-z plane.
        internal static Func<Vector3, Vector3> AboutX(float angle, Vector3 offset = default)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            return p => new Vector3(p.x, p.y * c - p.z * s, p.y * s + p.z * c) + offset;
        }
        // Lathe axis x -> z (for parts along the cylinder axis), then offset.
        internal static Func<Vector3, Vector3> XToZ(Vector3 offset = default) => p => new Vector3(-p.z, p.y, p.x) + offset;
        // Lathe axis x -> y (vertical pins), then offset.
        internal static Func<Vector3, Vector3> XToY(Vector3 offset = default) => p => new Vector3(p.z, p.x, p.y) + offset;

        // Stadium (rounded slot) outline in the x-z plane from a to b with end radii.
        internal static List<Vector2> Stadium(Vector2 a, Vector2 b, float ra, float rb, int arc = 10)
        {
            var d = b - a; float len = d.magnitude; if (len < 1e-5f) throw new ArgumentException("Stadium needs two ends.");
            var u = d / len; var n = new Vector2(-u.y, u.x);
            float baseAngle = (float)Math.Atan2(n.y, n.x);
            var pts = new List<Vector2>();
            for (int i = 0; i <= arc; i++) { float t = baseAngle - (float)Math.PI * i / arc; pts.Add(b + new Vector2((float)Math.Cos(t), (float)Math.Sin(t)) * rb); }
            for (int i = 0; i <= arc; i++) { float t = baseAngle + (float)Math.PI - (float)Math.PI * i / arc; pts.Add(a + new Vector2((float)Math.Cos(t), (float)Math.Sin(t)) * ra); }
            return pts;
        }

        // Ring of bolt heads (hex approximated by 6-sided lathes) on a flange face, about the x axis.
        internal static Part BoltRing(Finish finish, float x, float pitchRadius, int count, float headRadius, float headLength)
        {
            var part = new Part(finish);
            var bolt = Lathe(finish, new[] { new Vector2(0f, headRadius), new Vector2(headLength, headRadius), new Vector2(headLength, headRadius * .55f), new Vector2(headLength * 1.6f, headRadius * .55f) }, 6);
            for (int i = 0; i < count; i++)
            {
                float a = 2f * (float)Math.PI * (i + .5f) / count;
                var at = new Vector3(x, pitchRadius * (float)Math.Cos(a), pitchRadius * (float)Math.Sin(a));
                part.Append(bolt, p => p + at);
            }
            return part;
        }

        // ---- inside cylinder (lathe about local x = cylinder axis, x0 rear .. x1 front) ----

        internal static Part InsideCylinderCasting(float length, float radius)
        {
            float half = length * .5f, flange = radius + .035f, band = radius + .008f;
            var profile = new List<Vector2> {
                new Vector2(-half, 0f), new Vector2(-half, flange), new Vector2(-half + .035f, flange), new Vector2(-half + .035f, radius),
                new Vector2(-half * .55f - .02f, radius), new Vector2(-half * .55f - .02f, band), new Vector2(-half * .55f + .02f, band), new Vector2(-half * .55f + .02f, radius),
                new Vector2(half * .55f - .02f, radius), new Vector2(half * .55f - .02f, band), new Vector2(half * .55f + .02f, band), new Vector2(half * .55f + .02f, radius),
                new Vector2(half - .035f, radius), new Vector2(half - .035f, flange), new Vector2(half, flange), new Vector2(half, 0f) };
            return Lathe(Finish.Casing, profile, 40);
        }

        // Domed cover with a central boss; front covers carry the valve-spindle gland boss.
        // Rear covers are shallow (DomeRear) so the crosshead's piston-rod boss stops clear of them.
        internal const float DomeFront = .110f, DomeRear = .045f;
        internal static Part Cover(float radius, bool front)
        {
            float r = radius + .035f, dir = front ? 1f : -1f, dome = front ? DomeFront : DomeRear;
            var profile = new List<Vector2> {
                new Vector2(0f, 0f), new Vector2(0f, r), new Vector2(dir * .030f, r), new Vector2(dir * dome * .41f, r * .82f),
                new Vector2(dir * dome * .55f, r * .45f), new Vector2(dir * dome * .55f, r * .22f), new Vector2(dir * dome, r * .20f), new Vector2(dir * dome, 0f) };
            if (!front) profile.Reverse();
            var part = Lathe(Finish.Casing, profile, 40);
            part.Append(BoltRing(Finish.Rod, dir * .030f, r - .022f, 12, .014f, dir * .012f));
            return part;
        }

        // Axial offset of a cover's outer surface at radial distance rho from its axis
        // (piecewise linear along the same profile), for seating a gland on it.
        internal static float CoverSurface(float radius, float rho, bool front)
        {
            float r = radius + .035f, dome = front ? DomeFront : DomeRear;
            var profile = new[] { new Vector2(.030f, r), new Vector2(dome * .41f, r * .82f), new Vector2(dome * .55f, r * .45f),
                new Vector2(dome * .55f, r * .22f), new Vector2(dome, r * .20f) };
            if (rho >= r) return 0f;
            if (rho <= profile[profile.Length - 1].y) return dome;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                var a = profile[i]; var b = profile[i + 1];
                if (rho <= a.y && rho >= b.y) return a.y == b.y ? b.x : a.x + (b.x - a.x) * (a.y - rho) / (a.y - b.y);
            }
            return .030f;
        }

        internal static Part DrainCock(float drop)
        {
            var part = Rod(Finish.Rod, .016f, 0f, drop, 10);
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(drop * .55f, .028f), new Vector2(drop * .8f, .028f) }, 8));
            part.Append(Box(Finish.Rod, new Vector3(.09f, .015f, .02f), new Vector3(drop * .68f, .045f, 0f)));
            // James, 2 Dec 2026: the jet turns forward and down (local +x down, +z forward).
            float jet = drop * .9f, a = (float)Math.Cos(Math.PI / 4), b = (float)Math.Sin(Math.PI / 4);
            var pipe = Lathe(Finish.Rod, new[] { new Vector2(0f, .013f), new Vector2(jet, .013f), new Vector2(jet, .019f), new Vector2(jet + .02f, .019f), new Vector2(jet + .02f, .009f) }, 10);
            part.Append(pipe, p => new Vector3(drop + p.x * a - p.z * b, p.y, p.x * b + p.z * a));
            return part;
        }

        // ---- motion -----------------------------------------------------------

        internal const float CrossheadBoss = .04f, GlandLength = .06f;
        internal static Part Crosshead(float halfLength, float halfHeight, float halfWidth)
        {
            var part = Box(Finish.Rod, new Vector3(2f * halfWidth * .7f, 2f * halfHeight * .6f, 2f * halfLength));
            foreach (float s in new[] { 1f, -1f })    // slipper shoes on the bars
                part.Append(Box(Finish.Rod, new Vector3(2f * halfWidth, halfHeight * .4f, 2f * halfLength * 1.1f), new Vector3(0f, s * halfHeight * .8f, 0f)));
            // gudgeon pin across, with its retaining nuts
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(-halfWidth * 1.05f, .03f), new Vector2(halfWidth * 1.05f, .03f) }, 12), p => p + new Vector3(0f, 0f, -halfLength * .35f));
            foreach (float s in new[] { 1f, -1f })
                part.Append(Lathe(Finish.Rod, new[] { new Vector2(0f, .022f), new Vector2(s * .018f, .022f) }, 6), p => p + new Vector3(s * halfWidth * 1.05f, 0f, -halfLength * .35f));
            // piston-rod boss at the front
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(0f, .05f), new Vector2(CrossheadBoss, .045f) }, 12), XToZ(new Vector3(0f, 0f, halfLength)));
            return part;
        }

        // Slide bar with bolting blocks at both ends, along local z.
        internal static Part SlideBar(float length, float halfWidth, float halfThickness)
        {
            var part = Box(Finish.Rod, new Vector3(2f * halfWidth, 2f * halfThickness, length));
            foreach (float s in new[] { -1f, 1f })
            {
                part.Append(Box(Finish.Rod, new Vector3(2f * halfWidth * 1.2f, 2f * halfThickness * 1.8f, .08f), new Vector3(0f, 0f, s * (length * .5f - .04f))));
                foreach (float bx in new[] { -1f, 1f })
                    part.Append(Lathe(Finish.Rod, new[] { new Vector2(0f, .011f), new Vector2(.012f, .011f) }, 6), XToY(new Vector3(bx * halfWidth * .6f, halfThickness * 1.8f, s * (length * .5f - .04f))));
            }
            return part;
        }

        internal static Part GuideYoke(float halfSpan, float halfHeight, float depth)
        {
            var part = Box(Finish.Rod, new Vector3(2f * halfSpan, 2f * halfHeight, depth));
            foreach (float s in new[] { -1f, 1f })   // frame feet
                part.Append(Box(Finish.Rod, new Vector3(.03f, 2f * halfHeight * 1.15f, depth * 1.6f), new Vector3(s * (halfSpan - .015f), 0f, 0f)));
            part.Append(Box(Finish.Rod, new Vector3(2f * halfSpan * .9f, .025f, depth * 1.4f), new Vector3(0f, halfHeight, 0f)));
            return part;
        }

        // Crank web: a balanced plate in the y-z plane (thickness along x), its
        // bossed end at the pin (+y = throw) and a counterweight sector opposite.
        internal static Part CrankWeb(float throwLength, float pinBoss, float axleBoss, float halfThickness)
        {
            var outline = new List<Vector2>();
            int arc = 16;
            for (int i = 0; i <= arc; i++) { double a = Math.PI * i / arc; outline.Add(new Vector2(pinBoss * (float)Math.Cos(a), throwLength + pinBoss * (float)Math.Sin(a))); }
            float cw = axleBoss * 1.9f;   // counterweight sector below the axle
            for (int i = 0; i <= arc; i++) { double a = Math.PI + Math.PI * i / arc; outline.Add(new Vector2(cw * (float)Math.Cos(a), cw * .75f * (float)Math.Sin(a))); }
            var plate = Plate(Finish.Rod, outline, halfThickness);
            var part = new Part(Finish.Rod);
            // Plate is drawn in x-z with thickness y; turn it to the y-z plane (thickness x).
            part.Append(plate, p => new Vector3(p.y, p.z, p.x));
            return part;
        }

        // ---- Gresley conjugated gear (levers in the x-z plane, thickness along y) ----

        // Forged lever between two end pins with a central boss (fulcrum or link pin).
        internal static Part Lever(Vector2 endA, Vector2 endB, Vector2 boss, float halfDepth, float endRadius, float bossRadius)
        {
            var part = Plate(Finish.Rod, Stadium(endA, endB, endRadius, endRadius), halfDepth * .55f);
            foreach (var (p, r) in new[] { (endA, endRadius), (endB, endRadius), (boss, bossRadius) })
                part.Append(Lathe(Finish.Rod, new[] { new Vector2(-halfDepth, r), new Vector2(halfDepth, r) }, 16), XToY(new Vector3(p.x, 0f, p.y)));
            return part;
        }

        // Pin through a joint with washer, nut and split pin (vertical, centred on y = 0).
        internal static Part JointPin(float radius, float halfSpan)
        {
            var part = Rod(Finish.Rod, radius, -halfSpan, halfSpan, 12);
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(halfSpan - .008f, radius * 1.8f), new Vector2(halfSpan, radius * 1.8f) }, 12));
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(halfSpan, radius * 1.35f), new Vector2(halfSpan + .016f, radius * 1.35f) }, 6));
            part.Append(Lathe(Finish.Rod, new[] { new Vector2(-halfSpan - .012f, radius * 1.6f), new Vector2(-halfSpan, radius * 1.6f) }, 12));
            part.Append(Box(Finish.Rod, new Vector3(.004f, radius * 2.6f, .004f), new Vector3(halfSpan + .022f, 0f, 0f)));
            var turned = new Part(Finish.Rod); turned.Append(part, p => new Vector3(p.z, p.x, p.y)); return turned;
        }

        // Fulcrum bracket on a frame stretcher: stretcher across the frames, a pedestal
        // up to the lever, and fork cheeks either side of it.
        // No pedestal (pedestal false) where the lever sits too low: the fork's lower cheek rests on the stretcher.
        internal static Part FulcrumBracket(float frameHalfSpan, float rise, float leverHalfDepth, float bossRadius,
            float stretcherHalfThickness = ThreeCylinderValveGear.StretcherHalfThickness, bool pedestal = true)
        {
            var part = Box(Finish.Rod, new Vector3(2f * frameHalfSpan, 2f * stretcherHalfThickness, .12f), new Vector3(0f, -rise, 0f));
            if (pedestal)
                part.Append(Box(Finish.Rod, new Vector3(.16f, rise - leverHalfDepth - .02f, .09f), new Vector3(0f, -(rise + leverHalfDepth + .02f) * .5f, 0f)));
            foreach (float s in new[] { -1f, 1f })
                part.Append(Box(Finish.Rod, new Vector3(bossRadius * 2.6f, .022f, bossRadius * 2.6f), new Vector3(0f, s * (leverHalfDepth + .013f), 0f)));
            foreach (float s in new[] { -1f, 1f })
                part.Append(Box(Finish.Rod, new Vector3(.03f, Math.Max(.06f, 2f * stretcherHalfThickness + .01f), .12f), new Vector3(s * (frameHalfSpan - .015f), -rise, 0f)));
            return part;
        }

        // Link between the levers (fore-aft): two bossed eyes and a web, length along z from 0.
        internal static Part LeverLink(float length, float halfDepth, float eyeRadius)
        {
            var part = Plate(Finish.Rod, Stadium(Vector2.zero, new Vector2(0f, length), eyeRadius, eyeRadius), halfDepth * .5f);
            foreach (float z in new[] { 0f, length })
                part.Append(Lathe(Finish.Rod, new[] { new Vector2(-halfDepth * .8f, eyeRadius), new Vector2(halfDepth * .8f, eyeRadius) }, 12), XToY(new Vector3(0f, 0f, z)));
            return part;
        }

        // Spindle extension along local z, ending at z = 0 in a forked crosshead for the lever slot.
        internal static Part SpindleExtension(float length, float radius)
        {
            var part = Rod(Finish.Rod, radius, 0f, length, 12);
            var turned = new Part(Finish.Rod); turned.Append(part, XToZ(new Vector3(0f, 0f, -length)));
            turned.Append(Box(Finish.Rod, new Vector3(radius * 3.2f, radius * 3.6f, .07f), new Vector3(0f, 0f, -.05f)));
            foreach (float s in new[] { -1f, 1f })
                turned.Append(Box(Finish.Rod, new Vector3(radius * 3.2f, .012f, .07f), new Vector3(0f, s * radius * 2.4f, .02f)));
            return turned;
        }

        // Universal joint at the equal lever's inside end (James, 2 Dec 2026: the inside spindle is
        // angled down to the centre of the inside cylinder's front cover). All sizes in spindle radii r.
        // Knuckle, along local z: fork cheeks over and under the lever end on its vertical pin (z = 0),
        // a block, and a tongue carrying the horizontal cross pin at z = -UJointHingeBack(r).
        // Yoke, about that cross pin (local z = 0, the spindle running back along -z): cheeks either
        // side of the tongue, a base and the spindle. Shapes stay clear of each other at any pitch.
        internal const float UJointHingeRadii = 13f / 3f, UJointYokeBaseRadii = 8f / 3f;
        internal static float UJointHingeBack(float r) => UJointHingeRadii * r;

        // drop: the cross pin hangs that far below the lever (a drop arm), onto the cylinder's axis line.
        internal static Part UJointKnuckle(float r, float drop = 0f)
        {
            float hinge = UJointHingeBack(r);
            var part = Box(Finish.Rod, new Vector3(3.2f * r, 3.6f * r, 2.33f * r), new Vector3(0f, 0f, -1.667f * r));
            foreach (float s in new[] { -1f, 1f })
                part.Append(Box(Finish.Rod, new Vector3(3.2f * r, .4f * r, 2.33f * r), new Vector3(0f, s * 2.4f * r, .667f * r)));
            float tongueFront = -2.833f * r, tongueBack = -hinge - .833f * r;
            part.Append(Box(Finish.Rod, new Vector3(1.6f * r, 2.4f * r + drop, tongueFront - tongueBack), new Vector3(0f, -drop * .5f, (tongueFront + tongueBack) * .5f)));
            // Cross pin through tongue and yoke cheeks, with heads outside the cheeks.
            var pin = Lathe(Finish.Rod, new[] { new Vector2(-1.67f * r, .75f * r), new Vector2(-1.47f * r, .75f * r), new Vector2(-1.47f * r, .4f * r),
                new Vector2(1.47f * r, .4f * r), new Vector2(1.47f * r, .75f * r), new Vector2(1.67f * r, .75f * r) }, 12);
            part.Append(pin, p => p + new Vector3(0f, -drop, -hinge));
            return part;
        }

        // Spindle from the joint's cross pin (local z = 0) back to z = -length.
        internal static Part UJointSpindle(float length, float r)
        {
            float baseFront = -1.667f * r, baseBack = -UJointYokeBaseRadii * r;
            var part = Box(Finish.Rod, new Vector3(2.67f * r, 2.2f * r, baseFront - baseBack), new Vector3(0f, 0f, (baseFront + baseBack) * .5f));
            foreach (float s in new[] { -1f, 1f })
                part.Append(Box(Finish.Rod, new Vector3(.4f * r, 2.2f * r, 2.5f * r), new Vector3(s * 1.13f * r, 0f, -.417f * r)));
            part.Append(Rod(Finish.Rod, r, 0f, length + baseBack, 12), XToZ(new Vector3(0f, 0f, -length)));
            return part;
        }

        // ---- inside cylinder bay (James, 2 Dec 2026) ---------------------------------------------
        // In the car frame (x across, y up, z forward), from the inside cylinder's placement:
        //   frame finish: two gussets behind the rear cover flange, from the boiler support side
        //     plates to the cylinder, standing on a bottom plate that runs forward from the cut
        //     frame box; a crossmember under the front of the barrel with two brackets up to it.
        //   rod finish: live steam and exhaust pipes from the barrel top up to the smokebox,
        //     relief valves at each end, a lubricator atomiser and its oil pipe from the side
        //     plate, and the drain cocks' operating rod running back along the frames.
        // rear/front: the casting's rear and front joints on the axis; axis: unit, forward.
        internal const float SmokeboxUnderside = 1.879f;   // lowest s282a_body surface over the bay (LOD0, z8.6..9.2)
        internal const float MinSteamPipeRise = .08f;
        internal struct BayInfo
        {
            internal float GussetInnerX, GussetTop, CrossmemberHalfSpan, CrossmemberTop, CrossmemberBottom, CrossmemberZ, CrossmemberHalfDepth,
                LivePipe, ExhaustPipe, RodLow;
        }

        internal static (Part Frame, Part Plumbing, BayInfo Info) Bay(Vector3 rear, Vector3 front, Vector3 axis, float radius, float scale, float frameHalfSpan, float yokeHalfSpan)
        {
            var frame = new Part(Finish.Frame); var plumbing = new Part(Finish.Rod); var info = new BayInfo();
            var up = new Vector3(0f, axis.z, -axis.y);
            float flange = radius + .035f, plateX = ThreeCylinderBodyCut.BoxHalfWidth - ThreeCylinderBodyCut.PlateThickness;
            float YAt(float z) => rear.y + (z - rear.z) * axis.y / axis.z;
            Part Mirror(Part part) { var m = new Part(part.Finish); m.Append(part, p => new Vector3(-p.x, p.y, p.z)); return m.Outward(); }
            // Gussets: plates in the x-y plane behind the rear cover's flange, inner edge on the flange.
            float gz = rear.z - .045f, gyc = YAt(gz), gx = Math.Max(yokeHalfSpan + .02f, radius * .8f);
            float topIn = gyc + (float)Math.Sqrt(Math.Max(0f, flange * flange - gx * gx)) - .01f;
            float topOut = Math.Min(topIn + .1f, ThreeCylinderBodyCut.PlateTop - .02f), floor = ThreeCylinderBodyCut.PlateBottom;
            var outline = new List<Vector2> { new Vector2(plateX + .005f, floor - .01f), new Vector2(plateX + .005f, topOut), new Vector2(gx, topIn), new Vector2(gx, floor - .01f) };
            var gusset = new Part(Finish.Frame);
            gusset.Append(Plate(Finish.Frame, outline, .015f), p => new Vector3(p.x, p.z, gz + p.y));
            gusset.Outward();
            frame.Append(gusset); frame.Append(Mirror(gusset));
            info.GussetInnerX = gx; info.GussetTop = topOut;
            // Bottom plate from inside the cut frame box (box bottom y.852) to the gussets.
            float plateRear = rear.z - (ThreeCylinderInsideLayout.GlandLength + ThreeCylinderInsideLayout.CoverThickness + .02f) * scale * axis.z, plateFront = gz + .015f;
            frame.Append(Box(Finish.Frame, new Vector3(2f * plateX, .025f, plateFront - plateRear), new Vector3(0f, .8375f, (plateFront + plateRear) * .5f)));
            // Front crossmember under the barrel, behind the front flange, and two brackets up to the barrel.
            float cz = front.z - .12f * scale, barrelBottom = YAt(cz) - radius, cTop = barrelBottom - .015f, cHeight = .10f * scale, cDepth = .14f * scale;
            // The native air pump reaches in to x.40 from z9.91 (as the side plates stop for it).
            float cHalf = cz + cDepth * .5f > ThreeCylinderBodyCut.AirPumpRearZ - .01f ? Math.Min(frameHalfSpan, .38f) : frameHalfSpan;
            frame.Append(Box(Finish.Frame, new Vector3(2f * cHalf, cHeight, cDepth), new Vector3(0f, cTop - cHeight * .5f, cz)));
            foreach (float side in new[] { -1f, 1f })
            {
                float bx = .12f * scale, under = YAt(cz) - (float)Math.Sqrt(radius * radius - bx * bx) + .01f;
                frame.Append(Box(Finish.Frame, new Vector3(.05f * scale, under - cTop + .01f, .10f * scale), new Vector3(side * bx, (under + cTop - .01f) * .5f, cz)));
            }
            info.CrossmemberTop = cTop; info.CrossmemberBottom = cTop - cHeight; info.CrossmemberZ = cz; info.CrossmemberHalfDepth = cDepth * .5f; info.CrossmemberHalfSpan = cHalf;
            // Steam pipes from the barrel top up to the smokebox (ends 3 cm inside it), flanged at both ends.
            float Top(float z, float x) => YAt(z) + (float)Math.Sqrt(Math.Max(0f, radius * radius - x * x)) - .01f;
            float SteamPipe(float r, float x0, float z0, float x1, float dz)
            {
                var a = new Vector3(x0, Top(z0, x0), z0); var b = new Vector3(x1, SmokeboxUnderside + .03f, z0 + dz);
                if (b.y - a.y >= MinSteamPipeRise) plumbing.Append(Pipe(a, b, r, true));   // else no room: left out
                return b.y - a.y;
            }
            info.LivePipe = SteamPipe(.04f * scale, -.10f * scale, front.z - .22f * scale, -.22f, .08f);
            info.ExhaustPipe = SteamPipe(.055f * scale, .10f * scale, rear.z + .22f * scale, .19f, -.05f);
            // Relief valves on the barrel top at each end.
            foreach (float z in new[] { front.z - .07f * scale, rear.z + .07f * scale })
            {
                var valve = Lathe(Finish.Rod, new[] { new Vector2(-.01f, .032f * scale), new Vector2(.02f, .032f * scale), new Vector2(.02f, .022f * scale),
                    new Vector2(.07f * scale, .022f * scale), new Vector2(.07f * scale, .03f * scale), new Vector2(.085f * scale, .03f * scale),
                    new Vector2(.085f * scale, .012f * scale), new Vector2(.1f * scale, .012f * scale) }, 12);
                plumbing.Append(valve, XToY(new Vector3(0f, Top(z, 0f), z)));
            }
            // Lubricator atomiser on the barrel top and its oil pipe from the left side plate.
            float mz = (front.z + rear.z) * .5f + .05f * scale, ax = -.05f * scale;
            plumbing.Append(Box(Finish.Rod, new Vector3(.06f, .035f, .045f), new Vector3(ax, Top(mz, ax) + .015f, mz)));
            plumbing.Append(Pipe(new Vector3(ax - .03f, Top(mz, ax) + .02f, mz), new Vector3(-plateX - .005f, ThreeCylinderBodyCut.PlateTop - .12f, mz - .15f), .008f, false));
            // Drain cock operating rod: from the front cock's lever back past the rear cock towards the cut frame box.
            Vector3 Lever(Vector3 joint, float along) => joint + axis * along - up * (radius + .10f * scale * .68f) + Vector3.right * .08f;
            var frontLever = Lever(front, -.09f * scale); var rearLever = Lever(rear, .09f * scale);
            var back = rearLever - axis * (.30f * scale);
            plumbing.Append(Pipe(back, frontLever, .009f, false));
            info.RodLow = Math.Min(back.y, frontLever.y) - .009f;
            return (frame.Outward(), plumbing, info);
        }

        // Straight pipe from a to b (car frame) of radius r, optionally flanged at both ends.
        internal static Part Pipe(Vector3 a, Vector3 b, float r, bool flanged)
        {
            var d = b - a; float length = d.magnitude;
            if (!(length > .05f)) throw new ArgumentException("Pipe needs two ends.");
            var u = d / length; var v = Math.Abs(u.y) < .9f ? Vector3.Cross(u, Vector3.up).normalized : Vector3.Cross(u, Vector3.right).normalized;
            var w = Vector3.Cross(u, v);
            var profile = flanged
                ? new[] { new Vector2(0f, r * 1.7f), new Vector2(.02f, r * 1.7f), new Vector2(.02f, r), new Vector2(length - .02f, r), new Vector2(length - .02f, r * 1.7f), new Vector2(length, r * 1.7f) }
                : new[] { new Vector2(0f, r), new Vector2(length, r) };
            var lathe = Lathe(Finish.Rod, profile, 12);
            var part = new Part(Finish.Rod);
            part.Append(lathe, p => a + u * p.x + v * p.y + w * p.z);
            return part.Outward();
        }

        // Stuffing-box gland on a chest or cover face, along local z from 0 forward.
        internal static Part Gland(float spindleRadius)
        {
            var g = Lathe(Finish.Rod, new[] { new Vector2(0f, spindleRadius * 3.4f), new Vector2(.012f, spindleRadius * 3.4f), new Vector2(.012f, spindleRadius * 2.2f),
                new Vector2(.045f, spindleRadius * 2.2f), new Vector2(.045f, spindleRadius * 2.8f), new Vector2(GlandLength, spindleRadius * 2.8f), new Vector2(GlandLength, spindleRadius * 1.3f) }, 16);
            var part = new Part(Finish.Rod); part.Append(g, XToZ());
            part.Append(BoltRingZ(spindleRadius * 2.9f, 3, .011f));
            return part;
        }

        private static Part BoltRingZ(float pitch, int count, float r)
        {
            var part = new Part(Finish.Rod);
            for (int i = 0; i < count; i++)
            {
                float a = 2f * (float)Math.PI * i / count;
                part.Append(Lathe(Finish.Rod, new[] { new Vector2(0f, r), new Vector2(.012f, r) }, 6), XToZ(new Vector3(pitch * (float)Math.Cos(a), pitch * (float)Math.Sin(a), .015f)));
            }
            return part;
        }
    }
}
#endif
