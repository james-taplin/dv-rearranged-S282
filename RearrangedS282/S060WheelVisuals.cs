#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Model Tweaks 1.1.0. Its four wheel templates include a separate paintable
    // hub/pin. Keep the pair together on the animated wheel, never on a physical axle.
    internal sealed class S060WheelVisuals : MonoBehaviour
    {
        internal const string Id = "S060WheelsetDrivetrain";
        private const string Prefix = "s282_wheels_driving_";
        private const string Pitched = "[Rearranged pitched wheel ";
        private readonly Transform[] sources = new Transform[4];
        private Component owner;
        private TrainCar car;
        private bool exploded;
        private readonly Presentation locoSet = new Presentation(), tenderSet = new Presentation();

        internal static void Bind(TrainCar car, Component change, GameObject body)
        {
            var template = body != null ? body.transform.Find("Drivetrain") : null;
            if (template != null) template.gameObject.SetActive(false);
            var set = car.GetComponent<S060WheelVisuals>() ?? car.gameObject.AddComponent<S060WheelVisuals>();
            set.Clear();
            if (template == null) return;
            for (int i = 0; i < 4; ++i)
            {
                var source = template.Find(Prefix + (i + 1));
                var paint = source != null ? source.Find(source.name + "_paintable") : null;
                if (!Usable(source) || !Usable(paint))
                {
                    Main.Logger.Warning("Incomplete S060 wheelset. Keeping native drivers.");
                    return;
                }
                set.sources[i] = source;
            }
            set.car = car;
            set.owner = change;
            set.Refresh();
        }

        private static bool Usable(Transform part) => part != null &&
            part.GetComponent<MeshFilter>()?.sharedMesh != null && part.GetComponent<MeshRenderer>() != null;

        // Driver numbers are slots. A 2-6-0 can have a flanged wheel in slot 2
        // and the seventh wheel can share slot 1's mesh. Special pin edits, giant
        // singles and other non-native meshes deliberately keep their own geometry.
        private static int Role(Transform wheel, Mesh mesh)
        {
            var name = mesh.name.Replace(" (Instance)", "");
            if (name == Prefix + "2") return 1;
            if (name == Prefix + "3") return 2;
            if (name == Prefix + "4") return 3;
            if (name != Prefix + "1") return -1;
            return wheel.name == Prefix + "4" || wheel.name.EndsWith(" " + Prefix + "4]", StringComparison.Ordinal) ? 3 : 0;
        }

        private sealed class Presentation
        {
            private readonly List<GameObject> copies = new List<GameObject>();
            private readonly List<Renderer> hidden = new List<Renderer>();

            private void Hide(Renderer renderer)
            {
                if (renderer == null || renderer.forceRenderingOff) return;
                hidden.Add(renderer);
                renderer.forceRenderingOff = true;
            }

            internal void Fit(Transform root, Transform[] sources)
            {
                Clear();
                if (root == null) return;
                try
                {
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var wheel = filter.transform;
                        if (filter.sharedMesh == null || wheel.parent == null ||
                            !(wheel.name.StartsWith(Pitched, StringComparison.Ordinal) ||
                              (wheel.name.StartsWith(Prefix, StringComparison.Ordinal) && wheel.name.Length == Prefix.Length + 1))) continue;
                        if (wheel.parent.Find(Prefix + "1") == null) continue;
                        var ancestor = wheel;
                        while (ancestor != null && ancestor != root && ancestor.gameObject.activeSelf) ancestor = ancestor.parent;
                        if (ancestor != root) continue;
                        var detail = wheel.GetComponent<MeshRenderer>();
                        if (detail == null || !detail.enabled || detail.forceRenderingOff) continue;
                        int role = Role(wheel, filter.sharedMesh);
                        if (role < 0) continue;
                        var copy = new GameObject("[Rearranged S060 wheel]");
                        copies.Add(copy);
                        copy.transform.SetParent(wheel, false);
                        // Car Changer has already processed the source material and paint.
                        // Clone only renderers, without behaviour, controls or wheel registrations.
                        DeltaTrailingTruckVisuals.CloneRenderHierarchy(sources[role], copy.transform);
                        Hide(detail);
                        // Duplicated fifth through seventh drivers can retain an earlier
                        // LOD child's name. Never hide unrelated rod or oiling children.
                        for (int i = 0; i < wheel.childCount; ++i)
                        {
                            var child = wheel.GetChild(i);
                            if (child.name == "coarse" || (child.name.StartsWith(Prefix, StringComparison.Ordinal) &&
                                child.name.EndsWith("_LOD1", StringComparison.Ordinal))) Hide(child.GetComponent<MeshRenderer>());
                        }
                    }
                }
                catch (Exception error)
                {
                    Clear();
                    Main.Logger.LogException("S060 presentation failed. Restored native drivers", error);
                }
            }

            internal void Clear()
            {
                foreach (var copy in copies)
                    if (copy != null)
                    {
                        copy.SetActive(false);
                        copy.transform.SetParent(null, true);
                        Object.Destroy(copy);
                    }
                copies.Clear();
                foreach (var renderer in hidden) if (renderer != null) renderer.forceRenderingOff = false;
                hidden.Clear();
            }
        }

        internal void TenderChanged(Transform root)
        {
            tenderSet.Clear();
            if (owner != null && !exploded && root != null) tenderSet.Fit(root, sources);
        }

        internal void Refresh()
        {
            Suspend();
            if (owner == null || car == null) return;
            exploded = car.isExploded;
            if (exploded) return;
            locoSet.Fit(transform.Find("LocoS282A_Body/MovingParts_LOD0"), sources);
            TenderChanged(GetComponent<ExpansionLinkVisuals>()?.Tender);
        }

        internal void Suspend()
        {
            locoSet.Clear();
            tenderSet.Clear();
        }

        internal void Clear(Component change = null)
        {
            if (change != null && owner != change) return;
            Suspend();
            owner = null;
            Array.Clear(sources, 0, sources.Length);
        }

        private void LateUpdate()
        {
            if (car == null) return;
            if (owner == null) { Clear(); car = null; }
            else if (exploded != car.isExploded) Refresh();
        }

        private void OnDestroy() => Clear();
    }
}
#endif
