#if B99_TURBINE_TRIAL
using UnityEngine;

namespace RearrangedS282
{
    internal static class TurbineBodyFit
    {
        internal const float DriverSetback = 1f;
        // 7 Dec 2026 (James): the native S282 lead driver sits 1.6993 m from the main driver against 1.5533 m
        // for the other gaps (axle centres 3.196, 4.7495, 6.3026, 8.0019). The Turbine sets it back by the
        // difference so all four gaps are equal.
        internal const float LeadAxleBack = .146f;
        // Native islands that belong to the lead driver (axle 8.0019): spring seat, cheeks, springs, calipers.
        internal static bool IsLeadAxleIsland(Bounds b) => b.min.z > 7.2f && b.size.z < 2.5f;
        internal const float StackShoulderY = 3.450f;
        internal const float StackHeightScale = .10f;
        internal const float StackPlumeY = 3.668f;

        internal const float ReservoirCrossSection = .70f;
        private static readonly Vector3 ReservoirAxis = new Vector3(1f, 2.4155f, 0f);
        internal static readonly Vector3 LubricatorShift = new Vector3(-.340f, -.645f, -.650f);
        private static readonly Matrix4x4 RightReservoirFit =
            Matrix4x4.Translate(ReservoirAxis) * Matrix4x4.Rotate(Quaternion.AngleAxis(90f, Vector3.forward)) *
            Matrix4x4.Translate(-ReservoirAxis) *
            Matrix4x4.Translate(new Vector3(1f - .795f * ReservoirCrossSection,
                2.260f - 1.612f * ReservoirCrossSection, 0f)) *
            Matrix4x4.Scale(new Vector3(ReservoirCrossSection, ReservoirCrossSection, 1f));

        private static readonly Matrix4x4 ReservoirReflection = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
        private static readonly Matrix4x4 LeftReservoirFit = ReservoirReflection * RightReservoirFit * ReservoirReflection;

        internal static Matrix4x4 ReservoirFit(bool left) => left ? LeftReservoirFit : RightReservoirFit;

        internal static Vector3 ReservoirPlatePosition(Vector3 native) =>
            new Vector3(Mathf.Sign(native.x) * 1.149f, ReservoirAxis.y, native.z);

        // Paired gaps in the front running boards at the manifold riser.
        // The right-hand gap also clears the existing air line.
        internal static readonly Bounds[] BoardOpenings =
        {
            Opening(-1.26f, -.69f, 8.76f, 9.86f),
            Opening(.69f, 1.26f, 8.76f, 9.86f)
        };

        private static Bounds Opening(float left, float right, float rear, float front)
        {
            var box = new Bounds();
            // Both split decks and the native player/item boards lie in this band.
            box.SetMinMax(new Vector3(left, 2.170f, rear), new Vector3(right, 2.256f, front));
            return box;
        }

        internal static bool IsNativeFrameBox(Bounds b) =>
            b.min.x > -.525f && b.min.x < -.51f && b.max.x > .51f && b.max.x < .525f &&
            b.min.y > .84f && b.min.y < .86f && b.min.z > 1.80f && b.min.z < 1.84f && b.max.z > 10.49f;

        internal static bool ReachesBoardOpening(Bounds bounds)
        {
            foreach (var opening in BoardOpenings)
                if (bounds.Intersects(opening)) return true;
            return false;
        }

        internal static bool IsReservoir(Bounds b)
        {
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            return b.min.x * b.max.x > 0f && inner > .55f && inner < .62f && outer > .97f && outer < 1.03f &&
                b.min.y > 1.59f && b.min.y < 1.66f && b.max.y > 2.02f && b.max.y < 2.22f &&
                b.min.z > 6.90f && b.min.z < 6.98f && b.max.z > 8.90f && b.max.z < 8.97f;
        }

        internal static bool IsCoarseStack(Bounds b) =>
            b.min.x > -.48f && b.min.x < -.46f && b.max.x > .46f && b.max.x < .48f &&
            b.min.y > 3.28f && b.min.y < 3.31f && b.max.y > 4.11f && b.max.y < 4.13f &&
            b.min.z > 9.30f && b.min.z < 9.34f && b.max.z > 10.25f && b.max.z < 10.28f;

        // The tubes and lowest tie bar are separate from the pilot beam and ribs.
        internal static bool IsSlattedPilot(Bounds b) =>
            b.min.z > 11.32f && b.max.z < 12.04f && b.min.y < .15f && b.max.y < .85f;

        internal static bool IsSupersededRearRigging(Bounds b)
        {
            if (b.min.x * b.max.x <= 0f) return false;
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            bool longRod = inner > .408f && outer < .463f && b.min.y > .902f && b.max.y < .960f &&
                b.min.z > 1.99f && b.min.z < 2.04f && b.max.z > 7.92f && b.max.z < 7.97f;
            bool rearBar = inner > .085f && outer < .20f && b.min.y > .727f && b.max.y < .852f &&
                b.min.z > -2.28f && b.min.z < -2.24f && b.max.z > .84f && b.max.z < .89f;
            return longRod || rearBar;
        }

