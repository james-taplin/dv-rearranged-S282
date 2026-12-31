using RearrangedS282;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DV.ThingTypes;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using LocoSim.Definitions;
using Random = System.Random;
using DV.ModularAudioCar;
using DV.Simulation.Ports;
using DV.Simulation.Cars;
using DV.Logic.Job;
using System.Data;
using LocoSim.Implementations;
using DV.Simulation.Brake;
using HarmonyLib;
using DV.VRTK_Extensions;
using LocoMeshSplitter.MeshLoaders;
using DV.Simulation.Controllers;
using static DV.Simulation.Controllers.CylinderCockParticlePortReader;
using static DV.Wheels.PoweredWheelRotationViaAnimation;

using DV.Damage;
using UnityEngine.Events;
using DV;
using System.Runtime.ConstrainedExecution;

//abandon all hope ye who enter here

namespace RearrangedS282
{
	internal partial class WheelRearranger : MonoBehaviour
	{
#if B99_ALL_STANDARD
		private Settings ArrangementSettings => MultiplayerSync.SettingsFor(loco != null ? loco : GetComponent<TrainCar>());
#else
		private Settings ArrangementSettings => Main.settings;
#endif
		private TrainCar loco;
		private S282AMeshLoader splitS282A = null;

        private void MoveArrangementPilot(Vector2 offset)
        {
#if B99_ALL_STANDARD
            // The physical recipe already committed the anchor/mounts before
            // saved connections. LMS still owns the legacy pilot/frame visuals
            // and its future mount-spawn offsets; don't translate contacts twice.
            var layout=BodyLayout;
            var front=loco?.FrontCouplerAnchor;
            // LMS finds its mounts by name under the interior, where the front and
            // rear chains share "ChainCoupler"; with a committed body no mount may move.
            var mounts=new[]{loco?.frontCoupler?.visualCoupler?.chain,loco?.frontCoupler?.visualCoupler?.hoses,
                loco?.rearCoupler?.visualCoupler?.chain,loco?.rearCoupler?.visualCoupler?.hoses};
            var position=front!=null?front.localPosition:Vector3.zero;
            var poses=mounts.Select(t=>t!=null?t.localPosition:Vector3.zero).ToArray();
            splitS282A.MovePilot(offset);
            if(layout!=null)
            {
                front.localPosition=position;
                for(int i=0;i<mounts.Length;i++)if(mounts[i]!=null)mounts[i].localPosition=poses[i];
            }
            // Keep DV's OnEnable reset point on the mounts' current places.
            foreach(var mount in mounts)NativeChainReset.Follow(mount);
#else
            splitS282A.MovePilot(offset);
#endif
        }

		private Transform
			splitLoco,
			frontBogie,
			firstFrontAxle,
			firstFrontAxleSupport,
			firstFrontAxleSupportLOD,
			secondFrontAxle,
			secondFrontAxleSupport,
			secondFrontAxleSupportLOD,

			driveL,
			driveR,
			firstLeftDriveWheel,
			firstRightDriveWheel,
			secondLeftDriveWheel,
			secondRightDriveWheel,
			thirdLeftDriveWheel,
			thirdRightDriveWheel,
			fourthLeftDriveWheel,
			fourthRightDriveWheel,
			fifthLeftDriveWheel,
			fifthRightDriveWheel,
			sixthLeftDriveWheel,
			sixthRightDriveWheel,

			leftSideRod,
			rightSideRod,
			leftTwoAxleSideRod,
			rightTwoAxleSideRod,
			lfThreeAxleSideRod,
			rfThreeAxleSideRod,
			lrThreeAxleSideRod,
			rrThreeAxleSideRod,
			leftFiveAxleSideRod,
			rightFiveAxleSideRod,
			leftSixAxleSideRod,
			rightSixAxleSideRod,
			leftReachRod,
			rightReachRod,
			leftMainRod,
			rightMainRod,
			leftCrosshead,
			rightCrosshead,
			frontHandrail,

			leftFirstBrakeCaliper,
			rightFirstBrakeCaliper,
			leftSecondBrakeCaliper,
			rightSecondBrakeCaliper,
			leftThirdBrakeCaliper,
			rightThirdBrakeCaliper,
			leftFourthBrakeCaliper,
			rightFourthBrakeCaliper,
			leftFifthBrakeCaliper,
			rightFifthBrakeCaliper,
			leftSixthBrakeCaliper,
			rightSixthBrakeCaliper,

			rightBrakeShoes,
			leftBrakeShoes,
			leftFirstBrakeShoe,
			rightFirstBrakeShoe,
			leftSecondBrakeShoe,
			rightSecondBrakeShoe,
			leftThirdBrakeShoe,
			rightThirdBrakeShoe,
			leftFourthBrakeShoe,
			rightFourthBrakeShoe,
			leftFifthBrakeShoe,
			rightFifthBrakeShoe,
			leftSixthBrakeShoe,
			rightSixthBrakeShoe,

			//crosshead and lifting-arm supports
			lfCrossheadBracket,
			rfCrossheadBracket,
			lLiftingArmSupport,
			rLiftingArmSupport,

			//lubrication
			lubricator,
			lubricatorSightGlass,
			lubricatorSupport,
			lubricatorLabel,
			lubricatorOilLevel,
			rOilLines,
			fOilLines,

			//air
			lAirTank,
			rAirTank,
			airPump,
			airPumpInputPipe,
			airPumpOutputPipe,
			airValveLabel,

			lfCylinder,
			rfCylinder,
			cylinderCocks,
			lDryPipe,
			rDryPipe,

			lCrosshead,
			rCrosshead,

			reachRodSupport,

			/*
			 * These drive axles are misleadingly named.
			 * 
			 * For a 10-coupled loco, the whole rear bogie gets moved back so that driveAxle4
			 * lines up with the fifth drive wheels.
			 * For a 12-coupled loco:
			 *	- driveAxle4 lines up with the sixth drivers
			 *	- driveAxle3 lines up with the fifth drivers
			 *	- driveAxle5 lines up with the fourth drivers
			 *	- driveAxle6 lines up with the third drivers
			 *	
			 * So driveAxle3 and 4 are always the last two drivers, and driveAxle5 and 6
			 * are added to the middle as needed.
			 */
			driveAxle1,
			driveAxle2,
			driveAxle3,
			driveAxle4,
			driveAxle5,
			driveAxle6,

			//wheel spark locations
			spark1L,
			spark2L,
			spark3L,
			spark4L,
			spark5L,
			spark6L,
			spark1R,
			spark2R,
			spark3R,
			spark4R,
			spark5R,
			spark6R,



			rearBogie,
			firstRearAxle,
			secondRearAxle,
			secondRearAxleSupport,
			thirdRearAxle,



			//sounds
			valveGearMechanism = null;



		private ReciprocatingSteamEngine steamEngine;

		private Mesh flangedDriver, blindDriver, blindDriverBigWeight,
			mainRod,
			lCrossheadGuide,
			rCrossheadGuide;

		//This stuff will be used to switch between the default valve gear animation,
		//and our franklin valve gear animation.
		//We switch between the two by setting Animator.runtimeAnimatorController to
		//one or the other.
		private RuntimeAnimatorController
			lfDefaultAnimatorCtrl,
			rfDefaultAnimatorCtrl;

		private Animator lfAnimator, rfAnimator;

		private bool skipWheelArrangementChange = false;

		private static readonly Random rand = new();

		public WheelArrangementType currentWA
		{get; private set; } = WheelArrangementType.s282;

		private float derailModifier = 0f;

		public float GetDerailModifier()
		{
			return derailModifier;
		}

		void Start()
		{
#if B99_STAGE2 || B99_ALL_STANDARD
			// Stage 2 initializes lazily on selection. Unselected cars remain untouched.
			return;
#else
			loco = GetComponent<TrainCar>();
			splitS282A = GetComponent<S282AMeshLoader>();

			if (loco == null )
			{
				Main.Logger.Error("WheelRearranger initialized on something that isn't a train car");
				return;
			}
			if (!S282Target.IsType(loco))
			{
				Main.Logger.Error("WheelRearranger initialized on something that isn't an S282");
				return;
			}

			if (splitS282A == null)
			{
				Main.Logger.Error("WheelRearranger can't find S282AMeshLoader");
				return;
			}

			SetupBody();
			SetupLubrication();
			SetupAir();
			SetupFrontBogie();
			SetupRearBogie();
			SetupDrivers();

			//set locomotive to initial wheel arrangement
			int savedWA = ArrangementSaveManager.GetWheelArrangement(loco);
			if (savedWA != -1)
			{
				SwitchWheelArrangement(savedWA);
			}
			else if (ArrangementSettings.spawnRandomWA)
			{
				SwitchWheelArrangementRandom();
			}
			else
			{
				SwitchWheelArrangement((int)WheelArrangementType.s282);
			}
#endif
		}

		//Sets the wheel radius in the sim
		private void setWheelRadius(float radius)
		{
			Transform traction = transform.Find("[sim]/traction");
			TractionPortsFeeder tractionPortsFeeder = traction.GetComponent<TractionPortsFeeder>();
			DrivingForce drivingForce = traction.GetComponent<DrivingForce>();
			if (tractionPortsFeeder is null)
			{
				Main.Logger.Error("Couldn't find TractionPortsFeeder");
				return;
			}
			if (drivingForce is null)
			{
				Main.Logger.Error("Couldn't find DrivingForce");
				return;
			}
			//These three lines basically redo the math that is done in the Init method of TractionPortsFeeder
			float num = 2f * radius * (float)Math.PI;
			tractionPortsFeeder.speedMsToWheelRpmConst = 60f / num;
			tractionPortsFeeder.wheelRpmToSpeedKmhConst = 1f / tractionPortsFeeder.speedMsToWheelRpmConst * 3.6f;

			drivingForce.wheelRadius = radius;
		}

		private void SetupBody()
		{
			splitLoco = transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)");
			lfCrossheadBracket = splitLoco.Find("s282a_crosshead_guide_l");
			rfCrossheadBracket = splitLoco.Find("s282a_crosshead_guide_r");
			// Preserve the shared originals. Articulated edits own separate copies.
			lCrossheadGuide = lfCrossheadBracket.GetComponent<MeshFilter>().sharedMesh;
			rCrossheadGuide = rfCrossheadBracket.GetComponent<MeshFilter>().sharedMesh;
			lLiftingArmSupport = splitLoco.Find("s282a_lifting_arm_support_l");
			rLiftingArmSupport = splitLoco.Find("s282a_lifting_arm_support_r");
			reachRodSupport = splitLoco.Find("s282a_reach_rod_support");

			lfCylinder = splitLoco.Find("s282a_cylinder_l");
			rfCylinder = splitLoco.Find("s282a_cylinder_r");
			cylinderCocks = splitLoco.Find("s282a_cylinder_cocks");

			lDryPipe = splitLoco.Find("s282a_dry_pipe_l");
			rDryPipe = splitLoco.Find("s282a_dry_pipe_r");

			frontHandrail = splitLoco.Find("s282a_handrail_f");
		}

		private void SetupLubrication()
		{
			lubricator = splitLoco.Find("s282a_lubricator");
			lubricatorSupport = splitLoco.Find("s282a_lubricator_support");
			lubricatorSightGlass = transform.Find("LocoS282A_Body/Static_LOD0/s282_gauge_lubricator_glass");
			rOilLines = splitLoco.Find("s282a_oil_lines_r");
			fOilLines = splitLoco.Find("s282a_oil_lines_f");
			loco.ExternalInteractableLoaded += OnExternalInteractablesLoaded;
			loco.ExternalInteractableAboutToBeUnloaded += OnExternalInteractablesUnloading;
#if B99_ALL_STANDARD
			loco.InteriorLoaded += OnInteriorLoadedForGauges;
			loco.InteriorAboutToBeUnloaded += OnInteriorUnloadingForGauges;
#endif
		}

		// DV raises these inside TrainCar.Load/UnloadExternalInteractables, each time the
		// player comes near. A throw would skip later subscribers and fail DV's own call, so
		// the event path logs once per locomotive instead. Setup still calls
		// LoadExternalInteractables directly and lets it throw, so the setup rolls back.
		private bool externalInteractablesFailureLogged;
		private void OnExternalInteractablesLoaded(GameObject externalInteractables)
		{
			try { LoadExternalInteractables(externalInteractables); }
			catch (Exception ex) { ReportExternalInteractablesFailure("loading", ex); }
		}
		private void OnExternalInteractablesUnloading(GameObject externalInteractables)
		{
			try { UnloadExternalInteractables(externalInteractables); }
			catch (Exception ex) { ReportExternalInteractablesFailure("unloading", ex); }
		}
		private void ReportExternalInteractablesFailure(string stage, Exception ex)
		{
			if (externalInteractablesFailureLogged) return;
			externalInteractablesFailureLogged = true;
			Main.Logger.LogException("S282 external controls may be incomplete after an error while " + stage +
				" them; later errors on this locomotive are not logged", ex);
		}

		private Transform lubricatorControlPivot, airValveControl;
		private Vector3 originalLubricatorLabelPosition, originalOilGaugePosition,
			originalLubricatorPivotPosition, originalAirLabelPosition, originalAirControlPosition;

		private static Transform RequireExternalTransform(Transform root, string path)
		{
			var found = root.Find(path);
			if (found == null) throw new InvalidOperationException("S282 external control hierarchy is missing: " + path);
			return found;
		}

		private void LoadExternalInteractables(GameObject externalInteractables)
		{
			if (externalInteractables == null) return;
			var root = externalInteractables.transform;
			// B99's native Button and Rotary controls have no HingeJoint. Move the
			// lubricator's parent pivot so its ratchet/button geometry stays together.
			var label = RequireExternalTransform(root, "LocoS282A_ExternalInteractables_Labels/Lubricator");
			var gauges = RequireExternalTransform(root, "Gauges");
			var pivot = RequireExternalTransform(root, "Interactables/lubricator pivot");
			RequireExternalTransform(pivot, "C_Lubricator");
			var airLabel = RequireExternalTransform(root, "LocoS282A_ExternalInteractables_Labels/AirPump");
			var airControl = RequireExternalTransform(root, "Interactables/C_BrakeCompressor");
			lubricatorLabel = label; lubricatorOilLevel = gauges; lubricatorControlPivot = pivot;
			airValveLabel = airLabel; airValveControl = airControl;
			originalLubricatorLabelPosition = label.localPosition;
			originalOilGaugePosition = gauges.localPosition;
			originalLubricatorPivotPosition = pivot.localPosition;
			originalAirLabelPosition = airLabel.localPosition;
			originalAirControlPosition = airControl.localPosition;
#if B99_ALL_STANDARD
			BindBrakeReleaseHandle(root);
#endif
			UpdateExternalControlPositions();
#if B99_ALL_STANDARD
			RestoreNativeLubricatorAnimation();
			ApplyOilCupMounts();
			ApplyBrakeReleaseMount();
			B99Oilcups.Bind(loco, externalInteractables);
			RefreshBigEndOiling(externalInteractables);
#endif
		}

		private void UpdateExternalControlPositions()
		{
			if (lubricatorControlPivot == null || airValveControl == null) return;
			var oilOffset = currentWA == WheelArrangementType.s282 ? Vector3.zero : lubricator.localPosition;
			var airOffset = currentWA == WheelArrangementType.s282 ? Vector3.zero : airPumpInputPipe.localPosition;
			lubricatorLabel.localPosition = originalLubricatorLabelPosition + oilOffset;
			lubricatorOilLevel.localPosition = originalOilGaugePosition + oilOffset;
			airValveLabel.localPosition = originalAirLabelPosition + airOffset;
#if B99_ALL_STANDARD
			// James, 2 Dec 2026: the air compressor valve flickered; move the jointed controls
			// with their joints and rigidbodies, at rest, as the dynamo (JointAnchorRestoration.MoveJointed).
			int joints = MoveControl(lubricatorControlPivot, originalLubricatorPivotPosition + oilOffset)
				+ MoveControl(airValveControl, originalAirControlPosition + airOffset);
			if (joints > 0) Main.Logger.Log($"External controls: lubricator and air compressor valve moved with {joints} joint anchor(s) at rest.");
			ApplyBrakeReleaseMount();
#else
			lubricatorControlPivot.localPosition = originalLubricatorPivotPosition + oilOffset;
			airValveControl.localPosition = originalAirControlPosition + airOffset;
#endif
		}

#if B99_ALL_STANDARD
		private static int MoveControl(Transform control, Vector3 localTarget) =>
			JointAnchorRestoration.MoveJointed(control, control.parent != null
				? control.parent.TransformVector(localTarget - control.localPosition)
				: localTarget - control.localPosition);
#endif

