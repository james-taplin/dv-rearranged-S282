using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DV;
using DV.Localization;
using DV.Logic.Job;
using DV.ThingTypes;
using DV.ThingTypes.TransitionHelpers;
using DV.Utils;
using HarmonyLib;
using UnityEngine;
using VLB;

namespace RearrangedS282
{
	internal class CommsRadioS282Rearranger : MonoBehaviour, ICommsRadioMode
	{
		protected enum State
		{
			SelectS282,
			SelectWheelArrangement,
		}

		private CommsRadioController Controller => GetComponent<CommsRadioController>();

		public ButtonBehaviourType ButtonBehaviour { get; private set; }

		public CommsRadioDisplay display;
		public Transform signalOrigin;
		public Material selectionMaterial;
		public Material skinningMaterial;
		public GameObject trainHighlighter;

		// Sounds
		public AudioClip HoverCarSound;
		public AudioClip SelectedCarSound;
		public AudioClip ConfirmSound;
		public AudioClip CancelSound;

		private State CurrentState;
		private LayerMask TrainCarMask;
		private RaycastHit Hit;
		private TrainCar SelectedCar = null;
		private TrainCar PointedCar = null;
		private MeshRenderer HighlighterRender;
		private static bool SettingsMenuOpen => UnityModManagerNet.UnityModManager.UI.Instance?.Opened == true;
#if B99_ALL_STANDARD
		internal static string ReapplyStatus { get; private set; }
		internal TrainCar SettingsTarget => SelectedCar != null ? SelectedCar : PointedCar;
		internal string SettingsSelectionStatus => $"Radio: {CurrentState}; {ButtonBehaviour}; target " +
			(SettingsTarget != null ? SettingsTarget.ID : "none");

		internal void ResetSelectionFromSettings()
		{
			Main.Logger.Log("Radio selection reset from UMM: " + SettingsSelectionStatus);
			ResetState();
			ReapplyStatus = "Radio selection reset. Close UMM, select the S282, then cycle arrangements.";
		}

		internal void ReapplyFromSettings()
		{
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            if (Stage2RuntimeChecks.Running) { ReapplyStatus = "Wait for the structural test to finish before reapplying."; return; }
#endif
			var target = SettingsTarget;
			if (!S282Target.CanModify(target) || signalOrigin == null ||
				(target.transform.position - signalOrigin.position).magnitude > SIGNAL_RANGE)
			{
				ReapplyStatus = "Highlight the S282 with the wheel-arranger radio before opening UMM.";
				return;
			}
			var rearranger = target.GetOrAddComponent<WheelRearranger>();
			int id = (int)rearranger.currentWA;
			Main.Logger.Log($"UMM reapply requested: {target.ID}, {WheelArrangement.WheelArrangementNames[id]}; " + SettingsSelectionStatus);
			bool applied = MultiplayerSync.RequestChange(target, id, out var reason);
			ReapplyStatus = MultiplayerSync.IsClient ? reason : applied ? $"Reapplied {WheelArrangement.WheelArrangementNames[id]} to {target.ID}."
				: "Reapply refused: " + reason;
			Main.Logger.Log(ReapplyStatus);
			ResetState();
		}
#endif

		private static bool Offered(int id)
        {
#if B99_ALL_STANDARD
            if (WheelArrangement.IsTank(id)) return TankVehicle.Available;
#endif
            return WheelArrangement.IsRuntimeId(id);
        }

        private static int NextChoice(int id, int direction)
        {
            int next = WheelArrangement.NextRuntimeId(id, direction);
            while (!Offered(next) && next != id) next = WheelArrangement.NextRuntimeId(next, direction);
            return next;
        }

        private int selectedWheelArrangement = (int)WheelArrangementType.s282;

		private const float SIGNAL_RANGE = 100f;
		private static readonly Vector3 HIGHLIGHT_BOUNDS_EXTENSION = new Vector3(0.25f, 0.8f, 0f);
		private static readonly Color LASER_COLOR = new Color(0f, 0.4f, 0.07f);

		public Color GetLaserBeamColor()
		{
			return LASER_COLOR;
		}
		public void OverrideSignalOrigin(Transform signalOrigin) => this.signalOrigin = signalOrigin;

		#region Initialization

