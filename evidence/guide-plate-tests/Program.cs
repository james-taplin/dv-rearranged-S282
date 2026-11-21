using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using RearrangedS282;

// Native crosshead guide meshes (LMS split export, build/body-contact-3.0.5): the rear plate is the only part of the
// guide that stands full frame height inside the first PlateDepthM; GuidePlate.WithoutPlate must remove it and keep the bars.
// Arguments: lms-lod0.json [lms-lod1.json]. LMS LOD1 parts keep the whole LOD1 body's vertex buffer, so every
// measurement here uses only the vertices the guide's triangles reference, as the production code must.
internal static class Program
{
    static int checks;
    static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception(why); }
    static float[] Floats(JsonElement e) => e.EnumerateArray().SelectMany(x => x.ValueKind == JsonValueKind.Array ? x.EnumerateArray().Select(c => c.GetSingle()) : new[] { x.GetSingle() }).ToArray();
    static int[] Ints(JsonElement e) => e.EnumerateArray().SelectMany(x => x.ValueKind == JsonValueKind.Array ? x.EnumerateArray().Select(c => c.GetInt32()) : new[] { x.GetInt32() }).ToArray();

    static void Main(string[] args)
    {
        if (args.Length == 0) throw new ArgumentException("Pass the LMS LOD0 export and optionally the LOD1 export.");
        for (int lod = 0; lod < args.Length; lod++)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(args[lod]));
            // The LOD1 guide draws 137 triangles; its bars are 44 of them. LOD0 bars are 76 of 622.
            int minimumKept = lod == 0 ? 70 : 40;
            foreach (string name in new[] { "s282a_crosshead_guide_l", "s282a_crosshead_guide_r" })
            {
                string label = "LOD" + lod + " " + name;
                var part = doc.RootElement.EnumerateArray().Single(p => p.GetProperty("part").GetString() == name);
                var v = Floats(part.GetProperty("vertices")); var t = Ints(part.GetProperty("triangles"));
                int n = v.Length / 3;
                var z = Enumerable.Range(0, n).Select(i => v[3 * i + 2]).ToArray();
                var y = Enumerable.Range(0, n).Select(i => v[3 * i + 1]).ToArray();
                var used = t.Distinct().ToArray();
                float min = used.Min(i => z[i]), limit = min + GuidePlate.PlateDepthM;
                Check(GuidePlate.RearmostDrawnZ(z, t) == min, label + ": rearmost drawn point ignores unreferenced buffer vertices");
                if (lod == 1) Check(z.Min() < min - 5f, label + ": the export really carries the whole LOD1 body buffer (otherwise this case tests nothing)");
                // Every drawn vertex is either in the plate slab or at least .5 m clear of it, so the depth is unambiguous.
                Check(used.All(i => z[i] <= min + .22f || z[i] >= min + .6f), label + ": plate slab is separated from the bars");
                // Triangles touching the slab, as kept by a given strip: the bars stay inside y .40..1.03; the plate spans .11..1.59.
                Func<int[], float[]> slabY = tris => Enumerable.Range(0, tris.Length / 3)
                    .Where(k => Enumerable.Range(0, 3).Any(c => z[tris[3 * k + c]] <= limit))
                    .SelectMany(k => Enumerable.Range(0, 3).Select(c => y[tris[3 * k + c]])).ToArray();
                var before = slabY(t);
                Check(before.Max() - before.Min() > 1.4f, label + ": the untouched guide has a full-height plate in its rear slab");
                var kept = GuidePlate.WithoutPlate(z, t);
                Check(kept.Length % 3 == 0 && kept.Length < t.Length && kept.Length >= 3 * minimumKept, label + ": plate removed, bars kept (" + kept.Length / 3 + " of " + t.Length / 3 + " triangles)");
                var after = slabY(kept);
                Check(after.Length > 0 && after.Max() - after.Min() < .7f, label + ": no plate-height geometry is left at the rear end");
                Check(kept.All(i => i >= 0 && i < n) && !Enumerable.Range(0, kept.Length / 3).Any(k => Enumerable.Range(0, 3).All(c => z[kept[3 * k + c]] <= limit)), label + ": no kept triangle lies inside the slab");
                // A split per submesh with the whole mesh's rearmost point gives the same result as one list.
                int half = (t.Length / 6) * 3;
                var first = t.Take(half).ToArray(); var second = t.Skip(half).ToArray();
                float rear = GuidePlate.RearmostDrawnZ(z, first, second);
                Check(GuidePlate.WithoutPlate(z, first, rear).Concat(GuidePlate.WithoutPlate(z, second, rear)).SequenceEqual(kept), label + ": submesh split keeps the same triangles");
                // An unreferenced vertex far behind the guide (as in an LMS shared buffer) changes nothing.
                var padded = z.Concat(new[] { min - 20f }).ToArray();
                Check(GuidePlate.WithoutPlate(padded, t).SequenceEqual(kept), label + ": unreferenced rear vertex is ignored");
                Check(GuidePlate.WithoutPlate(z, new int[0]).Length == 0, label + ": empty triangle list");
            }
        }
        Console.WriteLine("{\"passed\":true,\"checks\":" + checks + "}");
    }
}
