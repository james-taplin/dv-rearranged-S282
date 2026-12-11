#if B99_ALL_STANDARD
using System;
using System.Linq;
using DV;
using DV.Logic.Job;
using DV.ThingTypes;
using DV.Utils;
using LocoSim.Resources;
using UnityEngine;

namespace RearrangedS282
{
    // A tender swap creates an ordinary native/CCL car. Its livery, track
    // position, coupling and remaining supplies then use the normal game save.
    internal sealed class TenderReplacement
    {
        private const float RailEndMargin = .25f;
        private const float RailFitTolerance = .05f;
        private readonly TrainCar loco, oldTender, prefab;
        private readonly Vector3 frontPivot, rearPivot;
        private readonly Bounds bounds;
        private readonly CarSpawner spawner;
        private readonly ChainCouplerInteraction.State locoChain, tenderChain;
        private readonly bool locoCock, tenderCock, tenderMadeJoint;
        private TrainCar newTender;
        private bool oldDisconnected;

        private TenderReplacement(TrainCar loco, TrainCar oldTender, TrainCar prefab, CarSpawner spawner,
                                  Vector3[] pivots, Bounds bounds)
        {
            this.loco = loco;
            this.oldTender = oldTender;
            this.prefab = prefab;
            this.spawner = spawner;
            rearPivot = pivots[0];
            frontPivot = pivots[1];
            this.bounds = bounds;
            locoCock = loco.rearCoupler.IsCockOpen;
            tenderCock = oldTender.frontCoupler.IsCockOpen;
            locoChain = loco.rearCoupler.state;
            tenderChain = oldTender.frontCoupler.state;
            tenderMadeJoint = oldTender.frontCoupler.rigidCJ != null && loco.rearCoupler.rigidCJ == null;
        }

        internal static TenderReplacement Prepare(TrainCar loco, Settings.TenderChoice choice,
                                                  BodyLengthTender body, float delta)
        {
            if (!Settings.CustomTendersEnabled && choice is (Settings.TenderChoice.Short or Settings.TenderChoice.Venti))
                throw new InvalidOperationException("Short and Venti tenders are unavailable in this edition.");
            string targetId = choice == Settings.TenderChoice.Short ? BodyLengthTender.ShortLivery :
                              choice == Settings.TenderChoice.Venti ? BodyLengthTender.LongLivery :
                              BodyLengthTender.RegularLivery;
            var oldTender = loco.rearCoupler.coupledTo.train;
            if (oldTender.carLivery.id == targetId) return null;
            if (MultiplayerSync.InSession)
                throw new InvalidOperationException("Swapping the tender vehicle requires single player.");
            if (oldTender.uniqueCar || oldTender.logicCar == null ||
                JobsManager.Instance?.GetJobOfCar(oldTender.logicCar) != null)
                throw new InvalidOperationException("A unique or job-assigned tender cannot be replaced.");
            if (PlayerManager.Car == oldTender)
                throw new InvalidOperationException("Step off the tender before swapping it.");
            var types = Globals.G?.Types;
            if (types == null || !types.TryGetLivery(targetId, out TrainCarLivery livery) || livery.prefab == null ||
                !CarTypes.IsTender(livery))
                throw new InvalidOperationException("The selected tender is unavailable. Load the S282T Short and S282T Long CCL packs.");
            var prefab = livery.prefab.GetComponent<TrainCar>();
            var spawner = CarSpawner.Instance;
            if (prefab == null || prefab.FrontCouplerAnchor == null || prefab.RearCouplerAnchor == null || spawner == null)
                throw new InvalidOperationException("The selected tender prefab or the native spawner is not ready.");
            // CCL keeps imported templates inactive until the native spawner instantiates them.
            var pivots = prefab.GetComponentsInChildren<Bogie>(true)
                .Select(b => prefab.transform.InverseTransformPoint(b.transform.position)).OrderBy(p => p.z).ToArray();
            if (pivots.Length != 2 || pivots[1].z - pivots[0].z < 1f)
                throw new InvalidOperationException("The selected tender does not have two usable rail supports.");
            var boxes = prefab.transform.Find("[colliders]/[collision]")?.GetComponentsInChildren<BoxCollider>(true);
            if (boxes == null || boxes.Length == 0)
                throw new InvalidOperationException("The selected tender has no body clearance envelope.");
            var bounds = BoundsUtil.BoxColliderAABB(boxes[0], prefab.transform);
            for (int i = 1; i < boxes.Length; i++)
                bounds.Encapsulate(BoundsUtil.BoxColliderAABB(boxes[i], prefab.transform));
            bounds.Encapsulate(prefab.FrontCouplerAnchor.localPosition);
            bounds.Encapsulate(prefab.RearCouplerAnchor.localPosition);

            var change = new TenderReplacement(loco, oldTender, prefab, spawner, pivots, bounds);
            var pose = body.PlannedTenderPose(delta);
            change.PlaceAt(pose.Position, pose.Rotation, pose.Shift);
            return change;
        }

