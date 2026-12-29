#if B99_ALL_STANDARD
using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Cross-shaft pin from the reverse arm's face out through the slid reach rod's boss, with a
        // nut (see SlideReachRodClear). It rides on the rod's animated transform (origin = arm pin);
        // that frame carries the drive's y/z scale, so the radius is divided back out. Removed with
        // the rod's retarget in SuspendHiddenNativeLinkages.
        partial void AddReachRodPin(Transform drive, Transform rod, float outboard, float frontY)
        {
            var source = rod.GetComponent<MeshRenderer>();
            var owner = drive.GetComponent<DriveRetarget>();
            float scale = (transform.worldToLocalMatrix * rod.localToWorldMatrix).MultiplyVector(Vector3.up).magnitude;
            float r = .016f / scale;
            // One plain-steel texture sample from the native rod's own mesh.
            var native = owner != null ? owner.ReadableMeshOf(rod) : null;
            var uvs = native != null && native.isReadable ? native.uv : new Vector2[0];
            var uv = uvs.Length > 0 ? uvs.Aggregate(Vector2.zero, (a, b) => a + b) / uvs.Length : Vector2.zero;
            var parts = new[]
            {
                FranklinGearMesh.Cylinder(ReachPinName, Vector3.zero, r, r, -.012f, outboard + .02f),
                FranklinGearMesh.Cylinder(ReachPinName + " nut", Vector3.zero, r * 1.45f, r * 1.45f, outboard + .011f, outboard + .025f),
            };
            var mesh = new Mesh { name = ReachPinName };
            mesh.CombineMeshes(parts.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), true, true);
            foreach (var m in parts) Object.Destroy(m);
            mesh.uv = Enumerable.Repeat(uv, mesh.vertexCount).ToArray();
            mesh.RecalculateBounds();

            var go = new GameObject(ReachPinName);
            reachPinObjects.Add(go);
            go.layer = rod.gameObject.layer;
            go.transform.SetParent(rod, false);
            go.transform.position += drive.TransformVector(Vector3.forward * DriveRetarget.LinkShiftOf(drive));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            // Cull with the rod: the LODs list its retarget proxy (and the source renderer).
            var drawn = rod.GetComponentsInChildren<MeshRenderer>(true).Where(x => x != renderer &&
                x.name.StartsWith("[Rearranged retarget]", StringComparison.Ordinal) && x.transform.parent == rod)
                .Cast<Renderer>().Concat(new Renderer[] { source }).ToArray();
            JoinLodsOf(drawn, renderer);
            Main.Logger.Log($"Reach rod on {drive.name} slid {outboard * 100f:F0} cm outboard to clear the boiler (front pin y {frontY:F2} m).");
        }
    }
}
#endif
