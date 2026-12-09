#if B99_TURBINE_TRIAL
using System;
using DV.Simulation.Cars;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed class TurbineDrive
    {
        private const float AtmosphereBar = 1f;
        private const float ReferenceGaugeBar = (float)TractiveEffortModel.ReferencePressureBarAbs - AtmosphereBar;
        private const float RestKmh = .5f;
        private const float Closed = .01f;
        private const float AheadFlow = 5.9f, ReverseFlow = 2f;
        private static readonly Vector2[] AheadCurve =
        {
            new Vector2(0f, 180f), new Vector2(20f, 165f), new Vector2(50f, 135f),
            new Vector2(80f, 100f), new Vector2(113f, 76f), new Vector2(161f, 48f)
        };
        private static readonly Vector2[] ReverseCurve =
        {
            new Vector2(0f, 166f), new Vector2(10f, 120f), new Vector2(20f, 80f),
            new Vector2(32f, 60f), new Vector2(35.4f, 56f)
        };

        private readonly TrainCar car;
        private readonly DrivingForce force;
        private readonly CompoundMainEngine engine;
        private float admission;
        private int direction;
        private bool ownsTorque;
        internal TurbineAudio Audio { get; private set; }
        internal TurbineReverser Selector { get; private set; }
        internal TurbinePlume Plume { get; private set; }
        internal bool ReverseEngaged => direction < 0;
        internal int Direction => direction;
        // Regulator closed with loco and drivers at rest: the only state that accepts a direction change.
        internal bool AtRest { get; private set; }
        internal bool HasTicked { get; private set; }
        internal float RotorRpm { get; private set; }
        internal float ExhaustKgPerSecond { get; private set; }
        internal float Load { get; private set; }

        private TurbineDrive(TrainCar car, DrivingForce force, CompoundMainEngine engine)
        {
            this.car = car;
            this.force = force;
            this.engine = engine;
        }

        internal static TurbineDrive Bind(TrainCar car, DrivingForce force, ReciprocatingSteamEngine engine)
        {
            if (!(engine is CompoundMainEngine main) || force == null)
                throw new InvalidOperationException("The native S282 turbine simulation is unavailable.");
            var drive = new TurbineDrive(car, force, main);
            main.Turbine = drive;
            try
            {
                drive.Audio = TurbineAudio.Create(car, drive, main.chuffEventReadOut.id);
                ArticulatedEffects.StopTurbineChuffs(car, drive.Audio);
                main.chuffFrequencyReadOut.Value = 0f;
                drive.Selector = TurbineReverser.Attach(car, drive);
                drive.Plume = TurbinePlume.Apply(car);
                return drive;
            }
            catch
            {
                drive.Release();
                throw;
            }
        }

        internal bool CanDrive => engine.Turbine == this && car != null && force != null &&
            MultiplayerSync.IsSimulationAuthority && !MultiplayerSync.InSession;
        internal bool OwnsTorque => ownsTorque && CanDrive;

        internal void Tick(float delta)
        {
            float wheelRpm = engine.crankRpm.Value;
            float wheelKmh = Mathf.Abs(wheelRpm) * force.wheelRadius * (2f * Mathf.PI * .06f);
            float roadKmh = Mathf.Abs(car.GetForwardSpeed()) * 3.6f;
            float regulator = Mathf.Clamp01(engine.throttleControl.Value);
            float reverser = engine.reverserControl.Value;
            int requested = reverser > .05f ? 1 : reverser < -.05f ? -1 : 0;
            AtRest = regulator <= Closed && roadKmh <= RestKmh && wheelKmh <= RestKmh;
            HasTicked = true;
            if (requested != direction && AtRest)
                direction = requested;

            bool engaged = requested != 0 && requested == direction;
            float target = engaged && regulator > Closed ? regulator : 0f;
            float timeConstant = target > admission ? 1f : .25f;
            admission = engaged ? Mathf.Lerp(admission, target, 1f - Mathf.Exp(-delta / timeConstant)) : 0f;
            float governor = direction < 0 ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35.4f, 37f, roadKmh)) : 1f;
            float ratedFlow = direction < 0 ? ReverseFlow : AheadFlow;
            RotorRpm = ReverseEngaged ? wheelKmh * (8300f / 35.4056f) : wheelKmh * (9000f / 160.9344f);
            float pressure = ChestPressure(engine.steamChestSteamMass);
            float pressureFraction = Mathf.Clamp01((pressure - AtmosphereBar) / ReferenceGaugeBar);
            float atmosphericMass = engine.steamChestVolume / SteamTables.SteamSpecificVolume(AtmosphereBar);
            float availableMass = Mathf.Max(0f, engine.steamChestSteamMass - atmosphericMass);
            float dischargedMass = Mathf.Min(availableMass, ratedFlow * admission * pressureFraction * governor * delta);
            float exhaustFlow = dischargedMass / delta;
            ExhaustKgPerSecond = exhaustFlow;
            engine.steamChestSteamMass -= dischargedMass;

            // Compare with the target mass after discharge. B99's reciprocating
            // helper compares pre-discharge pressure and can skip this refill.
            float intakePressure = Mathf.Max(AtmosphereBar, engine.intakePressure.Value);
            float targetMass = engine.steamChestVolume / SteamTables.SteamSpecificVolume(intakePressure);
            float intakeLimit = regulator * engine.throttleMaxFlow;
            float intakeMass = Mathf.Clamp(targetMass - engine.steamChestSteamMass,
                -intakeLimit * delta, intakeLimit * delta);
            engine.steamChestSteamMass += intakeMass;
            engine.steamChestPressureReadOut.Value = ChestPressure(engine.steamChestSteamMass);
            engine.intakeFlowReadOut.Value = intakeMass / delta;
            engine.intakeFlowNormalizedReadOut.Value = engine.intakeFlowReadOut.Value / engine.throttleMaxFlow;
            engine.exhaustFlowReadOut.Value = exhaustFlow;
            engine.exhaustPressureReadOut.Value = AtmosphereBar;

            float turns = wheelRpm / 60f * delta;
            engine.prevCrankRotation = engine.crankRotation;
            engine.crankRotation = Mathf.Repeat(engine.crankRotation + turns, 1f);
            engine.crankRotationReadOut.Value = engine.crankRotation;
            // Leave chuff event subscribers intact. Rods use the crank rotation port.
            engine.chuffFrequencyReadOut.Value = 0f;
            engine.cylindersInletValveOpen.Value = 0f;
            engine.cylinderCockFlowNormalizedReadOut.Value = 0f;
            engine.cylinderCrackFlowNormalizedReadOut.Value = 0f;
            engine.ashesInPipesReadOut.Value = 0f;
            engine.damageThisTick = 0f;
            engine.SimulateDamage(Mathf.Abs(turns));
            float health = engine.gameParams.DrivetrainFailuresAllowed ?
                Mathf.Clamp01(engine.healthStateExtIn.Value / .3f) : 1f;
            float requestedForce = direction * FullAdmissionForce(wheelKmh, direction < 0);
            float rimForce = requestedForce * (exhaustFlow / ratedFlow) * health;
            engine.torqueOut.Value = rimForce * force.wheelRadius;
            Load = Mathf.Clamp01(Mathf.Abs(rimForce) / (ReverseEngaged ? 166000f : 180000f));
            ownsTorque = true;
        }

        private float ChestPressure(float mass) => mass <= 0f ? AtmosphereBar :
            Mathf.Max(AtmosphereBar, SteamTables.SteamSpecificVolumeToPressure(engine.steamChestVolume / mass));

        internal static float FullAdmissionForce(float wheelKmh, bool reverse)
        {
            var curve = reverse ? ReverseCurve : AheadCurve;
            var last = curve[curve.Length - 1];
            float forceKn = last.y;
            for (int i = 1; i < curve.Length; i++)
            {
                if (wheelKmh > curve[i].x) continue;
                forceKn = Mathf.Lerp(curve[i - 1].y, curve[i].y, Mathf.InverseLerp(curve[i - 1].x, curve[i].x, wheelKmh));
                break;
            }
            float peakWatts = reverse ? 550000f : wheelKmh > last.x ? last.x / 3.6f * last.y * 1000f : 2400000f;
            return Mathf.Min(forceKn * 1000f, peakWatts / Mathf.Max(1f, wheelKmh / 3.6f));
        }

        internal void Release()
        {
            if (engine.Turbine != this) return;
            engine.Turbine = null;
            if (Audio != null) Audio.Release();
            Audio = null;
            if (Selector != null) Selector.Release();
            Selector = null;
            Plume?.Restore();
            Plume = null;
            // The boiler still consumes the last recorded intake on its next tick.
            StopTorque();
        }

        internal void SuspendOutput()
        {
            StopTorque();
            if (!MultiplayerSync.IsSimulationAuthority) return;
            engine.intakeFlowReadOut.Value = 0f;
            engine.intakeFlowNormalizedReadOut.Value = 0f;
        }

        private void StopTorque()
        {
            if (ownsTorque && MultiplayerSync.IsSimulationAuthority)
            {
                engine.torqueOut.Value = 0f;
                engine.torqueVelocity = 0f;
                engine.exhaustFlowReadOut.Value = 0f;
            }
            admission = 0f;
            ownsTorque = false;
        }
    }
}
#endif
