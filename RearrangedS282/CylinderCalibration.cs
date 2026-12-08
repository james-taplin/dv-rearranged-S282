#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Reflection;
using LocoSim.Implementations;

namespace RearrangedS282
{
    // Per-car native engine instances only. No definitions, ports, stroke, boiler,
    // event counters or shared data are rewritten. Steam flow and chest volume
    // change only while a simple articulated layout shares its engines equally
    // or a compound sizes its HP and LP pairs.
    internal sealed class CylinderCalibration
    {
        private static readonly FieldInfo Area = Field("pistonArea"), Volume = Field("cylinderVolume"),
            MaxFlow = Field("throttleMaxFlow"), Chest = Field("steamChestVolume"), ChestSteam = Field("steamChestSteamMass");
        private sealed class Snapshot
        {
            internal ReciprocatingSteamEngine Engine;
            internal float Bore, Stroke, Area, Volume, Flow, ChestVolume;
            internal int Cylinders;
        }
        // The working size an engine starts from before any capacity scale.
        private struct Base
        {
            internal Snapshot Stock;
            internal float Bore, Flow, ChestVolume;
        }
        // 3.x sizes locomotive cylinders from their visible casings only. The
        // former design-adhesion (reduction-only FoA) mode was removed with its
        // setting; the tender engine keeps its own reduction below.
        private readonly Snapshot[] stock;
        internal bool GeometrySizing { get; private set; }
        internal int EqualisedEngines { get; private set; }
        internal float TenderAreaScale { get; private set; } = 1f;
        internal double TenderMinimumFactorOfAdhesion { get; private set; }
        internal const float TenderDesignMassKg = 50000f, TenderDesignDriverShare = .8f;