        // The split body retains the right-hand cylinder linkage cross-rod,
        // guides and tabs as separate islands in the original cylinder bay.
        internal static bool IsOrphanedFrontLinkage(Bounds b)
        {
            if (b.min.z <= 8.65f || b.max.z >= 8.86f) return false;
            bool tab = b.min.x > .563f && b.min.x < .566f && b.max.x > .585f && b.max.x < .589f &&
                b.min.y > .91f && b.min.y < .94f && b.max.y > 1.105f && b.max.y < 1.111f;
            bool rigging = b.min.x > .20f && b.max.x < .712f && b.min.y > 1.04f && b.max.y < 1.146f &&
                b.min.z > 8.685f && b.max.z < 8.812f;
            return tab || rigging;
        }

        internal static bool IsInboardDriverSuspension(Bounds b)
        {
            if (b.min.x * b.max.x <= 0f || b.min.z < 2.47f || b.max.z > 8.74f) return false;
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            // LOD0 has one linked inner web per side and separate lower seats.
            bool linkedWeb = inner > .167f && inner < .170f && outer > .449f && outer < .451f &&
                b.min.y > .508f && b.min.y < .512f && b.max.y > 1.926f && b.max.y < 1.930f && b.size.z > 6.23f;
            bool lowerSeat = inner > .353f && inner < .356f && outer > .378f && outer < .382f &&
                b.min.y > .532f && b.min.y < .536f && b.max.y > .600f && b.max.y < .604f;
            // LOD1 bakes the individual pedestal cheeks and springs into the body.
            bool cheek = inner > .300f && inner < .304f && outer > .351f && outer < .355f &&
                b.min.y > .508f && b.min.y < .512f && b.max.y > 1.631f && b.max.y < 1.636f;
            bool spring = inner > .374f && inner < .378f && outer > .612f && outer < .616f &&
                b.min.y > .624f && b.min.y < .628f && b.max.y > .969f && b.max.y < .974f;
            // The same baked LOD1 spring packs: the leaf and its two end hangers were left at the stock
            // axle stations while their cheeks and seats moved with the drivers.
            bool leaf = inner > .364f && inner < .368f && outer > .580f && outer < .584f &&
                b.min.y > 1.237f && b.min.y < 1.241f && b.max.y > 1.539f && b.max.y < 1.543f &&
                b.size.z > 1.41f && b.size.z < 1.425f;
            bool hanger = inner > .299f && inner < .303f && outer > .665f && outer < .669f &&
                b.min.y > 1.339f && b.min.y < 1.343f && b.max.y > 1.609f && b.max.y < 1.617f &&
                b.size.z > .119f && b.size.z < .122f;
            return linkedWeb || lowerSeat || cheek || spring || leaf || hanger;
        }

        internal static bool IsFrontStep(Bounds b)
        {
            if (b.min.x * b.max.x <= 0f) return false;
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            return inner > .83f && outer < 1.17f && b.min.z > 10.35f && b.max.z < 10.86f &&
                b.min.y > 1.02f && b.max.y < 2.20f;
        }

        internal static bool IsRetiredCompositeFitting(Bounds b)
        {
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            bool side = b.min.x * b.max.x > 0f;
            bool cylinder = side && inner > .73f && inner < .76f && outer > 1.41f && outer < 1.46f &&
                b.min.y > .25f && b.min.y < .40f && b.max.y > 1.68f && b.max.y < 1.71f &&
                b.min.z > 7.05f && b.min.z < 9f && b.max.z > 10.04f && b.max.z < 10.24f;
            bool dryPipe = side && inner > .63f && inner < .65f && outer > 1.09f && outer < 1.12f &&
                b.min.y > 1.53f && b.min.y < 1.58f && b.max.y > 2.42f &&
                b.max.y < 2.45f && b.min.z > 9.33f && b.max.z < 9.67f;
            bool guide = !side && b.min.x < -1.34f && b.max.x > 1.34f && b.min.y < .13f &&
                b.max.y > 1.57f && b.max.y < 1.60f && b.min.z > 7.09f && b.max.z < 7.23f;
            bool subframe = side && inner > .42f && outer < .55f && b.min.y > .51f && b.min.y < .55f &&
                b.max.y < 1.1f && b.min.z > .58f && b.min.z < .61f && b.max.z > 3.27f && b.max.z < 3.30f;
            bool oldCarrier = side && inner > .68f && outer < .82f && b.min.y < .02f &&
                b.max.y < 1.18f && (b.max.z < 1.27f || b.min.z > 10.17f);
            return cylinder || dryPipe || guide || subframe || oldCarrier;
        }

        internal static bool FollowsDriverBank(Bounds b)
        {
            if (b.min.x * b.max.x <= 0f || b.min.z < 2.40f || b.max.z > 8.94f) return false;
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            bool wheel = inner > .68f && outer < .82f && b.min.y < .02f && b.max.y < 1.46f;
            bool caliper = inner > .59f && outer < .79f && b.min.y > .09f && b.min.y < .12f &&
                b.max.y < .54f && b.size.z < .23f;
            bool suspension = inner > .35f && outer < .59f && b.min.y > 1.23f && b.min.y < 1.25f &&
                b.max.y < 1.56f && b.size.z > 1.4f && b.size.z < 1.44f;
            return wheel || caliper || suspension;
        }
    }
}
#endif
