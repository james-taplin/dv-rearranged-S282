#if B99_TURBINE_TRIAL
using UnityEngine;

namespace RearrangedS282
{
    internal static class TurbineBodyFit
    {
        internal const float DriverSetback = 1f;

        // Car-space apertures from build_long_body.pipe_openings. Round
        // outwards so the same coamings cover both the visible and contact cuts.
        internal static readonly Bounds[] BoardOpenings =
        {
            Opening(.6369f, .7431f, 4.3280f, 4.4440f),
            Opening(.8269f, .9331f, 4.3280f, 4.4440f),
            Opening(.6369f, .7431f, 4.6180f, 4.7377f),
            Opening(.8269f, .9331f, 4.6180f, 4.7377f),
            Opening(-.9467f, -.7489f, 4.3950f, 4.5850f)
        };

        private static Bounds Opening(float left, float right, float rear, float front)
        {
            var box = new Bounds();
            // Both split decks and the native player/item boards lie in this band.
            box.SetMinMax(new Vector3(left, 1.903f, rear), new Vector3(right, 2.256f, front));
            return box;
        }

        internal static bool IsNativeFrameBox(Bounds b) =>
            b.min.x > -.525f && b.min.x < -.51f && b.max.x > .51f && b.max.x < .525f &&
            b.min.y > .84f && b.min.y < .86f && b.min.z > 1.80f && b.min.z < 1.84f && b.max.z > 10.49f;

        internal static bool IsCompositeBoard(Bounds b)
        {
            if (b.min.x * b.max.x <= 0f) return false;
            float inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            bool deck = inner > .70f && outer < 1.19f && b.min.y > 2.17f && b.max.y < 2.25f &&
                b.max.z > 4.7f && b.min.z < 5f;
            bool innerAssembly = inner > .56f && inner < .59f && outer > .93f && outer < .96f &&
                b.min.y > 1.73f && b.min.y < 1.76f && b.max.y > 2.52f && b.max.y < 2.55f &&
                b.min.z > .79f && b.min.z < .83f && b.max.z > 7.36f && b.max.z < 7.40f;
            bool stays = inner > .61f && inner < .62f && outer > .80f && outer < .82f &&
                b.min.y > 1.80f && b.max.y < 2f && b.min.z > .82f && b.min.z < .85f && b.max.z > 6.94f && b.max.z < 6.98f;
            return deck || innerAssembly || stays;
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