		private void UnloadExternalInteractables(GameObject externalInteractables)
		{
			try
			{
#if B99_ALL_STANDARD
				ClearBigEndCups(externalInteractables);
#endif
			}
			finally
			{
				// The prefab instance is destroyed next; never keep its transforms.
				lubricatorLabel = null; lubricatorOilLevel = null; lubricatorControlPivot = null;
				airValveLabel = null; airValveControl = null;
#if B99_ALL_STANDARD
				brakeReleaseHandle = null;
#endif
			}
		}

		private void SetupAir()
		{
			lAirTank = splitLoco.Find("s282a_air_tank_l");
			rAirTank = splitLoco.Find("s282a_air_tank_r");
			airPump = splitLoco.Find("s282a_air_pump");
			airPumpInputPipe = splitLoco.Find("s282a_air_pump_input_pipe");
			airPumpOutputPipe = splitLoco.Find("s282a_air_pump_output_pipe");
		}

		private void SetupFrontBogie()
		{
			//Hide first axle and its support
			frontBogie = transform.Find("Axle_F/bogie_car");
			firstFrontAxle = frontBogie.Find("[axle] 1");
			firstFrontAxleSupport = transform.Find("LocoS282A_Body/Static_LOD0/s282_wheels_front_support");
			firstFrontAxleSupportLOD = transform.Find("LocoS282A_Body/Static_LOD1/s282_wheels_front_support_LOD1");
			firstFrontAxleSupport.gameObject.SetActive(false);
			firstFrontAxleSupportLOD.gameObject.SetActive(false);

			//Stock axle support is actually misaligned by 0.03m, this sets it to the correct position
			firstFrontAxleSupport.localPosition = new Vector3(0, 0.38f, 10.54f);
			firstFrontAxleSupportLOD.localPosition = new Vector3(0, 0.38f, 10.55f);

			//rename front axles to something reasonable
			Transform driveAxleTransform = null;
			int driveAxleCounter = 0;
			for (int i = 0; i < frontBogie.transform.childCount; i++)
			{
				if (frontBogie.transform.GetChild(i).localPosition.z > 2.4)
				{//if the ith front axle is the first front axle, grab it
					firstFrontAxle = frontBogie.transform.GetChild(i);
					firstFrontAxle.gameObject.name = "[axle] 1";
					firstFrontAxle.localPosition = new Vector3(firstFrontAxle.localPosition.x, 0.36f, firstFrontAxle.localPosition.z);
				}
				else
				{//while we're here, grab the extra drive axles and rename them so we can easily access them later
					driveAxleTransform = frontBogie.GetChild(i);
					driveAxleTransform.gameObject.name = $"[axle] drive {driveAxleCounter}";
					driveAxleCounter++;
				}
			}
			driveAxle1 = frontBogie.Find("[axle] drive 0");
			driveAxle2 = frontBogie.Find("[axle] drive 1");

			//Generate the second front axle
			GameObject secondFrontAxleGO = Instantiate(firstFrontAxle.gameObject, firstFrontAxle.parent);
			secondFrontAxleGO.SetActive(false);
			secondFrontAxleGO.name = "[axle] 2";
			secondFrontAxle = secondFrontAxleGO.transform;
			secondFrontAxle.localPosition = new Vector3(0, 0.36f, 1.45f);
			secondFrontAxle.Find("axleF_modelLOD1").gameObject.SetActive(false);

			//also generate the wheel support for the second front axle
			secondFrontAxleSupport = Instantiate(firstFrontAxleSupport.gameObject, firstFrontAxleSupport.parent).transform;
			secondFrontAxleSupport.gameObject.SetActive(false);
			secondFrontAxleSupport.gameObject.name = "s282_wheels_front_support_2";
			secondFrontAxleSupport.localPosition = new Vector3(0, 0.38f, 9.44f);
			secondFrontAxleSupportLOD = Instantiate(firstFrontAxleSupportLOD.gameObject, firstFrontAxleSupportLOD.parent).transform;
			secondFrontAxleSupportLOD.gameObject.SetActive(false);
			secondFrontAxleSupportLOD.gameObject.name = "s282_wheels_front_support_2_LOD1";
			secondFrontAxleSupportLOD.localPosition = new Vector3(0, 0.38f, 9.45f);
			
			//get the second front axle to rotate
			WheelRotationViaCode[] wheelRotaters = loco.transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>();
			foreach (WheelRotationViaCode wheelRotater in wheelRotaters)
			{
				if (wheelRotater.wheelRadius == 0.355f)
				{
					wheelRotater.transformsToRotate = wheelRotater.transformsToRotate.Append(secondFrontAxle.transform).ToArray();
				}
			}
		}

		//Should be run after SetupRearBogie()
		private void SetupDrivers()
		{
			steamEngine = GetComponent<SimController>().simFlow.OrderedSimComps.OfType<ReciprocatingSteamEngine>().First();

			driveL = transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain L");
			driveR = transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain R");
			if (driveL == null || driveR == null)
				throw new InvalidOperationException("S282 native left/right drivetrain roots were not found.");

			//I refuse to use Altfuture's names for the valve gear parts
			lCrosshead = driveL.Find("s282_mech_push_rod");
			rCrosshead = driveR.Find("s282_mech_push_rod");

			lfAnimator = driveL.GetComponent<Animator>();
			rfAnimator = driveR.GetComponent<Animator>();
			lfDefaultAnimatorCtrl = lfAnimator.runtimeAnimatorController;
			rfDefaultAnimatorCtrl = rfAnimator.runtimeAnimatorController;
#if B99_ALL_STANDARD
			CacheNativeQuartering();
#endif
			leftReachRod = driveL.Find("s282_mech_cutoff_rod");
			rightReachRod = driveR.Find("s282_mech_cutoff_rod");
#if B99_ALL_STANDARD
			CacheHiddenLinkageFrames();
#endif

			firstLeftDriveWheel = driveL.Find("s282_wheels_driving_1");
			firstRightDriveWheel = driveR.Find("s282_wheels_driving_1");

			secondLeftDriveWheel = driveL.Find("s282_wheels_driving_2");
			secondRightDriveWheel = driveR.Find("s282_wheels_driving_2");

			thirdLeftDriveWheel = driveL.Find("s282_wheels_driving_3");
			thirdRightDriveWheel = driveR.Find("s282_wheels_driving_3");

			fourthLeftDriveWheel = driveL.Find("s282_wheels_driving_4");
			fourthRightDriveWheel = driveR.Find("s282_wheels_driving_4");

			//generate the fifth drive axle
			fifthLeftDriveWheel = Instantiate(fourthLeftDriveWheel.gameObject, fourthLeftDriveWheel.parent).transform;
			fifthRightDriveWheel = Instantiate(fourthRightDriveWheel.gameObject, fourthRightDriveWheel.parent).transform;
			fifthLeftDriveWheel.gameObject.name = "s282_wheels_driving_5";
			fifthRightDriveWheel.gameObject.name = "s282_wheels_driving_5";
			fifthLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 1.65f);
			fifthRightDriveWheel.localPosition = new Vector3(0, 0.71f, 1.65f);

			//hide fifth drive axle LODs
			fifthLeftDriveWheel.transform.GetChild(0).gameObject.SetActive(false);
			fifthRightDriveWheel.transform.GetChild(0).gameObject.SetActive(false);

