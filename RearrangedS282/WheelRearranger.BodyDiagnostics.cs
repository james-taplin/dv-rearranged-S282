#if B99_ALL_STANDARD && (B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS)
using System.Linq;
using Newtonsoft.Json.Linq;
namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal JObject CaptureBodyPhysics()
        {
            var body=loco.GetComponent<BodyLengthRestoration>();
            if(body?.Committed==true)body.AssertCommitted();
            var mass=loco.GetComponent<BodyMassPhysics>();
            var boiler=BodyBoilerPhysics.Report(loco);
            bool single=false;int motions=0,renderers=0;
#if B99_STIRLING_SINGLE
            single=StirlingSingleActive;motions=stirlingMotion.Count(m=>m!=null&&m.enabled);
            renderers=stirlingMotion.Where(m=>m!=null).SelectMany(m=>m.Renderers).Count(r=>r!=null&&r.enabled);
#endif
            return new JObject{["arrangementId"]=(int)currentWA,["massEnabled"]=mass?.Enabled==true,
                ["massArrangement"]=mass?.Arrangement,["dryMassKg"]=loco.massController.CarMass,
                ["massModel"]="stock-component-formula-v1",["dryMassDeltaKg"]=mass?.GeometryDeltaKg,
                ["geometryDeltaKg"]=mass?.GeometryDeltaKg,["ratedMassKg"]=mass?.RatedMass,
                ["physicalRecipe"]=body?.Committed==true,["presentationComplete"]=body?.PresentationComplete==true,
                ["deltaM"]=body?.Layout?.Delta??0f,["pilotM"]=body?.Layout?.PilotOffset??0f,
                ["boiler"]=boiler,["superSingle"]=single,["singleMotions"]=motions,["singleRenderers"]=renderers,
                ["driverDiameterM"]=GiantSingleDriverDiameter,["oilcups"]=CaptureOilCupPresentation()};
        }
    }
}
#endif
