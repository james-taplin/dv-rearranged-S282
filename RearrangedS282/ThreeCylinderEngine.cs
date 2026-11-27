#if B99_ALL_STANDARD
using System;
using System.Reflection;
using LocoSim.Implementations;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 1 (James, 27 Nov 2026): the native engine
    // already models three cylinders. Its constructor sets a 1/3 crank lead and
    // six beats per revolution when numCylinders == 3, but caches the cylinder
    // array, lead, beat count, piston area and volume once. Changing the public
    // numCylinders afterwards does nothing on its own, so this rebuilds exactly
    // the fields the constructor derives from the count, per car instance, and
    // can put the stock two-cylinder values back. Ports, the definition, the
    // graph and save data (only the cracked-cylinder flag) are left alone.
    //
    // Total piston area is kept by default: each of the three bores is
    // sqrt(2/3) of the stock bore, so mean torque and swept volume per
    // revolution match the two-cylinder engine. throttleMaxFlow is not changed
    // because it also sets the regulator's intake; the per-beat valve cap
    // (cutoff / rev/s / 2 * throttleMaxFlow) therefore totals 3/2 of stock.
    // James accepted that extra power on 27 Nov 2026 (three valves pass more
    // steam): at short cutoff and speed, up to ~2x torque and 1.5x steam;
    // at long cutoff or low speed within ~10%. The regulator intake is
    // unchanged. evidence/three-cylinder-tests bounds it at those values.
    internal sealed class ThreeCylinderEngine
    {
        internal const int StockCylinders = 2, Cylinders = 3;
        internal static readonly float AreaScale = (float)StockCylinders / Cylinders;
        internal static readonly float BoreScale = (float)Math.Sqrt(AreaScale);

        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo DataField = Field("cylinderData"), LeadField = Field("pistonRotationLead"),
            ChuffField = Field("chuffsPerCycle"), AreaField = Field("pistonArea"), VolumeField = Field("cylinderVolume");
        private static readonly Type DataType = typeof(ReciprocatingSteamEngine).GetNestedType("CylinderData", BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingMemberException(nameof(ReciprocatingSteamEngine), "CylinderData");

        private readonly ReciprocatingSteamEngine engine;
        private readonly Array stockData;
        private readonly float stockLead, stockBore, stockArea, stockVolume;
        private readonly int stockChuffs;

        internal bool Active { get; private set; }
        private bool changedBore;

        private static FieldInfo Field(string name) => typeof(ReciprocatingSteamEngine).GetField(name, Fields)
            ?? throw new MissingFieldException(nameof(ReciprocatingSteamEngine), name);

        internal ThreeCylinderEngine(ReciprocatingSteamEngine engine)
        {
            this.engine = engine ?? throw new ArgumentNullException(nameof(engine));
            if (engine.numCylinders != StockCylinders)
                throw new InvalidOperationException("Three-cylinder conversion needs a stock two-cylinder engine, found " + engine.numCylinders + ".");
            stockData = (Array)DataField.GetValue(engine);
            stockLead = (float)LeadField.GetValue(engine);
            stockChuffs = (int)ChuffField.GetValue(engine);
            stockBore = engine.cylinderBore;
            stockArea = (float)AreaField.GetValue(engine);
            stockVolume = (float)VolumeField.GetValue(engine);
            if (stockData == null || stockData.Length != StockCylinders || stockLead != .25f || stockChuffs != 2 * StockCylinders ||
                !(stockBore > 0f) || !(stockArea > 0f) || !(stockVolume > 0f))
                throw new InvalidOperationException("Native two-cylinder engine state is not the expected stock layout.");
        }

        // Same arithmetic as the native constructor for numCylinders == 3.
        // keepTotalArea: false leaves the bore, area and volume as they are, for
        // the game path, where the remodelled casings already carry the smaller
        // bore through CylinderCalibration (ThreeCylinderCasingShape).
        internal void Apply(bool keepTotalArea = true)
        {
            if (Active) return;
            var data = Array.CreateInstance(DataType, Cylinders);
            for (int i = 0; i < Cylinders; i++)
                data.SetValue(Activator.CreateInstance(DataType, Fields, null, new object[] { engine }, null), i);
            try
            {
                engine.numCylinders = Cylinders;
                DataField.SetValue(engine, data);
                LeadField.SetValue(engine, 1f / 3f);
                ChuffField.SetValue(engine, Cylinders * 2);
                if (keepTotalArea)
                {
                    float bore = stockBore * BoreScale, area = (float)Math.PI / 4f * bore * bore;
                    engine.cylinderBore = bore;
                    AreaField.SetValue(engine, area);
                    VolumeField.SetValue(engine, area * engine.pistonStroke * 1000f);
                    changedBore = true;
                }
                Active = true;
            }
            catch { Active = true; Restore(); throw; }
        }

        // Back to the exact stock instances and values, including the original
        // CylinderData objects, so a converted car can return to two cylinders.
        // Bore values are put back only when Apply changed them.
        internal void Restore()
        {
            if (!Active) return;
            engine.numCylinders = StockCylinders;
            DataField.SetValue(engine, stockData);
            LeadField.SetValue(engine, stockLead);
            ChuffField.SetValue(engine, stockChuffs);
            if (changedBore)
            {
                engine.cylinderBore = stockBore;
                AreaField.SetValue(engine, stockArea);
                VolumeField.SetValue(engine, stockVolume);
                changedBore = false;
            }
            Active = false;
        }

        // True when every count-derived field agrees with numCylinders, as the
        // native constructor would have left them.
        internal static bool Consistent(ReciprocatingSteamEngine engine)
        {
            int n = engine.numCylinders;
            var data = (Array)DataField.GetValue(engine);
            float area = (float)AreaField.GetValue(engine);
            return data != null && data.Length == n && (int)ChuffField.GetValue(engine) == 2 * n &&
                (float)LeadField.GetValue(engine) == (n == 3 ? 1f / 3f : .25f) &&
                Math.Abs(area - (float)Math.PI / 4f * engine.cylinderBore * engine.cylinderBore) < .000001f &&
                Math.Abs((float)VolumeField.GetValue(engine) - area * engine.pistonStroke * 1000f) < .001f;
        }
    }
}
#endif
