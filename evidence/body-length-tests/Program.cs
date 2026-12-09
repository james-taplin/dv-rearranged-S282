using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RearrangedS282;
using UnityEngine;

internal static class Program
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static bool Near(float a, float b) => Math.Abs(a - b) < 2e-5f;
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); } catch (ArgumentException) { rejected = true; }
        Check(rejected, message);
    }

    // James, 20 Nov 2026: the boiler course seam and rivet row (car z
    // 6.239..6.284) must keep its native length at every fleet body length.
    private static int seamChecks;
    private static float MapAll(BodySectionMap[] maps, float z) { foreach (var map in maps) z = map.MapZ(z); return z; }
    private static void BoilerSeam()
    {
        const float seamRear = 6.239f, seamFront = 6.284f;
        Check(BoilerStretch.SeamRear < seamRear && BoilerStretch.SeamFront > seamFront, "Rigid band does not cover the measured seam");
        Check(BoilerStretch.RearCut < BoilerStretch.SeamRear && BoilerStretch.SeamFront < BoilerStretch.DomeRear, "Seam band outside the rear bay");
        var deltas = Enumerable.Range(0, 64).Where(WheelArrangement.IsSupportedId)
            .Select(id => { try { return (float?)BodyPhysicsProfile.Delta(id); } catch (ArgumentOutOfRangeException) { return null; } })
            .Where(d => d.HasValue).Select(d => d.Value).Concat(new[] { -2f, -1.6f, .001f, -.001f, 6.883f, 8f }).Distinct().ToArray();
        Check(deltas.Min() <= -2f && deltas.Max() >= 6.883f, "Fleet delta range not covered");
        foreach (float delta in deltas)
        {
            var maps = BoilerStretch.Maps(delta);
            // Seam keeps its native length and is only translated.
            float rear = MapAll(maps, seamRear), front = MapAll(maps, seamFront);
            Check(Math.Abs((front - rear) - (seamFront - seamRear)) < 1e-4f, "Boiler seam resized at delta " + delta);
            for (float z = BoilerStretch.SeamRear + .005f; z <= BoilerStretch.SeamFront - .005f; z += .01f)
                Check(Math.Abs((MapAll(maps, z + .001f) - MapAll(maps, z - .001f)) / .002f - 1f) < 1e-2f, "Seam band slope not 1 at delta " + delta);
            // Fixed rear datum, total length change, monotonic mapping.
            float rearDatum = (delta > 0f ? BoilerStretch.ExtensionSlices[0].Rear : BoilerStretch.RearCut) - .5f;
            float frontDatum = BoilerStretch.StretchFront(delta) + .5f;
            Check(Near(MapAll(maps, rearDatum), rearDatum), "Rear datum moved at delta " + delta);
            Check(Math.Abs(MapAll(maps, frontDatum) - (frontDatum + delta)) < 1e-4f, "Front did not follow delta " + delta);
            float previous = float.NegativeInfinity;
            for (float z = 2f; z < 10f; z += .02f) { float next = MapAll(maps, z); Check(next > previous, "Body folded at delta " + delta); previous = next; }
            if (delta > 0f) ExtensionSlices(maps, delta);
            // Lengthening keeps the sand-dome footprint rigid as before.
            if (delta > 0f)
                Check(Math.Abs((MapAll(maps, 7.9375f) - MapAll(maps, 6.4246f)) - (7.9375f - 6.4246f)) < 1e-4f, "Sand-dome footprint resized at delta " + delta);
            seamChecks++;
        }
        Check(extensionChecks > 0, "No lengthening delta exercised the extension strips");
        // Before 22 Nov 2026 lengthening used bays 5.65..6.20 and 7.96..8.55, which
        // crossed the handrail standoffs at 5.75..5.79 and 8.14..8.17.
        Check(5.65f < 5.75f && 6.20f > 5.79f && 7.96f < 8.14f && 8.55f > 8.17f, "Reproduction: old lengthening bays crossed both standoff pairs");
        // Before 20 Nov 2026 the rear bay ran 5.65..6.40 across the seam.
        float legacyRear = 5.65f + (6.239f - 5.65f) * (.75f + 3.63f) / .75f, legacyFront = 5.65f + (6.284f - 5.65f) * (.75f + 3.63f) / .75f;
        Check(legacyFront - legacyRear > .2f, "Reproduction: old rear bay stretched the 2-10-10-2 seam over 0.2 m");
    }

    // The stock side reference gives each strip a share of delta by width.
    // Fittings between and around them keep their native length.
    private static int extensionChecks;
    private static void ExtensionSlices(BodySectionMap[] maps, float delta)
    {
        var slices = new[] { (2.160f, 2.300f), (2.500f, 2.790f), (3.045f, 3.100f),
            (4.907f, 5.017f), (5.660f, 5.720f), (5.928f, 6.096f),
            (8.220f, 8.610f), (9.092f, 9.159f), (9.245f, 9.285f) };
        Check(maps.Length == slices.Length, "Lengthened bodies must use all nine strips");
        float width = slices.Sum(s => s.Item2 - s.Item1), scale = 1f + delta / width;
        float Slope(float z) => (MapAll(maps, z + .001f) - MapAll(maps, z - .001f)) / .002f;
        foreach (var (rear, front) in slices)
        {
            Check(Math.Abs((MapAll(maps, front) - MapAll(maps, rear)) - (front - rear) * scale) < 1e-3f, "Slice " + rear + " not proportional at delta " + delta);
            for (float z = rear + .005f; z < front - .004f; z += .01f)
                Check(Math.Abs(Slope(z) / scale - 1f) < 1e-2f, "Slice " + rear + " not uniform at delta " + delta);
        }
        // Both sides of the stock body normal map plus the native fitting meshes.
        var rigid = new[] { (8.80f, 8.96f), (9.18f, 9.23f), (9.01f, 9.08f),
            (4.37f, 4.60f), (4.85f, 4.88f), (5.04f, 5.08f), (5.23f, 5.55f), (5.57f, 5.63f),
            (5.75f, 5.79f), (5.86f, 5.89f), (6.11f, 6.14f), (6.20f, 6.32f), (6.42f, 7.94f), (8.14f, 8.17f),
            (1.74f, 2.13f), (2.33f, 2.47f), (2.83f, 3.03f), (3.14f, 4.36f) };
        foreach (var (rear, front) in rigid)
        {
            Check(Math.Abs((MapAll(maps, front) - MapAll(maps, rear)) - (front - rear)) < 1e-4f, "Fitting " + rear + " resized at delta " + delta);
            for (float z = rear + .002f; z < front - .001f; z += .005f)
                Check(Math.Abs(Slope(z) - 1f) < 1e-2f, "Fitting " + rear + " stretched at delta " + delta);
        }
        extensionChecks++;
    }

    // Wide-boiler fit for other mods' Car Changer add-ons. Bounds measured from the CruzLocoTweaks
    // 1.2.2 and S282ExtraLamps 1.0.0 bundles (UnityPy, 8 Dec 2026); deflectors are representative.
    private static void AddOnFitChecks()
    {
        AddOnFit.Fit F(float x0, float y0, float z0, float x1, float y1, float z1, bool wide = true, bool door = true) =>
            AddOnFit.Classify(x0, y0, z0, x1, y1, z1, wide, door);
        var funnel = F(-.47f, 3.16f, 9.32f, .47f, 3.90f, 10.26f);
        Check(funnel.Kind == AddOnFit.Kind.Lift && Near(funnel.Y, .075f) && Near(funnel.Scale, .945f / .87f), "S118 funnel lifts and widens with the barrel crown");
        var nuts = F(-.09f, 3.37f, 10.68f, .09f, 3.41f, 10.70f);
        Check(nuts.Kind == AddOnFit.Kind.Lift && Near(nuts.Y, .075f), "Extra Lamps door nuts lift with the crown");
        var door = F(-.87f, 1.73f, 10.57f, .87f, 3.47f, 11.25f);
        Check(door.Kind == AddOnFit.Kind.ScaleAboutAxis && Near(door.Scale, .945f / .87f), "Smokebox door widens with the Fat Fellow door");
        Check(F(-.87f, 1.73f, 10.57f, .87f, 3.47f, 11.25f, door: false).Kind == AddOnFit.Kind.None, "Turbine keeps a native-size door");
        var deflectors = F(-1.15f, 1.95f, 9.4f, 1.15f, 3.6f, 10.4f);
        Check(deflectors.Kind == AddOnFit.Kind.SpreadX && Near(deflectors.Scale, 1.225f / 1.15f), "Deflector pair spreads out by the growth");
        var side = F(.80f, 2.40f, 5f, 1.0f, 2.70f, 6f);
        Check(side.Kind == AddOnFit.Kind.Radial && side.X > .07f && Math.Abs(side.Y) < .01f, "One-sided barrel fitting moves radially out");
        Check(F(-1.03f, 1.03f, 11.09f, 1.03f, 1.49f, 11.39f).Kind == AddOnFit.Kind.None, "Low pilot lamps stay");
        Check(F(-1.17f, .09f, 9.81f, 1.17f, 1.15f, 11.67f).Kind == AddOnFit.Kind.None, "Pilot stays");
        Check(F(-.75f, .93f, 9.19f, .75f, 1.97f, 9.79f).Kind == AddOnFit.Kind.None, "Cylinder mounts stay");
        Check(F(-.47f, 3.16f, 9.32f, .47f, 3.90f, 10.26f, wide: false).Kind == AddOnFit.Kind.None, "Standard boiler moves nothing radially");
        Check(F(-1.59f, 1.25f, -1.11f, 1.59f, 3.79f, .95f).Kind == AddOnFit.Kind.None, "Cab behind the barrel join stays");
        Check(Near(AddOnFit.GrowthAt(.95f), 0f) && Near(AddOnFit.GrowthAt(2.68f), .075f) && Near(AddOnFit.GrowthAt(9f), .075f), "Growth taper matches the barrel");
        Check(AddOnFit.AxisY == 2.607f && AddOnFit.Growth == .075f && AddOnFit.RearJoinZ == .950f && AddOnFit.FullRadiusZ == 2.680f, "Constants match WideBoilerBarrel (2.607, .075, .950, 2.680)");

        // Car Changer add-on colliders (car-space bounds measured from the Loco Tweaks 1.2.2 bundle, 9 Dec 2026).
        // A collider takes its mesh unit's fit at its own centre: the Wagner foot box (x 1.107..1.167,
        // y 1.028..1.736) spreads with the deflector pair as far as the plate beside it.
        AddOnFit.PointOffset(deflectors, 1.137f, 1.382f, out float footX, out float footY);
        AddOnFit.PointOffset(deflectors, 1.137f, 2.681f, out float plateX, out _);
        Check(Near(footX, plateX) && footX > .07f && footY == 0f, "Deflector foot collider spreads with its plate");
        AddOnFit.PointOffset(deflectors, -1.137f, 2.681f, out float leftX, out _);
        Check(Near(leftX, -plateX), "Left deflector collider spreads the other way");
        AddOnFit.PointOffset(funnel, 0f, 3.49f, out float funnelX, out float funnelY);
        Check(Near(funnelX, 0f) && Near(funnelY, .075f), "Funnel collider lifts with its funnel");
        AddOnFit.PointOffset(door, 0f, AddOnFit.AxisY, out float doorX, out float doorY);
        Check(Near(doorX, 0f) && Near(doorY, 0f), "A point on the boiler axis stays when the door scales about it");
        AddOnFit.PointOffset(F(-1.17f, .09f, 9.81f, 1.17f, 1.15f, 11.67f), .9f, .6f, out float pilotX, out float pilotY);
        Check(pilotX == 0f && pilotY == 0f, "Pilot colliders keep x/y");
        // Fallback, no visible mesh unit: the short funnel's collider reaches below the crown band.
        var shortFunnel = AddOnFit.ClassifyCollider(-.29f, 3.079f, 9.51f, .29f, 3.904f, 10.086f, true, true);
        Check(shortFunnel.Kind == AddOnFit.Kind.Lift && Near(shortFunnel.Y, .075f), "Short funnel collider lifts on its own");
        Check(AddOnFit.ClassifyCollider(-.29f, 3.079f, 9.51f, .29f, 3.904f, 10.086f, false, false).Kind == AddOnFit.Kind.None, "Standard boiler: collider fallback moves nothing");
        var wagnerSide = AddOnFit.ClassifyCollider(.824f, 2.203f, 8.712f, 1.164f, 3.453f, 10.502f, true, true);
        AddOnFit.PointOffset(wagnerSide, .994f, 2.828f, out float sideX, out _);
        Check(wagnerSide.Kind == AddOnFit.Kind.Radial && Math.Abs(sideX - plateX) < .01f, "Fallback deflector side box moves out within 1 cm of the plate");
        Check(AddOnFit.ClassifyCollider(-1.17f, .417f, 9.746f, 1.17f, 1.657f, 11.726f, true, true).Kind == AddOnFit.Kind.None, "Pilot collision box stays");
    }
    private static int Main(string[] args)
    {
        AddOnFitChecks();
        var source = Tube();
        var original = Signature(source);
        var cases = new[] {
            (36, BodyLengthPreset.VeryShort, -1.6f, "2-2-2"),
            (0, BodyLengthPreset.Short, -.8f, "4-4-0"),
            (34, BodyLengthPreset.Short, -.8f, "2-6-0"),
            (10, BodyLengthPreset.Stock, 0f, "2-8-2 baseline"),
            (39, BodyLengthPreset.Extended, 1.4f, "4-14-4"),
            (46, BodyLengthPreset.Extended, 1.4f, "2-10-10-2")
        };
        foreach (var item in cases)
        {
            Check(BodyLengthPresets.TryGetInitialTest(item.Item1, out var preset) && preset == item.Item2,
                "Wrong requested preset: " + item.Item4);
            // Synthetic fixture dimensions ONLY. These are not authored S282 cuts
            // or length deltas, and must not be copied into production recipes.
            var map = new BodySectionMap(-1f, 1f, item.Item3);
            Check(Near(map.MapZ(-4f), -4f), "Rear datum moved");
            Check(Near(map.MapZ(4f), 4f + item.Item3), "Front datum did not follow delta");
            Check(Near(map.MapZ(-1f), -1f) && Near(map.MapZ(1f), 1f + item.Item3), "Boundary mapping");
            float previous = map.MapZ(-4f);
            for (int step = 1; step <= 160; step++)
            {
                float next = map.MapZ(-4f + step * .05f);
                Check(next > previous, "Section folded over");
                previous = next;
            }
            string signature;
            using (var result = BodySectionResizer.Create(source, map))
            {
                Check(result.Sections.Count == (item.Item3 == 0f ? 1 : 3), "Wrong section count");
                if (item.Item3 == 0f) Check(ReferenceEquals(result.Sections[0], source), "Stock must be exact original");
                var positions = result.Sections.SelectMany(m => m.vertices).ToArray();
                Check(Near(positions.Min(p => p.z), -4f) && Near(positions.Max(p => p.z), 4f + item.Item3), "Wrong total length");
                foreach (var mesh in result.Sections)
                {
                    Check(mesh.subMeshCount == 2, "Material slots changed");
                    Check(mesh.normals.Length == mesh.vertices.Length && mesh.tangents.Length == mesh.vertices.Length &&
                        mesh.colors.Length == mesh.vertices.Length, "Attributes missing");
                    for (int channel = 0; channel < 8; channel++)
                        Check(mesh.Uv(channel).Length == mesh.vertices.Length, "UV channel missing");
                    for (int section = 0; section < mesh.subMeshCount; section++)
                    {
                        var triangles = mesh.GetTriangles(section);
                        for (int i = 0; i < triangles.Length; i += 3)
                        {
                            var a = mesh.vertices[triangles[i]];
                            var b = mesh.vertices[triangles[i + 1]];
                            var c = mesh.vertices[triangles[i + 2]];
                            var normal = Vector3.Cross(b - a, c - a);
                            Check(normal.sqrMagnitude > 1e-12f, "Degenerate triangle");
                            Check(Vector3.Dot(normal, new Vector3(a.x + b.x + c.x, a.y + b.y + c.y, 0)) > 0,
                                "Triangle winding changed");
                        }
                    }
                    Check(mesh.tangents.All(t => t.w == -1f), "Tangent handedness changed");
                }
                if (item.Item3 != 0f)
                {
                    Check(Seam(result.Sections[0], -1f).SetEquals(Seam(result.Sections[1], -1f)), "Rear seam opened");
                    Check(Seam(result.Sections[1], 1f + item.Item3).SetEquals(Seam(result.Sections[2], 1f + item.Item3)), "Front seam opened");
                    Check(result.Sections[0].vertices.All(p => p.z <= -1f + 1e-5f), "Rear span distorted");
                    Check(result.Sections[2].vertices.All(p => p.z >= 1f + item.Item3 - 1e-5f), "Front span distorted");
                }
                signature = string.Join("|", result.Sections.Select(Signature));
            }
            using (var again = BodySectionResizer.Create(source, map))
                Check(signature == string.Join("|", again.Sections.Select(Signature)), "Repeated application accumulated deformation");
            Check(Signature(source) == original && !source.destroyed, "Original mesh changed or destroyed");
        }
        for (int id = -1; id <= 52; id++)
            Check(BodyLengthPresets.TryGetInitialTest(id, out _) == cases.Any(c => c.Item1 == id), "Test expanded beyond requested arrangements");
        Reject(() => new BodySectionMap(1f, -1f, 1f), "Reversed cuts accepted");
        Reject(() => new BodySectionMap(1f, 1f, 1f), "Zero span accepted");
        Reject(() => new BodySectionMap(-1f, 1f, -2f), "Collapsed section accepted");
        Reject(() => new BodySectionMap(-1f, 1f, -3f), "Inverted section accepted");
        Reject(() => new BodySectionMap(float.NaN, 1f, 0f), "NaN accepted");
        Reject(() => new BodySectionMap(-1f, 1f, float.PositiveInfinity), "Infinity accepted");
        Reject(() => new BodySectionMap(0f, float.MaxValue, float.MaxValue), "Overflow accepted");
        Reject(() => new BodySectionMap(-1f, 1f, 1f).MapZ(float.NaN), "Non-finite coordinate accepted");
        source.isReadable = false;
        using (var stock = BodySectionResizer.Create(source, new BodySectionMap(-1, 1, 0)))
            Check(ReferenceEquals(stock.Sections[0], source), "Stock tried to read native GPU-only mesh");
        bool unreadableRejected = false;
        try { BodySectionResizer.Create(source, new BodySectionMap(-1, 1, 1)); }
        catch (InvalidOperationException) { unreadableRejected = true; }
        Check(unreadableRejected, "Unreadable changed mesh accepted");
        source.isReadable = true;
        bool outsideRejected = false;
        try { BodySectionResizer.Create(source, new BodySectionMap(-10, -9, 1)); }
        catch (InvalidOperationException) { outsideRejected = true; }
        Check(outsideRejected, "Unspanned section accepted");
        NormalTransform();
        BoilerSeam();
        var disposable = BodySectionResizer.Create(source, new BodySectionMap(-1, 1, .5f));
        disposable.Dispose(); disposable.Dispose();
        Check(disposable.Sections.All(m => m.destroyed) && !source.destroyed, "Result ownership or idempotent disposal failed");
        var report = new {
            passed = true, checks, cases = cases.Select(c => c.Item4).ToArray(),
            evidence = "Actual production section helper and frame clipper with existing lightweight Unity mesh stand-ins; synthetic two-material tube, eight UV channels, seams, winding, exact stock, repetition, disposal and invalid-input checks.",
            limitations = "No native S282 cut positions or dimensions authored. No game/Unity runtime, final shading, fittings, LOD membership, physical resizing, collision, save/reload or multiplayer acceptance. Fixture deltas are not production recipes."
        };
        File.WriteAllText(args[0], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("PASS " + checks + " assertions; six requested cases (synthetic geometry only).");
        return 0;
    }

    private static void NormalTransform()
    {
        var source = Tube();
        var n = new Vector3(1f, 0f, 1f).normalized;
        source.normals = Enumerable.Repeat(n, source.vertices.Length).ToArray();
        var tangent = new Vector3(1f, 0f, -1f).normalized;
        source.tangents = Enumerable.Repeat(new Vector4(tangent.x, 0, tangent.z, -1), source.vertices.Length).ToArray();
        using var result = BodySectionResizer.Create(source, new BodySectionMap(-1, 1, 2));
        var normal = result.Sections[1].normals[0];
        var t = result.Sections[1].tangents[0];
        var expected = new Vector3(1, 0, .5f).normalized;
        Check(Near(normal.x, expected.x) && Near(normal.z, expected.z), "Normal inverse transpose missing");
        Check(Near(Vector3.Dot(normal, new Vector3(t.x, t.y, t.z)), 0f), "Mapped tangent not perpendicular");
    }

    private static HashSet<string> Seam(Mesh mesh, float z)
    {
        var values = new HashSet<string>();
        for (int i = 0; i < mesh.vertices.Length; i++)
        {
            var p = mesh.vertices[i];
            if (!Near(p.z, z)) continue;
            var uv = mesh.Uv(0)[i];
            values.Add($"{Math.Round(p.x, 4)},{Math.Round(p.y, 4)},{Math.Round(uv.x, 4)},{Math.Round(uv.y, 4)}");
        }
        Check(values.Count > 0, "Missing seam");
        return values;
    }

    private static string Signature(Mesh mesh) => JsonSerializer.Serialize(new {
        positions = mesh.vertices.Select(v => new[] { v.x, v.y, v.z }),
        normals = mesh.normals.Select(v => new[] { v.x, v.y, v.z }),
        tangents = mesh.tangents.Select(v => new[] { v.x, v.y, v.z, v.w }),
        colors = mesh.colors.Select(v => new[] { v.r, v.g, v.b, v.a }),
        uv = Enumerable.Range(0, 8).Select(c => mesh.Uv(c).Select(v => new[] { v.x, v.y, v.z, v.w })),
        triangles = Enumerable.Range(0, mesh.subMeshCount).Select(mesh.GetTriangles)
    });

    private static Mesh Tube()
    {
        const int sides = 12;
        var mesh = new Mesh { name = "synthetic tube", subMeshCount = 2 };
        var vertices = new List<Vector3>(); var normals = new List<Vector3>();
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < sides; i++)
            {
                float x = (float)Math.Cos(i * 2 * Math.PI / sides), y = (float)Math.Sin(i * 2 * Math.PI / sides);
                vertices.Add(new Vector3(x, y, ring == 0 ? -4 : 4)); normals.Add(new Vector3(x, y, 0));
            }
        mesh.SetVertices(vertices); mesh.SetNormals(normals);
        mesh.SetTangents(Enumerable.Repeat(new Vector4(0, 0, 1, -1), vertices.Count).ToList());
        mesh.SetColors(vertices.Select(p => new Color((p.x + 1) / 2, (p.y + 1) / 2, .5f)).ToList());
        for (int channel = 0; channel < 8; channel++)
            mesh.SetUVs(channel, vertices.Select(p => new Vector4(p.x + channel, p.z, p.y, channel)).ToList());
        for (int section = 0; section < 2; section++)
        {
            var triangles = new List<int>();
            for (int i = section; i < sides; i += 2)
            {
                int next = (i + 1) % sides;
                triangles.AddRange(new[] { i, next, sides + i, next, sides + next, sides + i });
            }
            mesh.SetTriangles(triangles, section);
        }
        return mesh;
    }
}
