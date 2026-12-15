#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 10 Dec 2026 (2-10-10-2, both ends): carrying wheels slewed the wrong way and ran off the
        // rail on curves. Every S282 axle rides one of the two native bogies, and Bogie.UpdateRotation turns
        // a bogie to the track tangent at its own traveller point. An axle d metres ahead of or behind that
        // point therefore keeps the pivot's heading and sits on the tangent line: outside the curve by about
        // d^2/2R and turned by d/R the wrong way for its own position. Rearranged layouts put carrying axles
        // several metres from the pivots, so it shows. Each frame, every carrying axle on a native bogie is
        // put back on the track at its own station: sideways onto the centreline and turned to the local
        // tangent. Visual only; drivers (coupled by rods) and the Turbine's framed trucks are left alone.
        private const float CarryingSteerMinOffsetM = .5f, CarryingSteerMaxLateralM = .4f, CarryingSteerMaxYawDeg = 20f;

        private void SteerCarryingAxles()
        {
            // Easy Rider steers its own pinned singles; the Turbine's framed three-axle trucks are not per axle.
            // Those layouts (and a derailed car) get their carrying axles straightened instead, so no turn left
            // over from an earlier layout stays on a reused axle.
            bool steer = inspectionLeadPin == null && !loco.derailed;
#if B99_TURBINE_TRIAL
            steer &= turbineFront == null;
#endif
            SteerCarryingAxles(frontBogie, steer);
            SteerCarryingAxles(rearBogie, steer);
        }

        private void SteerCarryingAxles(Transform bogieCar, bool steer)
        {
            if (bogieCar == null) return;
            var bogie = bogieCar.GetComponentInParent<Bogie>();
            if (bogie == null || bogie.track == null) steer = false;
            var truck = bogieCar == frontBogie ? frontTruck : rearTruck;
            truck?.Steer(bogieCar, steer ? bogie : null);
            var single = bogieCar == frontBogie ? leadCarrier : tailCarrier;
            single?.Steer(bogieCar, bogie, steer);
            var up = bogieCar.up;
            for (int i = 0; i < bogieCar.childCount; i++)
            {
                var axle = bogieCar.GetChild(i);
                if (single != null && axle == single.Axle) continue;
                if (truck != null && truck.Contains(axle)) continue;
                if (!axle.gameObject.activeSelf || !axle.name.StartsWith("[axle]", StringComparison.Ordinal) ||
                    axle.name.IndexOf("drive", StringComparison.Ordinal) >= 0) continue;
                var local = axle.localPosition;
                if (Mathf.Abs(local.z) < CarryingSteerMinOffsetM || Mathf.Abs(local.x) > CarryingSteerMaxLateralM) continue;
                // Neutral station: the axle on the bogie's centreline (native axles all sit at x 0).
                if (!steer)
                {
                    if (local.x != 0f) axle.localPosition = new Vector3(0f, local.y, local.z);
                    Turn(axle, 0f);
                    continue;
                }
                var neutral = bogieCar.TransformPoint(new Vector3(0f, local.y, local.z));
                var along = bogieCar.forward * .5f;
                if (float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral, up, out _, out _, out var rail)) ||
                    float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral + along, up, out _, out _, out var ahead)) ||
                    float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral - along, up, out _, out _, out var behind)))
                    continue;
                float lateral = Mathf.Clamp(bogieCar.InverseTransformVector(rail - neutral).x, -CarryingSteerMaxLateralM, CarryingSteerMaxLateralM);
                var tangent = Vector3.ProjectOnPlane(ahead - behind, up);
                if (tangent.sqrMagnitude < 1e-6f) continue;
                float yaw = Mathf.Clamp(Vector3.SignedAngle(bogieCar.forward, tangent, up), -CarryingSteerMaxYawDeg, CarryingSteerMaxYawDeg);
                axle.localPosition = new Vector3(lateral, local.y, local.z);
                Turn(axle, yaw);
            }
        }

        private SingleCarrier leadCarrier, tailCarrier;

        private void BindSingleCarriers()
        {
            if (!ArticulatedGeometryActive) return;
            if (frontTruck == null && firstFrontAxle.gameObject.activeSelf && !secondFrontAxle.gameObject.activeSelf)
                leadCarrier = new SingleCarrier(transform, MalletBody, articulatedFrontRoot, firstFrontAxle, firstFrontAxleSupport, firstFrontAxleSupportLOD);
            if (rearTruck == null && secondRearAxle.gameObject.activeSelf && !thirdRearAxle.gameObject.activeSelf)
                tailCarrier = new SingleCarrier(transform, MalletBody, articulatedRearRoot, secondRearAxle, secondRearAxleSupport);
        }

        // Keep the entire native bearing, web and circular shoe rigid. A separate
        // cross-slide in the same renderer carries the shoe under the engine.
        private sealed class CarrierMount
        {
            private readonly Transform part;
            private readonly Vector3 position;
            private readonly Quaternion rotation;
            private readonly MeshFilter filter;
            private readonly Mesh original, mesh;
            private readonly Vector3[] vertices, seat;
            private readonly int guideStart;

            internal CarrierMount(Transform part, Transform neutral, float axleHeight)
            {
                this.part = part;
                position = part.localPosition;
                rotation = part.localRotation;
                filter = part.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) return;
                original = filter.sharedMesh;
                try
                {
                    var source = MeshFinder.Instance.ReadableBodyMesh(original);
                    var points = source.vertices;
                    guideStart = points.Length;
                    var uv = source.uv;
                    var triangles = source.triangles;
                    int index = triangles.Length;
                    Array.Resize(ref triangles, index + 36);
                    Array.Resize(ref uv, guideStart + 24);
                    Array.Resize(ref points, guideStart + 24);
                    vertices = points;
                    var toEngine = neutral.worldToLocalMatrix * part.localToWorldMatrix;
                    var top = toEngine.MultiplyPoint3x4(Vector3.up * source.bounds.max.y);
                    float bottom = axleHeight + toEngine.MultiplyVector(Vector3.up * source.bounds.max.y).y - .012f;
                    top.y = Mathf.Max(top.y, bottom + .055f);
                    // Cover the measured +/- .40 m slide, with a bearing land
                    // either side. Separate face vertices keep the edges sharp.
                    var corners = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                        corners[i] = new Vector3(top.x + ((i & 1) == 0 ? -.62f : .62f),
                            (i & 2) == 0 ? bottom : top.y, top.z + ((i & 4) == 0 ? -.23f : .23f));
                    int[] faces = {0,2,3,1, 4,5,7,6, 0,4,6,2, 1,3,7,5, 0,1,5,4, 2,6,7,3};
                    seat = Array.ConvertAll(faces, i => corners[i]);
                    int texel = Array.FindIndex(points, p => p.y > .44f);
                    var toPart = toEngine.inverse;
                    for (int i = 0; i < seat.Length; i++)
                    {
                        vertices[guideStart + i] = toPart.MultiplyPoint3x4(seat[i]);
                        uv[guideStart + i] = uv[Math.Max(0, texel)];
                    }
                    for (int i = 0; i < 24; i += 4)
                        foreach (int corner in new[] {0,1,2,0,2,3}) triangles[index++] = guideStart + i + corner;
                    mesh = UnityEngine.Object.Instantiate(source);
                    mesh.MarkDynamic();
                    mesh.vertices = vertices;
                    mesh.uv = uv;
                    mesh.triangles = triangles;
                    filter.sharedMesh = mesh;
                }
                catch (Exception e)
                {
                    Main.Logger.Warning("Carrying support will follow axle without seat correction: " + e.Message);
                }
            }

            internal void Place(Transform engine, Vector3 centre, Quaternion heading)
            {
                part.SetPositionAndRotation(centre, heading * rotation);
                if (mesh == null) return;
                var toSocket = part.worldToLocalMatrix * engine.localToWorldMatrix;
                for (int i = 0; i < seat.Length; i++)
                    vertices[guideStart + i] = toSocket.MultiplyPoint3x4(seat[i]);
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
            }

            internal void Release()
            {
                if (part != null) { part.localPosition = position; part.localRotation = rotation; }
                if (mesh == null) return;
                if (filter != null && filter.sharedMesh == mesh) filter.sharedMesh = original;
                UnityEngine.Object.Destroy(mesh);
            }
        }

        private sealed class SingleCarrier
        {
            internal readonly Transform Axle;
            private readonly Transform body, neutral, engine;
            private readonly Vector3 rest;
            private readonly CarrierMount[] supports;

            internal SingleCarrier(Transform body, Transform neutral, Transform engine, Transform axle, params Transform[] parts)
            {
                this.body = body;
                this.neutral = neutral;
                this.engine = engine;
                Axle = axle;
                rest = new Vector3(0f, axle.localPosition.y, axle.localPosition.z);
                var pivot = axle.GetComponentInParent<Bogie>();
                float height = neutral.InverseTransformPoint(pivot != null
                    ? body.TransformPoint(pivot.startingLocalPosition + rest) : axle.position).y;
                supports = Array.ConvertAll(parts, t => new CarrierMount(t, neutral, height));
            }

            internal void Release()
            {
                if (Axle != null) { Axle.localPosition = rest; Turn(Axle, 0f); }
                foreach (var support in supports) support.Release();
            }

            internal void Steer(Transform parent, Bogie pivot, bool steer)
            {
                // Evaluate the slide at the engine's station, not along the
                // distant native bogie tangent. Retain native wheel height and spin.
                if (pivot == null || engine == null) return;
                var origin = engine.TransformPoint(neutral.InverseTransformPoint(body.TransformPoint(pivot.startingLocalPosition + rest)));
                var centre = origin;
                var forward = engine.forward;
                if (steer && Axle.gameObject.activeSelf && TrySlide(pivot, origin, out var point, out var tangent))
                {
                    centre = point;
                    forward = tangent;
                }
                var local = parent.InverseTransformPoint(centre);
                local.y = rest.y;
                Axle.localPosition = local;
                float yaw = Vector3.SignedAngle(parent.forward, Vector3.ProjectOnPlane(forward, parent.up), parent.up);
                Turn(Axle, yaw);
                var heading = parent.rotation * Quaternion.AngleAxis(yaw, Vector3.up);
                foreach (var support in supports) support.Place(engine, Axle.position, heading);
            }

            private bool TrySlide(Bogie bogie, Vector3 origin, out Vector3 point, out Vector3 tangent)
            {
                point = origin;
                tangent = engine.forward;
                var half = engine.forward * .5f;
                float slide = 0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    if (!Sample(point, out var rail) || !Sample(point + half, out var ahead) ||
                        !Sample(point - half, out var behind)) return false;
                    tangent = ahead - behind;
                    var dir = engine.InverseTransformDirection(tangent);
                    var delta = engine.InverseTransformDirection(rail - point);
                    if (!(dir.z > .5f) || Mathf.Abs(delta.z) > .5f ||
                        Mathf.Abs(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) > CarryingSteerMaxYawDeg) return false;
                    slide += delta.x - delta.z * dir.x / dir.z;
                    if (Mathf.Abs(slide) > 1.5f) return false;
                    point = origin + engine.right * slide;
                }
                return true;

                bool Sample(Vector3 at, out Vector3 rail) =>
                    EasyRiderBogiePlacement.Project(bogie, at, engine.up, out _, out _, out rail) < 2.25f;
            }
        }

        private CarryingTruck frontTruck, rearTruck;

        private void ReleaseCarryingTrucks()
        {
            leadCarrier?.Release();
            tailCarrier?.Release();
            leadCarrier = tailCarrier = null;
            frontTruck?.Place(0f);
            rearTruck?.Place(0f);
            frontTruck = rearTruck = null;
        }

        // A framed pair has one degree of freedom. Keep the [axle] transforms directly
        // under bogie_car for DV and apply the same rigid swing to all three siblings.
        private sealed class CarryingTruck
        {
            private readonly Transform frame, a, b;
            private readonly Vector3 pin, frameArm, armA, armB;
            private readonly Quaternion frameRest;
            internal Transform Frame => frame;

            internal CarryingTruck(Transform frame, Transform a, Transform b)
            {
                this.frame = frame;
                this.a = a;
                this.b = b;
                var first = a.localPosition;
                var second = b.localPosition;
                first.x = second.x = 0f; // clear any previous independent steering
                // For a circular rail tangent at the native pivot, the two swung
                // stations lie on the same circle when (a-p)(b-p) = p*p.
                // A centred truck already turns with its native pivot.
                float p = first.z * second.z > 0f ? first.z * second.z / (first.z + second.z) : 0f;
                pin = Vector3.forward * p;
                armA = first - pin;
                armB = second - pin;
                frameArm = frame.localPosition - pin;
                frameRest = frame.localRotation;
                Place(0f);
            }

            internal bool Contains(Transform axle) => axle == a || axle == b;

            internal void Steer(Transform parent, Bogie bogie)
            {
                float yaw = 0f;
                if (bogie != null && armA.z * armB.z > 0f &&
                    a.gameObject.activeSelf && b.gameObject.activeSelf)
                {
                    // Balance signed errors at the two axle centres on transitions.
                    // Reproject after rotating since the wheel stations also move in Z.
                    float lever = armA.z + armB.z;
                    for (int i = 0; i < 3; i++)
                    {
                        var turn = Quaternion.AngleAxis(yaw, Vector3.up);
                        if (!Error(parent, bogie, turn * armA, out float left) ||
                            !Error(parent, bogie, turn * armB, out float right))
                        {
                            yaw = 0f;
                            break;
                        }
                        float correction = (left + right) / lever * Mathf.Rad2Deg;
                        if (Mathf.Abs(correction) < .001f) break;
                        yaw = Mathf.Clamp(yaw + correction, -CarryingSteerMaxYawDeg, CarryingSteerMaxYawDeg);
                    }
                }
                Place(yaw);
            }

            private bool Error(Transform parent, Bogie bogie, Vector3 arm, out float error)
            {
                var point = parent.TransformPoint(pin + arm);
                float distanceSq = EasyRiderBogiePlacement.Project(bogie, point, parent.up, out _, out _, out var rail);
                var delta = parent.InverseTransformVector(rail - point);
                error = delta.x;
                return distanceSq < 2.25f && Mathf.Abs(delta.z) < .4f;
            }

            internal void Place(float yaw)
            {
                var turn = Quaternion.AngleAxis(yaw, Vector3.up);
                if (frame != null)
                {
                    frame.localPosition = pin + turn * frameArm;
                    frame.localRotation = turn * frameRest;
                }
                if (a != null) { a.localPosition = pin + turn * armA; Turn(a, yaw); }
                if (b != null) { b.localPosition = pin + turn * armB; Turn(b, yaw); }
            }
        }

        // The axle's spin is about its own x axis, so that axis carries only our yaw: read the current yaw
        // from it and turn by the difference about the bogie's up. Spin code multiplying on the right is unaffected.
        private static void Turn(Transform axle, float yaw)
        {
            var across = Vector3.ProjectOnPlane(axle.localRotation * Vector3.right, Vector3.up);
            float current = across.sqrMagnitude < 1e-6f ? 0f : Vector3.SignedAngle(Vector3.right, across, Vector3.up);
            if (Mathf.Abs(yaw - current) > .001f) axle.localRotation = Quaternion.AngleAxis(yaw - current, Vector3.up) * axle.localRotation;
        }
    }
}
#endif
