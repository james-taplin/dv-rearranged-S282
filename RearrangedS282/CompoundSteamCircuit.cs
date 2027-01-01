#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Collections.Generic;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed class CompoundMainDefinition : ReciprocatingSteamEngineDefinition
    {
        internal CompoundSteamCircuit Circuit;
        public override SimComponent InstantiateImplementation()=>new CompoundMainEngine(this);
    }

    // The native engine runs unchanged outside the selected compound layouts.
    // Only these owned per-car instances use the finite HP/receiver/LP circuit.
    internal sealed class CompoundMainEngine : ReciprocatingSteamEngine
    {
        internal readonly CompoundSteamCircuit Circuit;
#if B99_TURBINE_TRIAL
        internal TurbineDrive Turbine;
#endif
        private readonly CompoundStageState stageState = new CompoundStageState();
        internal void CompleteStageRestore(bool restore) => stageState.Complete(this, restore);
        internal CompoundMainEngine(CompoundMainDefinition definition):base(definition){Circuit=definition.Circuit;}
        public override void Tick(float delta)
        {
#if B99_TURBINE_TRIAL
            if (Turbine != null)
            {
                if (!Turbine.CanDrive) Turbine.SuspendOutput();
                else if (delta > 0f) Turbine.Tick(delta);
                return;
            }
#endif
            if(!Circuit.Active){base.Tick(delta);return;}
            if(!MultiplayerSync.IsSimulationAuthority||delta<=0)return;
            Circuit.TickMain(delta);
        }
        public override JObject GetSaveStateData()
        {
            var data=base.GetSaveStateData();var saved=Circuit.Save();
            if(saved!=null)data["s282Compound"]=saved;
            stageState.Save(this,data,Circuit.Active);
            return data;
        }
        public override void SetSaveStateData(JObject data)
        {
            if(data==null)return;
            base.SetSaveStateData(data);
            Circuit.Load(data["s282Compound"] as JObject);
            stageState.Load(this,data);
        }
    }

    // Keep the original stage payload while geometry restoration is deferred.
    // The ordinary main engine can tick in that interval; it must not replace
    // the saved compound temperature, water, damage meter or independent phase.
    internal sealed class CompoundStageState
    {
        private JToken pending;
        private bool crackedAtLoad;
        internal void Load(ReciprocatingSteamEngine engine,JObject data)
        {
            pending=data["compoundStage"]?.DeepClone();
            crackedAtLoad=engine.isCylinderCrackedReadOut.Value>0;
            CompoundSteamCircuit.LoadStage(engine,data);
        }
        internal void Save(ReciprocatingSteamEngine engine,JObject data,bool active)
        {
            if(active)CompoundSteamCircuit.SaveStage(engine,data);
            else if(pending!=null)
            {
                PreserveRepair(engine);
                data["compoundStage"]=pending.DeepClone();
            }
        }
        internal void Complete(ReciprocatingSteamEngine engine,bool restore)
        {
            if(restore&&pending!=null)
            {
                PreserveRepair(engine);
                CompoundSteamCircuit.LoadStage(engine,new JObject{["compoundStage"]=pending.DeepClone()});
            }
            pending=null;
        }
        private void PreserveRepair(ReciprocatingSteamEngine engine)
        {
            // Native repair may legitimately clear a cracked cylinder while
            // restoration waits. Never resurrect its pre-repair damage meter.
            if(crackedAtLoad&&engine.isCylinderCrackedReadOut.Value==0&&engine.waterInCylindersDamageMeter==0&&pending is JArray a&&a.Count==4)
            {a[2]=0f;crackedAtLoad=false;}
        }
    }

    internal sealed class CompoundSteamCircuit
    {
        internal CompoundSteamCycle Cycle {get;private set;}
        internal bool Active {get;private set;}
        internal int Arrangement {get;private set;}
        private ReciprocatingSteamEngine main;
        private ArticulatedRearEngine hp,tender;
        private Boiler boiler;
        private JObject pending;
        private double[] lpRpm,lpCocks;
        private bool[] lpActive,lpCracks;
        private readonly Dictionary<ReciprocatingSteamEngine,Port> temperatures=new Dictionary<ReciprocatingSteamEngine,Port>();
        private readonly Dictionary<ReciprocatingSteamEngine,Port> qualities=new Dictionary<ReciprocatingSteamEngine,Port>();
        // EXHAUST_PRESSURE only feeds the game's chuff sounds and chimney puffs, both authored for the stock pair at
        // boiler pressure. The LP cylinders pass the same steam per beat at a fraction of that pressure, so their own
        // figure fell under the sounds' 1 bar cut-out and the compounds ran silent once notched up. Give the
        // pressure a stock-size pair would need to pass that steam. It fades in over the first quarter bar, so an
        // engine coasting with its chest at atmospheric stays as silent as the stock one.
        internal static double BlastPressure(double barAbsolute)=>Math.Max(1,barAbsolute)*
            (1+(CompoundSteamCycle.LowPressureAreaRatio-1)*Math.Max(0,Math.Min(1,(barAbsolute-1)*4)));
        internal static bool Supports(int id)=>id==37||id==41||id==42||id==43||id==45||id==46||id==52;
        // Only the Erie's tender engine is an LP stage of the circuit. A powered tender behind any other compound
        // takes boiler steam directly, and must be sized for it.
        internal static bool FeedsTender(int id)=>id==43;
        internal void Bind(ReciprocatingSteamEngine front,ArticulatedRearEngine rear,ArticulatedRearEngine middle,Boiler source)
        {
            main=front;hp=rear;tender=middle;boiler=source;rear.Compound=this;middle.Compound=this;
            foreach(var engine in new ReciprocatingSteamEngine[]{front,middle})
            {
                temperatures[engine]=new Port(engine.id,new PortDefinition(PortType.READONLY_OUT,PortValueType.GENERIC,"COMPOUND_TEMPERATURE"));
                qualities[engine]=new Port(engine.id,new PortDefinition(PortType.READONLY_OUT,PortValueType.GENERIC,"COMPOUND_QUALITY"));
                qualities[engine].Value=1;
            }
        }
        internal void TickMain(float delta){Advance(delta);TickLowPressure(main,Cycle.Lp,delta);}
        private void TickLowPressure(ReciprocatingSteamEngine engine,CompoundSteamCycle.Stage state,float delta)
        {
            var originalTemperature=engine.intakeTemperature.port;var originalQuality=engine.intakeQuality.port;
            try
            {
                temperatures[engine].Value=(float)(state.Chest.Temperature-273.15);
                engine.intakeTemperature.port=temperatures[engine];engine.intakeQuality.port=qualities[engine];
                TickStage(engine,state,delta,false);
            }
            finally{engine.intakeTemperature.port=originalTemperature;engine.intakeQuality.port=originalQuality;}
        }
        internal void Configure(int id)
        {
            Suspend();
            if(!Supports(id)){pending=null;CompleteStageRestore(false);return;}
            if(main==null||hp==null||boiler==null)throw new InvalidOperationException("Compound native source is missing.");
            int count=FeedsTender(id)?2:1;
            double hpSweep=Math.PI*hp.cylinderBore*hp.cylinderBore*hp.pistonStroke;
            Cycle=new CompoundSteamCycle(hp.cylinderBore,main.cylinderBore,hp.pistonStroke,
                hp.steamChestVolume/1000d,main.steamChestVolume/1000d,hp.throttleMaxFlow,
                hpSweep*2d,count);
            // LP intake capacity stays at least twice the HP flow (the cycle's own
            // default) now that the HP pair carries the full native flow.
            double lpIntake=2d*hp.throttleMaxFlow;
            Cycle.LowPressure[0]=new CompoundSteamCycle.Stage(main.cylinderBore,main.pistonStroke,main.steamChestVolume/1000d,Math.Max(main.throttleMaxFlow,lpIntake));
            if(count==2)Cycle.LowPressure[1]=new CompoundSteamCycle.Stage(tender.cylinderBore,tender.pistonStroke,tender.steamChestVolume/1000d,Math.Max(tender.throttleMaxFlow,lpIntake));
            lpRpm=new double[count];lpCocks=new double[count];lpActive=new bool[count];lpCracks=new bool[count];
            Arrangement=id;
            bool restoreStages=pending!=null&&(int?)pending["arrangement"]==id;
            if(pending!=null){RestoreSaved(pending);pending=null;}
            CompleteStageRestore(restoreStages);
            ClearNativeChest(main);ClearNativeChest(hp);if(FeedsTender(id))ClearNativeChest(tender);
            Active=true;
        }
        internal void Suspend()
        {
            Active=false;
            if(Cycle==null)return;
            // Changing a stopped arrangement vents trapped compound steam. It
            // never becomes a free refill of the parallel native engine chests.
            Cycle.AtmosphereMass+=Cycle.StoredMass;Cycle.AtmosphereEnergy+=Cycle.StoredEnergy;
            foreach(var v in Vessels())v.Restore(0,0);
            if(main!=null)ClearNativeChest(main);if(hp!=null)ClearNativeChest(hp);if(FeedsTender(Arrangement)&&tender!=null)ClearNativeChest(tender);
        }
        internal void ResetForFlow()
        {
            Suspend();Cycle=null;pending=null;
            CompleteStageRestore(false);
            temperatures.Clear();qualities.Clear();main=null;hp=tender=null;boiler=null;
            lpRpm=lpCocks=null;lpActive=lpCracks=null;
        }
        private void CompleteStageRestore(bool restore)
        {
            (main as CompoundMainEngine)?.CompleteStageRestore(restore);
            hp?.CompleteStageRestore(restore);tender?.CompleteStageRestore(restore);
        }
        private static void ClearNativeChest(ReciprocatingSteamEngine engine)
        {
            if(!MultiplayerSync.IsSimulationAuthority)return;
            engine.steamChestSteamMass=0;engine.steamChestPressureReadOut.Value=1;
            engine.torqueOut.Value=engine.torqueVelocity=0;
            engine.intakeFlowReadOut.Value=engine.intakeFlowNormalizedReadOut.Value=engine.exhaustFlowReadOut.Value=0;
        }
        private CompoundSteamCycle.Vessel[] Vessels()=>new[]{Cycle.Hp.Chest,Cycle.Receiver}.Concat(Cycle.LowPressure.Select(p=>p.Chest)).ToArray();
        internal void Advance(float delta)
        {
            if(delta<=0||delta>1)throw new InvalidOperationException("Invalid compound simulation timestep.");
            lpRpm[0]=main.crankRpm.Value;lpActive[0]=true;lpCracks[0]=main.isCylinderCrackedReadOut.Value>0;lpCocks[0]=main.cylinderCockControl.Value;
            if(lpRpm.Length==2){lpRpm[1]=tender.EffectiveCrankRpm;lpActive[1]=tender.Active&&tender.TenderMode;lpCracks[1]=tender.isCylinderCrackedReadOut.Value>0;lpCocks[1]=tender.cylinderCockControl.Value;}
            // Native boiler consumes previous-tick reported intake through its
            // existing consumption calculator. Bound this tick's fresh intake
            // by the currently available native vapour mass, not a second boiler.
            double available=boiler.vessel==null?0:Math.Max(0,boiler.vessel.mass*Mathf.Clamp01(boiler.vessel.steamMassFraction));
            if(!CompoundSteamCycle.Finite(available))available=0;
            Cycle.Advance(delta,hp.intakePressure.Value,hp.intakeTemperature.Value,hp.throttleControl.Value,hp.reverserControl.Value,
                hp.crankRpm.Value,lpRpm,hp.cylinderCockControl.Value,hp.isCylinderCrackedReadOut.Value>0,false,hp.minCutoff,hp.maxCutoff,
                available,lpActive,lpCracks,lpCocks);
        }
        internal bool Handles(ArticulatedRearEngine engine)=>Active&&(engine==hp||FeedsTender(Arrangement)&&engine==tender);
        internal void Tick(ArticulatedRearEngine engine,float delta)
        {
            bool high=engine==hp;
            if(high)TickStage(engine,Cycle.Hp,delta,true);
            else TickLowPressure(engine,Cycle.LowPressure[1],delta);
            if(high)engine.exhaustPressureReadOut.Value=(float)Math.Max(1,Cycle.Receiver.Pressure/100000);
        }
        internal static void TickStage(ReciprocatingSteamEngine engine,CompoundSteamCycle.Stage state,float delta,bool high)
        {
            engine.damageThisTick=0;
            engine.prevCrankRotation=engine.crankRotation;
            float turns=engine.crankRpm.Value/60f*delta;
            engine.crankRotation=Mathf.Repeat(engine.crankRotation+turns,1f);
            engine.crankRotationReadOut.Value=engine.crankRotation;
            int chuffs;
            if(high)
            {
                // Count the same native crank crossings for wear/damage without
                // publishing an atmospheric chuff event for internal HP transfer.
                float pitch=1f/(engine.numCylinders*2);
                chuffs=Mathf.FloorToInt(Mathf.Abs(turns)*engine.numCylinders*2);
                float before=engine.prevCrankRotation%pitch,after=engine.crankRotation%pitch;
                if(turns<0?after>before:after<before)chuffs++;
                engine.chuffFrequencyReadOut.Value=0;
            }
            else chuffs=engine.CheckChuff(engine.prevCrankRotation,turns);
            engine.isReverserForward=engine.reverserControl.Value>=0;
            engine.cutoff=Mathf.Lerp(engine.minCutoff,engine.maxCutoff,Mathf.Abs(engine.reverserControl.Value));
            int mask=0;
            for(int i=0;i<engine.numCylinders;i++){engine.cylinderData[i].SimulateCylinder(engine.pistonRotationLead*i);if(engine.cylinderData[i].isInletValveOpen)mask|=1<<i;}
            engine.cylindersInletValveOpen.Value=mask;
            engine.steamChestPressureReadOut.Value=(float)Math.Max(1,state.Chest.Pressure/100000d);
            // INTAKE_FLOW is the boiler-demand contract in the existing sum:
            // LP receiver transfers are accounted only inside the circuit.
            engine.intakeFlowReadOut.Value=high?(float)state.Intake:0;
            engine.intakeFlowNormalizedReadOut.Value=(float)(state.Intake/state.MaximumIntake);
            engine.exhaustFlowReadOut.Value=high?0:(float)state.Exhaust;
            engine.exhaustPressureReadOut.Value=high?1:(float)Math.Max(1,BlastPressure(state.AdmissionPressure/100000d)*engine.cutoff);
            // Native S282 wires boiler.FEEDWATER_TEMPERATURE to the main engine's
            // EXHAUST_TEMPERATURE, which native ReciprocatingSteamEngine never
            // writes (stock feedwater 0 C). The ideal-gas stage temperature
            // (300-415 C at low speed) made the injector heat the boiler past
            // its safety valve (Erie report, 30 Nov 2026); leave the port native.
            float cock=Mathf.Clamp01(engine.cylinderCockControl.Value),crack=engine.isCylinderCrackedReadOut.Value>0?5:0,total=cock+crack;
            engine.cylinderCockFlowNormalizedReadOut.Value=total>0?Mathf.Clamp01((float)state.Vent*cock/total/.05f):0;
            engine.cylinderCrackFlowNormalizedReadOut.Value=total>0?Mathf.Clamp01((float)state.Vent*crack/total/.05f):0;
            engine.SimulateWaterInCylinders(state.AdmissionPressure>100100&&mask!=0,chuffs,delta);
            engine.ashesInPipesReadOut.Value=engine.isReverserForward!=(engine.crankRpm.Value>=0)?engine.cutoff:0;
            if(chuffs>0)engine.damageThisTick+=chuffs*engine.ashChuffDamage*engine.ashesInPipesReadOut.Value;
            engine.SimulateDamage(Mathf.Abs(turns));
            float health=engine.gameParams.DrivetrainFailuresAllowed?NumberUtil.MapClamp(engine.healthStateExtIn.Value,.3f,0,1,0):1;
            engine.torqueOut.Value=(float)state.Torque*health;
        }
        internal JObject Save()
        {
            if(!Active)return pending==null?null:(JObject)pending.DeepClone();
            return new JObject{["version"]=1,["arrangement"]=Arrangement,["vessels"]=new JArray(Vessels().Select(v=>(object)new JArray(v.Mass,v.Energy))),
                ["ledger"]=new JArray(Cycle.BoilerMass,Cycle.BoilerEnergy,Cycle.AtmosphereMass,Cycle.AtmosphereEnergy,Cycle.Work,Cycle.HeatLoss)};
        }
        internal void Load(JObject data){pending=data==null?null:(JObject)data.DeepClone();}
        private void RestoreSaved(JObject data)
        {
            if((int?)data["version"]!=1)throw new InvalidOperationException("Unsupported compound save version; stored data retained.");
            if((int?)data["arrangement"]!=Arrangement)return;
            var vessels=data["vessels"] as JArray;var ledger=data["ledger"] as JArray;var target=Vessels();
            if(vessels==null||vessels.Count!=target.Length||ledger==null||ledger.Count!=6)throw new InvalidOperationException("Incomplete compound save.");
            var detached=target.Select(v=>new CompoundSteamCycle.Vessel(v.Volume)).ToArray();
            for(int i=0;i<detached.Length;i++){if(!(vessels[i] is JArray p)||p.Count!=2)throw new InvalidOperationException("Invalid compound vessel.");detached[i].Restore((double)p[0],(double)p[1]);}
            var values=ledger.Select(x=>(double)x).ToArray();
            if(values.Any(x=>!CompoundSteamCycle.Finite(x)||x<0)||Math.Abs(values[0]-values[2]-detached.Sum(v=>v.Mass))>1e-6||
                Math.Abs(values[1]-values[3]-values[4]-values[5]-detached.Sum(v=>v.Energy))>Math.Max(.01,values[1]*1e-9))throw new InvalidOperationException("Compound save violates conservation.");
            for(int i=0;i<target.Length;i++)target[i].Restore(detached[i].Mass,detached[i].Energy);
            Cycle.BoilerMass=values[0];Cycle.BoilerEnergy=values[1];Cycle.AtmosphereMass=values[2];Cycle.AtmosphereEnergy=values[3];Cycle.Work=values[4];Cycle.HeatLoss=values[5];
        }
        internal static void SaveStage(ReciprocatingSteamEngine engine,JObject data)
        {data["compoundStage"]=new JArray(engine.waterInCylindersNormalizedReadOut.Value,engine.temperatureInCylinders,engine.waterInCylindersDamageMeter,engine.crankRotation);}
        internal static void LoadStage(ReciprocatingSteamEngine engine,JObject data)
        {
            if(!(data["compoundStage"] is JArray a)||a.Count!=4)return;
            var v=a.Select(x=>(float)x).ToArray();
            if(v.Any(x=>float.IsNaN(x)||float.IsInfinity(x))||v[0]<0||v[0]>1||v[1]<0||v[1]>2000||v[2]<0||v[3]<0||v[3]>1)return;
            engine.waterInCylindersNormalizedReadOut.Value=v[0];engine.temperatureInCylinders=v[1];engine.cylinderTemperatureReadOut.Value=v[1];engine.waterInCylindersDamageMeter=v[2];
            engine.crankRotation=engine.prevCrankRotation=v[3];engine.crankRotationReadOut.Value=v[3];
        }
    }
}
#endif
