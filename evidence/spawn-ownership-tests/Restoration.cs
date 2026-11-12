using System.Collections.Generic;
using Newtonsoft.Json.Linq;
namespace DV.LocoRestoration {
    public sealed class LocoRestorationController {
        public enum RestorationState { S0_Initialized=0, S8_PartInstalled=8, S9_LocoServiced=9, S10_PaintJobDone=10 }
        public static readonly List<LocoRestorationController> allLocoRestorationControllers=new();
        public object locoLivery; public TrainCar loco; public JObject saveData;
        public bool loadingDone; public RestorationState State;
    }
}
