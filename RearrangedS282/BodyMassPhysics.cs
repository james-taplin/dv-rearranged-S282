#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // All masses in kg; wheel radii and body delta in metres. Rounded native
    // component references, evaluated from configuration only, never meshes.
    internal static class BodyMassFormula
    {
        internal const float StockDriverRadius=.712f;
        internal const float DriverWheelsetKg=2300f, RodsPerAxleKg=200f;
        internal const float CarryingAxleKg=1100f, TruckFrameKg=1200f;
        internal const float EngineEquipmentKg=6500f, FrameKgPerMetre=700f;
        // James, 30 Dec 2026: the 2-6-4T's own steel, which no other layout has. About 88 m2 of 8 mm plate in the two side
        // tanks, bunker and panniers (5.5 t), 15% for baffles and stays, and 2.2 m more frame behind the cab (1.5 t).
        internal const float TankStructureKg=7900f;
        internal static float Structure(int id)=>id==(int)WheelArrangementType.s264T?TankStructureKg:0f;
        internal const float TenderAxleKg=1200f, TenderBogieKg=4900f;
        internal static float RunningMass(int[] wheels,float radius)
        {
            if(wheels==null||wheels.Length<3||wheels.Any(n=>n<0||n%2!=0)||
                float.IsNaN(radius)||float.IsInfinity(radius)||radius<=0)
                throw new ArgumentException("Invalid mass formula arrangement or driver radius.");
            var groups=wheels.Skip(1).Take(wheels.Length-2).ToArray();
            int drivers=groups.Sum()/2, carrying=(wheels[0]+wheels[wheels.Length-1])/2;
            int engines=groups.Count(n=>n>0), trucks=(wheels[0]>0?1:0)+(wheels[wheels.Length-1]>0?1:0);
            float scale=radius/StockDriverRadius;
            return drivers*(DriverWheelsetKg*scale*scale+RodsPerAxleKg)+carrying*CarryingAxleKg+
                trucks*TruckFrameKg+engines*EngineEquipmentKg;
        }
        internal static float LocomotiveDelta(int[] wheels,float radius,float bodyDelta)
        {
            if(float.IsNaN(bodyDelta)||float.IsInfinity(bodyDelta))throw new ArgumentException("Invalid frame length delta.");
            return RunningMass(wheels,radius)-RunningMass(new[]{2,8,2},StockDriverRadius)+FrameKgPerMetre*bodyDelta;
        }
        internal static float TenderDelta(float radius)
            =>RunningMass(new[]{0,8,2},radius)-(4*TenderAxleKg+2*TenderBogieKg);
    }

    // A stock-anchored engineering estimate, not a historical weighing record.
    // Fixed component allowances are documented in SIMPLE_MASS_3_0_3.
    internal sealed class BodyMassPhysics : MonoBehaviour
    {
        internal const string SaveMember="bodyMass";
        internal const float SteelDensity=7850f;
        private static readonly MethodInfo SetDry=AccessTools.PropertySetter(typeof(TrainMassController),"CarMass");
        private TrainCar car;
        private string guid;
        private float stockMass,stockLength,stockDiameter,stockSpawnWater,stockCapacity;
        private Vector3 stockBodyCentre;
        private bool captured;
        private bool tender;
        internal bool Enabled {get;private set;}
        internal float RatedMass {get;private set;}=ConventionalPhysics.ReferenceOperatingMassKg;
        internal float GeometryDeltaKg {get;private set;}
        internal int Arrangement {get;private set;}=10;

        internal static BodyMassPhysics For(TrainCar car)
            => car.GetComponent<BodyMassPhysics>()??car.gameObject.AddComponent<BodyMassPhysics>();
        internal void Capture(TrainCar target)
        {
            if(captured)
            {if(car!=target||guid!=target.CarGUID)throw new InvalidOperationException("Mass identity changed before stock restoration.");return;}
            if(target.massController==null||target.rb==null||SetDry==null)
                throw new InvalidOperationException("Native mass controller is not ready.");
            car=target;guid=target.CarGUID;stockMass=car.massController.CarMass;stockBodyCentre=car.rb.centerOfMass;
            var def=car.SimController?.connectionsDefinition?.executionOrder.OfType<BoilerDefinition>().SingleOrDefault();
            tender=car.carType==DV.ThingTypes.TrainCarType.Tender;
            if(def==null&&!tender)throw new InvalidOperationException("Native boiler definition is missing from mass baseline.");
            stockLength=def==null?1f:BodyBoilerPhysics.StockLength(car,def.length);
            stockDiameter=def==null?0f:BodyBoilerPhysics.StockDiameter(car,def.diameter);
            stockSpawnWater=def==null?0f:BodyBoilerPhysics.StockSpawnWater(car,def.spawnWaterLevel);
            stockCapacity=def==null?0f:def.capacityMultiplier;
            captured=true;
        }
        internal void Enable(){Enabled=true;}
        internal void SetEnabled(bool value){if(!value)RestoreValues();Enabled=value;}
        internal void Apply(int id)
        {
            if(!Enabled)return;
            Capture(car??GetComponent<TrainCar>());
            if(tender)throw new InvalidOperationException("Tender mass requires its configured engine radius.");
            var wheels=car.GetComponent<WheelRearranger>()?.EffectiveLocomotiveWheels(id)??WheelArrangement.LocomotiveWheels(id);
            if(car.SimController?.drivingForce==null)throw new InvalidOperationException("Native driver radius is not ready for mass calculation.");
            float radius=car.SimController.drivingForce.wheelRadius;
            float delta=BodyPhysicsProfile.Delta(id);
            float barrelDelta=BarrelMassPerMetre(BodyPhysicsProfile.Diameter(id,stockDiameter),stockCapacity)*(stockLength+delta)
                -BarrelMassPerMetre(stockDiameter,stockCapacity)*stockLength;
            ApplyDelta(id,barrelDelta+BodyMassFormula.LocomotiveDelta(wheels,radius,delta)+BodyMassFormula.Structure(id));
        }
        internal void ApplyTender(int id,float radius)
        {
            if(!Enabled)return;
            Capture(car??GetComponent<TrainCar>());
            if(!tender)throw new InvalidOperationException("Tender mass cannot be applied to a locomotive.");
            ApplyDelta(id,BodyMassFormula.TenderDelta(radius));
        }
        private void ApplyDelta(int id,float delta)
        {
            if(!WheelArrangement.IsSupportedId(id))throw new ArgumentOutOfRangeException(nameof(id));
            float dry=stockMass+delta;
            if(!Finite(dry)||dry<stockMass*.35f||dry>stockMass*3f)
                throw new InvalidOperationException("Component mass estimate is outside the supported S282 range.");
            GeometryDeltaKg=delta; // Retained diagnostic field name for existing reports.
            SetDry.Invoke(car.massController,new object[]{dry});car.rb.centerOfMass=stockBodyCentre;
            car.massController.UpdateTrainCarMass();
            // Dry mass never includes water/steam. Native resource accounting
            // owns actual contents; this fixed design fill only calibrates pull.
            RatedMass=(tender?CylinderCalibration.TenderDesignMassKg:ConventionalPhysics.ReferenceOperatingMassKg)+delta+
                (tender?0f:stockSpawnWater*(BodyPhysicsProfile.VolumeRatio(id,stockDiameter,stockLength)-1f));
            Arrangement=id;
        }
        internal static float Rated(TrainCar car)=>car?.GetComponent<BodyMassPhysics>() is BodyMassPhysics owner&&owner.Enabled?owner.RatedMass:ConventionalPhysics.ReferenceOperatingMassKg;
        private void RestoreValues()
        {
            if(!captured)return;
            SetDry.Invoke(car.massController,new object[]{stockMass});car.rb.centerOfMass=stockBodyCentre;car.massController.UpdateTrainCarMass();
            RatedMass=tender?CylinderCalibration.TenderDesignMassKg:ConventionalPhysics.ReferenceOperatingMassKg;GeometryDeltaKg=0;
        }
        internal void RestoreStock(){RestoreValues();Arrangement=10;}
        internal static bool ResetForPool(TrainCar car)
        {
            var owner=car.GetComponent<BodyMassPhysics>();if(owner==null)return true;
            try{owner.RestoreValues();owner.captured=false;owner.Enabled=false;owner.car=null;owner.guid=null;return true;}
            catch(Exception ex){Main.Logger.LogException("Mass restoration before pooling failed",ex);return false;}
        }
        internal static void ValidatePayload(JObject arrangement)
        {
            var raw=arrangement?[SaveMember];if(raw==null)return;
            if(!(raw is JObject data)||data.Properties().Count()!=2||data["revision"]?.Type!=JTokenType.Integer||(int)data["revision"]!=1||
                data["arrangement"]?.Type!=JTokenType.Integer||arrangement["arrangement"]?.Type!=JTokenType.Integer||
                (int)data["arrangement"]!=(int)arrangement["arrangement"]||!WheelArrangement.IsSupportedId((int)data["arrangement"]))
                throw new InvalidOperationException("Saved geometry-mass profile is unavailable or inconsistent.");
        }
        internal static void RestoreSelection(TrainCar car,JObject arrangement)
        {ValidatePayload(arrangement);if(arrangement?[SaveMember]!=null){BodyLengthLoad.RequireProfileBatch(car,arrangement);For(car).Enable();}}
        internal static JToken Save(TrainCar car,JToken source)
        {
            var owner=car.GetComponent<BodyMassPhysics>();
            if(owner?.Enabled==true)
            {
                var data=(JObject)source;
                data[SaveMember]=new JObject{["revision"]=1,["arrangement"]=(int)data["arrangement"]};
            }
            return source;
        }
        internal static float BarrelMassPerMetre(float diameter,float capacity)
        {
            // 7/8 inch shell and measured-reference small/flue tube wall ratios.
            // The native excluded volume budgets tube envelopes, not solid steel.
            const float shell=.022225f,smallD=.05715f,smallWall=.0034f,flueD=.13335f,flueWall=.00396875f;
            float shellArea=Mathf.PI*((diameter*.5f+shell)*(diameter*.5f+shell)-diameter*diameter*.25f);
            float smallArea=121f*smallD*smallD,flueArea=43f*flueD*flueD;
            float metalRatio=(121f*(smallD*smallD-(smallD-2*smallWall)*(smallD-2*smallWall))+
                43f*(flueD*flueD-(flueD-2*flueWall)*(flueD-2*flueWall)))/(smallArea+flueArea);
            return SteelDensity*(shellArea+Mathf.PI*diameter*diameter*.25f*(1f-capacity)*metalRatio);
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        internal static float DriverShare(TrainCar car,Component[] powered,float fallback,float cappedShare)
        {
            var owner=car.GetComponent<BodyMassPhysics>();if(owner?.Enabled!=true||!owner.captured)return fallback;
            if(powered.Length==0)return 0f;
            var axles=car.Bogies.SelectMany(b=>b.Axles).Select(a=>a.transform).ToArray();
            var z=axles.Select(a=>car.transform.InverseTransformPoint(a.position).z).ToArray();
            var bogieCentre=car.Bogies.Average(b=>car.transform.InverseTransformPoint(b.rb.worldCenterOfMass).z);
            float centre=(car.rb.centerOfMass.z+bogieCentre)*.5f;
            var loads=AxleShares(z,centre);float share=0;
            for(int i=0;i<axles.Length;i++)if(powered.Any(p=>p.transform==axles[i]||p.transform.IsChildOf(axles[i])))share+=loads[i];
            return Mathf.Min(share,cappedShare);
        }
        // Equal vertical spring stiffness, static level track, no tension at a
        // wheel. Solve force and longitudinal moment equilibrium; native rail
        // adhesion still handles weather/sanding/slip and actual current mass.
        internal static float[] AxleShares(float[] positions,float centre)
        {
            if(positions==null||positions.Length==0||positions.Any(p=>!Finite(p))||!Finite(centre))throw new ArgumentException("Invalid axle support geometry.");
            var active=Enumerable.Range(0,positions.Length).ToList();var result=new float[positions.Length];
            for(int pass=0;pass<positions.Length;pass++)
            {
                double s=active.Sum(i=>(double)positions[i]),s2=active.Sum(i=>(double)positions[i]*positions[i]);
                double denominator=active.Count*s2-s*s;
                if(denominator<1e-8)throw new InvalidOperationException("The centre of mass lies outside the supported axle span.");
                double a=(s2-centre*s)/denominator,b=(active.Count*centre-s)/denominator;
                var negative=active.Where(i=>a+b*positions[i]<-1e-6).ToArray();
                if(negative.Length==0){foreach(int i in active)result[i]=Mathf.Max(0,(float)(a+b*positions[i]));return result;}
                active.RemoveAll(i=>negative.Contains(i));if(active.Count<2)break;
            }
            throw new InvalidOperationException("The estimated centre of mass is beyond the selected wheel support. Review the arrangement before conversion.");
        }
    }
}
#endif
