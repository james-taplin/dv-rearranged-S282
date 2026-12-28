#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Per-car native boiler parameters. Keep the live implementation and every
    // connected port; use the native factory for its private derived caches.
    // Stock-based dry mass and load estimates are owned by BodyMassPhysics.
    internal sealed class BodyBoilerPhysics : MonoBehaviour
    {
        internal const string SaveMember="bodyBoiler";
        private static readonly FieldInfo[] CacheFields=new[]{"totalVolume","aspectRatio","exteriorThermalConductance","spawnWaterMass"}
            .Select(n=>AccessTools.Field(typeof(Boiler),n)).ToArray();
        private static readonly FieldInfo Vessel=AccessTools.Field(typeof(Boiler),"vessel");
        private static readonly FieldInfo CrownTemperature=AccessTools.Field(typeof(Boiler),"crownSheetTemperature"),CrownLimit=AccessTools.Field(typeof(Boiler),"crownSheetOverheatTemp");
        private static readonly MethodInfo WaterLevel=AccessTools.Method(typeof(Boiler),"SimulateWaterLevel");
        private TrainCar car;
        private BoilerDefinition definition;
        private Boiler boiler;
        private string guid;
        private float originalLength,originalDiameter,originalSpawnWater;
        private object[] originalCaches;
        private int? applied;
        internal static float StockLength(TrainCar car,float fallback)=>car.GetComponent<BodyBoilerPhysics>() is BodyBoilerPhysics owner&&owner.boiler!=null?owner.originalLength:fallback;
        internal static float StockDiameter(TrainCar car,float fallback)=>car.GetComponent<BodyBoilerPhysics>() is BodyBoilerPhysics owner&&owner.boiler!=null?owner.originalDiameter:fallback;
        internal static float StockSpawnWater(TrainCar car,float fallback)=>car.GetComponent<BodyBoilerPhysics>() is BodyBoilerPhysics owner&&owner.boiler!=null?owner.originalSpawnWater:fallback;

        private static BodyBoilerPhysics Get(TrainCar car)
        {
            var owner=car.GetComponent<BodyBoilerPhysics>()??car.gameObject.AddComponent<BodyBoilerPhysics>();
            var live=car.SimController?.simFlow?.OrderedSimComps.OfType<Boiler>().SingleOrDefault();
            if(live==null)throw new InvalidOperationException("The native S282 boiler must be initialized before conversion/restoration.");
            if(owner.boiler!=null)
            {
                if(owner.guid!=car.CarGUID||!ReferenceEquals(owner.boiler,live))
                    throw new InvalidOperationException("Previous boiler ownership was not reset before reusing this car.");
                return owner;
            }
            if(CacheFields.Any(f=>f==null||f.FieldType!=typeof(float))||Vessel?.FieldType!=typeof(WaterPressureVessel)||WaterLevel==null||CrownTemperature?.FieldType!=typeof(float)||CrownLimit?.FieldType!=typeof(float))
                throw new InvalidOperationException("Installed native boiler fields differ from the measured implementation.");
            owner.definition=car.SimController.connectionsDefinition.executionOrder.OfType<BoilerDefinition>().Single();
            // Definitions in the car's graph must be instance-owned. Never edit
            // a prefab or a shared external definition through its reference.
            if(!owner.definition.transform.IsChildOf(car.transform))
                throw new InvalidOperationException("Boiler definition is not owned by this locomotive instance.");
            owner.car=car;owner.guid=car.CarGUID;owner.boiler=live;
            owner.originalDiameter=owner.definition.diameter;owner.originalLength=owner.definition.length;owner.originalSpawnWater=owner.definition.spawnWaterLevel;
            owner.originalCaches=CacheFields.Select(f=>f.GetValue(live)).ToArray();
            return owner;
        }
        private object[] CachesFor(int id)
        {
            float delta=BodyPhysicsProfile.Delta(id);
            if(delta==0f)return (object[])originalCaches.Clone();
            float length=originalLength+delta;
            if(length<=0f)throw new InvalidOperationException("The requested boiler length is invalid.");
            float oldLength=definition.length,oldDiameter=definition.diameter,oldWater=definition.spawnWaterLevel;
            try
            {
                definition.diameter=BodyPhysicsProfile.Diameter(id,originalDiameter);
                definition.length=length;
                definition.spawnWaterLevel=originalSpawnWater*BodyPhysicsProfile.VolumeRatio(id,originalDiameter,originalLength);
                var measured=new Boiler(definition);
                return CacheFields.Select(f=>f.GetValue(measured)).ToArray();
            }
            finally{definition.length=oldLength;definition.diameter=oldDiameter;definition.spawnWaterLevel=oldWater;}
        }
        internal sealed class Change
        {
            private readonly BodyBoilerPhysics owner;
            private readonly object[] previous,target;
            private readonly WaterPressureVessel before,after;
            private readonly float length,diameter,water;
            private readonly int? prior;
            private readonly int id;
            private bool changed;
            internal Change(BodyBoilerPhysics owner,int id,bool normalize)
            {
                this.owner=owner;this.id=id;prior=owner.applied;
                previous=CacheFields.Select(f=>f.GetValue(owner.boiler)).ToArray();
                before=(WaterPressureVessel)Vessel.GetValue(owner.boiler);
                length=owner.definition.length;diameter=owner.definition.diameter;water=owner.definition.spawnWaterLevel;
                target=owner.CachesFor(id);
                try
                {
                    owner.definition.diameter=BodyPhysicsProfile.Diameter(id,owner.originalDiameter);
                    after=normalize?ResizeNormalized(before,(float)previous[0],(float)target[0],owner.definition,owner.boiler.angleExtIn.Value):before;
                }
                finally{owner.definition.diameter=diameter;}
            }
            internal void Apply()
            {
                changed=true;
                try{owner.Write(target,after,owner.originalLength+BodyPhysicsProfile.Delta(id),
                    BodyPhysicsProfile.Diameter(id,owner.originalDiameter),
                    owner.originalSpawnWater*BodyPhysicsProfile.VolumeRatio(id,owner.originalDiameter,owner.originalLength),
                    BodyPhysicsProfile.Delta(id)==0f?(int?)null:id);}
                catch{Rollback();throw;}
            }
            internal void Rollback()
            {if(changed){owner.Write(previous,before,length,diameter,water,prior);changed=false;}}
        }
        internal static Change Prepare(TrainCar car,int id)
        {
            if(BodyPhysicsProfile.Delta(id)==0f&&car.GetComponent<BodyBoilerPhysics>()?.applied==null)return null;
            if(!S282Target.CanModify(car)||MultiplayerSync.IsClient)
                throw new InvalidOperationException("Body boiler conversion requires an eligible S282 and host authority.");
            return new Change(Get(car),id,true);
        }
        private void Write(object[] caches,WaterPressureVessel vessel,float length,float diameter,float water,int? id)
        {
            for(int i=0;i<CacheFields.Length;i++)CacheFields[i].SetValue(boiler,caches[i]);
            definition.length=length;definition.diameter=diameter;definition.spawnWaterLevel=water;
            Vessel.SetValue(boiler,vessel);applied=id;
            PublishContents();
        }
        private void PublishContents()
        {
            var vessel=(WaterPressureVessel)Vessel.GetValue(boiler);
            boiler.pressureReadOut.Value=vessel.pressure;boiler.temperatureReadOut.Value=vessel.waterTemp;
            boiler.enthalpyReadOut.Value=vessel.enthalpy*1000f;
            boiler.normalizedCrownSheetTemperatureReadOut.Value=Mathf.InverseLerp(vessel.waterTemp,(float)CrownLimit.GetValue(boiler),(float)CrownTemperature.GetValue(boiler));
            WaterLevel.Invoke(boiler,new object[]{0f});
            // Native resource mass reads the water-mass readout only on its 120 s
            // timer. Refresh now so live weight and grip use the new contents,
            // through the native call that waits for every bogie body.
            if(car?.massController!=null&&car.SimController?.resourceContainerController!=null)
                car.UpdateMassRatioWhenBogiesInitialized();
        }
        internal static WaterPressureVessel ResizeNormalized(WaterPressureVessel source,float sourceVolume,float volume,BoilerDefinition definition,float angle)
        {
            if(source==null||!Finite(sourceVolume)||sourceVolume<=0||!Finite(volume)||volume<=0||
                !Finite(source.mass)||source.mass<0||!Finite(source.enthalpy)||!Finite(source.pressure)||!Finite(source.waterVolume))
                throw new InvalidOperationException("Native boiler contents are invalid.");
            // Manual conversion preserves intensive state, not absolute inventory.
            // Scaling mass and total enthalpy together retains specific volume
            // and specific enthalpy for the native saturated-vessel solver.
            float ratio=volume/sourceVolume;
            var next=new WaterPressureVessel(volume,source.pressure,source.mass*ratio){enthalpy=source.enthalpy*ratio};
            next.Update();
            float fraction=next.waterVolume/volume;
            // Only accept the range modeled by the native saturated vessel.
            // Its solver does not itself reject an overfilled shortened boiler.
            if(!Finite(next.pressure)||!Finite(next.mass)||!Finite(next.enthalpy)||!Finite(next.waterTemp)||!Finite(fraction)||next.pressure<1f||fraction<0f)
                throw new InvalidOperationException("Native boiler normalization produced invalid contents.");
            if(fraction>=definition.steamOutletNormalizedWaterLevel)
                throw new InvalidOperationException("The boiler is already overfilled. Reduce the water level before conversion.");
            if(next.pressure>definition.safetyValveOpeningPressure+.01f)
                throw new InvalidOperationException("The selected boiler would exceed its native safety pressure. Let the boiler cool before conversion.");
            float targetLength=volume/BodyPhysicsProfile.VolumeLitres(definition.diameter,1f,definition.capacityMultiplier);
            float level=fraction+(targetLength/definition.diameter)*.5f*Mathf.Tan(-angle*Mathf.Deg2Rad);
            if(source.mass>0f&&level<definition.crownSheetNormalizedWaterLevel)
                throw new InvalidOperationException("The selected boiler would expose its crown sheet. Add water or use level track before conversion.");
            if(Mathf.Abs(next.pressure-source.pressure)>.01f||Mathf.Abs(fraction-source.waterVolume/sourceVolume)>.0001f)
                throw new InvalidOperationException("Native boiler normalization did not retain pressure and water-fill percentage.");
            return next;
        }
        internal static JObject Report(TrainCar car)
        {
            var owner=Get(car);
            return new JObject{["diameterM"]=owner.definition.diameter,["lengthM"]=owner.definition.length,
                ["stockDiameterM"]=owner.originalDiameter,["stockLengthM"]=owner.originalLength,
                ["capacityMultiplier"]=owner.definition.capacityMultiplier,["volumeLitres"]=(float)CacheFields[0].GetValue(owner.boiler)};
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        internal static void ValidatePayload(JObject arrangement)
        {
            var raw=arrangement?[SaveMember];if(raw==null)return;
            var data=raw as JObject;
            if(data==null||data.Properties().Count()!=2||data["revision"]?.Type!=JTokenType.Integer||
                (int)data["revision"]!=BodyPhysicsProfile.Revision||data["arrangement"]?.Type!=JTokenType.Integer||
                arrangement["arrangement"]?.Type!=JTokenType.Integer||(int)data["arrangement"]!=(int)arrangement["arrangement"]||
                !WheelArrangement.IsSupportedId((int)data["arrangement"])||BodyPhysicsProfile.Delta((int)data["arrangement"])==0f||
                !BodyLengthRecipe.HasPayload(BodyLengthRecipe.Payload(arrangement)))
                throw new InvalidOperationException("Saved boiler profile is unavailable or inconsistent with the physical body.");
        }
        internal static JToken Save(TrainCar car,JToken source)
        {
            var owner=car.GetComponent<BodyBoilerPhysics>();
            if(owner?.applied!=null)
            {
                var data=(JObject)source;
                if(owner.guid!=car.CarGUID||(int)data["arrangement"]!=owner.applied)
                    throw new InvalidOperationException("Boiler and saved arrangement identities disagree.");
                data[SaveMember]=new JObject{["revision"]=BodyPhysicsProfile.Revision,["arrangement"]=owner.applied.Value};
            }
            return source;
        }
        internal static void RestoreBeforeNative(TrainCar car,JObject arrangement)
        {
            ValidatePayload(arrangement);
            if(arrangement?[SaveMember]==null)return; // 3.0.2 keeps legacy physics.
            BodyLengthLoad.RequirePhysicsBatch(car,arrangement);
            new Change(Get(car),(int)arrangement["arrangement"],false).Apply();
        }
        // The saved pressure and water level, read again into the native volume.
        internal static void AbandonToStock(TrainCar car,JObject sim)
        {
            var owner=car.GetComponent<BodyBoilerPhysics>();if(owner?.applied==null)return;
            owner.Write(owner.originalCaches,(WaterPressureVessel)Vessel.GetValue(owner.boiler),
                owner.originalLength,owner.originalDiameter,owner.originalSpawnWater,null);
            if(sim?["sim"]?[owner.boiler.id] is JObject saved){owner.boiler.SetSaveStateData(saved);owner.PublishContents();}
        }
        internal static string CaptureReplicaState(TrainCar car)
        {
            var owner=car.GetComponent<BodyBoilerPhysics>();if(owner?.applied==null)return null;
            if(owner.guid!=car.CarGUID||owner.boiler==null)throw new InvalidOperationException("Native boiler replica identity changed.");
            var data=owner.boiler.GetSaveStateData();ValidateReplicaState(data);
            return data.ToString(Newtonsoft.Json.Formatting.None);
        }
        internal static void ValidateReplicaState(JObject data)
        {
            // Nexus report, 25 Nov 2026: Realistic Firing appends its own scalar boiler fields
            // (rfSolids, rfSludge*, rfWaterTemp, rfScale, rfSoot, rfFoulingWear) to the native save.
            // Carry such plain number/bool fields through to the guest's native SetSaveStateData,
            // where that mod reads them back; only nested or text payloads stay unsupported.
            if(data==null||data.Properties().Any(p=>!new[]{"pressure","waterLevelNormalized","crownSheetTemperature","broken"}.Contains(p.Name)&&
                    !(p.Value.Type==JTokenType.Float&&Finite((float)p.Value)||p.Value.Type==JTokenType.Integer||p.Value.Type==JTokenType.Boolean))||
                data["broken"]!=null&&data["broken"].Type!=JTokenType.Boolean)
                throw new InvalidOperationException("Native boiler replica state is unsupported.");
            foreach(string field in new[]{"pressure","waterLevelNormalized","crownSheetTemperature"})
            {
                var value=data[field];
                if(value==null||(value.Type!=JTokenType.Float&&value.Type!=JTokenType.Integer)||!Finite((float)value)||
                    field!="crownSheetTemperature"&&(float)value<0f)
                    throw new InvalidOperationException("Invalid native boiler replica field: "+field);
            }
        }
        internal static void RestoreReplicaContents(TrainCar car,JObject arrangement,string json)
        {
            if(arrangement?[SaveMember]==null)return;
            BodyLengthLoad.RequirePhysicsBatch(car,arrangement);
            var data=JObject.Parse(json);ValidateReplicaState(data);
            var owner=Get(car);
            // MP bypasses SimCarStateSave. Native SetSaveStateData constructs a
            // vessel with the newly restored totalVolume and host pressure/fill.
            // Never run the host's manual inventory normalization on a replica.
            owner.boiler.SetSaveStateData(data);owner.PublishContents();
        }
        internal static bool ResetForPool(TrainCar car)
        {
            var owner=car.GetComponent<BodyBoilerPhysics>();if(owner?.boiler==null)return true;
            try
            {
                // This is deletion cleanup, not live conversion: the game
                // currently excludes locomotives from its reusable pool. Keep
                // a coherent stock vessel if another caller uses this boundary.
                Boiler stock;
                float oldLength=owner.definition.length,oldDiameter=owner.definition.diameter,oldWater=owner.definition.spawnWaterLevel;
                try{owner.definition.diameter=owner.originalDiameter;owner.definition.length=owner.originalLength;owner.definition.spawnWaterLevel=owner.originalSpawnWater;stock=new Boiler(owner.definition);}
                finally{owner.definition.diameter=oldDiameter;owner.definition.length=oldLength;owner.definition.spawnWaterLevel=oldWater;}
                owner.Write(owner.originalCaches,(WaterPressureVessel)Vessel.GetValue(stock),owner.originalLength,owner.originalDiameter,owner.originalSpawnWater,null);
                owner.boiler=null;owner.definition=null;owner.car=null;owner.guid=null;owner.originalCaches=null;
                return true;
            }
            catch(Exception ex){Main.Logger.LogException("Boiler restoration before pooling failed",ex);return false;}
        }
    }
}
#endif
