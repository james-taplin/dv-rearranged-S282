#if B99_ALL_STANDARD
using System.Linq;
using LocoSim.Implementations.Wheels;
namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal bool HasManagedGeometry => stockGeometry!=null && (currentWA!=WheelArrangementType.s282 || PoweredTenderSelected || trailingTruckRemoved);
        private bool trailingTruckRemoved;
        internal bool LocomotiveTrailingTruckRemoved => trailingTruckRemoved;
        private void RemoveSelectedTrailingTruck()
        {
            firstRearAxle.gameObject.SetActive(false);secondRearAxle.gameObject.SetActive(false);
            thirdRearAxle.gameObject.SetActive(false);secondRearAxleSupport.gameObject.SetActive(false);
            // The Little Boy's and the 2-6-4 Adriatic's own two-axle frame goes with its wheels.
            if(rearTruck!=null)rearTruck.Frame.gameObject.SetActive(false);
        }
        internal int[] EffectiveLocomotiveWheels(int id) => TruckOptions.Wheels(id,ArrangementSettings?.RemoveTrailingTruck(id)==true);
        private void ApplyStockTrailingTruckRemoval()
        {
            RemoveSelectedTrailingTruck();trailingTruckRemoved=true;
            foreach(var bogie in loco.Bogies)
                bogie.axles=Enumerable.Range(0,bogie.transform.Find("bogie_car").childCount)
                    .Select(i=>bogie.transform.Find("bogie_car").GetChild(i))
                    .Where(t=>t.name.StartsWith("[axle]",System.StringComparison.Ordinal)&&t.gameObject.activeInHierarchy)
                    .Select(t=>new Bogie.AxleInfo(t)).ToArray();
            var powered=stage2Physics.OriginalPowered;
            var wheels=EffectiveLocomotiveWheels(10);
            loco.GetComponent<BodyMassPhysics>()?.Apply(10);
            var fraction=ConventionalPhysics.TargetDriverWeightFraction(wheels,BodyMassPhysics.Rated(loco),false);
            preliminaryDriverShare=fraction;
            stage2Physics.Apply(stage2Physics.DriverRadius,powered,wheels.Sum()/2,fraction);
        }
    }
}
#endif
