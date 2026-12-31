#if B99_ALL_STANDARD
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 31 Dec 2026: the 2-6-4T's ashpan is raised over its truck axle (TankBody.Adapt), but the
    // native inner firebox belongs to the loaded cab interior and still hung .48 m out of its bottom.
    // Raise its lower part by the same rule, as TurbineFirebox does. The coal bed (from y 1.087),
    // simulation, fire door and shovel target are all above it and stay native.
    internal sealed class TankFirebox : IDisposable
    {
        private const float StockFloorY = .15548f, PanTopY = .8f, PanScale = .24f;
        private readonly MeshFilter chamber;
        private readonly Mesh stockMesh, fittedMesh;

        private TankFirebox(MeshFilter chamber, Mesh fittedMesh)
        {
            this.chamber = chamber;
            stockMesh = chamber.sharedMesh;
            this.fittedMesh = fittedMesh;
            chamber.sharedMesh = fittedMesh;
        }

        // The raised ashpan: native floor y .15 becomes .64, everything from .80 up is native.
        internal static float PanY(float y) => y < PanTopY ? .64f + (y - .15f) * PanScale : y;

        internal static TankFirebox Fit(GameObject interior)
        {
            var chamber = interior.transform.Find("Indicators/I_FireboxCoal/Firebox")?.GetComponent<MeshFilter>();
            if (chamber?.sharedMesh == null || !chamber.sharedMesh.isReadable)
                throw new InvalidOperationException("The native S282 firebox chamber is unavailable.");
            var fitted = Object.Instantiate(chamber.sharedMesh);
            try
            {
                var toInterior = interior.transform.worldToLocalMatrix * chamber.transform.localToWorldMatrix;
                BodyLengthMesh.Transform(fitted, toInterior);
                if (Mathf.Abs(fitted.bounds.min.y - StockFloorY) > .003f)
                    throw new InvalidOperationException("The native S282 firebox floor datum has changed.");
                var vertices = fitted.vertices;
                for (int i = 0; i < vertices.Length; i++) vertices[i].y = PanY(vertices[i].y);
                fitted.vertices = vertices;
                BodyLengthMesh.Transform(fitted, toInterior.inverse);
                fitted.RecalculateNormals();
                if (fitted.uv.Length != 0) fitted.RecalculateTangents();
                fitted.RecalculateBounds();
                fitted.name = "S282 2-6-4T raised inner firebox";
                return new TankFirebox(chamber, fitted);
            }
            catch { Object.Destroy(fitted); throw; }
        }

        public void Dispose()
        {
            if (chamber != null && chamber.sharedMesh == fittedMesh) chamber.sharedMesh = stockMesh;
            Object.Destroy(fittedMesh);
        }
    }
}
#endif
