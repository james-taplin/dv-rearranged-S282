#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // A stock-anchored engineering estimate, not a historical weighing record.
    // Explicit hollow-section assumptions are documented in BODY_PHYSICS_3_0_3.
    internal sealed class BodyMassPhysics : MonoBehaviour
    {
        internal const string SaveMember="bodyMass";
        internal const float SteelDensity=7850f;
        private static readonly MethodInfo SetDry=AccessTools.PropertySetter(typeof(TrainMassController),"CarMass");
        private static readonly Dictionary<string,JObject> NativeMetrics=ReadMetrics();
        private TrainCar car;
        private string guid;
        private float stockMass,stockGeometryMass,stockLength,stockDiameter,stockSpawnWater;
        private Vector3 stockBodyCentre,stockWholeCentre,stockGeometryMoment;
        private bool captured;
        private bool tender;
        private int stockAxles;
        internal bool Enabled {get;private set;}
        internal float RatedMass {get;private set;}=ConventionalPhysics.ReferenceOperatingMassKg;
        internal float GeometryDeltaKg {get;private set;}
        internal int Arrangement {get;private set;}=10;

        private static Dictionary<string,JObject> ReadMetrics()
        {
            using(var stream=typeof(BodyMassPhysics).Assembly.GetManifestResourceStream("RearrangedS282.NativeMassMetrics.json"))
            using(var reader=new StreamReader(stream??throw new InvalidOperationException("Native mass geometry catalogue is missing.")))
                return JObject.Parse(reader.ReadToEnd()).Properties().ToDictionary(p=>p.Name,p=>(JObject)p.Value,StringComparer.Ordinal);
        }
        internal static BodyMassPhysics For(TrainCar car)
            => car.GetComponent<BodyMassPhysics>()??car.gameObject.AddComponent<BodyMassPhysics>();
        internal void Capture(TrainCar target)
        {
            if(captured)
            {if(car!=target||guid!=target.CarGUID)throw new InvalidOperationException("Mass identity changed before stock restoration.");return;}
            if(target.massController==null||target.rb==null||SetDry==null)
                throw new InvalidOperationException("Native mass controller is not ready.");
            car=target;guid=target.CarGUID;stockMass=car.massController.CarMass;stockBodyCentre=car.rb.centerOfMass;
            stockWholeCentre=(stockBodyCentre+car.Bogies.Select(b=>car.transform.InverseTransformPoint(b.rb.worldCenterOfMass)).Aggregate(Vector3.zero,(a,b)=>a+b)/car.Bogies.Length)*.5f;
            stockAxles=car.Bogies.Sum(b=>b.Axles.Length);
            var def=car.SimController?.connectionsDefinition?.executionOrder.OfType<BoilerDefinition>().SingleOrDefault();
            tender=car.carType==DV.ThingTypes.TrainCarType.Tender;
            if(def==null&&!tender)throw new InvalidOperationException("Native boiler definition is missing from mass baseline.");
            stockLength=def==null?1f:BodyBoilerPhysics.StockLength(car,def.length);
            stockDiameter=def==null?0f:BodyBoilerPhysics.StockDiameter(car,def.diameter);
            stockSpawnWater=def==null?0f:BodyBoilerPhysics.StockSpawnWater(car,def.spawnWaterLevel);
            var baseline=Measure(car);stockGeometryMass=baseline.Mass;stockGeometryMoment=baseline.Moment;
            if(stockGeometryMass<=0f||stockGeometryMass>=stockMass)
                throw new InvalidOperationException("Measured component mass does not fit the native stock mass budget.");
            captured=true;
        }
        internal void Enable(){Enabled=true;}
        internal void SetEnabled(bool value){if(!value)RestoreValues();Enabled=value;}
        internal void Apply(int id)
        {
            if(!Enabled)return;
            Capture(car??GetComponent<TrainCar>());
            if(id==10&&!tender&&car.Bogies.Sum(b=>b.Axles.Length)==stockAxles)
            {RestoreValues();Arrangement=10;return;}
            var now=Measure(car);float delta=tender?0f:BodyPhysicsProfile.Delta(id);
            var def=car.SimController?.connectionsDefinition?.executionOrder.OfType<BoilerDefinition>().SingleOrDefault();
            float barrelPerM=tender?0f:BarrelMassPerMetre(stockDiameter,def.capacityMultiplier);
            float targetPerM=tender?0f:BarrelMassPerMetre(BodyPhysicsProfile.Diameter(id,stockDiameter),def.capacityMultiplier);
            float barrelDelta=targetPerM*(stockLength+delta)-barrelPerM*stockLength;
            GeometryDeltaKg=now.Mass-stockGeometryMass+barrelDelta;
            float dry=stockMass+GeometryDeltaKg;
            if(!Finite(dry)||dry<stockMass*.35f||dry>stockMass*3f)
                throw new InvalidOperationException("Derived component mass is outside the supported S282 estimate range.");
            // Native half-body/half-bogie distribution remains authoritative.
            // Put the incremental dry-mass moment into the body's half, keeping
            // the actual bogie poses and their equal native mass allocations.
            var bogieCentre=car.Bogies.Select(b=>car.transform.InverseTransformPoint(b.rb.worldCenterOfMass)).Aggregate(Vector3.zero,(a,b)=>a+b)/car.Bogies.Length;
            float barrelCentre=7.1f; // centre of the two measured resizing cuts
            var stockBarrelCentre=new Vector3(0,2.8f,barrelCentre);
            var newBarrelCentre=stockBarrelCentre-Vector3.forward*delta*.5f;
            var barrelMoment=targetPerM*(stockLength+delta)*newBarrelCentre-barrelPerM*stockLength*stockBarrelCentre;
            var centre=(stockMass*stockWholeCentre+now.Moment-stockGeometryMoment+barrelMoment)/dry;
            var bodyCentre=centre*2f-bogieCentre;
            if(!Finite(bodyCentre.x)||!Finite(bodyCentre.y)||!Finite(bodyCentre.z))throw new InvalidOperationException("Derived centre of mass is invalid.");
            SetDry.Invoke(car.massController,new object[]{dry});car.rb.centerOfMass=bodyCentre;
            car.massController.UpdateTrainCarMass();
            // Rated fill is fixed: current consumption cannot resize cylinders.
            RatedMass=(tender?CylinderCalibration.TenderDesignMassKg:ConventionalPhysics.ReferenceOperatingMassKg)+GeometryDeltaKg+(tender?0f:stockSpawnWater*(BodyPhysicsProfile.VolumeRatio(id,stockDiameter,stockLength)-1f));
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
            var data=(JObject)source;var owner=car.GetComponent<BodyMassPhysics>();
            if(owner?.Enabled==true)data[SaveMember]=new JObject{["revision"]=1,["arrangement"]=(int)data["arrangement"]};
            return data;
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
        internal struct Ledger {internal float Mass;internal Vector3 Moment;internal int Parts;}
        private static bool Active(Transform part,Transform root)
        {for(var t=part;t!=null&&t!=root;t=t.parent)if(!t.gameObject.activeSelf)return false;return true;}
        private static bool Detail(Transform part,Transform root)
        {
            for(var t=part;t!=null&&t!=root;t=t.parent)
                if(t.name.IndexOf("LOD1",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("LOD2",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("LOD3",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("LOD4",StringComparison.OrdinalIgnoreCase)>=0)return false;
            var group=part.GetComponentInParent<LODGroup>();
            if(group!=null){var lods=group.GetLODs();var renderer=part.GetComponent<Renderer>();if(lods.Length>0&&lods.Any(l=>l.renderers.Contains(renderer)))return lods[0].renderers.Contains(renderer);}
            return true;
        }
        internal static Ledger Measure(TrainCar car)
        {
            var result=new Ledger();var root=car.transform;
            foreach(var filter in car.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;
                if(mesh==null||renderer==null||!renderer.enabled||!Active(filter.transform,root)||!Detail(filter.transform,root))continue;
                string name=mesh.name.ToLowerInvariant(),part=filter.name.ToLowerInvariant();
                // James approved leaving this negligible fastener detail in the
                // fixed stock residual. Its unreadable presentation clone must
                // not prevent conversion; other unknown components still refuse.
                if(name.Replace(" instance","").Replace("(clone)","").Trim()=="s282_locomotive_smokebox_door_nuts")continue;
                bool authored=false;
#if B99_STIRLING_SINGLE
                authored=filter.GetComponentsInParent<StirlingBodywork>(true).Length!=0;
#endif
                if(!authored&&!name.Contains("s282")&&!part.Contains("rearranged")&&!part.Contains("franklin")&&!part.Contains("stirling")&&!NativeMetrics.ContainsKey(mesh.name))continue;
                // LMS sections retain the original body mesh name. Identify
                // the unsplit body by its object name, otherwise frames,
                // cylinders, springs and boxes disappear from the ledger.
                if(name.Contains("collider")||name.Contains("glass")||part.Contains("light")||part=="s282a_body"||part.StartsWith("s282_locomotive_body")||name.Contains("tender_body")||name=="s282_tender"||name.Contains("coal"))continue;
                var matrix=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                float volume,area;Vector3 centre;
                if(mesh.isReadable)Metrics(mesh,matrix,out volume,out area,out centre);
                else
                {
                    string key=mesh.name.Replace(" Instance","").Replace("(Clone)","").Trim();
                    if(!NativeMetrics.TryGetValue(key,out var metric))throw new InvalidOperationException("Unmeasured unreadable mass mesh: "+key);
                    volume=(float)metric["volumeM3"]*Mathf.Abs(matrix.determinant);
                    area=(float)metric["areaM2"]*Mathf.Pow(Mathf.Abs(matrix.determinant),2f/3f);
                    var c=metric["center"];centre=matrix.MultiplyPoint3x4(new Vector3((float)c[0],(float)c[1],(float)c[2]));
                }
                float thickness=Thickness(part,name);
                float mass=thickness>0?area*thickness*SteelDensity:volume*SteelDensity;
                if(!Finite(mass)||mass<0f)throw new InvalidOperationException("Invalid derived component mass: "+part);
                result.Mass+=mass;result.Moment+=mass*centre;result.Parts++;
            }
            return result;
        }
        private static float Thickness(string part,string mesh)
        {
            string n=part+" "+mesh;
            if(n.Contains("stirling cylinder"))return n.Contains("cover")?0f:.04f;
            if(n.Contains("cylinder_l")||n.Contains("cylinder_r")||n.Contains("cylinder casing"))return .04f;
            if(n.Contains("cab")||n.Contains("toolbox"))return .003f;
            if(n.Contains("air_tank")||n.Contains("stack"))return .006f;
            if(n.Contains("sand_dome"))return .004f;
            if(n.Contains("smokebox_door"))return .01f;
            if(n.Contains("pipe")||n.Contains("oil_line")||n.Contains("pilot_tubes"))return .003f;
            if(n.Contains("running_boards"))return .006f;
            return 0f;
        }
        internal static void Metrics(Mesh mesh,Matrix4x4 matrix,out float volume,out float area,out Vector3 centre)
        {
            var vertices=mesh.vertices;var triangles=Enumerable.Range(0,mesh.subMeshCount).SelectMany(mesh.GetTriangles).ToArray();
            var origin=matrix.MultiplyPoint3x4(mesh.bounds.center);double sum=0,surface=0;var moment=Vector3.zero;
            foreach(int i in Enumerable.Range(0,triangles.Length/3))
            {
                var a=matrix.MultiplyPoint3x4(vertices[triangles[i*3]])-origin;
                var b=matrix.MultiplyPoint3x4(vertices[triangles[i*3+1]])-origin;
                var c=matrix.MultiplyPoint3x4(vertices[triangles[i*3+2]])-origin;
                double v=Vector3.Dot(a,Vector3.Cross(b,c))/6d;sum+=v;moment+=(a+b+c)*(float)(v*.25d);
                surface+=Vector3.Cross(b-a,c-a).magnitude*.5d;
            }
            volume=(float)Math.Abs(sum);area=(float)surface;
            // Open decorative meshes need an envelope-centre approximation.
            centre=Math.Abs(sum)>1e-7?origin+moment/(float)sum:origin;
            if((centre-origin).magnitude>matrix.MultiplyVector(mesh.bounds.size).magnitude)centre=origin;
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
