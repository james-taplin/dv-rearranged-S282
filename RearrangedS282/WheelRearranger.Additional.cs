#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // The normal build retains the original clearance prototype. The
        // isolated Stirling build supplies authored wheels and fitted motion
        // only when the existing shortened 2-2-2 body recipe is active.
        private readonly Transform[] giantSingleWheels = new Transform[2];
        private readonly List<(MeshRenderer Renderer,bool Enabled)> singleHiddenRenderers = new List<(MeshRenderer,bool)>();

        private void HideSingleSourceRenderers()
        {
            RestoreSingleSourceRenderers();
            foreach(var drive in new[]{driveL,driveR})
                foreach(var renderer in drive.GetComponentsInChildren<MeshRenderer>(true))
                {
                    singleHiddenRenderers.Add((renderer,renderer.enabled));
                    renderer.enabled=false;
                }
        }

        private void RestoreSingleSourceRenderers()
        {
            // Includes lazy parts created after preparedGeometry, e.g. the
            // seventh driver/rod. Preserve intentional hidden states as well.
            foreach(var entry in singleHiddenRenderers)
                if(entry.Renderer!=null)entry.Renderer.enabled=entry.Enabled;
            singleHiddenRenderers.Clear();
        }
#if B99_STIRLING_SINGLE
        private readonly StirlingMotion[] stirlingMotion = new StirlingMotion[2];
        internal bool StirlingSingleActive { get; private set; }
