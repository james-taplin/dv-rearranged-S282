#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 19 Dec 2026: the native chamber and coal bed belong to the loaded cab interior and
    // stood outside the Singles' smaller casing. Refit both after the interior loads, as
    // TurbineFirebox does. The simulation, fire door and shovel target are untouched.
    internal sealed class StirlingInnerFirebox : IDisposable
    {
        // Native coal bed travel is .295 m; the raised, shallower grate leaves room for .10 m.
        private const float CoalLift = .274f, CoalEndLift = .079f;
        private static readonly Vector3 CoalScale = new Vector3(.72f, .35f, .82f);
        private readonly MeshFilter chamber;
        private readonly Mesh stockMesh, fittedMesh;
        private readonly IndicatorSlider coal;
        private readonly Transform bed;
        private readonly Vector3 stockStart, stockEnd, bedPosition, bedScale;

        private StirlingInnerFirebox(MeshFilter chamber, Mesh fittedMesh, IndicatorSlider coal, Transform bed)
        {
            this.chamber = chamber;
            stockMesh = chamber.sharedMesh;
            this.fittedMesh = fittedMesh;
            this.coal = coal;
            this.bed = bed;
            stockStart = coal.startPosition;
            stockEnd = coal.endPosition;
            bedPosition = bed.localPosition;
            bedScale = bed.localScale;
            chamber.sharedMesh = fittedMesh;
            // Scale the bed about the pivot. Its sibling fire particles keep their native size.
            bed.localPosition = Vector3.Scale(bedPosition, CoalScale);
            bed.localScale = Vector3.Scale(bedScale, CoalScale);
            SetCoalTravel(stockStart + Vector3.up * CoalLift, stockEnd + Vector3.up * CoalEndLift);
        }

        internal static StirlingInnerFirebox Fit(GameObject interior, float shift)
        {
            var fire = interior.transform.Find("Indicators/I_FireboxCoal");
            var chamber = fire?.Find("Firebox")?.GetComponent<MeshFilter>();
            var coal = fire?.Find("slider")?.GetComponent<IndicatorSlider>();
            var pivot = fire?.Find("firebox_coal_pivot");
            var bed = pivot?.Find("firebox_coal_01");
            if (chamber?.sharedMesh == null || !chamber.sharedMesh.isReadable || bed == null ||
                coal?.pointer == null || coal.pointer != pivot)
                throw new InvalidOperationException("The native S282 chamber or coal bed is unavailable.");
            var fitted = Object.Instantiate(chamber.sharedMesh);
            try
            {
                // Car space: the interior is native apart from its shift along the car.
                var toCar = Matrix4x4.Translate(Vector3.forward * shift) *
                    interior.transform.worldToLocalMatrix * chamber.transform.localToWorldMatrix;
                var fromCar = toCar.inverse;
                var vertices = fitted.vertices;
                float floor = float.MaxValue;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var point = toCar.MultiplyPoint3x4(vertices[i]);
                    floor = Mathf.Min(floor, point.y);
                    vertices[i] = fromCar.MultiplyPoint3x4(StirlingFirebox.FitChamberPoint(point));
                }
                if (Mathf.Abs(floor - .15548f) > .003f)
                    throw new InvalidOperationException("The native S282 firebox floor datum has changed.");
                fitted.vertices = vertices;
                fitted.RecalculateNormals();
                if (fitted.uv.Length != 0) fitted.RecalculateTangents();
                fitted.RecalculateBounds();
                fitted.name = "S282 Stirling inner firebox";
                return new StirlingInnerFirebox(chamber, fitted, coal, bed);
            }
            catch { Object.Destroy(fitted); throw; }
        }

        private void SetCoalTravel(Vector3 start, Vector3 end)
        {
            var pointer = coal.pointer;
            if (pointer != null)
            {
                float fraction = Mathf.InverseLerp(coal.startPosition.y, coal.endPosition.y, pointer.localPosition.y);
                pointer.localPosition = Vector3.Lerp(start, end, fraction);
            }
            coal.startPosition = start;
            coal.endPosition = end;
        }

        public void Dispose()
        {
            if (chamber != null && chamber.sharedMesh == fittedMesh) chamber.sharedMesh = stockMesh;
            if (bed != null) { bed.localPosition = bedPosition; bed.localScale = bedScale; }
            if (coal != null) SetCoalTravel(stockStart, stockEnd);
            Object.Destroy(fittedMesh);
        }
    }
}
#endif
