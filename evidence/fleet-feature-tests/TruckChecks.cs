using System;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine
{
    public class Component {public GameObject gameObject;public Transform transform=>gameObject.transform;}
    public class MonoBehaviour:Component{}
    public class GameObject
    {
        public readonly Transform transform;public bool activeSelf=true;public string name;
        public bool activeInHierarchy=>activeSelf&&(transform.parent==null||transform.parent.gameObject.activeInHierarchy);
        public GameObject(string value){name=value;transform=new Transform{gameObject=this};}
        public void SetActive(bool value){activeSelf=value;}
    }
    public class Transform:Component
    {
        public string name=>gameObject.name;public Transform parent;public readonly List<Transform> children=new();
        public int childCount=>children.Count;public Transform GetChild(int i)=>children[i];
        public Transform Find(string name)=>children.FirstOrDefault(c=>c.name==name);
        public void Add(Transform child){child.parent=this;children.Add(child);}
    }
}
public sealed class Bogie:UnityEngine.Component
{
    public readonly struct AxleInfo{public readonly UnityEngine.Transform transform;public AxleInfo(UnityEngine.Transform t){transform=t;}}
    public AxleInfo[] axles;public AxleInfo[] Axles=>axles;
}
public sealed class TrainCar
{
    public Bogie[] Bogies;public readonly List<object> Components=new();
    public T GetComponent<T>() where T:class=>Components.OfType<T>().FirstOrDefault();
}
namespace LocoSim.Implementations.Wheels {public sealed class PoweredWheel {}}
namespace RearrangedS282
{
    internal sealed class Settings {internal bool RemoveTrailingTruck(int id)=>true;}
    // Boundary double for the stock-anchored mass owner (3.0.3+): records the
    // profile applied and reports its rated mass only while enabled, as production does.
    internal sealed class BodyMassPhysics
    {
        internal bool Enabled=true;internal float RatedMass=129649f;internal int Applied=-1;
        internal void Apply(int id){if(Enabled)Applied=id;}
        internal static float Rated(TrainCar car)=>car?.GetComponent<BodyMassPhysics>() is BodyMassPhysics owner&&owner.Enabled?owner.RatedMass:ConventionalPhysics.ReferenceOperatingMassKg;
    }
    internal sealed class B99PhysicsState
    {
        internal float DriverRadius=.712f;internal LocoSim.Implementations.Wheels.PoweredWheel[] OriginalPowered=Enumerable.Range(0,4).Select(_=>new LocoSim.Implementations.Wheels.PoweredWheel()).ToArray();
        internal int Total,Powered;internal float Share;
        internal void Apply(float radius,LocoSim.Implementations.Wheels.PoweredWheel[] powered,int total,float share){if(radius!=DriverRadius)throw new Exception("Changed native driver radius");Total=total;Powered=powered.Length;Share=share;}
    }
    internal partial class WheelRearranger
    {
        private object stockGeometry=new();internal WheelArrangementType currentWA=WheelArrangementType.s282;internal bool PoweredTenderSelected;
        private readonly Settings ArrangementSettings=new();private readonly B99PhysicsState stage2Physics=new();private TrainCar loco;
        private UnityEngine.Transform firstRearAxle,secondRearAxle,thirdRearAxle,secondRearAxleSupport;private float preliminaryDriverShare;
        private sealed class CarryingTruck{internal UnityEngine.Transform Frame;}private CarryingTruck rearTruck;
        static UnityEngine.Transform Child(UnityEngine.Transform parent,string name,bool active=true){var t=new UnityEngine.GameObject(name).transform;t.gameObject.SetActive(active);parent.Add(t);return t;}
        internal void CheckPhysicalTruck(Action<bool,string> check,BodyMassPhysics mass=null)
        {
            var front=new Bogie{gameObject=new UnityEngine.GameObject("front")};var rear=new Bogie{gameObject=new UnityEngine.GameObject("rear")};
            var f=Child(front.transform,"bogie_car");var r=Child(rear.transform,"bogie_car");
            Child(f,"[axle] leading");Child(f,"[axle] drive 0");Child(f,"[axle] drive 1");Child(r,"[axle] drive 2");Child(r,"[axle] drive 3");
            firstRearAxle=Child(r,"[axle] native trailer");secondRearAxle=Child(r,"[axle] extra trailer",false);thirdRearAxle=Child(r,"[axle] third trailer",false);secondRearAxleSupport=Child(r,"support");
            var tender=new UnityEngine.GameObject("untouched tender");var tenderAxle=Child(tender.transform,"trailing axle");
            loco=new TrainCar{Bogies=new[]{front,rear}};if(mass!=null)loco.Components.Add(mass);ApplyStockTrailingTruckRemoval();
            string label=mass==null?" (stock mass)":" (body mass)";
            if(mass!=null)check(mass.Applied==10,"Truck removal re-applies the stock-length mass profile"+label);
            check(Math.Abs(preliminaryDriverShare-ConventionalPhysics.TargetDriverWeightFraction(new[]{2,8,0},mass?.RatedMass??ConventionalPhysics.ReferenceOperatingMassKg,false))<1e-6,
                "Truckless driver share uses the rated mass that owns this car"+label);
            check(front.Axles.Length==3&&rear.Axles.Length==2,"Actual stock truck override rebuilds native bogie axle arrays without trailing axles");
            check(loco.Bogies.SelectMany(b=>b.Axles).All(a=>!a.transform.name.Contains("trailer")),"Removed physical axles are absent from registered bogies");
            check(!firstRearAxle.gameObject.activeSelf&&!secondRearAxleSupport.gameObject.activeSelf,"Native trailing wheel and support are disabled together");
            check(stage2Physics.Total==5&&stage2Physics.Powered==4,"Native physics receives five total/four driven axles for truckless Mikado");
            check(Math.Abs(stage2Physics.Share-preliminaryDriverShare)<1e-6,"Native physics receives the effective truckless share"+label);
            check(tenderAxle.gameObject.activeSelf&&tender.activeSelf,"Locomotive override leaves tender truck active");
            check(HasManagedGeometry&&LocomotiveTrailingTruckRemoved,"Managed stock override is explicitly owned");
        }
    }
}
internal static class Program
{
    static int Main()
    {
        int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
        new RearrangedS282.WheelRearranger().CheckPhysicalTruck(check);
        var body=new RearrangedS282.BodyMassPhysics();new RearrangedS282.WheelRearranger().CheckPhysicalTruck(check,body);
        check(Math.Abs(body.RatedMass-RearrangedS282.ConventionalPhysics.ReferenceOperatingMassKg)>1000f,"Body-mass case differs from the stock rated mass");
        Console.WriteLine("PASS "+count+" actual truck override checks");return 0;
    }
}
