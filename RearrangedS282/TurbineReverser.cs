#if B99_TURBINE_TRIAL
using DV.CabControls;
using DV.HUD;
using DV.UI;
using DV.UIFramework;
using DV.Utils;
using UnityEngine;

namespace RearrangedS282
{
    // James, 9 Dec 2026: the S2 had a separate reverse turbine and no cut-off, so on the Turbine
    // the reverser is a three-position selector: full forward (1), neutral (.5) or full reverse
    // (0), the native ReverserControl values (port = control x 2 - 1). Whatever moves it (cab
    // lever, HUD, keyboard, scroll), once it has been left still it snaps to a notch: the nearest
    // one, or the next one in the direction it was moved if it was only nudged. A change into the
    // opposite direction is refused unless TurbineDrive accepts it (regulator closed, loco and
    // drivers at rest); the selector then goes to neutral, which closes admission, and a short
    // note says why. Neutral is always allowed. Single player only, as TurbineDrive.
    internal sealed class TurbineReverser : MonoBehaviour
    {
        private const float Tolerance = TurbineControlRules.Tolerance, SettleSeconds = .25f, NoteSeconds = 4f, NoteRepeat = 2f;
        internal const string RefusedNote = "Turbine: stop and close the regulator before changing direction.";

        private TrainCar car;
        private TurbineDrive drive;
        private float snapped = TurbineControlRules.Neutral, lastValue = float.NaN, still, nextNote;
        private GameObject note;
        private GameObject scannedInterior;
        private ControlImplBase lever;

        internal static TurbineReverser Attach(TrainCar car, TurbineDrive drive)
        {
            var owner = car.gameObject.AddComponent<TurbineReverser>();
            owner.car = car;
            owner.drive = drive;
            var control = car.SimController?.controlsOverrider?.Reverser;
            if (control != null) owner.snapped = TurbineControlRules.Nearest(control.Value);
            return owner;
        }

        private void LateUpdate()
        {
            if (car == null || drive == null || !drive.CanDrive || !drive.HasTicked) return;
            var control = car.SimController?.controlsOverrider?.Reverser;
            if (control == null) return;
            float value = control.Value;
            if (Held() || Mathf.Abs(value - lastValue) > Tolerance)
            {
                lastValue = value;
                still = 0f;
                return;
            }
            if (Mathf.Abs(value - snapped) <= Tolerance && Mathf.Abs(value - TurbineControlRules.Nearest(value)) <= Tolerance) return;
            still += Time.unscaledDeltaTime;
            if (still < SettleSeconds) return;

            float target = TurbineControlRules.Settle(snapped, value, drive.Direction, drive.AtRest, out bool refused);
            if (refused) ShowRefusal();
            snapped = target;
            lastValue = target;
            still = 0f;
            if (Mathf.Abs(value - target) > Tolerance) control.Set(target);
        }

        // Never snap the cab lever out of the player's hand.
        private bool Held()
        {
            var interior = car.loadedInterior;
            if (interior != scannedInterior)
            {
                scannedInterior = interior;
                var manager = interior != null ? interior.GetComponentInChildren<InteriorControlsManager>(true) : null;
                lever = manager != null && manager.TryGetControl(InteriorControlsManager.ControlType.Reverser, out var reference)
                    ? reference.controlImplBase : null;
            }
            return lever != null && lever.IsGrabbed();
        }

        private void ShowRefusal()
        {
            if (Time.unscaledTime < nextNote) return;
            nextNote = Time.unscaledTime + NoteRepeat;
            Main.Logger.Log(RefusedNote);
            var manager = SingletonBehaviour<ACanvasController<CanvasController.ElementType>>.Instance?.NotificationManager;
            if (manager == null) return;
            if (note != null) manager.ClearNotification(note);
            note = manager.ShowNotification(RefusedNote, null, NoteSeconds, clearExisting: false, localize: false);
        }

        internal void Release()
        {
            enabled = false;
            car = null;
            drive = null;
            Destroy(this);
        }
    }
}
#endif
