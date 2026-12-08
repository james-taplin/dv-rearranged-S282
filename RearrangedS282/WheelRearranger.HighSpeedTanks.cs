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
            RaiseReservoirsOntoBoard();
        }

        // James, 7 Dec 2026: the multiplex layouts take the same raised tanks, clearing
        // the space under the boards so the articulated steam runs can come inboard.
        // Fat Fellow included (James, 7 Dec 2026): on its 75 mm wider barrel (r ~.711 about y2.607)
        // the raised, rolled tank (axis ~(.935, 2.325), r .225) still clears by ~4 cm; only the
        // stand-offs reach ~8 cm into the barrel, as intended.
        internal static bool RaisesReservoirs(int id) => IsHighSpeed(id) || WheelArrangement.IsArticulatedId(id);

        private void RaiseReservoirsOntoBoard()
        {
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
            // Absolute from the native anchor (keeps the current z, which the body layout owns), so a
            // repeated or stale application cannot stack the raise.
            foreach (string name in PlateAnchors.Names)
            {
                var anchor = transform.Find(name);
                if (anchor == null) continue;
                float side = PlateAnchors.Side(transform, anchor);
                PlateAnchors.Set(transform, anchor, new Vector3(side * (PlateAnchors.NativeX + HighSpeedTankOutboardM),
                    PlateAnchors.NativeY + HighSpeedTankLiftM, PlateAnchors.Current(transform, anchor).z));
            }
        }

        // As the raised x-4-x casing does (Show4Drivers, 22 Nov 2026): base (native y1.798)
        // flush on the running board top (y2.224), support hidden. Drive rod, sight glass,
        // oil lines and cab controls follow lubricator.localPosition. Keeps its x/z.
        internal const float LubricatorBoardLiftM = .426f;
        private void SeatLubricatorOnBoard()
        {
            if (lubricator == null) return;
            var before = lubricator.localPosition;
            if (before.y >= LubricatorBoardLiftM - .01f) return;
            lubricator.localPosition = new Vector3(before.x, LubricatorBoardLiftM, before.z);
            if (lubricatorSupport != null) lubricatorSupport.gameObject.SetActive(false);
            if (lubricatorSightGlass != null) lubricatorSightGlass.localPosition += lubricator.localPosition - before;
            if (rOilLines != null) rOilLines.localPosition = lubricator.localPosition;
            if (fOilLines != null) fOilLines.localPosition = lubricator.localPosition;
        }

        private void RaiseOntoRunningBoard(Transform part, float side)
        {
            if (part == null) return;
            part.position += transform.TransformVector(new Vector3(side * HighSpeedTankOutboardM, HighSpeedTankLiftM, 0f));
        }
    }
}
#endif
