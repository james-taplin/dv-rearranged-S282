#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using DV.ModularAudioCar;
using UnityEngine;

namespace RearrangedS282
{
    // Move the existing native outlet holders as rigid objects. Native readers
    // retain their exact steam/water/crank ports, timing and particle shapes.
    internal sealed class StirlingOutlets : IDisposable
    {
        private readonly List<Action> restore = new List<Action>();
        private readonly HashSet<Transform> moved = new HashSet<Transform>();
        private bool disposed;
        private TrainCar car;
        internal int ParticleHolderCount { get; private set; }
        internal int AudioHolderCount { get; private set; }

        internal static StirlingOutlets Attach(TrainCar car)
        {
            if (car == null) throw new ArgumentNullException(nameof(car));
            var owner = new StirlingOutlets{car=car};
            car.OnCarAboutToBeDestroyed+=owner.Dispose;
            try
            {
                foreach (var side in new[] { (name: "L", sign: -1f), (name: "R", sign: 1f) })
                {
                    float x = side.sign * StirlingLayout.CrossheadPlaneX;
                    owner.Particle(car, "CylCockSteam/CylCockSteam F" + side.name,
                        new Vector3(x, StirlingLayout.CylinderCockY, StirlingLayout.CylinderCockFrontZ));
                    owner.Particle(car, "CylCockSteam/CylCockSteam R" + side.name,
                        new Vector3(x, StirlingLayout.CylinderCockY, StirlingLayout.CylinderCockRearZ));
                    owner.Particle(car, "CylCockWaterDrip/CylCockWaterDrip " + side.name,
                        new Vector3(x, StirlingLayout.CylinderCockY, StirlingLayout.CylinderZ));
                }
                owner.Particle(car, "CylinderCrack", new Vector3(StirlingLayout.CrossheadPlaneX + StirlingLayout.CylinderRadius,
                    StirlingLayout.DriverY, StirlingLayout.CylinderZ));
                // BodyLengthRecipe has already moved the native top outlets to
                // the short body. Apply only the same radial map as their donor
                // fittings; no new effects, ports or clock are introduced.
                foreach (string path in new[] { "SteamSmoke", "SteamSafetyRelease", "Whistle", "DynamoSteam" })
                {
                    var holder = car.transform.Find("LocoS282A_Particles/" + path);
                    if (holder == null || holder.GetComponentsInChildren<ParticleSystem>(true).Length == 0)
                        throw new InvalidOperationException("Measured native Stirling top outlet is missing: " + path);
                    var centre = car.transform.InverseTransformPoint(holder.TransformPoint(PacificHudsonAffine.EmitterCentreLocal(holder)));
                    owner.Particle(car, path, StirlingPresentation.NarrowPoint(centre));
                }

                // The native interior/audio object can be a separate scene root.
                // Move only live per-car sources, never an audio-prefab reference.
                var readers = car.GetComponentsInChildren<CylinderCockLayeredPortReader>(true).AsEnumerable();
                if (car.interior != null) readers = readers.Concat(car.interior.GetComponentsInChildren<CylinderCockLayeredPortReader>(true));
                foreach (var reader in readers.Distinct().Where(r => r != null && !ArticulatedEffects.IsOwnedPresentation(r.transform)))
                foreach (var audio in reader.cylCockAudio ?? Array.Empty<LayeredAudio>())
                {
                    if (audio == null || !LiveOwner(car, audio.transform)) continue;
                    var centre = car.transform.InverseTransformPoint(audio.transform.position);
                    // A shared centreline source is not a left/right outlet.
                    if (Mathf.Abs(centre.x) < .2f) continue;
                    owner.MoveCentre(car, audio.transform,
                        new Vector3(Mathf.Sign(centre.x) * StirlingLayout.CrossheadPlaneX, StirlingLayout.CylinderCockY, StirlingLayout.CylinderZ), false);
                    owner.AudioHolderCount++;
                }
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private static bool LiveOwner(TrainCar car, Transform part) => part.IsChildOf(car.transform) ||
            car.interior != null && part.IsChildOf(car.interior);

        private void Particle(TrainCar car, string path, Vector3 target)
        {
            var holder = car.transform.Find("LocoS282A_Particles/" + path);
            if (holder == null || holder.GetComponentsInChildren<ParticleSystem>(true).Length == 0)
                throw new InvalidOperationException("Measured native Stirling cylinder outlet is missing: " + path);
            MoveCentre(car, holder, target, true);
            ParticleHolderCount++;
        }

        private void MoveCentre(TrainCar car, Transform holder, Vector3 targetCar, bool particle)
        {
            if (!moved.Add(holder)) return;
            var local = holder.localPosition;
            restore.Add(() => { if (holder != null) holder.localPosition = local; });
            // The proven native mapping uses descendant emitter centres, not
            // container origins. Preserve rotations/scales and all child offsets.
            var centre = particle ? PacificHudsonAffine.EmitterCentreLocal(holder) : Vector3.zero;
            var worldCentre = holder.TransformPoint(centre);
            holder.position += car.transform.TransformPoint(targetCar) - worldCentre;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if(car!=null)car.OnCarAboutToBeDestroyed-=Dispose;
            car=null;
            for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
            restore.Clear(); moved.Clear();
        }
    }
}
#endif
