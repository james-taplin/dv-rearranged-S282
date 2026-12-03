using UnityEngine;

namespace RearrangedS282
{
    // James, 3 Dec 2026 (3.1.2): where the air tanks stand on top of the running board (the high-speed
    // 2-8-x, and the 2-2-2/4-2-2 singles that replace the boards) their native stand-offs, which hang the
    // tank under the board, pointed up into the air. Roll each tank a quarter turn about its own long axis
    // so the stand-offs point inward into the boiler. The number plates are separate anchors and keep
    // their place on the tank's outward face; they are not rolled.
    internal static class ReservoirRoll
    {
        // Native reservoir: car |X| .57..1.02 (.45 m across), bottom Y1.61, stand-offs up to Y2.20.
        internal const float NativeAxisX = .795f, NativeAxisY = 1.835f;

        // +90 deg about car forward on the right (+X) side and -90 deg on the left: up (+Y) turns
        // toward the car centre line on each side.
        internal static Quaternion Rotation(float side) => Quaternion.AngleAxis(side * 90f, Vector3.forward);

        // Car-frame point of a tank whose axis is at (±axisX, axisY); used for reshaped meshes and contacts.
        internal static Vector3 Point(Vector3 point, float axisX, float axisY)
        {
            float side = point.x < 0f ? -1f : 1f;
            var axis = new Vector3(side * axisX, axisY, point.z);
            return axis + Rotation(side) * (point - axis);
        }

        // Rolls a tank transform about its axis; car is the locomotive root.
        internal static void Apply(Transform car, Transform tank, float side, float axisX, float axisY)
        {
            if (car == null || tank == null) return;
            tank.RotateAround(car.TransformPoint(new Vector3(side * axisX, axisY, 0f)), car.forward, side * 90f);
        }
    }
}