			//generate the sixth drive axle
			sixthLeftDriveWheel = Instantiate(fourthLeftDriveWheel.gameObject, fourthLeftDriveWheel.parent).transform;
			sixthRightDriveWheel = Instantiate(fourthRightDriveWheel.gameObject, fourthRightDriveWheel.parent).transform;
			sixthLeftDriveWheel.gameObject.name = "s282_wheels_driving_6";
			sixthRightDriveWheel.gameObject.name = "s282_wheels_driving_6";
			sixthLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 0.1f);
			sixthRightDriveWheel.localPosition = new Vector3(0, 0.71f, 0.1f);

			//hide sixth drive axle LODs
			sixthLeftDriveWheel.transform.GetChild(0).gameObject.SetActive(false);
			sixthRightDriveWheel.transform.GetChild(0).gameObject.SetActive(false);

			//get fifth and sixth drive axle to rotate
			fifthLeftDriveWheel.gameObject.AddComponent<PoweredWheelRotater>().Init(fourthLeftDriveWheel.gameObject);
			fifthRightDriveWheel.gameObject.AddComponent<PoweredWheelRotater>().Init(fourthRightDriveWheel.gameObject);
			sixthLeftDriveWheel.gameObject.AddComponent<PoweredWheelRotater>().Init(fourthLeftDriveWheel.gameObject);
			sixthRightDriveWheel.gameObject.AddComponent<PoweredWheelRotater>().Init(fourthRightDriveWheel.gameObject);

			//create driveAxles for fifth and sixth axles
			driveAxle5 = Instantiate(driveAxle4.gameObject, rearBogie).transform;
			driveAxle5.gameObject.name = "[axle] drive 2";
			driveAxle5.localPosition = new Vector3(
				driveAxle5.localPosition.x,
				driveAxle5.localPosition.y,
				3.25f);
			driveAxle6 = Instantiate(driveAxle4.gameObject, frontBogie).transform;
			driveAxle6.gameObject.name = "[axle] drive 3";
			driveAxle6.localPosition = new Vector3(
				driveAxle5.localPosition.x,
				driveAxle5.localPosition.y,
				-0.05f); //TODO: GET THE RIGHT POSITION OF THE SIXTH DRIVE AXLE

			flangedDriver = firstRightDriveWheel.GetComponent<MeshFilter>().sharedMesh;
			blindDriver = secondRightDriveWheel.GetComponent<MeshFilter>().sharedMesh;
			blindDriverBigWeight = thirdRightDriveWheel.GetComponent<MeshFilter>().sharedMesh;

			//duplicate side rods and extend the copies to the fifth axle
			leftSideRod = loco.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain L/s282_mech_wheels_connect");
			rightSideRod = loco.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain R/s282_mech_wheels_connect");
			if (leftSideRod is null)
				Main.Logger.Error("Error: RemoveFifthDriveAxle: leftSideRod not found");
			if (rightSideRod is null)
				Main.Logger.Error("Error: RemoveFifthDriveAxle: rightSideRod not found");
			leftFiveAxleSideRod = Instantiate(leftSideRod.gameObject, leftSideRod).transform;
			rightFiveAxleSideRod = Instantiate(rightSideRod.gameObject, rightSideRod).transform;
			leftFiveAxleSideRod.gameObject.SetActive(false);
			rightFiveAxleSideRod.gameObject.SetActive(false);
			leftFiveAxleSideRod.transform.localPosition = new Vector3(0.003f, 0.004f, -3.1f);
			leftFiveAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);
			rightFiveAxleSideRod.transform.localPosition = new Vector3(0.003f, 0.004f, -3.1f);
			rightFiveAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);

			//hide siderod LODs
			leftFiveAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rightFiveAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);

			//create rear side rods for 12-coupled locomotives
			leftSixAxleSideRod = Instantiate(leftSideRod.gameObject, leftSideRod).transform;
			rightSixAxleSideRod = Instantiate(rightSideRod.gameObject, rightSideRod).transform;
			leftSixAxleSideRod.gameObject.SetActive(false);
			rightSixAxleSideRod.gameObject.SetActive(false);
			leftSixAxleSideRod.transform.localPosition = new Vector3(-0.003f, -0.004f, -3.1f);
			leftSixAxleSideRod.transform.localEulerAngles = new Vector3(0, 0, 180);
			rightSixAxleSideRod.transform.localPosition = new Vector3(-0.003f, -0.004f, -3.1f);
			rightSixAxleSideRod.transform.localEulerAngles = new Vector3(0, 0, 180);

			//hide siderod LODs
			leftSixAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rightSixAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);


			//create side rods for 6-coupled locomotives
			lfThreeAxleSideRod = Instantiate(leftSideRod.gameObject, leftSideRod).transform;
			rfThreeAxleSideRod = Instantiate(rightSideRod.gameObject, rightSideRod).transform;
			lfThreeAxleSideRod.gameObject.SetActive(false);
			rfThreeAxleSideRod.gameObject.SetActive(false);
			lfThreeAxleSideRod.transform.localPosition = new Vector3(0, 0, -3.11f);
			lfThreeAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);
			rfThreeAxleSideRod.transform.localPosition = new Vector3(0, 0, -3.11f);
			rfThreeAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);

			lrThreeAxleSideRod = Instantiate(leftSideRod.gameObject, leftSideRod).transform;
			rrThreeAxleSideRod = Instantiate(rightSideRod.gameObject, rightSideRod).transform;
			lrThreeAxleSideRod.gameObject.SetActive(false);
			rrThreeAxleSideRod.gameObject.SetActive(false);
			lrThreeAxleSideRod.transform.localPosition = new Vector3(0, 0, 0);
			lrThreeAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);
			lrThreeAxleSideRod.localScale = new Vector3(1, 1, -1);
			rrThreeAxleSideRod.transform.localPosition = new Vector3(0, 0, 0);
			rrThreeAxleSideRod.transform.localEulerAngles = new Vector3(0, 180, 0);
			rrThreeAxleSideRod.localScale = new Vector3(1, 1, -1);

			//hide siderod LODs
			lfThreeAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rfThreeAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			lrThreeAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rrThreeAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);

			//create side rods for 4-coupled locomotives
			leftTwoAxleSideRod = Instantiate(leftSideRod.gameObject, leftSideRod).transform;
			rightTwoAxleSideRod = Instantiate(rightSideRod.gameObject, rightSideRod).transform;
			leftTwoAxleSideRod.gameObject.SetActive(false);
			rightTwoAxleSideRod.gameObject.SetActive(false);
			leftTwoAxleSideRod.localPosition = new Vector3(0, 0, -1.38f);
			leftTwoAxleSideRod.localEulerAngles = new Vector3(0, 0, 180);
			rightTwoAxleSideRod.localPosition = new Vector3(0, 0, -1.38f);
			rightTwoAxleSideRod.localEulerAngles = new Vector3(0, 0, 180);

			//hide siderod LODs
			leftTwoAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rightTwoAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);

			//get rid of all the extra valve gear that we accidentally copied when cloning siderods
			ClearSideRodChildren(leftTwoAxleSideRod);
			ClearSideRodChildren(rightTwoAxleSideRod);

			//create side rods for 4-coupled locomotives
			//hide siderod LODs
			leftTwoAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);
			rightTwoAxleSideRod.transform.Find("s282_mech_wheels_connect_LOD1").gameObject.SetActive(false);

			//get rid of all the extra valve gear that we accidentally copied when cloning siderods
			ClearSideRodChildren(lfThreeAxleSideRod);
			ClearSideRodChildren(rfThreeAxleSideRod);
			ClearSideRodChildren(lrThreeAxleSideRod);
			ClearSideRodChildren(rrThreeAxleSideRod);

			ClearSideRodChildren(leftFiveAxleSideRod);
			ClearSideRodChildren(rightFiveAxleSideRod);

			ClearSideRodChildren(leftSixAxleSideRod);
			ClearSideRodChildren(rightSixAxleSideRod);

			//alter siderod mesh to fix gap between last and second-to-last axle on 10-coupled and 12-coupled engines
			MeshFilter leftTwoSideRodMeshfilter = leftTwoAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter rightTwoSideRodMeshfilter = rightTwoAxleSideRod.GetComponent<MeshFilter>();

			MeshFilter lfThreeSideRodMeshfilter = lfThreeAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter rfThreeSideRodMeshfilter = rfThreeAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter lrThreeSideRodMeshfilter = lrThreeAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter rrThreeSideRodMeshfilter = rrThreeAxleSideRod.GetComponent<MeshFilter>();

			MeshFilter leftFiveSideRodMeshfilter = leftFiveAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter rightFiveSideRodMeshfilter = rightFiveAxleSideRod.GetComponent<MeshFilter>();

			MeshFilter leftSixSideRodMeshfilter = leftSixAxleSideRod.GetComponent<MeshFilter>();
			MeshFilter rightSixSideRodMeshfilter = rightSixAxleSideRod.GetComponent<MeshFilter>();


			leftTwoSideRodMeshfilter.sharedMesh = MeshFinder.Instance.TwoAxleSideRodMesh;
			rightTwoSideRodMeshfilter.sharedMesh = MeshFinder.Instance.TwoAxleSideRodMesh;

			lfThreeSideRodMeshfilter.sharedMesh = MeshFinder.Instance.ThreeAxleSideRodMesh;
			rfThreeSideRodMeshfilter.sharedMesh = MeshFinder.Instance.ThreeAxleSideRodMesh;
			lrThreeSideRodMeshfilter.sharedMesh = MeshFinder.Instance.ThreeAxleSideRodMesh;
			rrThreeSideRodMeshfilter.sharedMesh = MeshFinder.Instance.ThreeAxleSideRodMesh;

			leftFiveSideRodMeshfilter.sharedMesh = MeshFinder.Instance.FiveSixAxleSideRodMesh; 
			rightFiveSideRodMeshfilter.sharedMesh = MeshFinder.Instance.FiveSixAxleSideRodMesh;

			leftSixSideRodMeshfilter.sharedMesh = MeshFinder.Instance.FiveSixAxleSideRodMesh;
			rightSixSideRodMeshfilter.sharedMesh = MeshFinder.Instance.FiveSixAxleSideRodMesh;

			leftMainRod = leftSideRod.Find("s282_mech_push_rod_to_connect");
			rightMainRod = rightSideRod.Find("s282_mech_push_rod_to_connect");
			mainRod = leftMainRod.GetComponent<MeshFilter>().sharedMesh;
			leftCrosshead = driveL.Find("s282_mech_push_rod");
			rightCrosshead = driveR.Find("s282_mech_push_rod");

			//Setup the brake calipers
			splitLoco = transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)");
			rightFirstBrakeCaliper = splitLoco.Find("s282a_caliper_r_1");
			
			rightSecondBrakeCaliper = splitLoco.Find("s282a_caliper_r_2");

			rightThirdBrakeCaliper = splitLoco.Find("s282a_caliper_r_3");

			rightFourthBrakeCaliper = splitLoco.Find("s282a_caliper_r_4");
			rightFifthBrakeCaliper = Instantiate(rightThirdBrakeCaliper.gameObject, splitLoco).transform;
			rightSixthBrakeCaliper = Instantiate(rightThirdBrakeCaliper.gameObject, splitLoco).transform;
			leftFirstBrakeCaliper = splitLoco.Find("s282a_caliper_l_1");
			leftSecondBrakeCaliper = splitLoco.Find("s282a_caliper_l_2");
			leftThirdBrakeCaliper = splitLoco.Find("s282a_caliper_l_3");
			leftFourthBrakeCaliper = splitLoco.Find("s282a_caliper_l_4");
			leftFifthBrakeCaliper = Instantiate(leftThirdBrakeCaliper.gameObject, splitLoco).transform;
			leftSixthBrakeCaliper = Instantiate(leftThirdBrakeCaliper.gameObject, splitLoco).transform;

			rightFifthBrakeCaliper.gameObject.name = "s282a_caliper_r_5";
			leftFifthBrakeCaliper.gameObject.name = "s282a_caliper_l_5";
			rightSixthBrakeCaliper.gameObject.name = "s282a_caliper_r_6";
			leftSixthBrakeCaliper.gameObject.name = "s282a_caliper_l_6";

			rightBrakeShoes = driveR.Find("s282a_brake_shoes(Clone)");
			leftBrakeShoes = driveL.Find("s282a_brake_shoes(Clone)");

			rightFirstBrakeShoe = rightBrakeShoes.Find("s282a_brake_shoe_1");
			leftFirstBrakeShoe = leftBrakeShoes.Find("s282a_brake_shoe_1");
			rightSecondBrakeShoe = rightBrakeShoes.Find("s282a_brake_shoe_2");
			leftSecondBrakeShoe = leftBrakeShoes.Find("s282a_brake_shoe_2");
			rightThirdBrakeShoe = rightBrakeShoes.Find("s282a_brake_shoe_3");
			leftThirdBrakeShoe = leftBrakeShoes.Find("s282a_brake_shoe_3");
			rightFourthBrakeShoe = rightBrakeShoes.Find("s282a_brake_shoe_4");
			leftFourthBrakeShoe = leftBrakeShoes.Find("s282a_brake_shoe_4");
			
			if (rightFirstBrakeShoe is null)
			{
				Main.Logger.Error("First right brake shoe is null");
			}

			rightFifthBrakeShoe = Instantiate(rightFirstBrakeShoe.gameObject, rightBrakeShoes).transform;
			leftFifthBrakeShoe = Instantiate(rightFirstBrakeShoe.gameObject, leftBrakeShoes).transform;
			rightSixthBrakeShoe = Instantiate(rightFirstBrakeShoe.gameObject, rightBrakeShoes).transform;
			leftSixthBrakeShoe = Instantiate(rightFirstBrakeShoe.gameObject, leftBrakeShoes).transform;


			rightFifthBrakeShoe.gameObject.name = "s282a_brake_shoe_5";
			leftFifthBrakeShoe.gameObject.name = "s282a_brake_shoe_5";
			rightSixthBrakeShoe.gameObject.name = "s282a_brake_shoe_6";
			leftSixthBrakeShoe.gameObject.name = "s282a_brake_shoe_6";

			//Add brake shoes to BrakesOverheatingController to make them glow
			BrakesOverheatingController brakesOverheatingController = GetComponent<BrakesOverheatingController>();
			var brakeRenderers = brakesOverheatingController.brakeRenderers.ToList();
			brakeRenderers.Add(rightFifthBrakeShoe.GetComponent<MeshRenderer>());
			brakeRenderers.Add(leftFifthBrakeShoe.GetComponent<MeshRenderer>());
			brakeRenderers.Add(rightSixthBrakeShoe.GetComponent<MeshRenderer>());
			brakeRenderers.Add(leftSixthBrakeShoe.GetComponent<MeshRenderer>());
			brakesOverheatingController.brakeRenderers = brakeRenderers.ToArray();

			//Generate sparks for 5th and 6th drive axles.
			//In locomotives with less drive axles, we hide the uneeded spark transforms.
			Transform wheelSparks = loco.transform.Find("LocoS282A_Particles/[wheel sparks]");
			if (wheelSparks is null)
			{
				throw new InvalidOperationException("S282 [wheel sparks] hierarchy was not found.");
			}

			//In vanilla DV, sparks spawn too low. This patches that.
			//The "z=0.64" is in vanilla DV, this just changes the y coordinate
			wheelSparks.localPosition = new Vector3(0, 0.05f, 0.64f);
			WheelslipSparksController wheelslipSparks = wheelSparks.GetComponent<WheelslipSparksController>();
			WheelSlideSparksController wheelSlideSparks = wheelSparks.GetComponent<WheelSlideSparksController>();

			//Altfuture's naming for wheel sparks sucks. I refuse to use their names for these.
			spark1L = wheelSparks.Find("spark7");
			spark2L = wheelSparks.Find("spark5");
			spark3L = wheelSparks.Find("spark3");
			spark4L = wheelSparks.Find("spark1");
			spark1R = wheelSparks.Find("spark8");
			spark2R = wheelSparks.Find("spark6");
			spark3R = wheelSparks.Find("spark4");
			spark4R= wheelSparks.Find("spark2");

			//we don't bother setting positions here; that will be done in Remove5thAnd6thDriveAxle()
			spark5L = new GameObject("spark9").transform;
			spark5L.SetParent(wheelSparks);
			spark5L.localEulerAngles = Vector3.zero;
			spark5L.gameObject.SetActive(false);

			spark5R = new GameObject("spark10").transform;
			spark5R.gameObject.SetActive(false);
			spark5R.SetParent(wheelSparks);
			spark5R.localEulerAngles = Vector3.zero;

			spark6L = new GameObject("spark11").transform;
			spark6L.gameObject.SetActive(false);
			spark6L.SetParent(wheelSparks);
			spark6L.localEulerAngles = Vector3.zero;

			spark6R = new GameObject("spark12").transform;
			spark6R.gameObject.SetActive(false);
			spark6R.SetParent(wheelSparks);
			spark6R.localEulerAngles = Vector3.zero;

			WheelslipSparksController.WheelSparksDefinition axle5Sparks = new()
			{
				poweredWheel = driveAxle5.GetComponent<PoweredWheel>(),
				sparksLeftAnchor = spark5L,
				sparksRightAnchor = spark5R
			};
			axle5Sparks.Init();
			WheelslipSparksController.WheelSparksDefinition axle6Sparks = new()
			{
				poweredWheel = driveAxle6.GetComponent<PoweredWheel>(),
				sparksLeftAnchor = spark6L,
				sparksRightAnchor = spark6R
			};
			axle6Sparks.Init();

			if (wheelslipSparks is not null)
			{
				wheelslipSparks.wheelSparks = wheelslipSparks.wheelSparks
					.Append(axle5Sparks)
					.Append(axle6Sparks)
					.ToArray();
			}
			if (wheelSlideSparks is not null)
			{
				//Main.Logger.Log("Adding wheel slide sparks to 10-coupled S282");
				wheelSlideSparks.sparkAnchors = wheelSlideSparks.sparkAnchors
					.Append(spark5L)
					.Append(spark5R)
					.Append(spark6L)
					.Append(spark6R)
					.ToArray();
				wheelSlideSparks.sparks = null;
			}

		}

		/* Clears all the given side rod's children except the mesh we need
		 * 
		 * When we clone the new side rods, we clone a bunch of extra valve gear.
		 * This helper function gets rid of the extra valve gear we don't need to clone.
		 */
		private static void ClearSideRodChildren(Transform sideRod)
		{
			for (int i = 0; i < sideRod.childCount; i++)
			{
				GameObject child = sideRod.GetChild(i).gameObject;
				//kill all the children except our favorite
				if (!child.name.Equals("s282_mech_wheels_connect_LOD1"))
				{
					UnityEngine.Object.DestroyImmediate(child);
					i--; //gotta offset i because we deleted an object
				}
			}
		}

		private void SetupRearBogie()
		{
			//generate the rear axle supports

			rearBogie = loco.transform.Find("Axle_R/bogie_car");

			Transform driveAxleTransform;
			int driveAxleCounter = 0;

			//rename rear axles to something reasonable
			for (int i = 0; i < rearBogie.childCount; i++)
			{
				if (rearBogie.GetChild(i).localPosition.z < -2.4f)
				{//if the ith rear axle is the rear front axle, grab it
					firstRearAxle = rearBogie.GetChild(i);
					firstRearAxle.gameObject.name = "[axle] 1";
				}
				else
				{//while we're here, grab the extra drive axles and rename them so we can easily access them later
					driveAxleTransform = rearBogie.GetChild(i);
					driveAxleTransform.gameObject.name = $"[axle] drive {driveAxleCounter}";
					driveAxleCounter++;
				}
			}

			driveAxle3 = rearBogie.Find("[axle] drive 0");
			driveAxle4 = rearBogie.Find("[axle] drive 1");

			firstRearAxle.localPosition = new Vector3(firstRearAxle.localPosition.x, 0.53f, firstRearAxle.localPosition.z);
			firstRearAxle.localScale = new Vector3(1, 0.92f, 0.92f);

			//generate second and third axle
			secondRearAxle = Instantiate(firstFrontAxle, rearBogie).transform;
			secondRearAxle.gameObject.SetActive(false);
			secondRearAxle.gameObject.name = "[axle] 2";
			secondRearAxle.localPosition = new Vector3(0, 0.36f, -1.32f);
			secondRearAxle.transform.Find("axleF_modelLOD1").gameObject.SetActive(false);
			thirdRearAxle = Instantiate(secondRearAxle, rearBogie).transform;
			thirdRearAxle.gameObject.SetActive(false);
			thirdRearAxle.gameObject.name = "[axle] 3";
			thirdRearAxle.localPosition = new Vector3(0, 0.36f, -2.52f);
			thirdRearAxle.transform.Find("axleF_modelLOD1").gameObject.SetActive(false);

			//also generate the second and third axle supports
			secondRearAxleSupport = Instantiate(firstFrontAxleSupport.gameObject, firstFrontAxleSupport.parent).transform;
			secondRearAxleSupport.gameObject.name = "s282_wheels_rear_support_1";
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.38f, 9.44f);
			secondRearAxleSupport.transform.localScale = new Vector3(1f, 1.6f, 1f);
			/*secondRearAxleSupportLOD = UnityEngine.Object.Instantiate(firstFrontAxleSupportLOD, firstFrontAxleSupportLOD.transform.parent);
			secondRearAxleSupportLOD.name = "s282_wheels_rear_support_1_LOD1";
			secondRearAxleSupportLOD.transform.localPosition = new Vector3(0, 0.38f, 9.45f);
			secondRearAxleSupportLOD.transform.localScale = new Vector3(1f, 1.6f, 1f);*/
			/*thirdRearAxleSupport = UnityEngine.Object.Instantiate(firstFrontAxleSupport, firstFrontAxleSupport.transform.parent);
			thirdRearAxleSupport.name = "s282_wheels_rear_support_2";
			thirdRearAxleSupport.transform.localPosition = new Vector3(0, 0.38f, 9.44f);
			thirdRearAxleSupportLOD = UnityEngine.Object.Instantiate(firstFrontAxleSupportLOD, firstFrontAxleSupportLOD.transform.parent);
			thirdRearAxleSupportLOD.name = "s282_wheels_rear_support_2_LOD1";
			thirdRearAxleSupportLOD.transform.localPosition = new Vector3(0, 0.38f, 9.45f);*/

			//make wheels rotate
			WheelRotationViaCode[] wheelRotaters = loco.transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>();
			foreach (WheelRotationViaCode wheelRotater in wheelRotaters)
			{
				if (wheelRotater.wheelRadius == 0.355f)
				{
					wheelRotater.transformsToRotate
						= wheelRotater.transformsToRotate
						.Append(secondRearAxle)
						.Append(thirdRearAxle)
						.ToArray();
				}
				else if (wheelRotater.wheelRadius == 0.575f)
				{
					wheelRotater.wheelRadius = 0.529f;
					/*wheelRotater.transformsToRotate = wheelRotater.transformsToRotate
						.Append(firstRearAxle)
						.ToArray();*/
				}
			}
		}

		public void SwitchWheelArrangementRandom()
		{
			if (ArrangementSettings.RandomWAs.Count == 0)
			{
				SwitchWheelArrangement((int)WheelArrangementType.s282);
				return;
			}
			int wa = rand.Next(ArrangementSettings.RandomWAs.Count);
			SwitchWheelArrangement((int) ArrangementSettings.RandomWAs[wa]);
		}

		public void SwitchWheelArrangement(int wa)
		{
#if B99_STAGE2 || B99_ALL_STANDARD
			TrySwitchStage2(wa);
			return;
#else
			wa = WheelArrangement.NormalizeSavedId(wa);
			//Was having some issues with multiple requests coming in at once for the same
			//loco. This will hopefully stop that from happening.
			if (skipWheelArrangementChange)
				return;
			skipWheelArrangementChange = true;

			//When reloading a save, a bunch of the transforms go null for some reason.
			//This reloads everything if that happens.
			if (firstLeftDriveWheel is null)
			{
				Start();
			}

			WheelArrangementType oldWA = currentWA;

			WheelArrangementType waType = (WheelArrangementType)wa;
			currentWA = waType;

			Main.Logger.Log($"Switching an S282 from {oldWA} to {waType}");

			derailModifier = (WheelArrangement.NumOfNondrivenWheels[(int)currentWA]
				- WheelArrangement.NumOfNondrivenWheels[(int)WheelArrangementType.s282])
				/ 10.0f;
			Main.Logger.Log("Derail Modifier: " + derailModifier);

			ArrangementSaveManager.SetWheelArrangement(loco, waType);

			HideLeadingWheels();
			ResetBody();
			ResetToFourCoupled();
			HideTrailingWheels();

			FixExplodedModel();

			// James, 22 Nov 2026: the 0-x-x keep the stock pilot, steps and front
			// handrail (BodyPhysicsProfile.PilotOffset); nothing to undo here.

			//select leading axle configuration
			switch (waType)
			{
				case WheelArrangementType.s080:
				case WheelArrangementType.s082:
				case WheelArrangementType.s084:
				case WheelArrangementType.s0100:
				case WheelArrangementType.s0102:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s0120:
					break;
				case WheelArrangementType.s280:
				case WheelArrangementType.s282:
				case WheelArrangementType.s284:
				case WheelArrangementType.s280Big:
				case WheelArrangementType.s282Big:
				case WheelArrangementType.s284Big:
				case WheelArrangementType.s2100:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s2120:
				case WheelArrangementType.s2122:
					ShowTwoLeadingWheels();
					break;
				case WheelArrangementType.s4100:
				case WheelArrangementType.s4102:
				case WheelArrangementType.s4104:
				case WheelArrangementType.s4122:
				case WheelArrangementType.s482Big:
				//case WheelArrangementType.s4664:
					ShowFourLeadingWheels();
					break;

				case WheelArrangementType.s404:
				case WheelArrangementType.s440:
				case WheelArrangementType.s442:
				case WheelArrangementType.s444:
				case WheelArrangementType.s460:
				case WheelArrangementType.s462:
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch:
				case WheelArrangementType.s464:
				case WheelArrangementType.s480:
				case WheelArrangementType.s482:
				case WheelArrangementType.s484:
					ShowProper4LeadingWheels();
					break;
				default:
					break;
			};

			//select drive axle configuration
			switch (waType)
			{
				case WheelArrangementType.s404:
					ShowNoDrivers();
					break;
				case WheelArrangementType.s440:
				case WheelArrangementType.s442:
				case WheelArrangementType.s444:
					Show4Drivers();
					break;
				case WheelArrangementType.s460:
				case WheelArrangementType.s462:
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch:
				case WheelArrangementType.s464:
					Show6Drivers();
					break;
				case WheelArrangementType.s280Big:
				case WheelArrangementType.s282Big:
				case WheelArrangementType.s284Big:
				case WheelArrangementType.s482Big:
					Show8BigDrivers();
					break;
				case WheelArrangementType.s080:
				case WheelArrangementType.s082:
				case WheelArrangementType.s084:
				case WheelArrangementType.s280:
				case WheelArrangementType.s282:
				case WheelArrangementType.s284:
					if (!ArrangementSettings.show8CoupledValveGear)
					{
						HideValveGear();
					}
					break;
				case WheelArrangementType.s480:
				case WheelArrangementType.s482:
				case WheelArrangementType.s484:
					Show8RearDrivers();
					break;
				case WheelArrangementType.s0100:
				case WheelArrangementType.s0102:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s2100:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s4100:
				case WheelArrangementType.s4102:
				case WheelArrangementType.s4104:
					Show10Drivers();
					break;
				case WheelArrangementType.s0120:
				case WheelArrangementType.s2120:
				case WheelArrangementType.s2122:
				case WheelArrangementType.s4122:
					Show12SmallDrivers();
					break;


				default:
					break;
			};

			//select trailing axle configuration
			switch (waType)
			{
			//two trailing wheels:
				case WheelArrangementType.s442:
					switch (ArrangementSettings.x42Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsFor4CoupledVanilla();
							break;
						case Settings.X82Options.small_wheels:
							ShowTwoTrailingWheelsFor4Coupled();
							break;
						case Settings.X82Options.small_wheels_alternate:
							ShowTwoTrailingWheelsFor4CoupledAlternate();
							break;
					}
					break;
				case WheelArrangementType.s462:
					switch (ArrangementSettings.x62Options)
					{
						case Settings.X102Options.vanilla:
							ShowTwoTrailingWheelsFor6CoupledVanilla();
							break;
						case Settings.X102Options.small_wheels:
							ShowTwoTrailingWheelsFor6Coupled();
							break;
					}
					break;
				case WheelArrangementType.s082:
				case WheelArrangementType.s282:
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsVanilla();
							break;
						case Settings.X82Options.small_wheels:
							ShowTwoTrailingWheels();
							break;
						case Settings.X82Options.small_wheels_alternate:
							ShowTwoTrailingWheelsAlternate();
							break;
					}
					break;
				case WheelArrangementType.s482Big:
				case WheelArrangementType.s282Big: //don't want the alternate position for large drivers
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsVanilla();
							break;
						default:
							ShowTwoTrailingWheels();
							break;
					}
					break;
				case WheelArrangementType.s482:
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsFor10CoupledVanilla();
							break;
						case Settings.X82Options.small_wheels:
							ShowTwoTrailingWheelsFor482();
							break;
					}
					break;
				case WheelArrangementType.s0102:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s4102:
					switch (ArrangementSettings.x102Options)
					{
						case Settings.X102Options.vanilla:
							ShowTwoTrailingWheelsFor10CoupledVanilla();
							break;
						case Settings.X102Options.small_wheels:
							ShowTwoTrailingWheelsFor10Coupled();
							break;
					}
					break;
				case WheelArrangementType.s2122:
				case WheelArrangementType.s4122:
					ShowTwoTrailingWheelsFor12Coupled();
					// James, 16 Dec 2026: clear the Delta truck from the last driver; Delta grows to match.
					foreach (var part in new[] { secondRearAxle, secondRearAxleSupport })
						part.localPosition += Vector3.back * BodyPhysicsProfile.TwelveTrailingSetbackM;
					break;

				//four trailing wheels:
				case WheelArrangementType.s444:
					ShowFourTrailingWheelsFor4Coupled();
					break;
				case WheelArrangementType.s404:
				case WheelArrangementType.s084:
				case WheelArrangementType.s284:
					ShowFourTrailingWheels();
					break;
				case WheelArrangementType.s284Big:
					ShowFourTrailingWheelsForBig8Coupled();
					break;
				case WheelArrangementType.s464:
				case WheelArrangementType.s484:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s4104:
					ShowFourTrailingWheelsFor10Coupled();
					break;
				default:
					break;
			};

			//setting this to -1 forces an update based on the number of axles in each Bogie.axles
			loco.numberOfAxles = -1;

			//setting these to null forces an update based on the number of [axle]s in each Bogie
			loco.transform.Find("Axle_F").GetComponent<Bogie>().axles = null;
			loco.transform.Find("Axle_R").GetComponent<Bogie>().axles = null;

			//reset audio sources for both bogies
			Transform interior = loco.interior;
			if (interior is null)
			{
				skipWheelArrangementChange = false;
				return;
			}

			valveGearMechanism = interior.Find("LocoS282A_Audio(Clone)/[sim] Engine/ValveGearMechanism");

			Transform carBaseAudioModules = interior.Find("LocoS282A_Audio(Clone)/CarBaseAudioModules");
			if (carBaseAudioModules is null)
			{
				skipWheelArrangementChange = false;
				return;
			}
			CarRollingAudioModule carRollingAudioModule = carBaseAudioModules.GetComponent<CarRollingAudioModule>();
			if (carRollingAudioModule is null || carRollingAudioModule.car is null)
			{
				skipWheelArrangementChange = false;
				return;
			}
			carRollingAudioModule.ResetJointSoundValues();

			skipWheelArrangementChange = false;
