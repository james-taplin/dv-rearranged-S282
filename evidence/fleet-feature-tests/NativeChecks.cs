using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using RearrangedS282;

internal static partial class NativeFeatureProbe
{
    private static CompoundMainDefinition MainDefinition(JObject calibration,CompoundSteamCircuit circuit)
    {
        var source=Definition(calibration);
        var target=(CompoundMainDefinition)FormatterServices.GetUninitializedObject(typeof(CompoundMainDefinition));
        foreach(var field in typeof(ReciprocatingSteamEngineDefinition).GetFields(Fields))field.SetValue(target,field.GetValue(source));
        target.ID="steamEngine";target.Circuit=circuit;return target;
    }
    private sealed class Rig
    {
        internal CompoundSteamCircuit Circuit;
        internal CompoundMainEngine Main;
        internal ArticulatedRearEngine Hp,Tender;
        internal Boiler Boiler;
        internal int HpEvents,MainEvents,TenderEvents;
    }
    private static Rig Create(JObject calibration,int id,bool attached=true)
    {
        var rig=new Rig{Circuit=new CompoundSteamCircuit()};
        rig.Main=new CompoundMainEngine(MainDefinition(calibration,rig.Circuit));
        var hpDef=Definition(calibration,.484f);hpDef.ID="rear";
        var lpDef=Definition(calibration,.484f);lpDef.ID="middle";
        rig.Hp=new ArticulatedRearEngine(hpDef){Active=true};
        rig.Tender=new ArticulatedRearEngine(lpDef){Active=attached,TenderMode=true,TenderRpmRatio=.8f};
        Setup(rig.Main,100,true);Setup(rig.Hp,90,true);Setup(rig.Tender,80,true);
        rig.Boiler=(Boiler)FormatterServices.GetUninitializedObject(typeof(Boiler));
        Set(rig.Boiler,"vessel",WaterPressureVessel.FromSaveData(10000,16,.5f));
        rig.Circuit.Bind(rig.Main,rig.Hp,rig.Tender,rig.Boiler);
        rig.Circuit.Configure(id);
        rig.Hp.chuffEventReadOut.ValueUpdatedInternally+=_=>rig.HpEvents++;
        rig.Main.chuffEventReadOut.ValueUpdatedInternally+=_=>rig.MainEvents++;
        rig.Tender.chuffEventReadOut.ValueUpdatedInternally+=_=>rig.TenderEvents++;
        return rig;
    }
    private static void Step(Rig rig,int count)
    {
        for(int i=0;i<count;i++)
        {
            // Same previous-tick boiler-demand schedule as the production graph.
            rig.Boiler.vessel.RemoveSteam(rig.Hp.intakeFlowReadOut.Value*.02f);rig.Boiler.vessel.Update();
            Reference(rig.Hp.intakePressure,rig.Boiler.vessel.pressure);
            rig.Main.Tick(.02f);rig.Hp.Tick(.02f);rig.Tender.Tick(.02f);
            Check(Math.Abs(rig.Circuit.Cycle.MassResidual)<1e-7,"Native compound mass ledger");
            Check(Math.Abs(rig.Circuit.Cycle.EnergyResidual)<.1,"Native compound ideal-vapour energy ledger");
            Check(rig.Main.intakeFlowReadOut.Value==0,"Front LP cannot draw fresh boiler steam");
            Check(rig.Hp.exhaustFlowReadOut.Value==0,"Internal HP transfer cannot reach funnel exhaust sum");
            Check(rig.Tender.intakeFlowReadOut.Value==0,"Tender LP cannot double-charge boiler consumption");
            Check(rig.Tender.torqueOut.Value==0&&rig.Tender.exhaustFlowReadOut.Value==0,"Tender torque and discharge stay outside locomotive aggregation");
        }
    }
    internal static int Main(string[] args)
    {
        try
        {
            var calibration=JObject.Parse(File.ReadAllText(args[1]));
            for(int id=0;id<51;id++)
            {
                var authored=WheelArrangement.LocomotiveWheels(id);var removed=TruckOptions.Wheels(id,true);
                Check(removed.Last()==0&&removed.Take(removed.Length-1).SequenceEqual(authored.Take(authored.Length-1)),"Truck removal retains all leading/powered wheel groups: "+id);
                Check(TruckOptions.Supports(id)==(authored.Last()>0),"Truck option follows locomotive-only axle ownership: "+id);
            }
            Check(!TruckOptions.Supports(43),"Erie tender trailing truck is outside locomotive option");
            foreach(int id in new[]{0,10,31,32,38,40,47,50})
            {
                var circuit=new CompoundSteamCircuit();var engine=new CompoundMainEngine(MainDefinition(calibration,circuit));
                var native=new ReciprocatingSteamEngine(MainDefinition(calibration,new CompoundSteamCircuit()));
                Setup(engine,120,true);Setup(native,120,true);circuit.Configure(id);
                for(int tick=0;tick<25;tick++){engine.Tick(.02f);native.Tick(.02f);SameOutputs(engine,native,"Simple-expansion native equivalence "+id);}
                Check(!circuit.Active,"Simple arrangement never enables compounding: "+id);
            }
            var sized=new ReciprocatingSteamEngine(MainDefinition(calibration,new CompoundSteamCircuit()));Setup(sized,100,true);
            float bore=sized.cylinderBore,volume=PrivateFloat(sized,"cylinderVolume");
            var sizing=new CylinderCalibration(new[]{sized},.712f,.3f,4,6);
            foreach(float scale in new[]{.7f,1f,1.3f})
            {
                sizing.ApplyGeometry(new[]{sized},_=>scale);
                Near(sized.cylinderBore,bore*scale,"Bore follows selected geometry scale");
                Near(PrivateFloat(sized,"cylinderVolume"),volume*scale*scale,"Working volume follows bore-squared at native stroke");
                Check(sizing.Consistent,"Native bore/area/volume consistency retained");
            }
            sizing.Restore();Near(sized.cylinderBore,bore,"Original bore restored");Near(PrivateFloat(sized,"cylinderVolume"),volume,"Original volume restored");
            foreach(int id in new[]{37,41,42,43,45,46})
            {
                var rig=Create(calibration,id,id==43);Step(rig,500);
                Check(rig.Circuit.Active&&rig.Circuit.Cycle.Hp.Intake>0,"Compound HP receives bounded native boiler steam: "+id);
                Check(rig.Main.exhaustFlowReadOut.Value>0&&rig.MainEvents>0,"Front LP supplies funnel flow and native chuffs: "+id);
                Check(rig.HpEvents==0,"HP transfer publishes no atmospheric chuff events: "+id);
                if(id==43)
                {
                    Check(rig.Tender.TenderExhaust>0&&rig.TenderEvents>0,"Erie tender LP has its own discharge and chuffs");
                    var sourceRpm=rig.Tender.crankRpm.port;Step(rig,2);Check(rig.Tender.crankRpm.port==sourceRpm,"Tender RPM source restored after native stage tick");
                    double before=rig.Circuit.Cycle.LowPressure[1].Chest.Mass;rig.Tender.Disable();Step(rig,40);
                    Near((float)rig.Circuit.Cycle.LowPressure[1].Chest.Mass,(float)before,"Detached tender cannot draw receiver steam");
                    Check(rig.Tender.TenderExhaust==0,"Detached tender has no exhaust");rig.Tender.Active=true;Step(rig,20);
                    Check(rig.Tender.TenderExhaust>0,"Tender LP discharge resumes on reattach");
                }
                var saved=rig.Main.GetSaveStateData();var copy=Create(calibration,id,id==43);
                copy.Circuit.Suspend();copy.Main.SetSaveStateData(saved);
                var savedHp=rig.Hp.GetSaveStateData();var savedTender=rig.Tender.GetSaveStateData();
                copy.Hp.SetSaveStateData(savedHp);copy.Tender.SetSaveStateData(savedTender);
                // Native main simulation and activation can change these fields
                // while geometry is pending. Preserve the original saved payload.
                copy.Main.temperatureInCylinders=17;copy.Main.crankRotation=.91f;
                copy.Hp.crankRotation=.82f;copy.Tender.crankRotation=.73f;
                Check(JToken.DeepEquals(saved["s282Compound"],copy.Main.GetSaveStateData()["s282Compound"]),"Pending compound state survives save before arrangement restore");
                Check(JToken.DeepEquals(saved["compoundStage"],copy.Main.GetSaveStateData()["compoundStage"]),"Pending main stage survives save despite native tick drift: "+id);
                Check(JToken.DeepEquals(savedHp["compoundStage"],copy.Hp.GetSaveStateData()["compoundStage"]),"Pending HP stage survives save: "+id);
                Check(JToken.DeepEquals(savedTender["compoundStage"],copy.Tender.GetSaveStateData()["compoundStage"]),"Pending tender stage survives save: "+id);
                copy.Circuit.Configure(id);
                Check(JToken.DeepEquals(saved["s282Compound"],copy.Main.GetSaveStateData()["s282Compound"]),"Receiver/chests/ledger round trip exactly: "+id);
                Check(JToken.DeepEquals(saved["compoundStage"],copy.Main.GetSaveStateData()["compoundStage"])&&JToken.DeepEquals(savedHp["compoundStage"],copy.Hp.GetSaveStateData()["compoundStage"]),"Successful restore reapplies original main and HP stages: "+id);
                if(id==43)Check(JToken.DeepEquals(savedTender["compoundStage"],copy.Tender.GetSaveStateData()["compoundStage"]),"Successful Erie restore reapplies original tender stage");
                copy.Circuit.Suspend();copy.Main.SetSaveStateData(saved);copy.Hp.SetSaveStateData(savedHp);copy.Tender.SetSaveStateData(savedTender);
                copy.Circuit.Configure(31);
                Check(copy.Main.GetSaveStateData()["compoundStage"]==null&&copy.Hp.GetSaveStateData()["compoundStage"]==null&&copy.Tender.GetSaveStateData()["compoundStage"]==null,"Explicit simple switch discards pending compound stages: "+id);
                rig.Circuit.Configure(31);Check(!rig.Circuit.Active,"Switching to simple expansion releases compound owner");
            }
            var empty=Create(calibration,43);empty.Boiler.vessel.steamMassFraction=0;empty.Main.Tick(.02f);empty.Hp.Tick(.02f);
            var repaired=Create(calibration,43);Step(repaired,10);
            var repairMain=repaired.Main.GetSaveStateData();var repairHp=repaired.Hp.GetSaveStateData();var repairTender=repaired.Tender.GetSaveStateData();
            repaired.Circuit.Suspend();repaired.Hp.Disable();repaired.Tender.Disable();
            var repairEngines=new ReciprocatingSteamEngine[]{repaired.Main,repaired.Hp,repaired.Tender};
            var repairSaves=new[]{repairMain,repairHp,repairTender};
            for(int i=0;i<repairEngines.Length;i++)
            {
                var engine=repairEngines[i];engine.healthStateExtIn.ExternalValueUpdate(.4f);
                repairSaves[i]["cylCracked"]=true;repairSaves[i]["compoundStage"][2]=.25f;
                engine.SetSaveStateData(repairSaves[i]);engine.healthStateExtIn.ExternalValueUpdate(1f);engine.Tick(.02f);
                Check(engine.isCylinderCrackedReadOut.Value==0&&(float)engine.GetSaveStateData()["compoundStage"][2]==0,"Pending compound stage preserves native cylinder repair: "+i);
            }
            repaired.Circuit.Configure(43);
            Check(repairEngines.All(e=>e.waterInCylindersDamageMeter==0),"Compound restoration cannot resurrect pre-repair water damage");
            Check(empty.Circuit.Cycle.BoilerMass==0&&empty.Main.torqueOut.Value==0,"Empty native vapour budget cannot create LP steam or work");
            var authority=Create(calibration,43);Step(authority,15);double charged=authority.Circuit.Cycle.BoilerMass;float phase=authority.Main.crankRotation;
            MultiplayerSync.IsSimulationAuthority=false;authority.Main.Tick(.02f);authority.Hp.Tick(.02f);authority.Tender.Tick(.02f);MultiplayerSync.IsSimulationAuthority=true;
            Check(authority.Circuit.Cycle.BoilerMass==charged&&authority.Main.crankRotation==phase,"Guests do not advance compound steam, work or phase");
            var future=(JObject)authority.Main.GetSaveStateData()["s282Compound"].DeepClone();future["version"]=99;authority.Circuit.Suspend();authority.Circuit.Load(future);
            bool rejected=false;try{authority.Circuit.Configure(43);}catch(InvalidOperationException){rejected=true;}
            Check(rejected&&JToken.DeepEquals(future,authority.Circuit.Save()),"Unknown compound saves are retained and refused without replacement");
            authority.Circuit.ResetForFlow();Check(authority.Circuit.Save()==null&&!authority.Circuit.Active,"New simulation flow cannot inherit a pooled car's pending receiver state");
            var replica=Create(calibration,43);Step(replica,10);float replicaTorque=replica.Main.torqueOut.Value;
            MultiplayerSync.IsSimulationAuthority=false;replica.Circuit.Suspend();MultiplayerSync.IsSimulationAuthority=true;
            Check(replica.Main.torqueOut.Value==replicaTorque,"Guest compound cleanup does not zero replicated main-engine outputs");
            var report=new JObject{["passed"]=true,["checks"]=Checks.Count,["labels"]=new JArray(Checks),["gameLaunched"]=false,
                ["scope"]="Actual production compound/cylinder classes and native RSE ports/math/damage/save code against detached native definitions; reconstructed boiler and tick schedule, not a live TrainCar."};
            Directory.CreateDirectory(args[0]);File.WriteAllText(Path.Combine(args[0],"validation.json"),report.ToString());
            Console.WriteLine("PASS "+Checks.Count+" native fleet/compound checks");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
namespace RearrangedS282 {internal static class MultiplayerSync {internal static bool IsSimulationAuthority=true;}}
