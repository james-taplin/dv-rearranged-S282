namespace RearrangedS282
{
    // This is the requested first test matrix, not a migration of existing cars.
    // Dimensions belong to measured, part-specific recipes; a preset name alone
    // must never trigger a transform, save, or physical-length change.
    internal enum BodyLengthPreset
    {
        Stock,
        VeryShort,
        Short,
        Extended
    }

    internal static class BodyLengthPresets
    {
        internal static bool TryGetInitialTest(int arrangement, out BodyLengthPreset preset)
        {
            switch ((WheelArrangementType)arrangement)
            {
                case WheelArrangementType.s222:
                case WheelArrangementType.s422:
                    preset = BodyLengthPreset.VeryShort;
                    return true;
                case WheelArrangementType.s440:
                case WheelArrangementType.s260:
                    preset = BodyLengthPreset.Short;
                    return true;
                case WheelArrangementType.s282:
                    preset = BodyLengthPreset.Stock;
                    return true;
                case WheelArrangementType.s4144:
                case WheelArrangementType.s210102:
                case WheelArrangementType.s2882Simple:
                    preset = BodyLengthPreset.Extended;
                    return true;
                default:
                    preset = BodyLengthPreset.Stock;
                    return false;
            }
        }
    }
}