        private static FieldInfo Field(string name) => typeof(ReciprocatingSteamEngine).GetField(name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingFieldException(name);

        internal CylinderCalibration(ReciprocatingSteamEngine[] engines, float radius, float coefficient, int powered, int axles)
        {
            if (engines == null || engines.Length == 0 || !(radius > 0) || !(coefficient > 0) || powered <= 0 || axles < powered)
                throw new ArgumentException("Native cylinder calibration baseline is unavailable.");
            stock = engines.Select(e => new Snapshot { Engine = e, Bore = e.cylinderBore, Stroke = e.pistonStroke,
                Cylinders = e.numCylinders, Area = (float)Area.GetValue(e), Volume = (float)Volume.GetValue(e),
                Flow = (float)MaxFlow.GetValue(e), ChestVolume = (float)Chest.GetValue(e) }).ToArray();
            if (stock.Any(s => !(s.Bore > 0f) || !(s.Area > 0f) || !(s.Volume > 0f) || !(s.Flow > 0f) || !(s.ChestVolume > 0f)))
                throw new InvalidOperationException("Invalid native cylinder dimensions.");
        }

        private static double Force(Snapshot s, float bore, double radius, double pressureBarAbs = TractiveEffortModel.ReferencePressureBarAbs) =>
            TractiveEffortModel.MeanForceN(s.Cylinders, Math.PI / 4d * bore * bore, s.Stroke, radius, pressureBarAbs,
            TractiveEffortModel.ReferenceCutoff, TractiveEffortModel.ReferenceTemperatureC)
            ?? throw new InvalidOperationException("Native reference force is unavailable.");

        // A simple (non-compound) articulated layout divides its total capacity
        // equally between its engines, as a duplex divides one conventional
        // engine's cylinders. Total piston area, steam flow and chest volume
        // are kept, so the layout neither gains nor loses steam demand.
        private static Base[] Bases(Snapshot[] selected, bool equalise)
        {
            if (!equalise || selected.Length < 2)
                return selected.Select(s => new Base { Stock = s, Bore = s.Bore, Flow = s.Flow, ChestVolume = s.ChestVolume }).ToArray();
            if (selected.Any(s => s.Cylinders != selected[0].Cylinders || s.Stroke != selected[0].Stroke))
                throw new InvalidOperationException("Equal articulated engines need the same stroke and cylinder count.");
            int n = selected.Length;
            float area = selected.Sum(s => s.Area) / n;
            float bore = (float)Math.Sqrt(4d * area / Math.PI);
            float flow = selected.Sum(s => s.Flow) / n, chest = selected.Sum(s => s.ChestVolume) / n;
            return selected.Select(s => new Base { Stock = s, Bore = bore, Flow = flow, ChestVolume = chest }).ToArray();
        }

        // A compound's HP (rear) pair is a full native-size pair with native flow
        // and chest, so the boiler draw matches stock. The LP (front) pair takes
        // LowPressureAreaRatio times that area and chest; its native flow is kept.
        // The Erie shares that LP area equally with its tender engine (ApplyTender),
        // as the real Erie's two LP engines matched each other.
        internal const float ErieMainLowPressureShare = .5f, BoostFlowScale = 1.2f;
        private static Base[] CompoundBases(Snapshot[] selected, float lowPressureShare)
        {
            var main = selected.Single(s => !(s.Engine is ArticulatedRearEngine));
            float lp = (float)Math.Sqrt(CompoundSteamCycle.LowPressureAreaRatio * lowPressureShare);
            return selected.Select(s => ReferenceEquals(s, main)
                ? new Base { Stock = s, Bore = main.Bore * lp, Flow = main.Flow, ChestVolume = main.ChestVolume * lp * lp }
                : new Base { Stock = s, Bore = main.Bore, Flow = main.Flow, ChestVolume = main.ChestVolume }).ToArray();
        }

        private static void SetSizing(Snapshot s, float bore, float flow, float chestVolume)
        {
            float area = (float)Math.PI / 4f * bore * bore;
            s.Engine.cylinderBore = bore;
            Area.SetValue(s.Engine, area);
            Volume.SetValue(s.Engine, area * s.Stroke * 1000f);
            MaxFlow.SetValue(s.Engine, flow);
            float oldChest = (float)Chest.GetValue(s.Engine);
            if (oldChest == chestVolume) return;
            // A smaller chest keeps its pressure by venting the excess; a larger
            // one keeps its trapped mass at lower pressure. Never creates steam.
            float mass = (float)ChestSteam.GetValue(s.Engine);
            Chest.SetValue(s.Engine, chestVolume);
            if (chestVolume < oldChest) ChestSteam.SetValue(s.Engine, mass * chestVolume / oldChest);
        }

        private Snapshot[] Select(ReciprocatingSteamEngine[] engines)
        {
            var selected = engines.Select(e => stock.Single(s => ReferenceEquals(s.Engine, e))).ToArray();
            if (selected.Distinct().Count() != selected.Length) throw new ArgumentException("Duplicate native engine in calibration.");
            return selected;
        }

        // A three-cylinder test conversion (ThreeCylinderEngine) owns the count and
        // its derived arrays; the bore, area and volume checks below still apply.
        internal bool Consistent => stock.All(s => (s.Engine.numCylinders == s.Cylinders || s.Engine.numCylinders == 3) && s.Engine.pistonStroke == s.Stroke &&
            Math.Abs((float)Area.GetValue(s.Engine) - (float)Math.PI / 4f * s.Engine.cylinderBore * s.Engine.cylinderBore) < .000001f &&
            Math.Abs((float)Volume.GetValue(s.Engine) - (float)Area.GetValue(s.Engine) * s.Engine.pistonStroke * 1000f) < .001f);

        internal void ApplyGeometry(ReciprocatingSteamEngine[] engines,Func<ReciprocatingSteamEngine,float> boreScale,bool equalise=false,bool compound=false,float lowPressureShare=1f,float flowScale=1f)
        {
            Restore();
            if(equalise&&compound)throw new ArgumentException("A compound layout cannot also share its engines equally.");
            if(!(lowPressureShare>0f&&lowPressureShare<=1f))throw new ArgumentOutOfRangeException(nameof(lowPressureShare));
            // PowerBoost: the regulator and valves pass more steam with the boost.
            if(!(flowScale>=1f&&flowScale<=BoostFlowScale))throw new ArgumentOutOfRangeException(nameof(flowScale));
            var bases=compound?CompoundBases(Select(engines),lowPressureShare):Bases(Select(engines),equalise);
            try
            {
                foreach(var b in bases)
                {
                    float scale=boreScale(b.Stock.Engine);
                    if(!TractiveEffortModel.Finite(scale)||scale<.1f||scale>3f)throw new InvalidOperationException("Invalid working cylinder bore scale.");
                    SetSizing(b.Stock,b.Bore*scale,b.Flow*flowScale,b.ChestVolume);
                }
                GeometrySizing=true;
                EqualisedEngines=equalise&&bases.Length>1?bases.Length:0;
            }
            catch{Restore();throw;}
        }

        // boilerBarAbs is the loco's working pressure (raised by PowerBoost), so
        // the tender keeps its design adhesion when the boiler is boosted.
        // compoundHpBore: the Erie tender is the second LP stage. It starts from
        // its share of the LP area and is checked for grip at its admission
        // pressure, boiler / (1 + LowPressureAreaRatio) (4.4 bar at 15 bar; the
        // offline cycle gives 4.4), not at boiler pressure.
        internal void ApplyTender(ReciprocatingSteamEngine engine, float radius,float ratedMassKg=TenderDesignMassKg,
            double boilerBarAbs=TractiveEffortModel.ReferencePressureBarAbs,float? compoundHpBore=null)
        {
            if (engine == null || !(radius > 0f) || !TractiveEffortModel.Finite(radius) || !TractiveEffortModel.Finite(boilerBarAbs) || boilerBarAbs <= 1d ||
                compoundHpBore.HasValue && !(compoundHpBore.Value > 0f))
                throw new ArgumentException("Invalid tender calibration engine/radius.");
            var s = stock.Single(x => ReferenceEquals(x.Engine, engine));
            float bore = compoundHpBore.HasValue
                ? compoundHpBore.Value * (float)Math.Sqrt(CompoundSteamCycle.LowPressureAreaRatio * (1d - ErieMainLowPressureShare)) : s.Bore;
            double pressure = compoundHpBore.HasValue ? boilerBarAbs / (1d + CompoundSteamCycle.LowPressureAreaRatio) : boilerBarAbs;
            TenderMinimumFactorOfAdhesion = TractiveEffortModel.MinimumDesignFactorOfAdhesion(4, s.Cylinders,
                2d * radius, ratedMassKg * TenderDesignDriverShare);
            double nominalTarget = ratedMassKg * TenderDesignDriverShare * TractiveEffortModel.Gravity /
                TenderMinimumFactorOfAdhesion;
            TenderAreaScale = (float)Math.Min(1d, nominalTarget * TractiveEffortModel.ReferenceToNominalForceRatio / Force(s, bore, radius, pressure));
            try { SetSizing(s, bore * (float)Math.Sqrt(TenderAreaScale), s.Flow, s.ChestVolume); }
            catch { Restore(); throw; }
        }

        internal void Restore()
        {
            foreach (var s in stock) SetSizing(s, s.Bore, s.Flow, s.ChestVolume);
            GeometrySizing=false;
            EqualisedEngines=0;
            TenderAreaScale = 1f;
            TenderMinimumFactorOfAdhesion = 0d;
        }
    }
}
#endif
