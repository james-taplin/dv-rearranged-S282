#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.CabControls;
using DV.HUD;
using DV.KeyboardInput;
using DV.Optimizers;
using DV.Simulation.Ports;
using DV.Simulation.Cars;
using DV.Simulation.Controllers;
using HarmonyLib;
using LocoSim.Implementations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // The S060's cab light in the 2-6-4T (James, 31 Dec 2026): its bulb, fitting, lamps, switch box and switch, on
    // the dynamo's own circuit like the headlights. Its control is not saved, so it is off whenever the engine loads.
    internal static class TankCabLight
    {
        // S060 car metres to this car's: the ceiling here is 3.735 above the rail, 116 mm lower than there. Between the
        // roof ribs, in the middle of the cab.
        private static readonly Vector3 Lamp = new Vector3(0f, -.116f, 1.653f);
        // S060 interior metres to this interior's: the box screwed to the firebox side, above and ahead of the lamp switch.
        private static readonly Vector3 Box = new Vector3(-1.964f, -.669f, 2.600f);

        internal static void Hang(Transform car, Transform donor, Transform donorCab, Func<Mesh, Mesh> made)
        {
            var near = TankVehicle.Need(car, "StuffThatCanBeDisabledWhenNotClose");
            var holder = new GameObject("264T cab light fitting").transform;
            holder.SetParent(near, false);
            var bulb = Object.Instantiate(TankVehicle.Need(donor, "LocoS060_Body/Static/s060_cab_light_bulb").gameObject, holder, false);
            bulb.name = "s060_cab_light_bulb";
            bulb.transform.localPosition += Lamp;
            var fitting = Piece("264T cab light socket", TankVehicle.Need<MeshRenderer>(donorCab, "Static/s060_cab"), donorCab, holder,
                new Bounds(new Vector3(.007f, 3.735f, -2.316f), new Vector3(.06f, .24f, .08f)), Lamp, made);

            var lights = Object.Instantiate(TankVehicle.Need(donor, "[cab lights]").gameObject, car, false);
            lights.name = "[cab lights] - 264T cab";
            lights.transform.localPosition += Lamp;
            lights.GetComponent<CabLightsController>().lightRenderers = new Renderer[] { bulb.GetComponent<MeshRenderer>() };
            var sim = car.GetComponent<SimController>();
            sim.otherSimControllers = TankVehicle.With(sim.otherSimControllers, lights.AddComponent<TankCabLightStarter>());

            var optimizer = near.GetComponent<PlayerDistanceMultipleGameObjectsOptimizer>();
            optimizer.gameObjectsToDisable = TankVehicle.With(optimizer.gameObjectsToDisable?.ToArray(), holder.gameObject).ToList();
            var explosion = car.GetComponent<ExplosionModelHandler>();
            explosion.gameObjectsToDisable = TankVehicle.With(explosion.gameObjectsToDisable, holder.gameObject, lights);
        }

        internal static void Switch(Transform cab, Transform donor, Func<Mesh, Mesh> made)
        {
            var side = TankVehicle.Need(cab, "Left");
            var toggle = Object.Instantiate(TankVehicle.Need(donor, "Right/CabLight").gameObject, side, false);
            toggle.name = "CabLight";
            toggle.transform.localPosition += Box;
            var label = Object.Instantiate(TankVehicle.Need(donor, "LocoS060_Interior_Labels/CabLight").gameObject, TankVehicle.Need(cab, "LocoS282A_Interior_Labels"), false);
            label.name = "CabLight";
            label.transform.localPosition += Box;
            Piece("264T cab light switch box", TankVehicle.Need<MeshRenderer>(donor, "Static/s060_cab"), donor, side,
                new Bounds(new Vector3(1.20f, 3.393f, -2.085f), new Vector3(.08f, .16f, .13f)), Box, made);

            var control = TankVehicle.Need(toggle.transform, "C_CabLight").gameObject;
            // The cab light key already works the S282's gear lights.
            foreach (var key in control.GetComponents<AKeyboardInput>()) Object.DestroyImmediate(key);
            var feeders = cab.GetComponent<InteractablePortFeedersController>();
            feeders.entries = TankVehicle.With(feeders.entries, control.GetComponents<InteractablePortFeeder>());
            cab.GetComponent<LocoControlsReader>().cabLight = control;
        }

        // The connected pieces of the S060's cab that lie wholly inside a box, as a part of their own.
        private static GameObject Piece(string name, MeshRenderer from, Transform root, Transform parent, Bounds box, Vector3 move, Func<Mesh, Mesh> made)
        {
            var mesh = from.GetComponent<MeshFilter>().sharedMesh;
            var place = root.worldToLocalMatrix * from.transform.localToWorldMatrix;
            var points = mesh.vertices.Select(p => place.MultiplyPoint3x4(p)).ToArray();
            var faces = mesh.triangles;
            var piece = TankWindow.Pieces(points, new[] { faces });
            var outside = new HashSet<int>();
            for (int i = 0; i < points.Length; i++) if (!box.Contains(points[i])) outside.Add(piece[i]);
            var map = new Dictionary<int, int>();
            var kept = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                if (outside.Contains(piece[faces[i]])) continue;
                for (int k = 0; k < 3; k++)
                {
                    if (!map.TryGetValue(faces[i + k], out int to)) map[faces[i + k]] = to = map.Count;
                    kept.Add(to);
                }
            }
            if (kept.Count == 0) throw new InvalidOperationException(name + ": the S060's part was not found.");
            var used = map.OrderBy(p => p.Value).Select(p => p.Key).ToArray();
            var part = made(new Mesh { name = name });
            part.vertices = used.Select(i => points[i]).ToArray();
            var normals = mesh.normals; var tangents = mesh.tangents; var uv = mesh.uv;
            part.normals = used.Select(i => place.MultiplyVector(normals[i]).normalized).ToArray();
            if (tangents.Length > 0) part.tangents = used.Select(i => tangents[i]).ToArray();
            part.uv = used.Select(i => uv[i]).ToArray();
            part.triangles = kept.ToArray();
            part.RecalculateBounds();

            var item = new GameObject(name) { layer = from.gameObject.layer };
            item.transform.SetParent(parent, false);
            item.transform.localPosition = parent.InverseTransformPoint(parent.root.TransformPoint(move));
            item.AddComponent<MeshFilter>().sharedMesh = part;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = from.sharedMaterial;
            return item;
        }
    }

    // SimController starts one cab light controller, and the S282's gear lights have it. This starts the other.
    internal sealed class TankCabLightStarter : ASimInitializedController
    {
        public override void Init(TrainCar car, SimulationFlow simFlow) => GetComponent<CabLightsController>().Init(car, simFlow);
    }
}
#endif