        private (Vector3 Position, Quaternion Rotation, RailTrack Track, double Front, double Rear, int Direction)
            PlaceAt(Vector3 oldPosition, Quaternion oldRotation, float shift)
        {
            var track = oldTender.FrontBogie.track;
            int direction = (int)oldTender.FrontBogie.TrackDirectionSign;
            var front = frontPivot;
            var rear = rearPivot;
            var anchor = prefab.FrontCouplerAnchor.localPosition;
            var sharedFront = oldPosition + oldRotation * oldTender.FrontCouplerAnchor.localPosition;
            var up = oldRotation * Vector3.up;
            var position = sharedFront - oldRotation * anchor;
            Project(oldTender.FrontBogie, position + oldRotation * front, out Vector3 frontRail);
            Project(oldTender.RearBogie, position + oldRotation * rear, out Vector3 rearRail);
            if ((frontRail - rearRail).sqrMagnitude < 1f)
                throw new InvalidOperationException("The selected tender's bogies could not be seated on the track.");
            var rotation = Quaternion.LookRotation(frontRail - rearRail, up);
            position = sharedFront - rotation * anchor;
            double frontSpan = Project(oldTender.FrontBogie, position + rotation * front, out _);
            double rearSpan = Project(oldTender.RearBogie, position + rotation * rear, out _);
            double frontEnd = frontSpan + direction * (bounds.max.z - front.z + RailEndMargin);
            double rearEnd = rearSpan - direction * (rear.z - bounds.min.z + RailEndMargin);
            if ((frontSpan - rearSpan) * direction <= 0 ||
                Math.Min(frontEnd, rearEnd) < 0 || Math.Max(frontEnd, rearEnd) > oldTender.FrontBogie.traveller.pointSet.span)
                throw new InvalidOperationException("Insufficient clear track for the selected tender beyond the locomotive.");
            BodyLengthTender.CheckClearance(loco, oldTender, bounds, position, rotation, shift);
            return (position, rotation, track, frontSpan, rearSpan, direction);

            double Project(Bogie reference, Vector3 at, out Vector3 rail)
            {
                float distance = EasyRiderBogiePlacement.Project(reference, at, up, out var projectedTrack, out double span, out rail);
                if (projectedTrack != track || distance > RailFitTolerance * RailFitTolerance)
                    throw new InvalidOperationException("Use a straighter clear section for both axles or bogies of the selected tender.");
                return span;
            }
        }