#endif
		}


		private void ApplyLegacyGeometry(int wa)
		{
			WheelArrangementType oldWA = currentWA;

			WheelArrangementType waType = (WheelArrangementType)wa;
			currentWA = waType;

#if !B99_ALL_STANDARD
			// Stage 3 logs the switch in TrySwitchConventional: by this point it
			// has restored stock (currentWA = s282), so oldWA would always read s282.
			Main.Logger.Log($"Switching an S282 from {oldWA} to {waType}");
#endif

			derailModifier = (WheelArrangement.NumOfNondrivenWheels[(int)currentWA]
				- WheelArrangement.NumOfNondrivenWheels[(int)WheelArrangementType.s282])
				/ 10.0f;
#if !B99_ALL_STANDARD
			// Stage 3 excludes ChangeDerailThreshold, so the modifier is not applied there.
			Main.Logger.Log("Derail Modifier: " + derailModifier);
#endif



			HideLeadingWheels();
			ResetBody();
			ResetToFourCoupled(); 
			HideTrailingWheels();


			
			// James, 22 Nov 2026: the 0-x-x keep the stock pilot, steps and front
			// handrail (BodyPhysicsProfile.PilotOffset); nothing to undo here.

			//select leading axle configuration
			switch (waType)
			{
				case WheelArrangementType.s080:
				case WheelArrangementType.s082:
				case WheelArrangementType.s084:
				case WheelArrangementType.s0100:
				case WheelArrangementType.s0102:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s0120:
					break;
				case WheelArrangementType.s260:
				case WheelArrangementType.s262:
				case WheelArrangementType.s282T: case WheelArrangementType.s264T: case WheelArrangementType.s264:
				case WheelArrangementType.s240:
				case WheelArrangementType.s222:
				case WheelArrangementType.s280:
				case WheelArrangementType.s282:
				case WheelArrangementType.s284:
				case WheelArrangementType.s280Big:
				case WheelArrangementType.s282Big:
				case WheelArrangementType.s284Big:
				case WheelArrangementType.s2100:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s2120:
				case WheelArrangementType.s2122:
					ShowTwoLeadingWheels();
					break;
				case WheelArrangementType.s4100:
				case WheelArrangementType.s4102:
				case WheelArrangementType.s4104:
				case WheelArrangementType.s4122:
				case WheelArrangementType.s482Big:
				//case WheelArrangementType.s4664:
					ShowFourLeadingWheels();
					break;

				case WheelArrangementType.s404:
				case WheelArrangementType.s440:
				case WheelArrangementType.s442:
				case WheelArrangementType.s444:
				case WheelArrangementType.s460:
				case WheelArrangementType.s462:
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch:
				case WheelArrangementType.s464:
				case WheelArrangementType.s480:
				case WheelArrangementType.s482:
				case WheelArrangementType.s484:
				case WheelArrangementType.s422: // Stirling bogie; StirlingCarryingGeometry places both axles
					ShowProper4LeadingWheels();
					break;
				default:
					break;
			};

			//select drive axle configuration
			switch (waType)
			{

				#if B99_ALL_STANDARD
				case WheelArrangementType.s222:
				case WheelArrangementType.s422:
					ApplyGiantSingleDriverPrototype();
					break;
#endif
				case WheelArrangementType.s404:
					ShowNoDrivers();
					break;
				case WheelArrangementType.s240:
				case WheelArrangementType.s440:
				case WheelArrangementType.s442:
				case WheelArrangementType.s444:
					Show4Drivers();
					break;
				case WheelArrangementType.s260:
				case WheelArrangementType.s262:
				case WheelArrangementType.s282T: case WheelArrangementType.s264T: case WheelArrangementType.s264:
				case WheelArrangementType.s460:
				case WheelArrangementType.s462:
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch:
				case WheelArrangementType.s464:
					Show6Drivers();
					break;
				case WheelArrangementType.s280Big:
				case WheelArrangementType.s282Big:
				case WheelArrangementType.s284Big:
				case WheelArrangementType.s482Big:
					Show8BigDrivers();
					break;
				case WheelArrangementType.s080:
				case WheelArrangementType.s082:
				case WheelArrangementType.s084:
				case WheelArrangementType.s280:
				case WheelArrangementType.s282:
				case WheelArrangementType.s284:
					if (!ArrangementSettings.show8CoupledValveGear)
					{
						HideValveGear();
					}
					break;
				case WheelArrangementType.s480:
				case WheelArrangementType.s482:
				case WheelArrangementType.s484:
					Show8RearDrivers();
					break;
				case WheelArrangementType.s0100:
				case WheelArrangementType.s0102:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s2100:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s4100:
				case WheelArrangementType.s4102:
				case WheelArrangementType.s4104:
					Show10Drivers();
					break;
				case WheelArrangementType.s0120:
				case WheelArrangementType.s2120:
				case WheelArrangementType.s2122:
				case WheelArrangementType.s4122:
					Show12SmallDrivers();
					break;


				default:
					break;
			};

			//select trailing axle configuration
			switch (waType)
			{
			//two trailing wheels:
				case WheelArrangementType.s222:
				case WheelArrangementType.s422:
				case WheelArrangementType.s282T: // placed by ApplyAdriaticCarryingWheels
					ShowTwoTrailingWheels();
					break;
				case WheelArrangementType.s442:
					switch (ArrangementSettings.x42Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsFor4CoupledVanilla();
							break;
						case Settings.X82Options.small_wheels:
							ShowTwoTrailingWheelsFor4Coupled();
							break;
						case Settings.X82Options.small_wheels_alternate:
							ShowTwoTrailingWheelsFor4CoupledAlternate();
							break;
					}
					break;
				case WheelArrangementType.s462:
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch:
				case WheelArrangementType.s262:
					switch (ArrangementSettings.x62Options)
					{
						case Settings.X102Options.vanilla:
							ShowTwoTrailingWheelsFor6CoupledVanilla();
							break;
						case Settings.X102Options.small_wheels:
							ShowTwoTrailingWheelsFor6Coupled();
							break;
					}
					break;
				case WheelArrangementType.s082:
				case WheelArrangementType.s282:
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsVanilla();
							break;
						case Settings.X82Options.small_wheels:
							ShowTwoTrailingWheels();
							break;
						case Settings.X82Options.small_wheels_alternate:
							ShowTwoTrailingWheelsAlternate();
							break;
					}
					break;
				case WheelArrangementType.s482Big:
				case WheelArrangementType.s282Big: //don't want the alternate position for large drivers
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsVanilla();
							break;
						default:
							ShowTwoTrailingWheels();
							break;
					}
					break;
				case WheelArrangementType.s482:
					switch (ArrangementSettings.x82Options)
					{
						case Settings.X82Options.vanilla:
							ShowTwoTrailingWheelsFor10CoupledVanilla();
							break;
						case Settings.X82Options.small_wheels:
						case Settings.X82Options.small_wheels_alternate:
							ShowTwoTrailingWheelsFor482();
							break;
					}
					break;
				case WheelArrangementType.s0102:
				case WheelArrangementType.s2102:
				case WheelArrangementType.s4102:
					switch (ArrangementSettings.x102Options)
					{
						case Settings.X102Options.vanilla:
							ShowTwoTrailingWheelsFor10CoupledVanilla();
							break;
						case Settings.X102Options.small_wheels:
							ShowTwoTrailingWheelsFor10Coupled();
							break;
					}
					break;
				case WheelArrangementType.s2122:
				case WheelArrangementType.s4122:
					ShowTwoTrailingWheelsFor12Coupled();
					// James, 16 Dec 2026: clear the Delta truck from the last driver; Delta grows to match.
					foreach (var part in new[] { secondRearAxle, secondRearAxleSupport })
						part.localPosition += Vector3.back * BodyPhysicsProfile.TwelveTrailingSetbackM;
					break;

				//four trailing wheels:
				case WheelArrangementType.s444:
					ShowFourTrailingWheelsFor4Coupled();
					break;
				case WheelArrangementType.s404:
				case WheelArrangementType.s084:
				case WheelArrangementType.s284:
					ShowFourTrailingWheels();
					break;
				case WheelArrangementType.s284Big:
					ShowFourTrailingWheelsForBig8Coupled();
					break;
				case WheelArrangementType.s264T: case WheelArrangementType.s264:
				case WheelArrangementType.s464:
				case WheelArrangementType.s484:
				case WheelArrangementType.s0104:
				case WheelArrangementType.s2104:
				case WheelArrangementType.s4104:
					ShowFourTrailingWheelsFor10Coupled();
					break;
				default:
					break;
			};


		}

		//The idea is to only fix the exploded model if we haven't done it already.
		//To do this we need to know how many gameObjectSwaps the loco usually uses
		//so we know if we've added any or not.
		private static int stockNumOfMaterialSwaps = -1;

		// Exploded locos are handled separately from regular locos, so we need to alter
		// the model to look right when it gets exploded
		private void FixExplodedModel()
		{
			ExplosionModelHandler explosionModelHandler = GetComponent<ExplosionModelHandler>();
			if (explosionModelHandler is null)
			{
				Main.Logger.Error("ExplosionModelHandler is null in FixExplodedModel()");
			}

			//if we've already added the new axles to this loco, don't do it again
			if (stockNumOfMaterialSwaps == -1)
			{
				stockNumOfMaterialSwaps = explosionModelHandler.materialSwaps.Length;
			}
			else if (explosionModelHandler.materialSwaps.Length > stockNumOfMaterialSwaps)
			{
				return;
			}
			GameObject frontAxle2 = secondFrontAxle.gameObject;
			GameObject rearAxle2 = secondRearAxle.gameObject;
			GameObject rearAxle3 = thirdRearAxle.gameObject;

			//This incantation adds the axle to the explosionModelHandler.
			//By doing this, the axle textures (for all LODs) will be automatically
			//swapped out when the loco is exploded (or "exploaded" as Altfuture says, lol)
			explosionModelHandler.materialSwaps[1].affectedGameObjects
				= explosionModelHandler.materialSwaps[1].affectedGameObjects
				.Append(frontAxle2)
				.Append(rearAxle2)
				.Append(rearAxle3).ToArray();

			//Main.Logger.Log("Finished fixing exploded axles");
		}

		//------ HIDE WHEELS ------

		//This hides any leading wheels.
		private void HideLeadingWheels()
		{
			firstFrontAxle.gameObject.SetActive(false);
			secondFrontAxle.gameObject.SetActive(false);
			firstFrontAxleSupport.gameObject.SetActive(false);
			firstFrontAxleSupportLOD.gameObject.SetActive(false);
			secondFrontAxleSupport.gameObject.SetActive(false);
			secondFrontAxleSupportLOD.gameObject.SetActive(false);

			firstFrontAxle.localScale = Vector3.one;
			firstFrontAxle.localPosition = new Vector3(0, 0.36f, 2.55f);
			secondFrontAxle.localScale = Vector3.one;
			secondFrontAxle.localPosition = new Vector3(0, 0.36f, 1.5f);
		}

		//When testing, I ran into a bug where the locomotive would "hop" forward or
		//backward slightly when moving the bogies. This method turns off physics
		//updates during that transition so that the "hop" doesn't happen.
		private static async void setBogieKinematicLater(Rigidbody bogie)
		{
			bool isKinematic = bogie.isKinematic;
			bogie.isKinematic = true;
			Main.Logger.Log("Setting bogie kinematic true...");
			await System.Threading.Tasks.Task.Delay(100);//delay 1 frame @ 10fps
			bogie.isKinematic = isKinematic;
			Main.Logger.Log("Setting bogie kinematic back to its original value");
			await System.Threading.Tasks.Task.Delay(100);//delay 1 frame @ 10fps
			bogie.isKinematic = isKinematic;
			Main.Logger.Log("Setting bogie kinematic again");
		}

		private void ResetBody()
		{
			//lubrication
			lubricator.localPosition = Vector3.zero;
			lubricatorSupport.localPosition = Vector3.zero;
			lubricatorSupport.gameObject.SetActive(true);
			lubricatorSightGlass.localPosition = new Vector3(0, 0, -1.37f);
			rOilLines.localPosition = Vector3.zero;
			fOilLines.localPosition = Vector3.zero;

			// External control placement is applied once from its captured native baseline.

			//air
			lAirTank.localPosition = Vector3.zero;
			rAirTank.localPosition = Vector3.zero;
			airPump.localPosition = Vector3.zero;
			airPumpInputPipe.localPosition = Vector3.zero;
			airPumpOutputPipe.localPosition = Vector3.zero;
			airPumpOutputPipe.localScale = Vector3.one;

			//crosshead guide and lifting arm support
			lfCrossheadBracket.localPosition = Vector3.zero;
			lfCrossheadBracket.localScale = new Vector3(-1, 1, 1);
			lfCrossheadBracket.gameObject.SetActive(true);
			rfCrossheadBracket.localPosition = Vector3.zero;
			rfCrossheadBracket.localScale = new Vector3(-1, 1, 1);
			rfCrossheadBracket.gameObject.SetActive(true);

			lfCrossheadBracket.GetComponent<MeshFilter>().mesh = lCrossheadGuide;
			rfCrossheadBracket.GetComponent<MeshFilter>().mesh = rCrossheadGuide;


			lLiftingArmSupport.gameObject.SetActive(true);
			rLiftingArmSupport.gameObject.SetActive(true);

			splitS282A.MoveCylinders(Vector3.zero);
			lfCylinder.gameObject.SetActive(true);
			rfCylinder.gameObject.SetActive(true);
			cylinderCocks.gameObject.SetActive(true);

			lDryPipe.localPosition = Vector3.zero;
			rDryPipe.localPosition = Vector3.zero;
			lDryPipe.localScale = new Vector3(-1, 1, 1);
			rDryPipe.localScale = new Vector3(-1, 1, 1);
			lDryPipe.gameObject.SetActive(true);
			rDryPipe.gameObject.SetActive(true);

			lCrosshead.localScale = Vector3.one;
			rCrosshead.localScale = Vector3.one;


		}

		private void ResetToFourCoupled()
		{

			//disable rear engine

			driveL.gameObject.SetActive(true);
			driveR.gameObject.SetActive(true);
			lfAnimator.runtimeAnimatorController = lfDefaultAnimatorCtrl;
			rfAnimator.runtimeAnimatorController = rfDefaultAnimatorCtrl;



			leftTwoAxleSideRod.gameObject.SetActive(false);
			rightTwoAxleSideRod.gameObject.SetActive(false);
			lfThreeAxleSideRod.gameObject.SetActive(false);
			rfThreeAxleSideRod.gameObject.SetActive(false);
			lrThreeAxleSideRod.gameObject.SetActive(false);
			rrThreeAxleSideRod.gameObject.SetActive(false);
			leftFiveAxleSideRod.gameObject.SetActive(false);
			rightFiveAxleSideRod.gameObject.SetActive(false);
			leftSixAxleSideRod.gameObject.SetActive(false);
			rightSixAxleSideRod.gameObject.SetActive(false);

			//Main.Logger.Log("Hid siderods");

			firstLeftDriveWheel.gameObject.SetActive(true);
			firstRightDriveWheel.gameObject.SetActive(true);
			thirdLeftDriveWheel.gameObject.SetActive(true);
			thirdRightDriveWheel.gameObject.SetActive(true);
			fourthLeftDriveWheel.gameObject.SetActive(true);
			fourthRightDriveWheel.gameObject.SetActive(true);
			fifthLeftDriveWheel.gameObject.SetActive(false);
			fifthRightDriveWheel.gameObject.SetActive(false);
			sixthLeftDriveWheel.gameObject.SetActive(false);
			sixthRightDriveWheel.gameObject.SetActive(false);

			//Main.Logger.Log("showed standard wheels, hid extra wheels");

			//first and fourth drivers are moved for 4-coupled locomotives, so we move it back
			firstLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 8f);
			firstRightDriveWheel.localPosition = new Vector3(0, 0.71f, 8f);
			secondLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 6.3f);
			secondRightDriveWheel.localPosition = new Vector3(0, 0.71f, 6.3f);
			fourthLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 3.2f);
			fourthRightDriveWheel.localPosition = new Vector3(0, 0.71f, 3.2f);

			//Main.Logger.Log("moved first and fourth drive wheels to where they should be");

			driveL.localPosition = Vector3.zero;
			driveR.localPosition = Vector3.zero;
			driveL.localScale = new Vector3(-1, 1, 1);
			driveR.localScale = Vector3.one;

			//Main.Logger.Log("reset driver position and scale");

			driveAxle1.gameObject.SetActive(true);
			driveAxle2.gameObject.SetActive(true);
			driveAxle3.gameObject.SetActive(true);
			driveAxle4.gameObject.SetActive(true);
			driveAxle5.gameObject.SetActive(false);
			driveAxle6.gameObject.SetActive(false);

			//Main.Logger.Log("reset driveAxle show/hide");

			leftReachRod.gameObject.SetActive(true);
			rightReachRod.gameObject.SetActive(true);
			leftReachRod.localScale = Vector3.one;
			rightReachRod.localScale = Vector3.one;

			//Main.Logger.Log("reset reach rods");

			MeshFilter secondLeftMeshFilter = secondLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter secondRightMeshFilter = secondRightDriveWheel.GetComponent<MeshFilter>();
			secondLeftMeshFilter.mesh = blindDriver;
			secondRightMeshFilter.mesh = blindDriver;

			MeshFilter thirdLeftMeshFilter = thirdLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter thirdRightMeshFilter = thirdRightDriveWheel.GetComponent<MeshFilter>();
			thirdLeftMeshFilter.mesh = blindDriverBigWeight;
			thirdRightMeshFilter.mesh = blindDriverBigWeight;

			//Main.Logger.Log("reset blind drivers");

			MeshFilter fourthLeftMeshFilter = fourthLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter fourthRightMeshFilter = fourthRightDriveWheel.GetComponent<MeshFilter>();
			fourthLeftMeshFilter.mesh = flangedDriver;
			fourthRightMeshFilter.mesh = flangedDriver;

			//Main.Logger.Log("Hid fifth and sixth drive wheels, side rods");

			//Set wheel radius to stock (56 inch diameter)
			setWheelRadius(0.712f);

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 4;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 4;

			//Main.Logger.Log("Set poweredAxles to 4");

			//show stock siderods
			leftSideRod.GetComponent<MeshRenderer>().enabled = true;
			rightSideRod.GetComponent<MeshRenderer>().enabled = true;

			//show mechanical lubricator linkage
			driveR.Find("s282_mech_cutoff_rail/s282_mech_lubricator_rod").gameObject.SetActive(true);
			driveR.Find("LubricatorParts").gameObject.SetActive(true);

