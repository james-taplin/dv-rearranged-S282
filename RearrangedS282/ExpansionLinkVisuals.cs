#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    // Nitro 1.1.0 supplies a single, identity-local mesh using the S282 body material.
    // Borrow it on the animated filters, retaining their paint, damage, LOD and visibility.
    internal sealed class ExpansionLinkVisuals : MonoBehaviour
    {
        internal const string Id = "ExpansionLinkDrivetrain";
        private const string Rail = "s282_mech_cutoff_rail";
        private readonly Dictionary<MeshFilter, Mesh> original = new Dictionary<MeshFilter, Mesh>();
        private Component owner;
        private Mesh replacement;
        private Transform tender;
        internal Transform Tender => tender;

        internal static void Bind(TrainCar car, Component change, GameObject body)
        {
            var template = body != null ? body.transform.Find("Drivetrain") : null;
            if (template != null) template.gameObject.SetActive(false);
            var visuals = car.GetComponent<ExpansionLinkVisuals>() ?? car.gameObject.AddComponent<ExpansionLinkVisuals>();
            visuals.Clear();
            visuals.owner = change;
            var source = template != null ? template.Find(Rail) : null;
            visuals.replacement = source != null ? source.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (visuals.replacement == null)
            {
                Main.Logger.Warning("Model Tweaks expansion link mesh unavailable. Keeping native links.");
                return;
            }
            visuals.Refresh();
        }

        internal static void SetTender(TrainCar car, Transform root)
        {
            if (car == null) return;
            var visuals = car.GetComponent<ExpansionLinkVisuals>();
            if (visuals == null && root != null) visuals = car.gameObject.AddComponent<ExpansionLinkVisuals>();
            if (visuals == null) return;
            if (visuals.tender != null)
                foreach (var filter in visuals.tender.GetComponentsInChildren<MeshFilter>(true))
                    if (visuals.original.TryGetValue(filter, out var mesh))
                    {
                        if (filter.sharedMesh == visuals.replacement) filter.sharedMesh = mesh;
                        visuals.original.Remove(filter);
                    }
            visuals.tender = root;
            car.GetComponent<S060WheelVisuals>()?.TenderChanged(root);
            if (root != null) visuals.Refresh();
        }

        private void Fit(Transform root)
        {
            if (root == null) return;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var part = filter.transform;
                if (part.name != Rail || part.parent == null || part.parent.Find("s282_wheels_driving_1") == null) continue;
                // Skip retired engines and dormant source rigs. A hidden rail stays hidden.
                var ancestor = part;
                while (ancestor != null && ancestor != root && ancestor.gameObject.activeSelf) ancestor = ancestor.parent;
                if (ancestor != root) continue;
                Swap(part);
                Swap(part.Find(Rail + "_LOD1"));
            }
        }

        private void Swap(Transform part)
        {
            if (part == null) return;
            var filter = part.GetComponent<MeshFilter>();
            // DriveRetarget leaves the source filter empty and animates a child proxy.
            if (filter != null && filter.sharedMesh == null)
            {
                var proxy = part.Find("[Rearranged retarget] " + part.name);
                filter = proxy != null ? proxy.GetComponent<MeshFilter>() : null;
            }
            if (filter == null || filter.sharedMesh == null || original.ContainsKey(filter)) return;
            original.Add(filter, filter.sharedMesh);
            filter.sharedMesh = replacement;
        }

        internal void Refresh()
        {
            Suspend();
            if (owner == null || replacement == null) return;
            try
            {
                Fit(transform.Find("LocoS282A_Body/MovingParts_LOD0"));
                Fit(tender);
            }
            catch (Exception error)
            {
                Suspend();
                Main.Logger.LogException("Could not fit Model Tweaks expansion links", error);
            }
        }

        internal void Suspend()
        {
            foreach (var pair in original)
                if (pair.Key != null && pair.Key.sharedMesh == replacement) pair.Key.sharedMesh = pair.Value;
            original.Clear();
        }

        internal void Clear(Component change = null)
        {
            if (change != null && change != owner) return;
            Suspend();
            owner = null;
            replacement = null;
        }

        private void OnDestroy() => Clear();
    }
}
#endif
