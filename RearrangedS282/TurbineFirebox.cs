#if B99_TURBINE_TRIAL
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // The chamber and coal are separate native cab meshes, outside the
    // external ashpan edit. Refit those two presentation pieces after load.
    internal sealed class TurbineFirebox : IDisposable
    {
        private const float StockFloorY = .15548f;
        private const float FloorY = 1.205f;
        private const float GrateShoulderY = 1.42f;
        private const float LowerScale = (GrateShoulderY - FloorY) / (GrateShoulderY - StockFloorY);
        private readonly MeshFilter chamber;
        private readonly Mesh stockMesh, fittedMesh;
        private readonly IndicatorSlider coal;
        private readonly Vector3 stockStart, stockEnd;

        private TurbineFirebox(MeshFilter chamber, Mesh fittedMesh, IndicatorSlider coal)
        {
            this.chamber = chamber;
            stockMesh = chamber.sharedMesh;
            this.fittedMesh = fittedMesh;
            this.coal = coal;
            stockStart = coal.startPosition;
            stockEnd = coal.endPosition;
            chamber.sharedMesh = fittedMesh;
            // Keep the stock coal quantity animation and raise its lower end
            // with the grate. These are native bed minima at its two poses.
            SetCoalTravel(stockStart + Vector3.up * (FitY(1.0873f) - 1.0873f),
                stockEnd + Vector3.up * (FitY(1.38248f) - 1.38248f));
        }

        private static float FitY(float y) =>
            y >= GrateShoulderY ? y : GrateShoulderY + (y - GrateShoulderY) * LowerScale;

        internal static TurbineFirebox Fit(GameObject interior)
        {
            var fire = interior.transform.Find("Indicators/I_FireboxCoal");
            var chamber = fire?.Find("Firebox")?.GetComponent<MeshFilter>();
            var coal = fire?.Find("slider")?.GetComponent<IndicatorSlider>();
            if (chamber?.sharedMesh == null || !chamber.sharedMesh.isReadable || coal?.pointer == null ||
                coal.pointer != fire.Find("firebox_coal_pivot"))
                throw new InvalidOperationException("The native S282 chamber or coal pivot is unavailable.");
            var fitted = Object.Instantiate(chamber.sharedMesh);
            try
            {
                var toInterior = interior.transform.worldToLocalMatrix * chamber.transform.localToWorldMatrix;
                BodyLengthMesh.Transform(fitted, toInterior);
                if (Mathf.Abs(fitted.bounds.min.y - StockFloorY) > .003f)
                    throw new InvalidOperationException("The native S282 firebox floor datum has changed.");
                var vertices = fitted.vertices;
                var normals = fitted.normals;
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (vertices[i].y >= GrateShoulderY) continue;
                    vertices[i].y = FitY(vertices[i].y);
                    if (normals.Length != 0)
                    {
                        normals[i].y /= LowerScale;
                        normals[i].Normalize();
                    }
                }
                fitted.vertices = vertices;
                if (normals.Length != 0) fitted.normals = normals;
                BodyLengthMesh.Transform(fitted, toInterior.inverse);
                if (fitted.uv.Length != 0) fitted.RecalculateTangents();
                fitted.name = "S282 turbine raised inner firebox";
                return new TurbineFirebox(chamber, fitted, coal);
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
            if (coal != null) SetCoalTravel(stockStart, stockEnd);
            Object.Destroy(fittedMesh);
        }
    }
}
#endif