#if !B99_ALL_STANDARD
			float time = lfAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
			lfAnimator.runtimeAnimatorController = lfDefaultAnimatorCtrl;
			rfAnimator.runtimeAnimatorController = rfDefaultAnimatorCtrl;
			lfAnimator.Play(lfAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash, 0, time              );
			rfAnimator.Play(rfAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash, 0, (time + 0.75f) % 1);
#endif

			ShowValveGear();
			ShowReachRod();
			driveL.Find("s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base").localPosition = new Vector3(0.15f, 0, -1.55f);
			driveR.Find("s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base").localPosition = new Vector3(0.15f, 0, -1.55f);

			leftMainRod.GetComponent<MeshFilter>().mesh = mainRod;
			rightMainRod.GetComponent<MeshFilter>().mesh = mainRod;

			leftCrosshead.localScale = Vector3.one;

			//show stock brake calipers
			leftFirstBrakeCaliper.gameObject.SetActive(true);
			leftSecondBrakeCaliper.gameObject.SetActive(true);
			leftThirdBrakeCaliper.gameObject.SetActive(true);
			leftFourthBrakeCaliper.gameObject.SetActive(true);
			leftFifthBrakeCaliper.gameObject.SetActive(false);
			leftSixthBrakeCaliper.gameObject.SetActive(false);
			rightFirstBrakeCaliper.gameObject.SetActive(true);
			rightSecondBrakeCaliper.gameObject.SetActive(true);
			rightThirdBrakeCaliper.gameObject.SetActive(true);
			rightFourthBrakeCaliper.gameObject.SetActive(true);
			rightFifthBrakeCaliper.gameObject.SetActive(false);
			rightSixthBrakeCaliper.gameObject.SetActive(false);

			leftFirstBrakeShoe.gameObject.SetActive(true);
			leftSecondBrakeShoe.gameObject.SetActive(true);
			leftThirdBrakeShoe.gameObject.SetActive(true);
			leftFourthBrakeShoe.gameObject.SetActive(true);
			leftFifthBrakeShoe.gameObject.SetActive(false);
			leftSixthBrakeShoe.gameObject.SetActive(false);
			rightFirstBrakeShoe.gameObject.SetActive(true);
			rightSecondBrakeShoe.gameObject.SetActive(true);
			rightThirdBrakeShoe.gameObject.SetActive(true);
			rightFourthBrakeShoe.gameObject.SetActive(true);
			rightFifthBrakeShoe.gameObject.SetActive(false);
			rightSixthBrakeShoe.gameObject.SetActive(false);

			rightFirstBrakeCaliper.localPosition = new Vector3(0, 0, 0.04f);
			leftFirstBrakeCaliper.localPosition = new Vector3(0, 0, 0.04f);
			rightSecondBrakeCaliper.localPosition = new Vector3(0, 0, -1.67f);
			leftSecondBrakeCaliper.localPosition = new Vector3(0, 0, -1.67f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, 0, 0.03f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, 0, 0.03f);
			rightFourthBrakeCaliper.localPosition = new Vector3(0, 0, -1.52f);
			leftFourthBrakeCaliper.localPosition = new Vector3(0, 0, -1.52f);
			rightFifthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -2.36f);
			leftFifthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -2.36f);
			rightSixthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -3.67f);
			leftSixthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -3.67f);

			rightFirstBrakeShoe.localPosition = new Vector3(0, 0, 8.175f);
			leftFirstBrakeShoe.localPosition = new Vector3(0, 0, 8.175f);
			rightSecondBrakeShoe.localPosition = new Vector3(0, 0, 6.465f);
			leftSecondBrakeShoe.localPosition = new Vector3(0, 0, 6.465f);
			rightThirdBrakeShoe.localPosition = new Vector3(0, 0, 4.91f);
			leftThirdBrakeShoe.localPosition = new Vector3(0, 0, 4.91f);
			rightFourthBrakeShoe.localPosition = new Vector3(0, 0, 3.36f);
			leftFourthBrakeShoe.localPosition = new Vector3(0, 0, 3.36f);
			rightFifthBrakeShoe.localPosition = new Vector3(0, 0, 1.8f);
			leftFifthBrakeShoe.localPosition = new Vector3(0, 0, 1.8f);
			rightSixthBrakeShoe.localPosition = new Vector3(0, 0, 0.25f);
			leftSixthBrakeShoe.localPosition = new Vector3(0, 0, 0.25f);

			//reset particle effects
			spark1L.localPosition = new Vector3(-.75f, 0, 7.36f);
			spark1R.localPosition = new Vector3(.75f, 0, 7.36f);
			spark2L.localPosition = new Vector3(-.75f, 0, 5.67f);
			spark2R.localPosition = new Vector3(.75f, 0, 5.67f);
			spark3L.localPosition = new Vector3(-.75f, 0, 4.11f);
			spark3R.localPosition = new Vector3(.75f, 0, 4.11f);
			spark4L.localPosition = new Vector3(-.75f, 0, 2.56f);
			spark4R.localPosition = new Vector3(.75f, 0, 2.56f);
			spark5L.localPosition = new Vector3(-.75f, 0, 1.01f);
			spark5R.localPosition = new Vector3(.75f, 0, 1.01f);
			spark6L.localPosition = new Vector3(-.75f, 0, 0.55f);
			spark6R.localPosition = new Vector3(.75f, 0, 0.55f);

			spark1L.gameObject.SetActive(true);
			spark1R.gameObject.SetActive(true);
			spark2L.gameObject.SetActive(true);
			spark2R.gameObject.SetActive(true);
			spark3L.gameObject.SetActive(true);
			spark3R.gameObject.SetActive(true);
			spark4L.gameObject.SetActive(true);
			spark4R.gameObject.SetActive(true);
			spark5L.gameObject.SetActive(false);
			spark5R.gameObject.SetActive(false);
			spark6L.gameObject.SetActive(false);
			spark6R.gameObject.SetActive(false);



			if (valveGearMechanism is not null)
			{
				valveGearMechanism.gameObject.SetActive(true);
			}
		}

		//This hides any trailing wheels.
		private void HideTrailingWheels()
		{
			firstRearAxle.gameObject.SetActive(false);
			secondRearAxle.gameObject.SetActive(false);
			thirdRearAxle.gameObject.SetActive(false);
			secondRearAxleSupport.gameObject.SetActive(false);

			//reset trailing wheels to normal size if necessary
			secondRearAxle.localScale = Vector3.one;
			thirdRearAxle.localScale = Vector3.one;
			WheelRotationViaCode[] wheelRotaters = loco.transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>();
			foreach (WheelRotationViaCode wheelRotater in wheelRotaters)
			{
				if (wheelRotater.wheelRadius == 0.44375f)
				{
					wheelRotater.wheelRadius = 0.355f;
				}
			}
		}

