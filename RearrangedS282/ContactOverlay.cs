#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // A presentation edit layered over a body contact MeshCollider (James, 1 Dec 2026: the
    // three-cylinder front steps, running board and grab rails). BodyLengthPhysical binds,
    // restores and asserts the walkable/item contact meshes; it reads and writes them through
    // Read/Write, so it always sees its own base mesh while the collider shows the edited copy,
    // and a base it binds later is edited again. The shown copy keeps the base's name, so the
    // native role checks and DV's cloned contacts still recognise it.
    internal static class ContactOverlay
    {
        private sealed class Layer { internal Mesh Base, Shown; internal Func<Mesh, Mesh> Edit; }
        private static readonly Dictionary<MeshCollider, Layer> layers = new Dictionary<MeshCollider, Layer>();

        private static bool Active(MeshCollider collider, out Layer layer)
        {
            layer = null;
            if (collider == null || !layers.TryGetValue(collider, out layer)) return false;
            if (collider.sharedMesh == layer.Shown) return true;
            // Something else replaced the shown copy: it owns the collider now.
            Forget(collider, layer); layer = null; return false;
        }

        // The mesh BodyLengthPhysical bound (the base), whether or not an edit is shown.
        internal static Mesh Read(MeshCollider collider) =>
            Active(collider, out var layer) ? layer.Base : collider != null ? collider.sharedMesh : null;

        // Bind a new base; an active edit is rebuilt over it.
        internal static void Write(MeshCollider collider, Mesh mesh)
        {
            if (!Active(collider, out var layer)) { collider.sharedMesh = mesh; return; }
            var previous = layer.Shown;
            layer.Base = mesh;
            layer.Shown = Build(layer.Edit, mesh);
            collider.sharedMesh = layer.Shown ?? mesh;
            if (previous != null && previous != layer.Shown) Object.Destroy(previous);
            if (layer.Shown == null) layers.Remove(collider);
        }

        // edit returns a new readable mesh, or null for no change. Returns whether an edit is shown.
        internal static bool Set(MeshCollider collider, Func<Mesh, Mesh> edit, bool append = false)
        {
            if (collider == null) return false;
            // The pilot split follows the truckless step edit. Both are
            // retired on the same conversion and replayed on a new base.
            if (append && Active(collider, out var layer))
            {
                var first = layer.Edit;
                var next = edit;
                edit = source =>
                {
                    var intermediate = first(source);
                    try { return next(intermediate != null ? intermediate : source); }
                    finally { if (intermediate != null) Object.Destroy(intermediate); }
                };
            }
            Clear(collider);
            var source = collider.sharedMesh;
            var shown = Build(edit, source);
            if (shown == null) return false;
            layers[collider] = new Layer { Base = source, Shown = shown, Edit = edit };
            collider.sharedMesh = shown;
            return true;
        }

        internal static void Clear(MeshCollider collider)
        {
            if (collider == null || !layers.TryGetValue(collider, out var layer)) return;
            if (collider.sharedMesh == layer.Shown) collider.sharedMesh = layer.Base;
            Forget(collider, layer);
        }

        private static void Forget(MeshCollider collider, Layer layer)
        {
            layers.Remove(collider);
            if (layer.Shown != null) Object.Destroy(layer.Shown);
        }

        private static Mesh Build(Func<Mesh, Mesh> edit, Mesh source)
        {
            if (source == null) return null;
            try
            {
                var readable = source.isReadable ? source : MeshFinder.Instance.ReadableBodyMesh(source);
                var shown = edit(readable);
                if (shown != null) shown.name = source.name;
                return shown;
            }
            catch (Exception ex) { Main.Logger.LogException("Body contact edit skipped for " + source.name, ex); return null; }
        }
    }
}
#endif
