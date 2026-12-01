// Graph/lifecycle adapter only. The actual compound implementation is exercised
// by Validate.FleetFeatures against native engine/boiler/port/save mathematics.
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
namespace LocoSim.Implementations {public sealed class Boiler:SimComponent {public Boiler():base("boiler"){}public override void Tick(float delta){}}}
namespace RearrangedS282
{
    internal sealed class CompoundStageState
    {
        internal void Save(ReciprocatingSteamEngine engine,JObject data,bool active){}
        internal void Load(ReciprocatingSteamEngine engine,JObject data){}
        internal void Complete(ReciprocatingSteamEngine engine,bool restore){}
    }
    internal sealed class CompoundMainDefinition:ReciprocatingSteamEngineDefinition
    {internal CompoundSteamCircuit Circuit;public override SimComponent InstantiateImplementation()=>new ReciprocatingSteamEngine(this);}
    internal sealed class CompoundSteamCircuit
    {
        internal bool Active;
        internal void Configure(int id){Active=id==37||id==41||id==42||id==43||id==45||id==46;}
        internal void Bind(ReciprocatingSteamEngine main,ArticulatedRearEngine rear,ArticulatedRearEngine middle,Boiler boiler){}
        internal void Suspend(){Active=false;}
        internal void ResetForFlow(){Active=false;}
        internal bool Handles(ArticulatedRearEngine engine)=>false;
        internal void Tick(ArticulatedRearEngine engine,float delta){}
        internal static void SaveStage(ReciprocatingSteamEngine engine,JObject data){}
        internal static void LoadStage(ReciprocatingSteamEngine engine,JObject data){}
    }
}
