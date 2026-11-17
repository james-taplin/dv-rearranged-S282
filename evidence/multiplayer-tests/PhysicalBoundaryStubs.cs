// Boundary doubles for the physical-body systems that 3.x MultiplayerSync and
// MultiplayerSync.Physical (both compiled as actual sources) call into.
// This suite covers conventional arrangements only: production behaviour for
// a car without a committed physical body is mirrored exactly (no bodyLength,
// bodyBoiler or bodyMass member; Save*/Capture pass through or return null;
// RestoreEarly succeeds without a payload). Any physical payload is refused
// loudly instead of being accepted, so this suite cannot silently claim
// physical-body coverage. Physical bodies are covered by the native
// multiplayer boundary suite (Validate.MultiplayerPhysical.ps1) and the
// body-length/boiler/mass suites.
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    internal static class ConventionalArrangementState
    {
        // Values copied from ConventionalArrangementState.cs.
        internal const string SaveKey = "RearrangedS282";
        internal const int SaveVersion = 1;
    }

    internal static class PhysicalFixture
    {
        static void Refuse(JObject arrangement, string member)
        {
            if (arrangement?[member] != null)
                throw new InvalidOperationException("Policy fixture received a physical-body payload (" + member + "); not covered here.");
        }
        internal static void RefuseAll(JObject arrangement)
        {
            Refuse(arrangement, BodyLengthRecipe.SaveMember);
            Refuse(arrangement, BodyBoilerPhysics.SaveMember);
            Refuse(arrangement, BodyMassPhysics.SaveMember);
        }
    }

    internal sealed class BodyLengthRestoration
    {
        internal static readonly List<(TrainCar car, int id)> Presentations = new();
        // Production: no BodyLengthRestoration owner -> source unchanged.
        internal static JToken SaveApplied(TrainCar car, JToken source) => source;
        // Production asserts a committed owner; conventional replicas have none,
        // so record the call for policy assertions only.
        internal static void CompletePresentation(TrainCar car, int arrangement) => Presentations.Add((car, arrangement));
    }

    internal static class BodyLengthRecipe
    {
        internal const string SaveMember = "bodyLength";
        internal static object Read(JObject arrangement) { PhysicalFixture.RefuseAll(arrangement); return null; }
    }

    internal static class BodyBoilerPhysics
    {
        internal const string SaveMember = "bodyBoiler";
        internal static readonly List<(TrainCar car, string json)> ReplicaRestores = new();
        internal static void ValidatePayload(JObject arrangement) => PhysicalFixture.RefuseAll(arrangement);
        internal static JToken Save(TrainCar car, JToken source) => source;
        internal static void RestoreBeforeNative(TrainCar car, JObject arrangement) => ValidatePayload(arrangement);
        internal static string CaptureReplicaState(TrainCar car) => null;
        internal static void ValidateReplicaState(JObject data) => throw new InvalidOperationException("Boiler replica state is not covered by the policy fixture.");
        // Production returns before touching the boiler when no bodyBoiler member exists.
        internal static void RestoreReplicaContents(TrainCar car, JObject arrangement, string json) { ValidatePayload(arrangement); ReplicaRestores.Add((car, json)); }
    }

    internal static class BodyMassPhysics
    {
        internal const string SaveMember = "bodyMass";
        internal static void ValidatePayload(JObject arrangement) => PhysicalFixture.RefuseAll(arrangement);
        internal static void RestoreSelection(TrainCar car, JObject arrangement) => ValidatePayload(arrangement);
        internal static JToken Save(TrainCar car, JToken source) => source;
    }

    internal static class BodyLengthLoad
    {
        internal static string LastError { get; private set; }
        internal static int ActiveRestores, CompletedRestores;
        // Production SingleRestore preflights one saved car; without a payload
        // there is nothing to expect and Verify has nothing to check.
        internal sealed class SingleRestore : IDisposable
        {
            internal SingleRestore(JObject data)
            {
                if (ActiveRestores != 0) throw new InvalidOperationException("Nested saved-car restoration is not supported.");
                PhysicalFixture.RefuseAll((JObject)data["simCarState"]?[ConventionalArrangementState.SaveKey]);
                ActiveRestores++;
            }
            internal void Verify() => CompletedRestores++;
            public void Dispose() => ActiveRestores--;
        }
        // Production with no bodyLength payload and no expected recipe: true.
        internal static bool RestoreEarly(TrainCar car, JObject arrangement) { PhysicalFixture.RefuseAll(arrangement); LastError = null; return true; }
    }
}
