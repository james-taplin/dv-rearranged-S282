#if B99_ALL_STANDARD
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed partial class BodyLengthPresentation
    {
        // Extra Lamps keeps the lower pair and the fixed crown/door lens on one
        // renderer. Keep that renderer so the game's lighting still drives all three.
        private readonly List<(Transform Part, Transform Frame, Vector3 Point, Quaternion Rotation)> pilotLamps =
            new List<(Transform, Transform, Vector3, Quaternion)>();
        private int[] lowerLens;
        private Vector3[] restGlass, posedGlass, restNormals, posedNormals;
        private Matrix4x4 glassToCar, carToGlass;
        private Vector3 lastLampPosition;
        private Quaternion lastLampRotation = Quaternion.identity;

        private static bool LowerHousing(Transform part) =>
            part.name == "s282_bottom_lights" || part.name == "s282_bottom_lights_LOD1";

        private void TrackLamp(TrainCar car, Transform part)
        {
            var frame = Frame(car, part);
            pilotLamps.Add((part, frame, frame.InverseTransformPoint(part.position),
                Quaternion.Inverse(frame.rotation) * part.rotation));
        }

        private void TrackLenses(Mesh mesh, Matrix4x4 toCar, List<int> indices)
        {
            lowerLens = indices.ToArray();
            glassToCar = toCar;
            carToGlass = toCar.inverse;
            restGlass = mesh.vertices;
            posedGlass = (Vector3[])restGlass.Clone();
            restNormals = mesh.normals;
            posedNormals = (Vector3[])restNormals.Clone();
        }

        // Same straight-car coordinates as the front ladders. Always pose from
        // the fitted rest points, including after applying a kit on a curve.
        internal void PosePilotLamps(Vector3 position, Quaternion rotation)
        {
            if (pilotLamps.Count == 0 || (position == lastLampPosition && rotation.Equals(lastLampRotation))) return;
            lastLampPosition = position;
            lastLampRotation = rotation;
            foreach (var lamp in pilotLamps)
            {
                if (lamp.Part == null || lamp.Frame == null) continue;
                lamp.Part.SetPositionAndRotation(lamp.Frame.TransformPoint(position + rotation * lamp.Point),
                    lamp.Frame.rotation * rotation * lamp.Rotation);
            }
            if (lowerLens == null || glassFilter == null || glassWarp == null || glassFilter.sharedMesh != glassWarp) return;
            var pose = carToGlass * Matrix4x4.TRS(position, rotation, Vector3.one) * glassToCar;
            bool normals = restNormals.Length == restGlass.Length;
            foreach (int i in lowerLens)
            {
                posedGlass[i] = pose.MultiplyPoint3x4(restGlass[i]);
                if (normals) posedNormals[i] = pose.MultiplyVector(restNormals[i]);
            }
            glassWarp.vertices = posedGlass;
            if (normals) glassWarp.normals = posedNormals;
            glassWarp.RecalculateBounds();
        }

        private void ResetPilotLamps()
        {
            PosePilotLamps(Vector3.zero, Quaternion.identity);
            pilotLamps.Clear();
            lowerLens = null;
            restGlass = posedGlass = restNormals = posedNormals = null;
        }
    }
}
#endif
