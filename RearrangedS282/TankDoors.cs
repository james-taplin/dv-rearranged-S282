#if B99_ALL_STANDARD
using System;
using System.Collections;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using LocoSim.Definitions;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS282
{
    // James, 29 Dec 2026: the cab doors "must animate with full native grabbing, scrolling and highlighting".
    // Each is the S060's own cab door control (hinge, notches, limits, grab box, walking box) wearing our panel,
    // among the car's external interactables as on the S060. DV unloads those at a distance; the parked panel
    // then stands in at the same angle.
    internal sealed class TankDoors : MonoBehaviour
    {
        internal const string Label = "[Rearranged 264T door ";
        // Inner hinge edge, from the bodywork datum. The door swings in, flat towards the bunker wall.
        internal static Vector3 Hinge(float side) => new Vector3(side * 1.421f, 2.15f, -2.24f);
        private const float OpenAngle = 85f;
        private const float Bottom = 1.44f, Top = 3.262f, Length = .577f, Thickness = .042f;
        internal static readonly (float Bottom, float Top, float Front) Panel = (Bottom, Top, -2.24f + Length);

        private sealed class Door
        {
            internal string Side;
            internal Vector3 Hinge;
            internal MeshRenderer Parked, Live;
            internal Transform Leaf;
            internal InteractablePortFeeder Feeder;
            internal Coroutine Starting;
            // Remembers the door through DV's unloading, as the S060's own door port does.
            internal readonly Port Position = new Port("tankDoor", new PortDefinition(PortType.EXTERNAL_IN, PortValueType.CONTROL, "EXT_IN"));
        }
        private readonly Door[] doors = new Door[2];
        private TrainCar car;
        private Transform donor;

        internal void Build(TrainCar train, Transform external, MeshRenderer left, MeshRenderer right)
        {
            car = train;
            donor = external;
            doors[0] = new Door { Side = "L", Hinge = Hinge(-1f), Parked = left };
            doors[1] = new Door { Side = "R", Hinge = Hinge(1f), Parked = right };
            OnEnable();
        }
        private void OnEnable()
        {
            if (car == null) return;
            car.ExternalInteractableLoaded -= Loaded;
            car.ExternalInteractableLoaded += Loaded;
            Loaded(car.loadedExternalInteractables);
        }

        private void Loaded(GameObject external)
        {
            foreach (var door in doors)
            {
                Remove(door);
                if (external == null) continue;
                try
                {
                    Fit(door, external.transform);
                    door.Starting = StartCoroutine(Connect(door));
                }
                catch (Exception ex)
                {
                    Remove(door);
                    Main.Logger.LogException($"Cab door {door.Side} on {car.ID} could not be fitted; it stays shut", ex);
                }
            }
        }

        private void Fit(Door door, Transform external)
        {
            var source = donor.Find("Interactables/Doors/Door" + door.Side);
            if (source == null) throw new InvalidOperationException("The S060 cab door was not found.");
            var root = new GameObject(Label + door.Side + "]").transform;
            root.SetParent(external, false);
            // Car space: DV moves the cab separately, so the two need not be in step at this moment.
            root.localPosition = car.transform.InverseTransformPoint(transform.TransformPoint(door.Hinge));
            root.localRotation = Quaternion.Inverse(car.transform.rotation) * transform.rotation;
            // The native control makes its hinge a frame after it wakes, so shape and pose it in this one.
            var copy = Instantiate(source.gameObject, root, false).transform;
            copy.localPosition = Vector3.zero;
            door.Leaf = copy.Find("C_Door" + door.Side);
            // The S060 stops at 80 degrees; this doorway is narrower, and the player needs the last five.
            door.Leaf.GetComponent<DV.CabControls.Spec.Lever>().jointLimitMax = OpenAngle;
            door.Feeder = door.Leaf.GetComponent<InteractablePortFeeder>();
            if (door.Feeder == null) throw new InvalidOperationException("The S060 cab door has no control feeder.");
            // DV highlights a control's first renderer: leave exactly one, the whole door.
            foreach (var renderer in door.Leaf.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.transform != door.Leaf.Find("model")) renderer.gameObject.SetActive(false);
            var model = door.Leaf.Find("model");
            model.GetComponent<MeshFilter>().sharedMesh = door.Parked.GetComponent<MeshFilter>().sharedMesh;
            door.Live = model.GetComponent<MeshRenderer>();
            door.Live.sharedMaterial = door.Parked.sharedMaterial;
            foreach (string name in new[] { "collider", "WALKABLE" })
            {
                // Both native boxes lie with y along the door and z down it.
                var box = door.Leaf.Find(name).GetComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = new Vector3(Thickness, Length, Top - Bottom);
                box.transform.localPosition = new Vector3(Mathf.Sign(door.Hinge.x) * Thickness * .5f, (Top + Bottom) * .5f - door.Hinge.y, Length * .5f);
            }
            door.Parked.enabled = false;
        }

        // The order and frames DV's InteractablePortFeedersController uses.
        private IEnumerator Connect(Door door)
        {
            yield return null;
            yield return null;
            if (door.Feeder == null) yield break;
            door.Feeder.Init(door.Position, null);
            yield return null;
            if (door.Feeder != null) door.Feeder.SetupControlChangedListeners();
            door.Starting = null;
        }

        private void Remove(Door door)
        {
            if (door == null) return;
            if (door.Starting != null) { StopCoroutine(door.Starting); door.Starting = null; }
            if (door.Leaf != null)
            {
                if (door.Parked != null) door.Parked.transform.localRotation = door.Leaf.localRotation;
                if (door.Feeder != null) door.Feeder.Deinit();
                var root = door.Leaf.parent.parent.gameObject;
                root.SetActive(false);
                Destroy(root);
            }
            door.Leaf = null; door.Feeder = null; door.Live = null;
            if (door.Parked != null) door.Parked.enabled = true;
        }

        private void LateUpdate()
        {
            foreach (var door in doors)
                if (door?.Live != null && !ReferenceEquals(door.Live.sharedMaterial, door.Parked.sharedMaterial)) door.Live.sharedMaterial = door.Parked.sharedMaterial;
        }

        // Runs as soon as the conversion switches the bodywork off, before it is destroyed.
        private void OnDisable()
        {
            if (car == null) return;
            car.ExternalInteractableLoaded -= Loaded;
            foreach (var door in doors) Remove(door);
        }
    }
}
#endif
