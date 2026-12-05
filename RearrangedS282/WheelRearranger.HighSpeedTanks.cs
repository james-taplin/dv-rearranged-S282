#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 22 Nov 2026: the high-speed 2-8-x air tanks and number plates stood back from the bigger
        // drivers (the 1.75 m setback). Seat them on top of the running board instead, as the 2-2-2 does
        // (StirlingPresentation.FitReservoirPoint: native tank bottom Y1.61 up to the board top Y2.10), so the
        // driver group can go back to its place under the crosshead guide. Outboard keeps the tank off the barrel
        // as far as the board edge (|X| 1.17) allows. Pump pipes keep their native height beneath the board.
        internal const float HighSpeedTankLiftM = .49f;
        internal const float HighSpeedTankOutboardM = .14f;

        private void ApplyHighSpeedTanks(int id)
        {
            if (!IsHighSpeed(id)) return;
            foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
            {
                var container = transform.Find("LocoS282A_Body/" + lod);
                if (container == null) continue;
                foreach (Transform split in container)
                {
                    if (!split.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) continue;
                    foreach (string side in new[] { "l", "r" })
                    {
                        float sign = side == "l" ? -1f : 1f;
                        var tank = split.Find("s282a_air_tank_" + side);
                        RaiseOntoRunningBoard(tank, sign);
                        // James, 3 Dec 2026 (3.1.2): stand-offs into the boiler (ReservoirRoll); plates stay as they are.
                        ReservoirRoll.Apply(transform, tank, sign, ReservoirRoll.NativeAxisX + HighSpeedTankOutboardM,
                            ReservoirRoll.NativeAxisY + HighSpeedTankLiftM);
                    }
                }
            }
            foreach (string name in new[] { "[car plate anchor1]", "[car plate anchor2]" })
            {
                var anchor = transform.Find(name);
                if (anchor != null) RaiseOntoRunningBoard(anchor, Mathf.Sign(transform.InverseTransformPoint(anchor.position).x));
            }
        }

        private void RaiseOntoRunningBoard(Transform part, float side)
        {
            if (part == null) return;
            part.position += transform.TransformVector(new Vector3(side * HighSpeedTankOutboardM, HighSpeedTankLiftM, 0f));
        }
    }
}
#endif
