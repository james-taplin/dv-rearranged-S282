using System;
using System.Collections.Generic;

namespace RearrangedS282
{
    // Scoped presentation pitch, expressed in metres along the locomotive.
    // Driver 3 remains the native main axle; this does not change wheel size,
    // crank throw, cylinder dimensions or any simulation definition.
    internal sealed class DriverLayout
    {
        internal const float DefaultExtraPitchM = .15f, MaximumExtraPitchM = .20f;
        internal const float MaximumPrairieExtraPitchM = .22f;
        // James, 23 Nov 2026: the 4-6-0 Ten-Wheeler's rear driver sits this far behind its native place; the other two stay.
        internal const float TenWheelerRearSetbackM = .50f;
        internal const int TenWheelerId = 3;
        // The 2-6-4 Adriatic's three drivers stand 2.25 m apart, as on the British 2-6-4s.
        internal const int AdriaticId = 58;
        internal const float AdriaticExtraPitchM = .366f;
        // The 2-8-2T Mikado Tank's four drivers stand 1.80 m apart (James, 31 Dec 2026): native drivers 2, 3 and 4,
        // and a fifth behind them.
        internal const int MikadoTankId = 60;
        internal const float MikadoTankExtraPitchM = .25f;
        internal const int MainDriverNumber = 3;
        private readonly IReadOnlyList<int> drivers;

        internal int ArrangementId { get; }
        internal float ExtraCoupledPitchM { get; }
        internal IReadOnlyList<int> Drivers => drivers;
        internal bool FourDrivers => ArrangementId == MikadoTankId;
        internal bool ThreeDrivers => IsThreeDriverId(ArrangementId);
        internal static bool Supports(int id) => id == 34 || id == 35 || id == 0 || id == 1 || id == 2 || id == 44 || id == TenWheelerId || id == AdriaticId || id == 59 || id == MikadoTankId;
        internal static bool IsThreeDriverId(int id) => id == 34 || id == 44 || id == TenWheelerId || id == AdriaticId || id == 59 || id == MikadoTankId;

        private DriverLayout(int id, float pitch)
        {
            ArrangementId = id;
            ExtraCoupledPitchM = pitch;
            drivers = Array.AsReadOnly(ThreeDrivers ? new[] { 2, 3, 4 } : new[] { 2, 3 });
        }

        internal static DriverLayout Create(int id, float requestedPitchM)
        {
            if (!Supports(id)) throw new ArgumentOutOfRangeException(nameof(id));
            return new DriverLayout(id, ClampExtraPitch(requestedPitchM, id));
        }

        internal static float ClampExtraPitch(float requestedPitchM, int id = -1)
        {
            if (float.IsNaN(requestedPitchM) || float.IsInfinity(requestedPitchM)) requestedPitchM = DefaultExtraPitchM;
            return Math.Max(0f, Math.Min(id == MikadoTankId ? MikadoTankExtraPitchM : id == TenWheelerId ? TenWheelerRearSetbackM : (id == AdriaticId || id == 59) ? AdriaticExtraPitchM : id == 44 ? MaximumPrairieExtraPitchM : MaximumExtraPitchM,
                (float)Math.Round(requestedPitchM * 100d, MidpointRounding.AwayFromZero) / 100f));
        }

        internal float DriverOffsetM(int number)
        {
            // The Ten-Wheeler's setting is its rear driver's setback alone: the front and main drivers stay.
            if (number == 2) return ArrangementId == TenWheelerId ? 0f : ExtraCoupledPitchM;
            if (number == 3) return 0f;
            if (number == 4 && ThreeDrivers) return -ExtraCoupledPitchM;
            throw new ArgumentOutOfRangeException(nameof(number));
        }

        internal float[] OriginalRodPins()
            // Measured bore centres of the original generated meshes, rather
            // than the rounded coordinates used by their historical recipes.
            => ThreeDrivers ? new[] { -3.105580162f, -1.55294514f }
                : new[] { -.169580162f, 1.69832514f };
    }
}
