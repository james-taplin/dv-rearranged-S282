using System.Collections.Generic;
using Newtonsoft.Json.Linq;
namespace DV.LocoRestoration {
    public sealed class LocoRestorationController {
        public enum RestorationState { S0_Initialized=0, S8_PartInstalled=8, S9_LocoServiced=9, S10_PaintJobDone=10 }
        public static readonly List<LocoRestorationController> allLocoRestorationControllers=new();
        public object locoLivery; public TrainCar loco; public JObject saveData;
        public bool loadingDone; public RestorationState State; public GarageSpawner garageSpawner;
    }
    public sealed class GarageSpawner { public DV.ThingTypes.GarageType_v2 garageType; }
}
namespace DV.ThingTypes { public sealed class GarageType_v2 { } }
namespace DV.Utils { public class SingletonBehaviour<T> where T : class, new() { public static readonly T Instance = new(); } }
public sealed class LicenseManager : DV.Utils.SingletonBehaviour<LicenseManager> {
    public readonly HashSet<DV.ThingTypes.GarageType_v2> Unlocked = new();
    public bool IsGarageUnlocked(DV.ThingTypes.GarageType_v2 garage) => Unlocked.Contains(garage);
}