//------ SHOW LEADING WHEELS ------

		private void ShowTwoLeadingWheels()
		{
			//splitS282A.MovePilot(Vector2.zero);

			firstFrontAxle.gameObject.SetActive(true);

			firstFrontAxleSupport.localPosition = new Vector3(
				firstFrontAxleSupport.localPosition.x,
				firstFrontAxleSupport.localPosition.y,
				10.54f);
			firstFrontAxleSupportLOD.localPosition = new Vector3(
				secondFrontAxleSupportLOD.localPosition.x,
				secondFrontAxleSupportLOD.localPosition.y,
				10.54f);

			firstFrontAxleSupport.gameObject.SetActive(true);
			firstFrontAxleSupportLOD.gameObject.SetActive(true);
		}

		//Show four leading wheels, with the second axle where it should be (behind the cylinder saddle)
		//Also scale up the small trailing wheels to match
		private void ShowFourLeadingWheels()
		{
			ShowTwoLeadingWheels();
			firstFrontAxle.localPosition = new Vector3(0, 0.36f, 2.75f);
			secondFrontAxle.localPosition = new Vector3(secondFrontAxle.localPosition.x, secondFrontAxle.localPosition.y, 1.45f);
			secondFrontAxle.gameObject.SetActive(true);
			secondFrontAxleSupport.localPosition = new Vector3(
				secondFrontAxleSupport.localPosition.x,
				secondFrontAxleSupport.localPosition.y,
				9.46f);
			secondFrontAxleSupportLOD.localPosition = new Vector3(
				secondFrontAxleSupportLOD.localPosition.x,
				secondFrontAxleSupportLOD.localPosition.y,
				9.46f);
			secondFrontAxleSupport.gameObject.SetActive(true);
			secondFrontAxleSupportLOD.gameObject.SetActive(true);
		}

		private void ShowProper4LeadingWheels()
		{
			ShowTwoLeadingWheels();
			secondFrontAxle.localPosition = new Vector3(secondFrontAxle.localPosition.x, secondFrontAxle.localPosition.y, 0.44f);
			secondFrontAxle.gameObject.SetActive(true);

			firstFrontAxleSupport.localPosition = new Vector3(
				firstFrontAxleSupport.localPosition.x,
				firstFrontAxleSupport.localPosition.y,
				10.74f);
			firstFrontAxleSupportLOD.localPosition = new Vector3(
				secondFrontAxleSupportLOD.localPosition.x,
				secondFrontAxleSupportLOD.localPosition.y,
				10.74f);

			secondFrontAxleSupport.localPosition = new Vector3(
				secondFrontAxleSupport.localPosition.x,
				secondFrontAxleSupport.localPosition.y,
				8.3f);
			secondFrontAxleSupportLOD.localPosition = new Vector3(
				secondFrontAxleSupportLOD.localPosition.x,
				secondFrontAxleSupportLOD.localPosition.y,
				8.3f);
			secondFrontAxleSupport.gameObject.SetActive(true);
			secondFrontAxleSupportLOD.gameObject.SetActive(true);
			/*loco.transform.Find("LocoS282A_Body/Static_LOD0/s282_wheels_front_support_2").gameObject.SetActive(true);
			loco.transform.Find("LocoS282A_Body/Static_LOD1/s282_wheels_front_support_2_LOD1").gameObject.SetActive(true);*/

			firstFrontAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			firstFrontAxle.localPosition = new Vector3(0, 0.44f, 2.6f);
			secondFrontAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondFrontAxle.localPosition = new Vector3(0, 0.44f, 0.3f);

			WheelRotationViaCode[] wheelRotaters = loco.transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>();
			foreach (WheelRotationViaCode wheelRotater in wheelRotaters)
			{
				if (wheelRotater.wheelRadius == 0.355f)
				{
					wheelRotater.wheelRadius = 0.44375f;
				}
			}
		}

		// Fleet rule (James, 18 Nov 2026): no leading truck behind the cylinders.
		// The six-coupled 1.2879 (Scotch 1.335) drive frame carries the casings
		// forward to z9.24..10.65 (Scotch 9.36..10.77), while the shared bogie's
		// rear axle stays at z8.30, centring it 0.5-0.6 m behind them. Pull only
		// the rear axle (and its frame) forward; front axle and pilot unchanged.
		internal static float ScaledLeadBogieRearAxleZ(int id)
		{
			switch ((WheelArrangementType)id)
			{
				// Rear axle at z8.30 to keep the wheel behind the native casing.
				// James, 3 Dec 2026 (3.1.2): the Ten-Wheeler's rear lead axle forward to z8.455, its wheel's front
				// edge (radius .345) at the native casing rear face z8.803; the front axle and everything else stay.
				case WheelArrangementType.s460: return .455f;
				case WheelArrangementType.s462: return .30f;
				case WheelArrangementType.s464: return .30f;
				case WheelArrangementType.s482Big: return 1.65f; // 4-8-2 Express: bogie .2 m forward (see ExpressSetbackM)
				case WheelArrangementType.s462Alternate:
				case WheelArrangementType.s462Scotch: return .30f;
				default: return float.NaN;
			}
		}

		// 4-6-4 Hudson and 4-6-0 Ten-Wheeler (James, 19 Nov 2026): the bogie axles sat under the cylinder
		// block (casings z9.24..10.65: rear axle z9.10, front axle z10.60). Widen the
		// wheelbase so one axle straddles each end: rear axle to z8.95, front axle
		// to z10.85. Drivers, cab and trailing truck do not move.
		// Ten-Wheeler, Pacific, Hudson and Alternate: mirror z8.30 about the native casing centre z9.511437.
		internal static float ScaledLeadBogieFrontAxleZ(int id)
			=> id == (int)WheelArrangementType.s460 || id == (int)WheelArrangementType.s464 ||
				id == (int)WheelArrangementType.s462 || id == (int)WheelArrangementType.s462Alternate ? 2.722874f
				: id == (int)WheelArrangementType.s462Scotch ? 2.80f
				// 4-8-2 Express (James, 22 Nov 2026): front axle as far ahead of the cylinders (z10.216) as the
				// rear axle is behind them (z8.799 - 8.35 = .449): z10.665, clear of the cowcatcher (was 2.95).
				: id == (int)WheelArrangementType.s482Big ? 2.665f : float.NaN;

		private void ApplyScaledLeadBogie(int id)
		{
			float target = ScaledLeadBogieRearAxleZ(id);
			if (float.IsNaN(target) || !secondFrontAxle.gameObject.activeSelf) return;
			var shift = Vector3.forward * (target - secondFrontAxle.localPosition.z);
			secondFrontAxle.localPosition += shift;
			secondFrontAxleSupport.localPosition += shift;
			secondFrontAxleSupportLOD.localPosition += shift;
			float front = ScaledLeadBogieFrontAxleZ(id);
			if (float.IsNaN(front)) return;
			var frontShift = Vector3.forward * (front - firstFrontAxle.localPosition.z);
			firstFrontAxle.localPosition += frontShift;
			firstFrontAxleSupport.localPosition += frontShift;
			firstFrontAxleSupportLOD.localPosition += frontShift;
		}

		//------ HIDE/SHOW VALVE GEAR ------
		//These functions do not show or hide the reach rods or the mechanical lubricator linkage.
		//Those are wheel-arrangement dependent (they are always hidden on the 4-coupled and 6-coupled
		//locomotives, for example), so they are controlled by the ShowXDrivers() functions.

		private void HideValveGear()
		{
			driveR.Find("s282_mech_cutoff_boomerang_high").gameObject.SetActive(false);
			driveL.Find("s282_mech_cutoff_boomerang_high").gameObject.SetActive(false);
			driveR.Find("s282_mech_cutoff_rail").gameObject.SetActive(false);
			driveL.Find("s282_mech_cutoff_rail").gameObject.SetActive(false);
			driveR.Find("s282_mech_cutoff_rod_hinge").gameObject.SetActive(false);
			driveL.Find("s282_mech_cutoff_rod_hinge").gameObject.SetActive(false);
			driveR.Find("s282_mech_cylinder_rod").gameObject.SetActive(false);
			driveL.Find("s282_mech_cylinder_rod").gameObject.SetActive(false);
			driveR.Find("s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base").gameObject.SetActive(false);
			driveL.Find("s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base").gameObject.SetActive(false);
			rightSideRod.Find("s282_mech_connect_to_cutoff_base").gameObject.SetActive(false);
			leftSideRod.Find("s282_mech_connect_to_cutoff_base").gameObject.SetActive(false);
			reachRodSupport.gameObject.SetActive(false);
		}

		private void HideReachRod()
		{
			driveR.Find("s282_mech_cutoff_rod").gameObject.SetActive(false);
			driveL.Find("s282_mech_cutoff_rod").gameObject.SetActive(false);
		}

		private void ShowValveGear()
		{
			driveR.Find("s282_mech_cutoff_boomerang_high").gameObject.SetActive(true);
			driveL.Find("s282_mech_cutoff_boomerang_high").gameObject.SetActive(true);
			driveR.Find("s282_mech_cutoff_rail").gameObject.SetActive(true);
			driveL.Find("s282_mech_cutoff_rail").gameObject.SetActive(true);
			driveR.Find("s282_mech_cutoff_rod_hinge").gameObject.SetActive(true);
			driveL.Find("s282_mech_cutoff_rod_hinge").gameObject.SetActive(true);
			driveR.Find("s282_mech_cylinder_rod").gameObject.SetActive(true);
			driveL.Find("s282_mech_cylinder_rod").gameObject.SetActive(true);
			driveR.Find("s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base").gameObject.SetActive(true);
			driveL.Find("s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base").gameObject.SetActive(true);
			driveL.Find("s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base/s282_mech_connect_to_cutoff_rod").gameObject.SetActive(true);
			driveR.Find("s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base/s282_mech_connect_to_cutoff_rod").gameObject.SetActive(true);
			rightSideRod.Find("s282_mech_connect_to_cutoff_base").gameObject.SetActive(true);
			leftSideRod.Find("s282_mech_connect_to_cutoff_base").gameObject.SetActive(true);
			reachRodSupport.gameObject.SetActive(true);
		}

		private void ShowReachRod()
		{
			driveR.Find("s282_mech_cutoff_rod").gameObject.SetActive(true);
			driveL.Find("s282_mech_cutoff_rod").gameObject.SetActive(true);
		}

		//------ SHOW DRIVERS ------

		/*private void MoveRearBogieTo(float z, bool setKinematic)
		{
			//move rear bogie so that it lines up with the rearmost driver
			Transform axleR = loco.transform.Find("Axle_R");
			ConfigurableJoint axleRJoint = axleR.GetComponent<ConfigurableJoint>();
			if (axleRJoint is null)
			{
				Main.Logger.Log($"Couldn't find ConfigurableJoint on ten-coupled Axle_R.");
			}
			else
			{
				axleRJoint.autoConfigureConnectedAnchor = false;
				axleRJoint.connectedAnchor = new Vector3(axleRJoint.connectedAnchor.x, axleRJoint.connectedAnchor.y, z);
			}
			Rigidbody axleRRigidbody = axleR.GetComponent<Rigidbody>();
			if (axleRRigidbody is not null && setKinematic)
				setBogieKinematicLater(axleRRigidbody);
			axleR.localPosition = new Vector3(axleR.localPosition.x, axleR.localPosition.y, z);
			//axleRJoint.autoConfigureConnectedAnchor = true;
		}*/

		private void Show4Drivers()
		{
			//MoveRearBogieTo(2.86f, false);

			driveL.localPosition = new Vector3(0, 0, -3.935f);
			driveR.localPosition = new Vector3(0, 0, -3.935f);
			driveL.localScale = new Vector3(-1, 1.42f, 1.42f);
			driveR.localScale = new Vector3(1, 1.42f, 1.42f);

			firstLeftDriveWheel.gameObject.SetActive(false);
			firstRightDriveWheel.gameObject.SetActive(false);
			fourthLeftDriveWheel.gameObject.SetActive(false);
			fourthRightDriveWheel.gameObject.SetActive(false);
			secondLeftDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;
			secondRightDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;
			secondLeftDriveWheel.localPosition = new Vector3(0, 0.71f, 6.62f);
			secondRightDriveWheel.localPosition = new Vector3(0, 0.71f, 6.62f);
			thirdLeftDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;
			thirdRightDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;

			driveAxle1.gameObject.SetActive(false);
			driveAxle4.gameObject.SetActive(false);
			setWheelRadius(1.03376f); // == 1.42*0.728 = 40.75in*2 = 81.5in

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 2;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 2;

			leftReachRod.gameObject.SetActive(false);
			rightReachRod.gameObject.SetActive(false);

			leftSideRod.GetComponent<MeshRenderer>().enabled = false;
			rightSideRod.GetComponent<MeshRenderer>().enabled = false;
			leftTwoAxleSideRod.gameObject.SetActive(true);
			rightTwoAxleSideRod.gameObject.SetActive(true);

			//hide mechanical lubricator linkage
			driveR.Find("s282_mech_cutoff_rail/s282_mech_lubricator_rod").gameObject.SetActive(false);
			driveR.Find("LubricatorParts").gameObject.SetActive(false);

			//hide or show valve gear
			if (!ArrangementSettings.show4CoupledValveGear)
				HideValveGear();

			Transform leftConnectingRod = leftSideRod.Find("s282_mech_push_rod_to_connect");
			Transform rightConnectingRod = rightSideRod.Find("s282_mech_push_rod_to_connect");
			leftConnectingRod.localPosition = new Vector3(0.1f, 0, -1.55f);
			rightConnectingRod.localPosition = new Vector3(0.1f, 0, -1.55f);
			leftConnectingRod.localScale = Vector3.one;
			rightConnectingRod.localScale = Vector3.one;

			//For 4-4-x's, we use the first and third brake caliper. This is because we
			//want the sand pipe on the first drive axle, but not the second.
			leftFirstBrakeCaliper.localPosition = new Vector3(0, 0.13f, -2.19f);
			rightFirstBrakeCaliper.localPosition = new Vector3(0, 0.13f, -2.19f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, 0.13f, -1.59f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, 0.13f, -1.59f);
			leftSecondBrakeCaliper.gameObject.SetActive(false);
			rightSecondBrakeCaliper.gameObject.SetActive(false);
			leftFourthBrakeCaliper.gameObject.SetActive(false);
			rightFourthBrakeCaliper.gameObject.SetActive(false);

			leftFirstBrakeShoe.localPosition = new Vector3(0, 0, 6.79f);
			rightFirstBrakeShoe.localPosition = new Vector3(0, 0, 6.79f);
			leftThirdBrakeShoe.localPosition = new Vector3(0, 0, 4.92f);
			rightThirdBrakeShoe.localPosition = new Vector3(0, 0, 4.92f);
			leftSecondBrakeShoe.gameObject.SetActive(false);
			rightSecondBrakeShoe.gameObject.SetActive(false);
			leftFourthBrakeShoe.gameObject.SetActive(false);
			rightFourthBrakeShoe.gameObject.SetActive(false);

			spark1L.localPosition = new Vector3(-.75f, 0, 4.83f);
			spark1R.localPosition = new Vector3(.75f, 0, 4.83f);
			spark2L.localPosition = new Vector3(-.75f, 0, 2.2f);
			spark2R.localPosition = new Vector3(.75f, 0, 2.2f);

			spark3L.gameObject.SetActive(false);
			spark3R.gameObject.SetActive(false);
			spark4L.gameObject.SetActive(false);
			spark4R.gameObject.SetActive(false);

			splitS282A.MoveCylinders(new Vector3(0, 0.3f, 0));

			lCrosshead.localScale = new Vector3(1, 0.7f, 1);
			rCrosshead.localScale = new Vector3(1, 0.7f, 1);

			//lubrication
			// James, 22 Nov 2026: on the raised x-4-x casing the box sat 5 cm into the casing top.
			// 0.52 m further back (z .1 -> -.42): its front ends 3.5 cm behind the casing's rear
			// face. Its drive rod, sight glass, oil lines and cab controls follow
			// lubricator.localPosition (HiddenLinkages fixed endpoint). Height: its base (native
			// y1.798) seated flush on the running board top (y2.224, z4.77..9.33).
			lubricator.localPosition = new Vector3(-0.01f, 0.426f, -0.42f);
			lubricatorSupport.gameObject.SetActive(false);
			lubricatorSightGlass.localPosition += lubricator.localPosition;
			rOilLines.localPosition = lubricator.localPosition;
			fOilLines.localPosition = lubricator.localPosition;

			//air
			lAirTank.localPosition = new Vector3(0, 0, -0.1f);
			rAirTank.localPosition = lAirTank.localPosition;
			airPump.localPosition = new Vector3(0, 0, 0.07f);
			airPumpInputPipe.localPosition = airPump.localPosition;
			FitAirPumpOutputPipe(lAirTank.localPosition.z, airPump.localPosition.z);

			//move lubrication and air stuff in interior
			// External control placement is applied once from its captured native baseline.

			//crosshead guide and lifting arm support
			lfCrossheadBracket.localPosition = new Vector3(0, 0.3f, -1);
			lfCrossheadBracket.localScale = new Vector3(-1, 1, 1.25f);
			rfCrossheadBracket.localPosition = lfCrossheadBracket.localPosition;
			rfCrossheadBracket.localScale = lfCrossheadBracket.localScale;
			lLiftingArmSupport.gameObject.SetActive(false);
			rLiftingArmSupport.gameObject.SetActive(false);
		}

		private void Show6Drivers()
		{
			//MoveRearBogieTo(2.03f, false);

			driveL.localPosition = new Vector3(0, 0, -2.1f);
			driveR.localPosition = new Vector3(0, 0, -2.1f);
			driveL.localScale = new Vector3(-1, 1.2879f, 1.2879f);
			driveR.localScale = new Vector3(1, 1.2879f, 1.2879f);
			firstLeftDriveWheel.gameObject.SetActive(false);
			firstRightDriveWheel.gameObject.SetActive(false);
			driveAxle1.gameObject.SetActive(false);
			setWheelRadius(0.9144f); // == 1.3058*0.71 = 36.5in = 73in/2

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 3;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 3;

			secondLeftDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;
			secondRightDriveWheel.GetComponent<MeshFilter>().mesh = flangedDriver;

			leftReachRod.gameObject.SetActive(false);
			rightReachRod.gameObject.SetActive(false);

			leftSideRod.GetComponent<MeshRenderer>().enabled = false;
			rightSideRod.GetComponent<MeshRenderer>().enabled = false;
			lfThreeAxleSideRod.gameObject.SetActive(true);
			rfThreeAxleSideRod.gameObject.SetActive(true);
			lrThreeAxleSideRod.gameObject.SetActive(true);
			rrThreeAxleSideRod.gameObject.SetActive(true);

			//hide mechanical lubricator linkage
			driveR.Find("s282_mech_cutoff_rail/s282_mech_lubricator_rod").gameObject.SetActive(false);
			driveR.Find("LubricatorParts").gameObject.SetActive(false);

			//hide or show valve gear
			if (!ArrangementSettings.show6CoupledValveGear)
				HideValveGear();

			leftFirstBrakeCaliper.gameObject.SetActive(false);
			rightFirstBrakeCaliper.gameObject.SetActive(false);
			leftSecondBrakeCaliper.localPosition = new Vector3(0, 0.09f, -1.75f);
			rightSecondBrakeCaliper.localPosition = new Vector3(0, 0.09f, -1.75f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, 0.09f, -0.49f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, 0.09f, -0.49f);
			leftFourthBrakeCaliper.localPosition = new Vector3(0, 0.09f, -2.49f);
			rightFourthBrakeCaliper.localPosition = new Vector3(0, 0.09f, -2.49f);

			leftFirstBrakeShoe.gameObject.SetActive(false);
			rightFirstBrakeShoe.gameObject.SetActive(false);

			spark1L.localPosition = new Vector3(-.75f, 0, 5.37f);
			spark1R.localPosition = new Vector3(.75f, 0, 5.37f);
			spark2L.localPosition = new Vector3(-.75f, 0, 3.37f);
			spark2R.localPosition = new Vector3(.75f, 0, 3.37f);
			spark3L.localPosition = new Vector3(-.75f, 0, 1.37f);
			spark3R.localPosition = new Vector3(.75f, 0, 1.37f);

			spark4L.gameObject.SetActive(false);
			spark4R.gameObject.SetActive(false);

			splitS282A.MoveCylinders(new Vector3(0, 0.21f, 0));

			lCrosshead.localScale = new Vector3(1, 0.78f, 1);
			rCrosshead.localScale = new Vector3(1, 0.78f, 1);

			//lubrication
			lubricator.localPosition = new Vector3(-0.01f, 0.42f, 0.1f);
			lubricatorSupport.gameObject.SetActive(false);
			lubricatorSightGlass.localPosition += lubricator.localPosition;
			rOilLines.localPosition = lubricator.localPosition;
			fOilLines.localPosition = lubricator.localPosition;

			//air
			lAirTank.localPosition = new Vector3(0, 0, -0.1f);
			rAirTank.localPosition = lAirTank.localPosition;
			airPump.localPosition = new Vector3(0, 0, 0.07f);
			airPumpInputPipe.localPosition = airPump.localPosition;
			FitAirPumpOutputPipe(lAirTank.localPosition.z, airPump.localPosition.z);

			//move lubrication and air stuff in interior
			// External control placement is applied once from its captured native baseline.

			//crosshead guide and lifting arm support
			lfCrossheadBracket.localPosition = new Vector3(0, 0.21f, 0);
			rfCrossheadBracket.localPosition = lfCrossheadBracket.localPosition;
			lLiftingArmSupport.gameObject.SetActive(false);
			rLiftingArmSupport.gameObject.SetActive(false);
		}

		// James, 16 Dec 2026: the 4- and 6-coupled layouts move the air tanks back and the pump forward.
		// The old fixed pose for the delivery pipe (z -0.58, length x1.12) scaled it about the car's
		// origin, where the split body's pipe has its pivot, so its pump end and L-bend landed about
		// 0.55 m ahead of the pump, unconnected. Measure the native pipe instead and stretch it so its
		// rear end moves with the tanks and its front end with the pump.
		private void FitAirPumpOutputPipe(float tankShift, float pumpShift)
		{
			airPumpOutputPipe.localPosition = Vector3.zero;
			airPumpOutputPipe.localScale = Vector3.one;
			if (!OutputPipeSpan(out float rear, out float front) || front - rear < .05f) return;
			float length = front - rear;
			airPumpOutputPipe.localScale = new Vector3(1f, 1f, (length + pumpShift - tankShift) / length);
			if (!OutputPipeSpan(out float scaledRear, out _)) { airPumpOutputPipe.localScale = Vector3.one; return; }
			airPumpOutputPipe.position += loco.transform.TransformVector(Vector3.forward * (rear + tankShift - scaledRear));
		}

		// The delivery pipe's fore-and-aft span in the car's frame.
		private bool OutputPipeSpan(out float rear, out float front)
		{
			rear = float.PositiveInfinity; front = float.NegativeInfinity;
			var mesh = airPumpOutputPipe.GetComponent<MeshFilter>()?.sharedMesh;
			if (mesh == null) return false;
			var b = mesh.bounds;
			for (int i = 0; i < 8; i++)
			{
				var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
				float z = loco.transform.InverseTransformPoint(airPumpOutputPipe.TransformPoint(corner)).z;
				rear = Mathf.Min(rear, z); front = Mathf.Max(front, z);
			}
			return true;
		}

		private void RestoreStockCylinderFittings()
		{
			splitS282A.MoveCylinders(Vector3.zero);
			// The native air plumbing clears the native steam branches.
			lAirTank.localPosition = Vector3.zero;
			rAirTank.localPosition = Vector3.zero;
			airPump.localPosition = Vector3.zero;
			airPumpInputPipe.localPosition = Vector3.zero;
			airPumpOutputPipe.localPosition = Vector3.zero;
			airPumpOutputPipe.localScale = Vector3.one;
		}

		//moves drivers back for the 4-8-0 and 4-8-2.
		//Actually, it does this by hiding the first drivers and showing the fifth drivers.
		private void Show8RearDrivers()
		{
			//MoveRearBogieTo(1.5f, false);
			firstLeftDriveWheel.gameObject.SetActive(false);
			firstRightDriveWheel.gameObject.SetActive(false);

			fifthLeftDriveWheel.gameObject.SetActive(true);
			fifthRightDriveWheel.gameObject.SetActive(true);

			MeshFilter secondLeftMeshFilter = secondLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter secondRightMeshFilter = secondRightDriveWheel.GetComponent<MeshFilter>();
			secondLeftMeshFilter.mesh = flangedDriver;
			secondRightMeshFilter.mesh = flangedDriver;

			/*MeshFilter thirdLeftMeshFilter = thirdLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter thirdRightMeshFilter = thirdRightDriveWheel.GetComponent<MeshFilter>();
			thirdLeftMeshFilter.mesh = blindDriver;
			thirdRightMeshFilter.mesh = blindDriver;*/

			//show added side rods, and hide the vanilla ones
			leftFiveAxleSideRod.gameObject.SetActive(true);
			rightFiveAxleSideRod.gameObject.SetActive(true);
			leftSideRod.GetComponent<MeshRenderer>().enabled = false;
			rightSideRod.GetComponent<MeshRenderer>().enabled = false;

			rightFirstBrakeCaliper.localPosition = new Vector3(0, 0, -1.67f);
			leftFirstBrakeCaliper.localPosition = new Vector3(0, 0, -1.67f);
			rightSecondBrakeCaliper.localPosition = new Vector3(0, 0, -3.23f);
			leftSecondBrakeCaliper.localPosition = new Vector3(0, 0, -3.23f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, 0, -1.52f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, 0, -1.52f);
			rightFourthBrakeCaliper.localPosition = new Vector3(0, 0, -3.08f);
			leftFourthBrakeCaliper.localPosition = new Vector3(0, 0, -3.08f);

			leftFirstBrakeShoe.gameObject.SetActive(false);
			rightFirstBrakeShoe.gameObject.SetActive(false);
			leftFifthBrakeShoe.gameObject.SetActive(true);
			rightFifthBrakeShoe.gameObject.SetActive(true);

			//show correct sparks
			spark1L.gameObject.SetActive(false);
			spark1R.gameObject.SetActive(false);
			spark5L.gameObject.SetActive(true);
			spark5R.gameObject.SetActive(true);

			//hide or show valve gear
			if (!ArrangementSettings.show8CoupledValveGear)
				HideValveGear();
		}

		//embiggens drivers for the high-speed 2-8-2
		private void Show8BigDrivers()
		{
			driveL.localPosition = new Vector3(0, 0, -1.5f);
			driveR.localPosition = new Vector3(0, 0, -1.5f);
			driveL.localScale = new Vector3(-1, 1.198f, 1.198f);
			driveR.localScale = new Vector3(1, 1.198f, 1.198f);
			setWheelRadius(0.8509f); // == 1.198*0.71 = 42in = 73in/2

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 4;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 4;

			leftReachRod.gameObject.SetActive(false);
			rightReachRod.gameObject.SetActive(false);

			//hide mechanical lubricator linkage
			driveR.Find("s282_mech_cutoff_rail/s282_mech_lubricator_rod").gameObject.SetActive(false);
			driveR.Find("LubricatorParts").gameObject.SetActive(false);

			splitS282A.MoveCylinders(new Vector3(0, 0.145f, 0));

			//crosshead guide and lifting arm support
			lfCrossheadBracket.localPosition = new Vector3(0, 0.145f, 0);
			rfCrossheadBracket.localPosition = lfCrossheadBracket.localPosition;
			lLiftingArmSupport.gameObject.SetActive(false);
			rLiftingArmSupport.gameObject.SetActive(false);

			//hide or show valve gear
			if (!ArrangementSettings.show282BigValveGear)
				HideValveGear();

			rightFirstBrakeCaliper.localPosition = new Vector3(0, 0.06f, 0.235f);
			leftFirstBrakeCaliper.localPosition = new Vector3(0, 0.06f, 0.235f);
			rightSecondBrakeCaliper.localPosition = new Vector3(0, 0.06f, -1.78f);
			leftSecondBrakeCaliper.localPosition = new Vector3(0, 0.06f, -1.78f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, 0.06f, -0.38f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, 0.06f, -0.38f);
			rightFourthBrakeCaliper.localPosition = new Vector3(0, 0.06f, -2.24f);
			leftFourthBrakeCaliper.localPosition = new Vector3(0, 0.06f, -2.24f);

			rightFirstBrakeShoe.localPosition = new Vector3(0, 0, 8.15f);
			leftFirstBrakeShoe.localPosition = new Vector3(0, 0, 8.15f);

			spark1L.localPosition = new Vector3(-.75f, 0, 7.45f);
			spark1R.localPosition = new Vector3(.75f, 0, 7.45f);
			spark2L.localPosition = new Vector3(-.75f, 0, 5.41f);
			spark2R.localPosition = new Vector3(.75f, 0, 5.41f);
			spark3L.localPosition = new Vector3(-.75f, 0, 3.55f);
			spark3R.localPosition = new Vector3(.75f, 0, 3.55f);
			spark4L.localPosition = new Vector3(-.75f, 0, 1.69f);
			spark4R.localPosition = new Vector3(.75f, 0, 1.69f);

			//lubrication
			lubricator.localPosition = new Vector3(-0.01f, 0.42f, 0.1f);
			lubricatorSupport.gameObject.SetActive(false);
			lubricatorSightGlass.localPosition += lubricator.localPosition;
			rOilLines.localPosition = lubricator.localPosition;
			fOilLines.localPosition = lubricator.localPosition;

			//move lubrication stuff in interior
			// External control placement is applied once from its captured native baseline.
		}

		private void Show10Drivers()
		{
			/*//move bogie so that it lines up with the rearmost driver
			GameObject axleR = loco.transform.Find("Axle_R").gameObject;
			ConfigurableJoint axleRJoint = axleR.GetComponent<ConfigurableJoint>();
			if (axleRJoint is null)
			{
				Main.Logger.Log($"Couldn't find ConfigurableJoint on ten-coupled Axle_R.");
			}
			else
			{
				axleRJoint.autoConfigureConnectedAnchor = false;
				axleRJoint.connectedAnchor = new Vector3(axleRJoint.connectedAnchor.x, axleRJoint.connectedAnchor.y, 1.5f);
			}
			axleR.transform.localPosition =
				new Vector3(
					axleR.transform.localPosition.x,
					axleR.transform.localPosition.y,
					1.5f);*/

			//add fifth axle to ten-coupled rear bogie
			driveAxle5.gameObject.SetActive(true);

			fifthLeftDriveWheel.gameObject.SetActive(true);
			fifthRightDriveWheel.gameObject.SetActive(true);

			//show added side rods
			leftFiveAxleSideRod.gameObject.SetActive(true);
			rightFiveAxleSideRod.gameObject.SetActive(true);

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 5;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 5;

			MeshFilter fourthLeftMeshFilter = fourthLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter fourthRightMeshFilter = fourthRightDriveWheel.GetComponent<MeshFilter>();
			fourthLeftMeshFilter.mesh = blindDriver;
			fourthRightMeshFilter.mesh = blindDriver;

			//show sparks at fifth drive axle
			spark5L.gameObject.SetActive(true);
			spark5R.gameObject.SetActive(true);

			//hide or show valve gear
			if (!ArrangementSettings.show10CoupledValveGear)
				HideValveGear();

			//show brake calipers
			leftFifthBrakeCaliper.localPosition = new Vector3(0, 0, -3.08f);
			rightFifthBrakeCaliper.localPosition = new Vector3(0, 0, -3.08f);
			leftFifthBrakeCaliper.gameObject.SetActive(true);
			rightFifthBrakeCaliper.gameObject.SetActive(true);

			leftFifthBrakeShoe.gameObject.SetActive(true);
			rightFifthBrakeShoe.gameObject.SetActive(true);
		}

		private void Show12SmallDrivers()
		{
			/*//move bogie so that it lines up with the rearmost driver
			GameObject axleR = loco.transform.Find("Axle_R").gameObject;
			ConfigurableJoint axleRJoint = axleR.GetComponent<ConfigurableJoint>();
			if (axleRJoint is null)
			{
				Main.Logger.Log($"Couldn't find ConfigurableJoint on ten-coupled Axle_R.");
			}
			else
			{
				axleRJoint.autoConfigureConnectedAnchor = false;
				axleRJoint.connectedAnchor = new Vector3(axleRJoint.connectedAnchor.x, axleRJoint.connectedAnchor.y, 1.12f);
			}
			axleR.transform.localPosition =
				new Vector3(
					axleR.transform.localPosition.x,
					axleR.transform.localPosition.y,
					1.12f);*/

			driveL.localScale = new Vector3(-1, 0.84f, 0.84f);
			driveR.localScale = new Vector3(1, 0.84f, 0.84f);
			driveL.localPosition = new Vector3(0, 0, 1.1f);
			driveR.localPosition = new Vector3(0, 0, 1.1f);

			//add fifth and sixth axle to ten-coupled rear bogie
			driveAxle5.gameObject.SetActive(true);
			driveAxle6.gameObject.SetActive(true);

			fifthLeftDriveWheel.gameObject.SetActive(true);
			fifthRightDriveWheel.gameObject.SetActive(true);
			sixthLeftDriveWheel.gameObject.SetActive(true);
			sixthRightDriveWheel.gameObject.SetActive(true);

			//show added side rods
			leftSixAxleSideRod.gameObject.SetActive(true);
			rightSixAxleSideRod.gameObject.SetActive(true);

			setWheelRadius(0.6096f); // == 0.8586*0.71 = 24in = 48in/2

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 6;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 6;

			MeshFilter secondLeftMeshFilter = secondLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter secondRightMeshFilter = secondRightDriveWheel.GetComponent<MeshFilter>();
			secondLeftMeshFilter.mesh = flangedDriver;
			secondRightMeshFilter.mesh = flangedDriver;

			MeshFilter fourthLeftMeshFilter = fourthLeftDriveWheel.GetComponent<MeshFilter>();
			MeshFilter fourthRightMeshFilter = fourthRightDriveWheel.GetComponent<MeshFilter>();
			fourthLeftMeshFilter.mesh = blindDriver;
			fourthRightMeshFilter.mesh = blindDriver;

			//show sparks at fifth and sixth drive axle
			spark1L.localPosition = new Vector3(-.75f, 0, 7.2f);
			spark1R.localPosition = new Vector3(.75f, 0, 7.2f);
			spark2L.localPosition = new Vector3(-.75f, 0, 5.75f);
			spark2R.localPosition = new Vector3(.75f, 0, 5.75f);
			spark3L.localPosition = new Vector3(-.75f, 0, 4.45f);
			spark3R.localPosition = new Vector3(.75f, 0, 4.45f);
			spark4L.localPosition = new Vector3(-.75f, 0, 3.15f);
			spark4R.localPosition = new Vector3(.75f, 0, 3.15f);
			spark5L.localPosition = new Vector3(-.75f, 0, 1.85f);
			spark5R.localPosition = new Vector3(.75f, 0, 1.85f);
			spark6L.localPosition = new Vector3(-.75f, 0, 0.55f);
			spark6R.localPosition = new Vector3(.75f, 0, 0.55f);

			spark5L.gameObject.SetActive(true);
			spark5R.gameObject.SetActive(true);
			spark6L.gameObject.SetActive(true);
			spark6R.gameObject.SetActive(true);

			// Native clips own reach-rod scale. The endpoint presentation handles
			// its cab span without the old approximate 1.2 stretch.

			//hide mechanical lubricator linkage
			driveR.Find("s282_mech_cutoff_rail/s282_mech_lubricator_rod").gameObject.SetActive(false);
			driveR.Find("LubricatorParts").gameObject.SetActive(false);

			splitS282A.MoveCylinders(new Vector3(0, -0.11f, 0));

			lDryPipe.localPosition = new Vector3(0, -0.5f, 0);
			rDryPipe.localPosition = new Vector3(0, -0.5f, 0);
			lDryPipe.localScale = new Vector3(-1, 1.2f, 1);
			rDryPipe.localScale = new Vector3(-1, 1.2f, 1);

			//crosshead guide and lifting arm support
			lfCrossheadBracket.localPosition = new Vector3(0, -0.1f, 0);
			rfCrossheadBracket.localPosition = lfCrossheadBracket.localPosition;
			lLiftingArmSupport.gameObject.SetActive(false);
			rLiftingArmSupport.gameObject.SetActive(false);

			//hide or show valve gear
			if (!ArrangementSettings.show12CoupledValveGear)
				HideValveGear();

			//show brake calipers
			rightFirstBrakeCaliper.localPosition = new Vector3(0, -0.04f, -0.26f);
			leftFirstBrakeCaliper.localPosition = new Vector3(0, -0.04f, -0.26f);
			rightSecondBrakeCaliper.localPosition = new Vector3(0, -0.04f, -1.7f);
			leftSecondBrakeCaliper.localPosition = new Vector3(0, -0.04f, -1.7f);
			rightThirdBrakeCaliper.localPosition = new Vector3(0, -0.045f, 0.25f);
			leftThirdBrakeCaliper.localPosition = new Vector3(0, -0.045f, 0.25f);
			rightFourthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -1.05f);
			leftFourthBrakeCaliper.localPosition = new Vector3(0, -0.045f, -1.05f);

			leftFifthBrakeCaliper.gameObject.SetActive(true);
			rightFifthBrakeCaliper.gameObject.SetActive(true);
			leftSixthBrakeCaliper.gameObject.SetActive(true);
			rightSixthBrakeCaliper.gameObject.SetActive(true);

			leftFifthBrakeShoe.gameObject.SetActive(true);
			rightFifthBrakeShoe.gameObject.SetActive(true);
			leftSixthBrakeShoe.gameObject.SetActive(true);
			rightSixthBrakeShoe.gameObject.SetActive(true);

			//lubrication
			lubricator.localPosition = new Vector3(0f, -0.03f, 0.15f);
			lubricatorSupport.localPosition += lubricator.localPosition;
			lubricatorSightGlass.localPosition += lubricator.localPosition;
			rOilLines.localPosition = lubricator.localPosition;
			fOilLines.localPosition = lubricator.localPosition;

			//move lubrication and air stuff in interior
			// External control placement is applied once from its captured native baseline.
		}

		private void ShowNoDrivers()
		{
			driveL.gameObject.SetActive(false);
			driveR.gameObject.SetActive(false);

			leftFirstBrakeCaliper.gameObject.SetActive(false);
			leftSecondBrakeCaliper.gameObject.SetActive(false);
			leftThirdBrakeCaliper.gameObject.SetActive(false);
			leftFourthBrakeCaliper.gameObject.SetActive(false);
			leftFifthBrakeCaliper.gameObject.SetActive(false);
			leftSixthBrakeCaliper.gameObject.SetActive(false);
			rightFirstBrakeCaliper.gameObject.SetActive(false);
			rightSecondBrakeCaliper.gameObject.SetActive(false);
			rightThirdBrakeCaliper.gameObject.SetActive(false);
			rightFourthBrakeCaliper.gameObject.SetActive(false);
			rightFifthBrakeCaliper.gameObject.SetActive(false);
			rightSixthBrakeCaliper.gameObject.SetActive(false);

			leftFirstBrakeShoe.gameObject.SetActive(false);
			leftSecondBrakeShoe.gameObject.SetActive(false);
			leftThirdBrakeShoe.gameObject.SetActive(false);
			leftFourthBrakeShoe.gameObject.SetActive(false);
			leftFifthBrakeShoe.gameObject.SetActive(false);
			leftSixthBrakeShoe.gameObject.SetActive(false);
			rightFirstBrakeShoe.gameObject.SetActive(false);
			rightSecondBrakeShoe.gameObject.SetActive(false);
			rightThirdBrakeShoe.gameObject.SetActive(false);
			rightFourthBrakeShoe.gameObject.SetActive(false);
			rightFifthBrakeShoe.gameObject.SetActive(false);
			rightSixthBrakeShoe.gameObject.SetActive(false);

			driveAxle1.gameObject.SetActive(false);
			driveAxle2.gameObject.SetActive(false);
			driveAxle3.gameObject.SetActive(false);
			driveAxle4.gameObject.SetActive(false);

#if !B99_ALL_STANDARD
			steamEngine.maxCutoff = 0f;

			loco.transform.Find("[sim]/poweredAxles").GetComponent<ConfigurablePortDefinition>().value = 0;
			loco.transform.Find("[sim]/traction").GetComponent<WheelslipController>().numberOfPoweredAxlesPort.Value = 0;
#endif
		}

		//------ SHOW TRAILING WHEELS ------

		//Show the vanilla big trailing axle
		private void ShowTwoTrailingWheelsVanilla()
		{
			firstRearAxle.localPosition = new Vector3(0, 0.53f, -2.53f);
			firstRearAxle.gameObject.SetActive(true);
		}

		//Show the small trailing axle where the vanilla trailing axle is
		private void ShowTwoTrailingWheels()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.36f, -2.53f);
			secondRearAxle.gameObject.SetActive(true);
		}

		//Show the small trailing axle at the position suggested by discord
		private void ShowTwoTrailingWheelsAlternate()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.36f, -2.25f);
			secondRearAxle.gameObject.SetActive(true);
		}

		private void ShowTwoTrailingWheelsFor4Coupled()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.44f, -2.53f);
			secondRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondRearAxle.gameObject.SetActive(true);
		}

		private void ShowTwoTrailingWheelsFor4CoupledAlternate()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.44f, -2.25f);
			secondRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondRearAxle.gameObject.SetActive(true);
		}

		//show the vanilla training wheels in the position needed for the x-6-2 engines
		private void ShowTwoTrailingWheelsFor4CoupledVanilla()
		{
			firstRearAxle.transform.localPosition = new Vector3(0, 0.53f, -2.53f);
			firstRearAxle.gameObject.SetActive(true);
		}

		private void ShowTwoTrailingWheelsFor6Coupled()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.44f, -3.1f);
			secondRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondRearAxle.gameObject.SetActive(true);
		}

		//show the vanilla training wheels in the position needed for the 4-6-2 engines
		private void ShowTwoTrailingWheelsFor6CoupledVanilla()
		{
			firstRearAxle.transform.localPosition = new Vector3(0, 0.53f, -3.1f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.57f, 0.1f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.4f, 1.4f);
			firstRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		//Show the small trailing axle where the vanilla trailing axle is and scale it up
		private void ShowTwoTrailingWheelsFor482()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.44f, -3.1f);
			secondRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondRearAxleSupport.localPosition = new Vector3(0, 0.44f, 0.1f);
			secondRearAxleSupport.localScale = new Vector3(1, 1.7f, 1.3f);
			secondRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		//the ten-coupled engines (x-10-2) need a trailing axle further back than the
		//trailing axle for the eight coupled engines (x-8-2).
		private void ShowTwoTrailingWheelsFor10Coupled()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.36f, -3.1f);
			secondRearAxleSupport.localPosition = new Vector3(0, 0.44f, 0.1f);
			secondRearAxleSupport.localScale = new Vector3(1, 1.7f, 1.3f);
			secondRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		//show the vanilla training wheels in the position needed for the x-10-2 engines
		// Fleet rule (James, 18 Nov 2026): trailing wheels at least 40 cm behind
		// the drivers. The large vanilla wheel sits 0.1 m further back than the
		// small one (0.41 m behind the native-scale fifth driver).
		private void ShowTwoTrailingWheelsFor10CoupledVanilla()
		{
			firstRearAxle.transform.localPosition = new Vector3(0, 0.53f, -3.2f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.6f, 0.0f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.34f, 1.34f);
			firstRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		//show the small training wheels in the position needed for the x-12-2 engines
		// Fleet rule: 0.28 m further back, 41 cm behind the .84-scaled sixth driver.
		// The 2-10-10-2 calls this and then shifts relative to it (unaffected).
		private void ShowTwoTrailingWheelsFor12Coupled()
		{
			secondRearAxle.transform.localPosition = new Vector3(0, 0.36f, -3.38f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.57f, -0.18f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.4f, 1.4f);
			secondRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		// Fleet rule: whole truck 0.2 m back, 41 cm behind the 4-4-4's rear driver.
		private void ShowFourTrailingWheelsFor4Coupled()
		{
			secondRearAxle.transform.localPosition = new Vector3(0, 0.44f, -2.25f);
			secondRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			thirdRearAxle.transform.localPosition = new Vector3(0, 0.44f, -3.7f);
			thirdRearAxle.localScale = new Vector3(1, 1.25f, 1.25f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.4f, -0.5f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.7f, 1.3f);
			secondRearAxle.gameObject.SetActive(true);
			thirdRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		//Show four trailing wheels for 8-coupled engines
		// Fleet rule: truck 0.16 m back, 40 cm behind the native rear driver.
		private void ShowFourTrailingWheels()
		{
			secondRearAxle.localPosition = new Vector3(0, 0.36f, -2.68f);
			thirdRearAxle.localPosition = new Vector3(0, 0.36f, -1.48f);
			secondRearAxle.gameObject.SetActive(true);
			thirdRearAxle.gameObject.SetActive(true);
		}

		// Truck moved 0.48 m forward (18 Nov 2026, James): 45 cm tyre to tyre
		// behind the 1.11-scaled rear driver; wheelbase and frame offset kept.
		private void ShowFourTrailingWheelsForBig8Coupled()
		{
			secondRearAxle.transform.localPosition = new Vector3(0, 0.36f, -2.04f);
			thirdRearAxle.transform.localPosition = new Vector3(0, 0.36f, -3.22f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.4f, -0.02f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.7f, 1.3f);
			secondRearAxle.gameObject.SetActive(true);
			thirdRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		// Fleet rule: whole truck 0.33 m back, 41 cm behind the z1.65 rear driver
		// (Northern, x-10-4, Hudson). The Little Boy calls this and then shifts
		// the truck relative to it, so it is unaffected.
		private void ShowFourTrailingWheelsFor10Coupled()
		{
			secondRearAxle.transform.localPosition = new Vector3(0, 0.36f, -3.03f);
			thirdRearAxle.transform.localPosition = new Vector3(0, 0.36f, -4.03f);
			secondRearAxleSupport.transform.localPosition = new Vector3(0, 0.4f, -0.83f);
			secondRearAxleSupport.transform.localScale = new Vector3(1, 1.7f, 1.3f);
			secondRearAxle.gameObject.SetActive(true);
			thirdRearAxle.gameObject.SetActive(true);
			secondRearAxleSupport.gameObject.SetActive(true);
		}

		private void SetMassOnTrainPlate(int mass)
		{
			string massText = Mathf.RoundToInt(mass) + "kg";
			string lengthText = $"{loco.InterCouplerDistance:0.#}m";
			loco.trainPlatesCtrl.carMassLengthText = massText + lengthText.PadLeft(23 - massText.Length);
			foreach (TrainCarPlate trainCarPlate in loco.trainPlatesCtrl.trainCarPlates)
			{
				trainCarPlate.carMassLength.text = loco.trainPlatesCtrl.carMassLengthText;
			}
		}
	}
}