        internal void Apply()
        {
            var pose = PlaceAt(oldTender.transform.position, oldTender.transform.rotation, 0f);
            var forward = pose.Rotation * Vector3.forward;
            newTender = spawner.SpawnCar(prefab.gameObject, pose.Track,
                pose.Position + forward * bounds.center.z, forward, oldTender.playerSpawnedCar);
            if (newTender == null) throw new InvalidOperationException("The game did not spawn the selected tender.");
            if (!FinishedSetup(newTender))
            {
                // A car whose TrainCar.Awake stopped part-way (S282T 1.0.1 had no lights
                // optimizer) never reaches its customization and plate setup. Remove it and refuse.
                var failed = newTender;
                newTender = null;
                try { spawner.DeleteCar(failed); }
                catch (Exception e) { Main.Logger?.Warning("Removing the unfinished replacement tender: " + e.Message); }
                throw new InvalidOperationException("The game did not finish setting up the selected tender. Install the current S282T Short and S282T Long packs.");
            }
            newTender.frontCoupler.preventAutoCouple = true;
            var freeEnd = newTender.rearCoupler;
            freeEnd.preventAutoCouple = true;
            // SpawnCar has already started the rear's delayed scan. The rear
            // is fresh and has no joint to adapt, so cancel that scan here.
            freeEnd.StopAllCoroutines();
            freeEnd.fakeBuffersCollider.enabled = true;
            newTender.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            newTender.rb.position = pose.Position;
            newTender.rb.rotation = pose.Rotation;
            newTender.FrontBogie.SetTrack(pose.Track, pose.Front, pose.Direction);
            newTender.RearBogie.SetTrack(pose.Track, pose.Rear, pose.Direction);
            // Bogie rigidbodies are only created in Bogie.Start on the next frame, so
            // TrainCar.StopMovement would throw here. The fresh car body starts at rest.
            newTender.rb.velocity = Vector3.zero;
            newTender.rb.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();

            FillResource(ResourceContainerType.WATER);
            FillResource(ResourceContainerType.COAL);
            newTender.massController.UpdateTrainCarMass();
            newTender.CarDamage.LoadCarDamageState(oldTender.CarDamage.HealthPercentage);
            var brakes = oldTender.brakeSystem;
            var newBrakes = newTender.brakeSystem;
            newBrakes.SetHandbrakePosition(brakes.handbrakePosition);
            newBrakes.SetBrakePipePressure(brakes.brakePipePressure);
            newBrakes.SetAuxReservoirPressure(brakes.auxReservoirPressure);
            newBrakes.SetMainReservoirPressure(brakes.mainReservoirPressure);
            newBrakes.SetControlReservoirPressure(brakes.controlReservoirPressure);
            newBrakes.ForceCylinderPressure(brakes.brakeCylinderPressure);
            loco.rearCoupler.Uncouple(playAudio: false);
            oldDisconnected = !loco.rearCoupler.IsCoupled();
            Couple(newTender);
        }

        internal void Complete()
        {
            spawner.DeleteCar(oldTender);
            oldDisconnected = false;
        }

        internal void RemoveReplacement()
        {
            if (newTender != null) spawner.DeleteCar(newTender);
        }

        internal void RestoreConnection(BodyLengthTender body)
        {
            if (!oldDisconnected) return;
            body.RestoreRearAnchorForRecoupling();
            Couple(oldTender);
            oldDisconnected = false;
        }

        private void Couple(TrainCar tender)
        {
            var locoRear = loco.rearCoupler;
            var tenderFront = tender.frontCoupler;
            var first = tenderMadeJoint ? tenderFront : locoRear;
            var second = tenderMadeJoint ? locoRear : tenderFront;
            if (first.CoupleTo(second, playAudio: false) == null ||
                locoRear.coupledTo != tenderFront || locoRear.GetAirHoseConnectedTo() != tenderFront)
                throw new InvalidOperationException("Native coupling or brake hose failed to connect the tender.");
            if (!ZCouplersCompatibility.FinishTenderCoupling(locoRear, tenderFront))
            {
                locoRear.state = locoChain;
                tenderFront.state = tenderChain;
            }
            locoRear.IsCockOpen = locoCock;
            tenderFront.IsCockOpen = tenderCock;
        }

        private static bool FinishedSetup(TrainCar car)
        {
            try
            {
                // TrainCar.Awake assigns Customization right after SimController.Initialize,
                // where a broken CCL setup stops it. Bogie rigidbodies come later (Bogie.Start).
                var bogies = car.Bogies;
                return car.rb != null && car.frontCoupler != null && car.rearCoupler != null && car.SimController != null &&
                       car.Customization != null && car.CarDamage != null &&
                       bogies != null && bogies.Length >= 2 && bogies.All(b => b != null);
            }
            catch (Exception) { return false; }
        }

        // A tender supplied by the mod arrives full (James, 8 Dec 2026). The old
        // tender's contents are not carried over, so a smaller tender simply
        // drops any excess with no refusal.
        private void FillResource(ResourceContainerType type)
        {
            var target = newTender.SimController?.resourceContainerController?.GetResourceContainer(type);
            if (target == null)
                throw new InvalidOperationException("The tender's water and coal simulation is not ready.");
            float difference = target.capacity - target.amountReadOut.Value;
            if (difference > 0) target.refillExtIn.ExternalValueUpdate(difference);
            else if (difference < 0) target.consumeExtIn.ExternalValueUpdate(-difference);
        }
    }
}
#endif