		public void Awake()
		{
			// steal components from other radio modes
			CommsRadioCarDeleter deleter = Controller.deleteControl;

			if (deleter != null)
			{
				signalOrigin = deleter.signalOrigin;
				display = deleter.display;
				selectionMaterial = new Material(deleter.selectionMaterial);
				skinningMaterial = new Material(deleter.deleteMaterial);
				// Each mode owns its highlight object; do not reparent the vanilla one.
				trainHighlighter = Instantiate(deleter.trainHighlighter);

				// sounds
				HoverCarSound = deleter.hoverOverCar;
				SelectedCarSound = deleter.warningSound;
				ConfirmSound = deleter.confirmSound;
				CancelSound = deleter.cancelSound;
			}
			else
			{
				Main.Logger.Error("CommsRadioS282Rearranger: couldn't get properties from siblings");
			}

			if (!signalOrigin)
			{
				Main.Logger.Error("CommsRadioS282Rearranger: signalOrigin on isn't set, using this.transform!");
				signalOrigin = transform;
			}

			if (display == null)
			{
				Main.Logger.Error("CommsRadioS282Rearranger: display not set, can't function properly!");
			}

			if ((selectionMaterial == null) || (skinningMaterial == null))
			{
				Main.Logger.Error("CommsRadioS282Rearranger: Selection material(s) not set. Visuals won't be correct.");
			}

			if (trainHighlighter == null)
			{
				Main.Logger.Error("CommsRadioS282Rearranger: trainHighlighter not set, can't function properly!!");
			}

			if ((HoverCarSound == null) || (SelectedCarSound == null) || (ConfirmSound == null) || (CancelSound == null))
			{
				Main.Logger.Error("Not all audio clips set, some sounds won't be played!");
			}

			TrainCarMask = LayerMask.GetMask(new string[]
			{
			"Train_Big_Collider"
			});

			if (trainHighlighter != null)
			{
				HighlighterRender = trainHighlighter.GetComponentInChildren<MeshRenderer>(true);
				trainHighlighter.SetActive(false);
				trainHighlighter.transform.SetParent(null);
			}
		}

		public void Enable() { }

		public void Disable()
		{
			ResetState();
		}

		public void SetStartingDisplay()
		{
			string content = "Select an S282 to rearrange its wheels.";
#if B99_ALL_STANDARD
			if (MultiplayerSync.InSession) content += "\n" + MultiplayerSync.Status;
#endif
			display.SetDisplay("WHEEL REARRANGER", content, "");
		}

		#endregion

		#region Car Highlighting

		private void HighlightCar(TrainCar car, Material highlightMaterial)
		{
			if (car == null)
			{
				Debug.LogError("Highlight car is null. Ignoring request.");
				return;
			}

			if (!S282Target.CanModify(car))
			{
				Debug.LogError("Tried to rearrange something that wasn't an S282.");
				return;
			}

			if (!EnsureHighlighter()) return;
			HighlighterRender.material = highlightMaterial;

			trainHighlighter.transform.localScale = car.Bounds.size + HIGHLIGHT_BOUNDS_EXTENSION;
			Vector3 b = car.transform.up * (trainHighlighter.transform.localScale.y / 2f);
			Vector3 b2 = car.transform.forward * car.Bounds.center.z;
			Vector3 position = car.transform.position + b + b2;

			trainHighlighter.transform.SetPositionAndRotation(position, car.transform.rotation);
			trainHighlighter.SetActive(true);
			trainHighlighter.transform.SetParent(car.transform, true);
		}

		private void ClearHighlightedCar()
		{
			if (trainHighlighter == null) return;
			trainHighlighter.SetActive(false);
			trainHighlighter.transform.SetParent(null);
		}

		// The highlighter is parented to the car it marks, so deleting that car
		// (another player, job cleanup, the native deleter) destroys it too.
		// Rebuild it from the native deleter's template instead of failing on
		// every later use of this radio mode.
		private bool EnsureHighlighter()
		{
			if (trainHighlighter != null && HighlighterRender != null) return true;
			var template = Controller != null && Controller.deleteControl != null ? Controller.deleteControl.trainHighlighter : null;
			if (template == null)
			{
				Main.Logger.Error("CommsRadioS282Rearranger: the native highlighter template is unavailable.");
				return false;
			}
			if (trainHighlighter != null) Destroy(trainHighlighter);
			trainHighlighter = Instantiate(template);
			HighlighterRender = trainHighlighter.GetComponentInChildren<MeshRenderer>(true);
			trainHighlighter.SetActive(false);
			trainHighlighter.transform.SetParent(null);
			return HighlighterRender != null;
		}

