#if B99_ALL_STANDARD
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private EngineRail engineRail, tenderRail;
        private bool railSteering;

        // Body-space stations never include last frame's steering. Engine indices
        // run from rear to front. Physical bogies and their travellers stay native.
        private sealed class EngineRail
        {
            private readonly List<(int engine, float z)> samples = new List<(int, float)>();
            private float first = float.PositiveInfinity, last = float.NegativeInfinity;
            private ArticulatedRailFit fit;

            internal void Add(int engine, float z)
            {
                samples.Add((engine, z));
                first = Mathf.Min(first, z);
                last = Mathf.Max(last, z);
            }

            internal void Prepare(params float[] pins)
            {
                // A single axle supplies position but cannot determine yaw.
                // Include the pin stations on single-driver triplexes.
                if (samples.Count == pins.Length + 1)
                    for (int i = 0; i < pins.Length; i++) Add(i, pins[i]);
                var stations = new float[pins.Length + 2];
                stations[0] = first;
                pins.CopyTo(stations, 1);
                stations[stations.Length - 1] = last;
                fit = new ArticulatedRailFit(stations);
            }

            internal bool TryFit(TrainCar car, Transform body)
            {
                if (car == null || car.derailed || car.FrontBogie == null || car.RearBogie == null) return false;
                var front = car.FrontBogie;
                var rear = car.RearBogie;
                float middle = (body.InverseTransformPoint(front.transform.position).z +
                                body.InverseTransformPoint(rear.transform.position).z) * .5f;
                bool frontPositive = front.startingLocalPosition.z > rear.startingLocalPosition.z;
                var up = body.up;
                fit.Clear();
                foreach (var sample in samples)
                {
                    var bogie = (sample.z > middle) == frontPositive ? front : rear;
                    var point = body.TransformPoint(new Vector3(0f, 0f, sample.z));
                    float distanceSq = EasyRiderBogiePlacement.Project(bogie, point, up, out _, out _, out var rail);
                    if (!(distanceSq < 2.25f)) return false;
                    var local = body.InverseTransformPoint(rail);
                    if (Mathf.Abs(local.z - sample.z) > .4f) return false;
                    fit.Sample(sample.engine, sample.z, local.x);
                }
                return fit.Solve();
            }

            internal Quaternion Rotation(int index) =>
                Quaternion.AngleAxis(Mathf.Asin(fit.Sine(index)) * Mathf.Rad2Deg, Vector3.up);

            internal void PlaceRear(Transform root)
            {
                var rotation = Rotation(0);
                var end = new Vector3(0f, 0f, first);
                root.localRotation = rotation;
                root.localPosition = end + Vector3.right * fit.Lateral(0) - rotation * end;
            }
        }

        private EngineRail MeasureEngineRail(bool middle)
        {
            var rail = new EngineRail();
            foreach (var anchor in articulatedPoweredAnchors)
            {
                var parent = anchor.generated.parent;
                int index = parent == articulatedRearRoot ? 0 : parent == articulatedMiddleRoot ? 1 : middle ? 2 : 1;
                rail.Add(index, anchor.generated.localPosition.z);
            }
            if (middle) rail.Prepare(-articulatedMiddleRoot.localPosition.z, -articulatedFrontRoot.localPosition.z);
            else rail.Prepare(-articulatedFrontRoot.localPosition.z);
            return rail;
        }

        private void SteerArticulatedEngines()
        {
            if (tenderRail != null && tenderEngineRoot != null)
            {
                if (tenderRail.TryFit(tenderEngineCar, tenderEngineRoot.parent)) tenderRail.PlaceRear(tenderEngineRoot);
                else StraightenEngine(tenderEngineRoot);
            }
            if (!ArticulatedGeometryActive) return;
            bool middle = ArticulatedMiddleRoot != null;
            if (engineRail == null) engineRail = MeasureEngineRail(middle);
            if (!engineRail.TryFit(loco, MalletBody))
            {
                RestoreEngineSteering();
                return;
            }
            if (!railSteering) SetRailSteering(true, middle);
            engineRail.PlaceRear(articulatedRearRoot);

            // Carry the exact hinge forward through the chain. Each engine keeps
            // its authored length, even when chord shortening moves the next pin.
            var rearPin = middle ? triplexMiddlePin : articulatedPin;
            var rest = -(middle ? articulatedMiddleRoot : articulatedFrontRoot).localPosition;
            rearPin.localPosition = articulatedRearRoot.localPosition + articulatedRearRoot.localRotation * rest;
            if (middle)
            {
                articulatedMiddleFrame.localPosition = rearPin.localPosition;
                articulatedMiddleFrame.localRotation = engineRail.Rotation(1);
            }
            // Triplex front pin is already a child of the middle engine.
            articulatedFrontFrame.localPosition = middle
                ? MalletBody.InverseTransformPoint(articulatedPin.position) : rearPin.localPosition;
            articulatedFrontFrame.localRotation = engineRail.Rotation(middle ? 2 : 1);
        }

        private void SetRailSteering(bool steer, bool middle)
        {
            railSteering = steer;
            articulatedPosition.constraintActive = articulatedAim.constraintActive = !steer;
            if (middle) triplexMiddlePosition.constraintActive = triplexMiddleAim.constraintActive = !steer;
        }

        private static void StraightenEngine(Transform root)
        {
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
        }

        private void RestoreEngineSteering()
        {
            if (!railSteering) return;
            bool middle = articulatedPin.parent == articulatedMiddleRoot;
            StraightenEngine(articulatedRearRoot);
            if (middle)
            {
                triplexMiddlePin.localPosition = articulatedMiddleFrame.localPosition = -articulatedMiddleRoot.localPosition;
                articulatedMiddleFrame.localRotation = Quaternion.identity;
            }
            articulatedPin.localPosition = articulatedFrontFrame.localPosition = -articulatedFrontRoot.localPosition;
            articulatedFrontFrame.localRotation = Quaternion.identity;
            SetRailSteering(false, middle);
        }
    }
}
#endif
