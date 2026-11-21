using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using RearrangedS282;

// Native crosshead guide meshes (LMS split export, build/body-contact-3.0.5): the rear plate is the only part of the
// guide that stands full frame height inside the first PlateDepthM; GuidePlate.WithoutPlate must remove it and keep the bars.
internal static class Program
{
    static int checks;
    static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception(why); }
    static float[] Floats(JsonElement e) => e.EnumerateArray().SelectMany(x => x.ValueKind == JsonValueKind.Array ? x.EnumerateArray().Select(c => c.GetSingle()) : new[] { x.GetSingle() }).ToArray();
    static int[] Ints(JsonElement e) => e.EnumerateArray().SelectMany(x => x.ValueKind == JsonValueKind.Array ? x.EnumerateArray().Select(c => c.GetInt32()) : new[] { x.GetInt32() }).ToArray();

    static void Main(string[] args)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
        foreach (string name in new[] { "s282a_crosshead_guide_l", "s282a_crosshead_guide_r" })
        {
            var part = doc.RootElement.EnumerateArray().Single(p => p.GetProperty("part").GetString() == name);
            var v = Floats(part.GetProperty("vertices")); var t = Ints(part.GetProperty("triangles"));
            int n = v.Length / 3;
            var z = Enumerable.Range(0, n).Select(i => v[3 * i + 2]).ToArray();
            var y = Enumerable.Range(0, n).Select(i => v[3 * i + 1]).ToArray();
            float min = z.Min(), limit = min + GuidePlate.PlateDepthM;
            // Every vertex is either in the plate slab or at least .5 m clear of it, so the depth is unambiguous.
            Check(z.All(q => q <= min + .22f || q >= min + .6f), name + ": plate slab is separated from the bars");
            // Triangles touching the slab, as kept by a given strip: the bars stay inside y .40..1.03; the plate spans .11..1.59.
            Func<int[], float[]> slabY = tris => Enumerable.Range(0, tris.Length / 3)
                .Where(k => Enumerable.Range(0, 3).Any(c => z[tris[3 * k + c]] <= limit))
                .SelectMany(k => Enumerable.Range(0, 3).Select(c => y[tris[3 * k + c]])).ToArray();
            var before = slabY(t);
            Check(before.Max() - before.Min() > 1.4f, name + ": the untouched guide has a full-height plate in its rear slab");
            var kept = GuidePlate.WithoutPlate(z, t);
            Check(kept.Length % 3 == 0 && kept.Length < t.Length && kept.Length >= 3 * 70, name + ": plate removed, bars kept (" + kept.Length / 3 + " of " + t.Length / 3 + " triangles)");
            var after = slabY(kept);
            Check(after.Length > 0 && after.Max() - after.Min() < .7f, name + ": no plate-height geometry is left at the rear end");
            Check(kept.All(i => i >= 0 && i < n) && !Enumerable.Range(0, kept.Length / 3).Any(k => Enumerable.Range(0, 3).All(c => z[kept[3 * k + c]] <= limit)), name + ": no kept triangle lies inside the slab");
            Check(GuidePlate.WithoutPlate(z, new int[0]).Length == 0, name + ": empty triangle list");
        }
        Console.WriteLine("{\"passed\":true,\"checks\":" + checks + "}");
    }
}