		private void PointToCar(TrainCar car)
		{
			if (PointedCar != car)
			{
				if (car != null)
				{
					PointedCar = car;
					HighlightCar(PointedCar, selectionMaterial);
					CommsRadioController.PlayAudioFromRadio(HoverCarSound, transform);
				}
				else
				{
					PointedCar = null;
					ClearHighlightedCar();
				}
			}
		}

		#endregion

		#region State Machine Actions

		private void SetState(State newState)
		{
			if (newState == CurrentState) return;

			CurrentState = newState;
			switch (CurrentState)
			{
				case State.SelectS282:
					SetStartingDisplay();
					ButtonBehaviour = ButtonBehaviourType.Regular;
					break;

				case State.SelectWheelArrangement:
                    if (!Offered(selectedWheelArrangement)) selectedWheelArrangement = NextChoice(selectedWheelArrangement, 1);
					SetSelectedWheelArrangement(selectedWheelArrangement);
					ButtonBehaviour = ButtonBehaviourType.Override;
					break;
			}
		}

		private void ResetState()
		{
			PointedCar = null;

			SelectedCar = null;
			ClearHighlightedCar();

			SetState(State.SelectS282);
		}

		public void OnUpdate()
		{
			if (SettingsMenuOpen) return;
			TrainCar trainCar;

			switch (CurrentState)
			{
				case State.SelectS282:
					if (!(SelectedCar == null))
					{
						Main.Logger.Error("Invalid setup for current state, reseting flags!");
						ResetState();
						return;
					}

					//Check if not pointing at anything
					if (!Physics.Raycast(signalOrigin.position, signalOrigin.forward, out Hit, SIGNAL_RANGE, TrainCarMask))
					{
						PointToCar(null);
					}
					else
					{
						//Try to get the traincar we're pointing at
						trainCar = TrainCar.Resolve(Hit.transform.root);

						//Only highlight this traincar if it's an unexploded S282
						if (S282Target.CanModify(trainCar)
							&& trainCar.transform.GetComponent<ExplosionModelHandler>()?.usingExplodedModel != true)
						{
							PointToCar(trainCar);
						}
						else PointToCar(null);
					}

					break;

				case State.SelectWheelArrangement:
					// Only the selected locomotive can confirm; clicking anything
					// else cancels. Keep that locomotive marked and never move
					// the highlight to its tender or another car as if it could.
					trainCar = Physics.Raycast(signalOrigin.position, signalOrigin.forward, out Hit, SIGNAL_RANGE, TrainCarMask)
						? TrainCar.Resolve(Hit.transform.root) : null;
					bool aiming = trainCar != null && trainCar == SelectedCar;
					var target = aiming ? SelectedCar : null;
					if (PointedCar != target)
					{
						PointedCar = target;
						if (SelectedCar != null) HighlightCar(SelectedCar, aiming ? selectionMaterial : skinningMaterial);
						if (aiming) CommsRadioController.PlayAudioFromRadio(HoverCarSound, transform);
					}
					display.SetAction(aiming ? "confirm" : "cancel");

					break;

				default:
					ResetState();
					break;
			}
		}

		//Gets called when we click with the comms radio
		public void OnUse()
		{
			CommsRadio_Awake_Patch.rearranger = this;
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            if (Stage2RuntimeChecks.Running) return;
#endif
			if (SettingsMenuOpen) return;
			switch (CurrentState)
			{
				case State.SelectS282:
					if (S282Target.CanModify(PointedCar))
					{
						SelectedCar = PointedCar;
						PointedCar = null;

						HighlightCar(SelectedCar, skinningMaterial);
						CommsRadioController.PlayAudioFromRadio(SelectedCarSound, transform);
						SetState(State.SelectWheelArrangement);
					}
					break;

				case State.SelectWheelArrangement:
					bool refused = false;
					if ((PointedCar != null) && (PointedCar == SelectedCar))
					{
						//clicked on the selected car again, this means confirm
						bool applied = ApplySelectedWheelArrangement();
						refused = !applied;
						CommsRadioController.PlayAudioFromRadio(applied ? ConfirmSound : CancelSound, transform);
					}
					else
					{
						//clicked off the selected car, this means cancel
						CommsRadioController.PlayAudioFromRadio(CancelSound, transform);
					}
					ResetState();
					// James, 21 Nov 2026: say why on the radio, not only in the log/UMM.
					// The start screen keeps it until the next S282 is selected.
#if B99_ALL_STANDARD
					if (refused) display.SetDisplay("WHEEL REARRANGER", "Refused: " + ShortRefusal(ReapplyStatus), "");
#endif
					break;
			}
		}

