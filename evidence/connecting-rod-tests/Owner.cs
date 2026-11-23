using UnityEngine;
using System;
using System.Collections.Generic;
namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal Transform lfCrossheadBracket,rfCrossheadBracket;
        internal WheelArrangementType currentWA=WheelArrangementType.s260;
        internal void CacheConnectingFixture(){CacheOilCupMounts();CacheConnectingRodSpacing();}
        internal void ApplyConnectingFixture(int id,float cylinderAdvance=0f){currentWA=(WheelArrangementType)id;ApplyConnectingRodSpacing(id,cylinderAdvance);ApplyOilCupMounts();}
        private readonly List<FixtureDriverFitting> prairieDriverFittings=new();
        // Native guide stretch (GuideClearance.cs is outside this fixture): record the Mogul's request.
        internal float fixtureGuideStretch;
        private IEnumerable<Transform> NativeCrossheadGuides()=>Array.Empty<Transform>();
        private void StretchGuidesRearward(IEnumerable<Transform> guides,float advance){fixtureGuideStretch+=advance;}
        private sealed class FixtureDriverFitting { internal void Apply(Transform drive){} }
        internal void PrepareStockCylinderFixture(int id)
        {
            ApplyLargeDriverClearance(id,.9144f);
            ApplyThreeDriverForwardSpacing(id == (int)WheelArrangementType.s262 ? PrairieDriverForward : MogulDriverForward);
        }
        internal void SuspendConnectingFixture()=>SuspendConnectingRodSpacing();
        internal void DisposeConnectingFixture()=>DisposeConnectingRodSpacing();
    }
    // Tests the provider contract using actual extracted native mesh data.
    // AssetStudio/OBJ subprocess integration remains a compiled/source check.
    internal sealed class MeshFinder
    {
        internal static readonly MeshFinder Instance=new();
        internal static readonly Dictionary<string,Mesh> ReadableSources=new();
        internal static readonly List<string> Requests=new();
        internal static int FailAtRequest=-1;
        internal Mesh ReadableRetargetMesh(Mesh source)
        {
            Requests.Add(source.name);
            if(Requests.Count==FailAtRequest || !ReadableSources.TryGetValue(source.name,out var data))return null;
            return UnityEngine.Object.Instantiate(data);
        }
    }
}
internal static class ConnectingHarness
{
    private static void Main(string[] args)=>Program.RunConnectingTests(args);
}
