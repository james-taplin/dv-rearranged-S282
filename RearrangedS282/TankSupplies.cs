#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.PitStops;
using DV.Simulation.Controllers;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using LocoSim.Resources;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Per-car supplies. Attach only after the native tender broadcast has disconnected.
    // Keep remaining stores with this identity across radio reapplications and pooling.
    internal sealed class TankSupplies : MonoBehaviour
    {
        internal const string Key = "tankSupplies";
        // Measured from the drawn plates (James, 30 Dec 2026). Water: side tanks 9.0 m3 (6.9 before they met the
        // boiler on 31 Dec), and 5 m3 in the panniers and
        // under the coal, whose floor starts at the shovel opening (car y1.79) and slopes up to the back. Coal: 5.9 m3
        // above that floor, level with the bunker rim, at 850 kg/m3.
        internal const float WaterCapacity = 14000f, CoalCapacity = 5000f;
        // The 2-8-2T Mikado Tank's side tanks hold 1.3 m3 more outside the boiler, measured the same way (James, 31 Dec 2026).
        internal const float MikadoWaterCapacity = 15300f;
        // Loading can come before the arrangement is known: the larger tank then, so no saved water is lost.
        private float Room => car!=null && car.GetComponent<BodyLengthRestoration>()?.Arrangement==(int)WheelArrangementType.s264T
            ? WaterCapacity : MikadoWaterCapacity;
        private TrainCar car;
        private string guid;
        private ResourceContainer water, coal;
        private CoalPileSimController pile;
        private Port takeWater;
        private bool active;
        private readonly List<BroadcastPortValueConsumer> links = new List<BroadcastPortValueConsumer>();
        private readonly TankFees fees = new TankFees();
        internal float Fraction => coal?.normalizedReadOutPort.Value ?? 0;

        // SteamTenderAutoCoupleMechanism normally starts a new tender scan on every
        // uncouple and rerail. Suppress that scan on this vehicle only.
        [HarmonyPatch(typeof(SteamTenderAutoCoupleMechanism),"StartAutoCoupleCoroIfConditionsFulfilled")]
        internal static class AutoCouple
        {
            static bool Prefix(SteamTenderAutoCoupleMechanism __instance) =>
                !WheelArrangement.IsTank(__instance.GetComponent<BodyLengthRestoration>()?.Arrangement ?? -1);
        }

        internal static TankSupplies For(TrainCar train)
        {
            var owner=train.GetComponent<TankSupplies>() ?? train.gameObject.AddComponent<TankSupplies>();
            if(owner.guid!=train.CarGUID)
            {
                owner.ResetCar();
                owner.fees.Detach();
                owner.car=train;
                owner.guid=train.CarGUID;
            }
            return owner;
        }

        private static ResourceContainer Container(string id,ResourceContainerType type,PortValueType value,float capacity,float amount)
        {
            PortDefinition Input(string key)=>new PortDefinition(PortType.EXTERNAL_IN,value,key);
            PortDefinition Output(string key)=>new PortDefinition(PortType.READONLY_OUT,value,key);
            return new ResourceContainer(id,type,Mathf.Clamp(amount,0,capacity),capacity,
                Input("REFILL_EXT_IN"),Input("CONSUME_EXT_IN"),Output("AMOUNT"),
                new PortDefinition(PortType.READONLY_OUT,value,"NORMALIZED"),Output("CAPACITY"));
        }
        private void Create(float w,float c,float? waterStart=null,float? coalStart=null)
        {
            fees.Detach();
            water=Container("tankWater",ResourceContainerType.WATER,PortValueType.WATER,Room,w);
            coal=Container("tankCoal",ResourceContainerType.COAL,PortValueType.COAL,CoalCapacity,c);
            fees.Attach(car,water,waterStart??water.amountReadOut.Value);
            fees.Attach(car,coal,coalStart??coal.amountReadOut.Value);
        }
        // Changing between the two tank engines, or after a load, takes the capacity of the engine now fitted. Water
        // that no longer fits goes, and is not billed as used.
        private void FitCapacity()
        {
            if(water==null){Create(0,0);return;}
            if(water.capacity==Room)return;
            float held=water.amountReadOut.Value,spilt=Mathf.Max(0f,held-Room);
            Create(held,coal.amountReadOut.Value,fees.Start(water)-spilt,fees.Start(coal));
        }
        internal void Load(JObject data)
        {
            ResetCar();
            if(data!=null)Create((float?)data["water"]??0f,(float?)data["coal"]??0f,(float?)data["waterStart"],(float?)data["coalStart"]);
        }
        internal void Save(JObject data)
        {
            if(car!=null && car.CarGUID==guid && water!=null)
                data[Key]=new JObject {["water"]=water.amountReadOut.Value,["coal"]=coal.amountReadOut.Value,
                    ["waterStart"]=fees.Start(water),["coalStart"]=fees.Start(coal)};
        }
        private static ResourceContainer Resource(TrainCar t,ResourceContainerType type) =>
            t?.SimController?.resourceContainerController?.GetResourceContainer(type)
            ?? throw new InvalidOperationException("Missing tender supply: "+type);
        internal void Check(TrainCar source)
        {
            if(active)return;
            if(source!=null)
            {
                if(!source.brakeSystem.hasHandbrake || PlayerManager.Car==source)
                    throw new InvalidOperationException("Step off the tender. A working tender handbrake is required.");
                Resource(source,ResourceContainerType.WATER);
                Resource(source,ResourceContainerType.COAL);
            }
            var sim=car.SimController;
            if(sim.resourceContainerController==null || sim.broadcastPortController==null ||
                !sim.simFlow.TryGetPort("tenderWater.CONSUME_EXT_IN",out takeWater))
                throw new InvalidOperationException("Native S282 tender ports unavailable.");
            links.Clear();
            foreach(string id in new[]{"tenderWater.AMOUNT","tenderWater.NORMALIZED","tenderWater.CAPACITY","tenderCoal.NORMALIZED","tenderCoal.CAPACITY"})
                links.Add(sim.broadcastPortController.consumers.Single(c=>c.consumerPortId==id));
        }

        internal void Activate(TrainCar source)
        {
            if(active)
            {
                if(water.capacity==Room)return;
                Release();
            }
            Check(source);
            FitCapacity();
            var sim=car.SimController;
            var containers=sim.resourceContainerController.resourceContainers;
            if(pile==null)pile=gameObject.AddComponent<CoalPileSimController>();
            pile.coalChunkMass=source?.SimController?.coalPile?.coalChunkMass ?? 5f;
            pile.coalAvailablePort=coal.amountReadOut;
            pile.coalCapacityPort=coal.capacityReadOutPort;
            pile.coalConsumePort=coal.consumeExtIn;
            if(source!=null)
            {
                source.brakeSystem.SetHandbrakePosition(1f);
                car.rearCoupler.Uncouple(playAudio:false);
                if(car.rearCoupler.IsCoupled())throw new InvalidOperationException("Tender did not uncouple.");
            }
            active=true;
            sim.coalPile=pile;
            containers.Add(water);
            containers.Add(coal);
            var outputs=new[]{water.amountReadOut,water.normalizedReadOutPort,water.capacityReadOutPort,
                coal.normalizedReadOutPort,coal.capacityReadOutPort};
            for(int i=0;i<links.Count;i++)links[i].Connect(outputs[i]);
            takeWater.ValueUpdatedInternally+=Consume;
            if(source!=null)
            {
                foreach(var tank in new[]{water,coal})
                {
                    var from=Resource(source,tank.resourceType);
                    float amount=Mathf.Min(tank.capacity-tank.amountReadOut.Value,from.amountReadOut.Value);
                    from.consumeExtIn.ExternalValueUpdate(amount);
                    tank.refillExtIn.ExternalValueUpdate(amount);
                    fees.Moved(source,tank,amount);
                }
                source.massController.UpdateTrainCarMass();
            }
            Refresh();
            TankHandbrake.Set(car,true);
        }
        private void Consume(float amount)
        {
            if(amount==0f)return;
            water.consumeExtIn.ExternalValueUpdate(amount);
            takeWater.Value=0;
        }
        private void Refresh()
        {
            var pit=car.GetComponent<SimulatedCarPitStopParameters>();
            if(pit!=null)pit.Initialize(car.SimController.resourceContainerController.resourceContainers,
                                       car.GetComponent<DV.Damage.DamageController>());
            car.massController?.UpdateTrainCarMass();
        }
        // Also reached with nothing active: a saved tank engine whose conversion failed after its cars coupled.
        internal void Suspend()
        {
            Release();
            TankHandbrake.Set(car,false);
            TankLinks.Reconnect(car);
        }
        private void Release()
        {
            if(!active)return;
            active=false;
            takeWater.ValueUpdatedInternally-=Consume;
            foreach(var link in links)if(link!=null)link.Disconnect();
            links.Clear();
            if(car==null || car.SimController==null)return;
            var sim=car.SimController;
            if(sim.coalPile==pile)sim.coalPile=null;
            sim.resourceContainerController.resourceContainers.Remove(water);
            sim.resourceContainerController.resourceContainers.Remove(coal);
            Refresh();
        }
        internal void ResetCar()
        {
            Release();
            water=coal=null;
            if(pile!=null)Destroy(pile);
            pile=null;
        }
    }
}
#endif