		public bool ButtonACustomAction()
		{
			if (SettingsMenuOpen) return true;
			if (CurrentState == State.SelectWheelArrangement)
			{
				selectedWheelArrangement = NextChoice(selectedWheelArrangement, -1);
				SetSelectedWheelArrangement(selectedWheelArrangement);
				return true;
			}
			else
			{
				Main.Logger.Error($"Unexpected state {CurrentState}!");
				return false;
			}
		}

		public bool ButtonBCustomAction()
		{
			if (SettingsMenuOpen) return true;
			if (CurrentState == State.SelectWheelArrangement)
			{
				selectedWheelArrangement = NextChoice(selectedWheelArrangement, 1);
				SetSelectedWheelArrangement(selectedWheelArrangement);
				return true;
			}
			else
			{
				Main.Logger.Error($"Unexpected state {CurrentState}!");
				return false;
			}
		}

		#endregion

		#region wheel arrangment stuff

		// Every refusal names its own reason, so the radio never repeats an
		// older status (for example the previous locomotive's success).
		private bool RefuseSelection(string logMessage, string reason)
		{
			Main.Logger.Error(logMessage);
#if B99_ALL_STANDARD
			ReapplyStatus = reason;
#endif
			return false;
		}

		private bool ApplySelectedWheelArrangement()
		{
			if (!Offered(selectedWheelArrangement))
				return RefuseSelection("Tried to select out-of-bounds wheel arrangement",
					"The selected arrangement is not available in this build.");
			if (SelectedCar == null)
				return RefuseSelection("Tried to select null locomotive",
					"The selected locomotive is no longer available. Select it again.");
			if (!S282Target.CanModify(SelectedCar))
				return RefuseSelection("Tried to rearrange something that wasn't an S282",
					"This locomotive cannot be rearranged now. Complete its restoration and servicing first.");

#if B99_STAGE2 || B99_ALL_STANDARD
#if B99_ALL_STANDARD
			bool applied = MultiplayerSync.RequestChange(SelectedCar, selectedWheelArrangement, out var reason);
			ReapplyStatus = reason ?? (applied ? "Arrangement applied." : "Arrangement refused.");
			if (!applied) Main.Logger.Warning(ReapplyStatus);
#else
			bool applied = SelectedCar.GetOrAddComponent<WheelRearranger>().TrySwitchStage2(selectedWheelArrangement);
#endif
			return applied;
#else
			SelectedCar.GetOrAddComponent<WheelRearranger>().SwitchWheelArrangement(selectedWheelArrangement);
			return true;
#endif
		}

		// First sentence of the refusal, without the exception type or the measured
		// detail (the full text stays in the log and the UMM panel).
		internal static string ShortRefusal(string reason)
		{
			if (string.IsNullOrWhiteSpace(reason)) return "see the log or UMM panel.";
			string text = reason.Trim();
			int colon = text.IndexOf("Exception: ", StringComparison.Ordinal);
			if (colon >= 0) text = text.Substring(colon + "Exception: ".Length);
			foreach (string cut in new[] { " (", " [", "; " })
			{ int at = text.IndexOf(cut, StringComparison.Ordinal); if (at > 0) text = text.Substring(0, at); }
			int stop = text.IndexOf(". ", StringComparison.Ordinal);
			if (stop > 0) text = text.Substring(0, stop + 1);
			return text.Length <= 110 ? text : text.Substring(0, 107) + "...";
		}

		private void SetSelectedWheelArrangement(int wa)
		{
			string selectedWheelArrangement = WheelArrangement.WheelArrangementNames[wa];
			display.SetContent($"Select Wheel Arrangement:\n{selectedWheelArrangement}");
		}

		private void OnDestroy()
		{
			if (trainHighlighter != null) Destroy(trainHighlighter);
			if (selectionMaterial != null) Destroy(selectionMaterial);
			if (skinningMaterial != null) Destroy(skinningMaterial);
		}

		#endregion
	}

	[HarmonyPatch(typeof(CommsRadioController), "Awake")]
	static class CommsRadio_Awake_Patch
	{
		public static CommsRadioS282Rearranger rearranger = null;

		static void Postfix(CommsRadioController __instance, List<ICommsRadioMode> ___allModes)
		{
			var mode = __instance.GetComponent<CommsRadioS282Rearranger>();
			if (mode == null) mode = __instance.gameObject.AddComponent<CommsRadioS282Rearranger>();
			rearranger = mode;
			if (!___allModes.Contains(mode)) ___allModes.Add(mode);
		}
	}
}
