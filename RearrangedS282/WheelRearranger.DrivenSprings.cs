#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 24 Nov 2026: every driven axle shows one native leaf spring, centred on
    // its axle and sized to its wheel. Earlier layout code moves the springs case by
    // case (with the drive, by a pitch delta, or not at all), so this final pass reads
    // the finished layout instead:
    // - a spring already centred on a visible driver at that driver's scale is kept
    //   (articulated engines map theirs with the engine, so they keep their parent);
    // - any other spring is hidden;
    // - each driver still without one gets a hidden native spring re-placed from its
    //   stock pose, or else a copy of a kept spring on the same drive (so it follows
    //   that engine), or else a copy of a native one.
    // Placement maps the native spring about its stock axle centre onto the driver's
    // axle centre, scaled in height and length by driver radius / native radius; its
    // inboard offset is unchanged. Native springs are restored by preparedGeometry;
    // copies made here are destroyed before every restore.
    internal partial class WheelRearranger
    {
        private const string DrivenSpringPrefix = "[Rearranged driven spring] ";
        private static readonly Regex DriverWheelName = new Regex(@"^s282_wheels_driving_\d+$");
        private static readonly Regex SpringName = new Regex(@"s282a_suspension_(?<side>[lr])_(?<index>[1-4])$");
        internal const float SpringMatchToleranceM = .03f, SpringScaleTolerance = .015f;

        private sealed class NativeSpring
        {
            internal Transform Part, Parent;
            internal bool Coarse;
            internal string Side;
            internal int Index;
            internal Matrix4x4 CarFromPart;      // stock pose, car-local
            internal Vector3 AxleInPart;         // stock axle centre in the part's own frame
            internal Vector3 StockAxle;          // stock axle centre, car-local
            internal float StockLength;          // car-relative length scale of the stock part
        }

        private readonly List<NativeSpring> nativeSprings = new List<NativeSpring>();
        private readonly List<Transform> drivenSpringCopies = new List<Transform>();

        // Setup, from the stock pose (before any layout is applied).
        private void CacheDrivenSprings()
        {
            nativeSprings.Clear();
            foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
            {
                var container = transform.Find("LocoS282A_Body/" + lod);
                var split = container != null ? container.Cast<Transform>().FirstOrDefault(t =>
                    t.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) : null;
                if (split == null) continue;
                foreach (string side in new[] { "l", "r" })
                    for (int index = 1; index <= 4; index++)
                    {
                        var part = split.Find("s282a_suspension_" + side + "_" + index);
                        var drive = side == "l" ? driveL : driveR;
                        var wheel = drive != null ? drive.Find("s282_wheels_driving_" + index) : null;
                        if (part == null || wheel == null) continue;
                        var axle = transform.InverseTransformPoint(wheel.position);
                        nativeSprings.Add(new NativeSpring
                        {
                            Part = part, Parent = part.parent, Coarse = lod == "Static_LOD1", Side = side, Index = index,
                            CarFromPart = transform.worldToLocalMatrix * part.localToWorldMatrix,
                            AxleInPart = part.InverseTransformPoint(wheel.position),
                            StockAxle = axle,
                            StockLength = transform.InverseTransformVector(part.TransformVector(Vector3.forward)).magnitude
                        });
                    }
            }
        }

        private sealed class DriverAxle
        {
            internal Transform Wheel;
            internal string Side;
            internal Vector3 Axle;   // car-local axle centre
            internal float Scale;    // radius / native radius
        }

        private sealed class PlacedSpring
        {
            internal Transform Part;
            internal NativeSpring Native;
            internal Vector3 Axle;
            internal float Scale;
            internal DriverAxle Driver;
        }

        private List<DriverAxle> VisibleDriverAxles()
        {
            var found = new List<DriverAxle>();
            foreach (var t in GetComponentsInChildren<Transform>(false))
            {
                if (!DriverWheelName.IsMatch(t.name) && !t.name.StartsWith(PitchedWheelPrefix, StringComparison.Ordinal)) continue;
                if (InExplodedBody(t)) continue;
                var filter = t.GetComponent<MeshFilter>();
                var renderer = t.GetComponent<MeshRenderer>();
                if (filter == null || filter.sharedMesh == null || renderer == null || !renderer.enabled) continue;
                var right = transform.InverseTransformVector(t.TransformVector(Vector3.right));
                var axle = transform.InverseTransformPoint(t.position);
                string side = right.x < 0f ? "l" : "r";
                // The same axle seen twice (a source and its presentation) counts once.
                if (found.Any(d => d.Side == side && Mathf.Abs(d.Axle.z - axle.z) < .05f)) continue;
                found.Add(new DriverAxle { Wheel = t, Side = side, Axle = axle,
                    Scale = transform.InverseTransformVector(t.TransformVector(Vector3.up)).magnitude });
            }
            return found;
        }

        private NativeSpring NativeFor(Transform part, bool coarse)
        {
            var match = SpringName.Match(part.name);
            if (!match.Success) return null;
            string side = match.Groups["side"].Value; int index = int.Parse(match.Groups["index"].Value);
            return nativeSprings.FirstOrDefault(n => n.Coarse == coarse && n.Side == side && n.Index == index);
        }

        // The exploded body (after a boiler explosion) has its own copies; leave them alone.
        private static bool InExplodedBody(Transform t)
        {
            for (var p = t; p != null; p = p.parent) if (p.name.StartsWith("LocoS282AExploded", StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool UnderCoarse(Transform t)
        {
            for (var p = t; p != null; p = p.parent) if (p.name == "Static_LOD1") return true;
            return false;
        }

        // Car-local pose that puts the spring's axle centre on the driver's, scaled by ratio.
        private Matrix4x4 SpringPose(Matrix4x4 carFromPart, Vector3 fromAxle, DriverAxle to, float ratio)
            => Matrix4x4.Translate(new Vector3(fromAxle.x, to.Axle.y, to.Axle.z)) * Matrix4x4.Scale(new Vector3(1f, ratio, ratio))
                * Matrix4x4.Translate(-fromAxle) * carFromPart;

        private void PoseSpring(Transform part, Matrix4x4 carFromPart)
        {
            var local = part.parent.worldToLocalMatrix * transform.localToWorldMatrix * carFromPart;
            if (!PacificHudsonAffine.TryDecompose(local, part.localScale, out var position, out var rotation, out var scale))
                throw new InvalidOperationException("Driven spring " + part.name + " cannot be placed without shear.");
            part.localPosition = position; part.localRotation = rotation; part.localScale = scale;
        }

        private void ApplyDrivenSprings(int id)
        {
            SuspendDrivenSprings();
            if (nativeSprings.Count == 0) throw new InvalidOperationException("Native leaf springs were not prepared.");
            var drivers = VisibleDriverAxles();
            int kept = 0, placed = 0, copied = 0, hidden = 0;
            foreach (bool coarse in nativeSprings.Select(n => n.Coarse).Distinct().ToArray())
            {
                var springs = GetComponentsInChildren<Transform>(false)
                    .Where(t => UnderCoarse(t) == coarse && !InExplodedBody(t) && t.GetComponent<MeshRenderer>() != null)
                    .Select(t => (part: t, native: NativeFor(t, coarse))).Where(p => p.native != null)
                    .Select(p =>
                    {
                        var axle = transform.InverseTransformPoint(p.part.TransformPoint(p.native.AxleInPart));
                        float length = transform.InverseTransformVector(p.part.TransformVector(Vector3.forward)).magnitude;
                        return new PlacedSpring { Part = p.part, Native = p.native, Axle = axle, Scale = length / p.native.StockLength };
                    }).ToList();
                // Keep springs already on a driver (nearest first); everything else is hidden.
                foreach (var driver in drivers)
                {
                    var best = springs.Where(s => s.Driver == null && s.Native.Side == driver.Side &&
                            Mathf.Abs(s.Axle.z - driver.Axle.z) < SpringMatchToleranceM &&
                            Mathf.Abs(s.Axle.y - driver.Axle.y) < SpringMatchToleranceM &&
                            Mathf.Abs(s.Scale - driver.Scale) < SpringScaleTolerance)
                        .OrderBy(s => Mathf.Abs(s.Axle.z - driver.Axle.z)).FirstOrDefault();
                    if (best != null) { best.Driver = driver; kept++; }
                }
                foreach (var spring in springs.Where(s => s.Driver == null)) { spring.Part.gameObject.SetActive(false); hidden++; }
                var spare = nativeSprings.Where(n => n.Coarse == coarse && !n.Part.gameObject.activeSelf && n.Part.parent == n.Parent).ToList();
                foreach (var driver in drivers.Where(d => !springs.Any(s => s.Driver == d)).OrderByDescending(d => d.Axle.z))
                {
                    var sameDrive = springs.Where(s => s.Driver != null && s.Driver.Side == driver.Side && s.Driver.Wheel.parent == driver.Wheel.parent)
                        .OrderBy(s => Mathf.Abs(s.Driver.Axle.z - driver.Axle.z)).FirstOrDefault();
                    // A hidden native spring serves when it shares the kept springs' parent
                    // (always so on a rigid chassis); an articulated engine needs a copy.
                    var native = spare.Where(n => n.Side == driver.Side && (sameDrive == null || n.Parent == sameDrive.Part.parent))
                        .OrderBy(n => Mathf.Abs(n.StockAxle.z - driver.Axle.z)).FirstOrDefault();
                    if (native != null)
                    {
                        spare.Remove(native);
                        native.Part.gameObject.SetActive(true);
                        PoseSpring(native.Part, SpringPose(native.CarFromPart, native.StockAxle, driver, driver.Scale));
                        placed++;
                        continue;
                    }
                    var source = sameDrive != null ? sameDrive.Part : nativeSprings.First(n => n.Coarse == coarse && n.Side == driver.Side && n.Index == 2).Part;
                    var copy = Object.Instantiate(source.gameObject, source.parent).transform;
                    copy.name = DrivenSpringPrefix + (sameDrive != null ? sameDrive.Native : nativeSprings.First(n => n.Part == source)).Part.name;
                    drivenSpringCopies.Add(copy);
                    copy.gameObject.SetActive(true);
                    if (sameDrive != null)
                        PoseSpring(copy, SpringPose(transform.worldToLocalMatrix * source.localToWorldMatrix, sameDrive.Axle, driver, driver.Scale / sameDrive.Scale));
                    else
                    {
                        var stock = nativeSprings.First(x => x.Part == source);
                        PoseSpring(copy, SpringPose(stock.CarFromPart, stock.StockAxle, driver, driver.Scale));
                    }
                    copied++;
                }
            }
            Main.Logger.Log("Driven springs: " + WheelArrangement.WheelArrangementNames[id] + "; " + drivers.Count + " driven wheels, " +
                kept + " kept, " + placed + " re-placed, " + copied + " copied, " + hidden + " hidden.");
        }

        // Before every preparedGeometry/stock restore, which does not know the copies.
        private void SuspendDrivenSprings()
        {
            foreach (var copy in drivenSpringCopies.Where(t => t != null)) { copy.gameObject.SetActive(false); Object.Destroy(copy.gameObject); }
            drivenSpringCopies.Clear();
        }
    }
}
#endif