#endif
        internal float GiantSingleDriverDiameter { get; private set; }
        internal int GiantSingleDriverColliderCount
        {
            get
            {
                int count = 0;
                foreach (var wheel in giantSingleWheels)
                    if (wheel != null) count += wheel.GetComponentsInChildren<Collider>(true).Length;
                return count;
            }
        }

        internal static float ClampGiantDriverDiameter(float diameter)
            => float.IsNaN(diameter) || float.IsInfinity(diameter) ? 2.8f : Mathf.Clamp(diameter, 2.1f, 3.6f);

        private void ApplyGiantSingleDriverPrototype()
        {
#if B99_STIRLING_SINGLE
            bool stirling = BodyLayout != null && Mathf.Abs(BodyLayout.Delta + 2f) < .001f;
            float radius = stirling ? StirlingLayout.DriverRadius : 2.8f * .5f;
#else
            float radius = 2.8f * .5f;
#endif
            float stockRadius = stage2Physics.DriverRadius;
            // Scale only new renderer objects. Whole-drive scaling would also
            // stretch native oilcup anchors and animate the crank in the wrong place.
            driveL.localPosition = driveR.localPosition = Vector3.zero;
            driveL.localScale = new Vector3(-1f, 1f, 1f);
            driveR.localScale = Vector3.one;
            driveL.gameObject.SetActive(true); driveR.gameObject.SetActive(true);
            HideSingleSourceRenderers();

            // Leave the native phase, animation and oil-provider hierarchy
            // alive. Its old coupling rods are not part of a single driver.
            foreach (var axle in new[] {driveAxle1, driveAxle2, driveAxle4, driveAxle5, driveAxle6})
                axle.gameObject.SetActive(false);
            driveAxle3.gameObject.SetActive(true);
            foreach (var brake in new[] {leftFirstBrakeCaliper, leftSecondBrakeCaliper, leftThirdBrakeCaliper,
                leftFourthBrakeCaliper, leftFifthBrakeCaliper, leftSixthBrakeCaliper,
                rightFirstBrakeCaliper, rightSecondBrakeCaliper, rightThirdBrakeCaliper,
                rightFourthBrakeCaliper, rightFifthBrakeCaliper, rightSixthBrakeCaliper})
                brake.gameObject.SetActive(false);

            var drives = new[] {driveL, driveR};
            var sources = new[] {thirdLeftDriveWheel, thirdRightDriveWheel};
            float middleZ = (secondRightDriveWheel.localPosition.z + thirdRightDriveWheel.localPosition.z) * .5f;
            for (int i = 0; i < giantSingleWheels.Length; i++)
            {
                if (giantSingleWheels[i] == null)
                {
                    var visual = new GameObject("[Rearranged giant single driver " + (i == 0 ? "L" : "R") + "]");
                    visual.transform.SetParent(drives[i], false);
                    visual.AddComponent<MeshFilter>().sharedMesh = flangedDriver;
                    visual.AddComponent<MeshRenderer>().sharedMaterials = sources[i].GetComponent<MeshRenderer>().sharedMaterials;
                    visual.AddComponent<PoweredWheelRotater>().Init(sources[i].gameObject);
                    giantSingleWheels[i] = visual.transform;
                }
                var wheel = giantSingleWheels[i];
                wheel.localPosition = new Vector3(sources[i].localPosition.x,
                    sources[i].localPosition.y + radius - stockRadius, middleZ);
                wheel.localScale = new Vector3(1f, radius / stockRadius, radius / stockRadius);
                wheel.localRotation = sources[i].localRotation;
                // A retained visual may have belonged to the isolated Stirling
                // trial on its previous use. Restore the stock mesh explicitly.
                wheel.GetComponent<MeshFilter>().sharedMesh = flangedDriver;
                wheel.GetComponent<MeshRenderer>().sharedMaterials = sources[i].GetComponent<MeshRenderer>().sharedMaterials;
#if B99_STIRLING_SINGLE
                if (stirling)
                {
                    wheel.GetComponent<MeshFilter>().sharedMesh = StirlingBodywork.DriverMesh;
                    wheel.localPosition = new Vector3(0f, StirlingLayout.DriverY, StirlingLayout.DriverZ);
                    wheel.localScale = Vector3.one;
                }
#endif
                wheel.GetComponent<MeshRenderer>().enabled = true;
                wheel.gameObject.SetActive(true);
            }
            setWheelRadius(radius);
            GiantSingleDriverDiameter = radius * 2f;

            // Manager index zero is the sole retained powered axle after commit.
            // Spark arrays use that index, regardless of the original axle number.
            var contact = transform.InverseTransformPoint(giantSingleWheels[1].position);
            contact.y -= radius;
            spark1L.localPosition = new Vector3(-.75f, contact.y, contact.z);
            spark1R.localPosition = new Vector3(.75f, contact.y, contact.z);
            spark1L.gameObject.SetActive(true); spark1R.gameObject.SetActive(true);
            foreach (var spark in new[] {spark2L, spark2R, spark3L, spark3R, spark4L, spark4R,
                spark5L, spark5R, spark6L, spark6R}) spark.gameObject.SetActive(false);
#if B99_STIRLING_SINGLE
            if (stirling)
            {
                // Fixed cylinders and guides belong to the Stirling motion root.
                // Do not leave the stock lower cylinders/gear floating beside it.
                foreach (var part in new[] { lfCylinder, rfCylinder, cylinderCocks, lDryPipe, rDryPipe,
                    lfCrossheadBracket, rfCrossheadBracket, reachRodSupport, lLiftingArmSupport, rLiftingArmSupport })
                    if (part != null) part.gameObject.SetActive(false);
                for (int i = 0; i < stirlingMotion.Length; i++)
                {
                    var main = drives[i].Find("s282_mech_wheels_connect/s282_mech_push_rod_to_connect");
                    var metal = main != null ? main.GetComponent<MeshRenderer>() : null;
                    stirlingMotion[i] = StirlingMotion.Bind(drives[i], sources[i], giantSingleWheels[i], metal,
                        i == 1, renderers => explosionMaterials?.Forget(renderers));
                }
                StirlingSingleActive = true;
                Main.Logger.Log("2-2-2 Super Single: " + GiantSingleDriverDiameter.ToString("F3") +
                    " m drivers, fixed cylinders and wheel-phased rigid connecting rods; James's game acceptance pending.");
                return;
            }
#endif
            Main.Logger.Log("2-2-2 driver clearance: " + GiantSingleDriverDiameter.ToString("F2") +
                " m tread diameter; renderer-only drivers, hidden unfinished rods, unchanged native body colliders.");
        }

        private void AlignAdditionalPoweredAxles(int id)
        {
            // Native wheel transforms remain animation sources for respaced
            // layouts; physical axle anchors follow their displayed centres.
            Transform Presented(Transform wheel) => ResolvePresentedWheel(wheel);
            // The 4-6-0 (23 Nov 2026) sets its rear driver back, so its physical axle follows the displayed wheel too.
            if (id == (int)WheelArrangementType.s260 || id == (int)WheelArrangementType.s262 || id == (int)WheelArrangementType.s460 || WheelArrangement.IsAdriaticDrive(id) || WheelArrangement.IsScotchGliderVariant(id))
            {
                AlignAdditionalAxle(driveAxle2, Presented(secondRightDriveWheel));
                AlignAdditionalAxle(driveAxle3, Presented(thirdRightDriveWheel));
                AlignAdditionalAxle(driveAxle4, Presented(fourthRightDriveWheel));
                if (id == DriverLayout.MikadoTankId) AlignAdditionalAxle(driveAxle5, fifthRightDriveWheel);
            }
            else if (id == (int)WheelArrangementType.s280Big || id == (int)WheelArrangementType.s282Big ||
                id == (int)WheelArrangementType.s284Big || id == (int)WheelArrangementType.s482Big)
            {
                AlignAdditionalAxle(driveAxle1, Presented(firstRightDriveWheel));
                AlignAdditionalAxle(driveAxle2, Presented(secondRightDriveWheel));
                AlignAdditionalAxle(driveAxle3, Presented(thirdRightDriveWheel));
                AlignAdditionalAxle(driveAxle4, Presented(fourthRightDriveWheel));
            }
            else if (id == (int)WheelArrangementType.s240 || id == (int)WheelArrangementType.s440)
            {
                AlignAdditionalAxle(driveAxle2, Presented(secondRightDriveWheel));
                AlignAdditionalAxle(driveAxle3, Presented(thirdRightDriveWheel));
            }
            else if (WheelArrangement.IsSingleDriver(id))
                AlignAdditionalAxle(driveAxle3, giantSingleWheels[1]);
        }

        private static void AlignAdditionalAxle(Transform axle, Transform visual)
        {
            axle.position = visual.position;
            var powered = axle.GetComponent<PoweredWheel>();
            if (powered == null) throw new InvalidOperationException("Additional arrangement is missing a native powered axle.");
            powered.wheelTransform = visual;
        }

        private void SuspendAdditionalGeometry()
        {
#if B99_STIRLING_SINGLE
            SuspendStirlingPresentation();
            for (int i = 0; i < stirlingMotion.Length; i++)
            {
                stirlingMotion[i]?.Dispose();
                stirlingMotion[i] = null;
            }
            StirlingSingleActive = false;
#endif
            RestoreSingleSourceRenderers();
            foreach (var wheel in giantSingleWheels) if (wheel != null) wheel.gameObject.SetActive(false);
            GiantSingleDriverDiameter = 0f;
        }

        private void DisposeAdditionalGeometry()
        {
            SuspendAdditionalGeometry();
            for (int i = 0; i < giantSingleWheels.Length; i++)
            {
                if (giantSingleWheels[i] != null) Object.Destroy(giantSingleWheels[i].gameObject);
                giantSingleWheels[i] = null;
            }
        }
    }
}
#endif
