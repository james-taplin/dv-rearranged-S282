using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DV.Damage;
using DV.PitStops;
using DV.ServicePenalty;
using DV.Simulation.Cars;
using DV.Utils;
using LocoOwnership.OwnershipHandler;

// Explicit controlled boundaries: this is the installed LO method's contract,
// not Unity/native simulation, debt accounting or gameplay execution.
public sealed class TrainCar {
 public string CarGUID="owned-guid",ID="L-123";public object carType=new object();
 public object BodySaveState=new object();
 public event Action LogicCarInitialized;
 public event Action<TrainCar> OnDestroyCar;
 public void NotifyLogic()=>LogicCarInitialized?.Invoke();
 public void NotifyDestroy()=>OnDestroyCar?.Invoke(this);
}
public sealed class GameObject {
 public SimulatedCarPitStopParameters PitStop;
 public T AddComponent<T>() where T:new(){var value=new T();PitStop=value as SimulatedCarPitStopParameters;return value;}
}
namespace DV.Damage {public sealed class DamageController {}}
namespace DV.PitStops {
 public sealed class SimulatedCarPitStopParameters {
  public object Resources;public DamageController Damage;
  public void Initialize(object resources,DamageController damage){Resources=resources;Damage=damage;}
 }
}
namespace DV.Utils {public static class SingletonBehaviour<T> where T:new(){public static T Instance=new T();}}
namespace DV.Simulation.Cars {
 public sealed class ResourceContainerController {public object resourceContainers=new object();}
 public sealed class SimController {
  public TrainCar train=new TrainCar();public GameObject gameObject=new GameObject();
  public ResourceContainerController resourceContainerController=new ResourceContainerController();
  public object environmentDamageController=new object(),simFlow=new object(),SavedSimulationState=new object();
  public SimulatedCarDebtTracker debt;public DamageController Damage=new DamageController();
  public int NativeInitCalls,DestroyCalls;
  public T GetComponent<T>() where T:class=>Damage as T;
  public void OnLogicCarInitialized(){NativeInitCalls++;}
  public void OnCarDestroyed(TrainCar car){DestroyCalls++;}
 }
}
namespace DV.ServicePenalty {
 public sealed class SimulatedCarDebtTracker {
  public DamageController Damage;public ResourceContainerController Resources;public object Environment,Flow,CarType;public string Id;
  public SimulatedCarDebtTracker(DamageController damage,ResourceContainerController resources,object environment,object flow,string id,object carType){Damage=damage;Resources=resources;Environment=environment;Flow=flow;Id=id;CarType=carType;}
 }
 public sealed class OwnedCarsStateController {
  public TrainCar Car;public SimulatedCarDebtTracker Debt;public int Registrations;
  public void RegisterCarStateTracker(TrainCar car,SimulatedCarDebtTracker debt){Car=car;Debt=debt;Registrations++;}
 }
}
namespace LocoOwnership {
 internal static class Main {internal static void DebugLog(string value){}}
}
namespace LocoOwnership.OwnershipHandler {
 public sealed class OwnedLocosManager {
  public bool Owned,MarkOwnedOnAssign;public List<string> Events=new List<string>();
  public void AssignOwnershipComponent(TrainCar car){Events.Add("assign:"+car.CarGUID);if(MarkOwnedOnAssign)Owned=true;}
  public bool IsLocoAlreadyOwned(string guid){Events.Add("query:"+guid);return Owned;}
 }
}
namespace LocoOwnership.Patches {
 internal static partial class OnLogicCarInitializedPatch {internal static bool Invoke(SimController sim)=>Prefix(sim);}
}
internal static class Program {
 static int checks;
 static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
 static void Reset(bool owned,bool assign=false){SingletonBehaviour<OwnedLocosManager>.Instance=new OwnedLocosManager{Owned=owned,MarkOwnedOnAssign=assign};SingletonBehaviour<OwnedCarsStateController>.Instance=new OwnedCarsStateController();}
 static SimController Rig(){var sim=new SimController();sim.train.LogicCarInitialized+=sim.OnLogicCarInitialized;return sim;}
 static void Unowned(){
  Reset(false);var sim=Rig();bool runNative=LocoOwnership.Patches.OnLogicCarInitializedPatch.Invoke(sim);
  Check(runNative,"unowned car permits native debt initialization");
  Check(SingletonBehaviour<OwnedLocosManager>.Instance.Events.SequenceEqual(new[]{"assign:owned-guid","query:owned-guid"}),"unowned assignment runs before ownership decision");
  Check(sim.gameObject.PitStop==null&&sim.debt==null&&SingletonBehaviour<OwnedCarsStateController>.Instance.Registrations==0,"unowned path does not create ownership debt or pitstop");
  sim.train.NotifyLogic();Check(sim.NativeInitCalls==1,"unowned path retains native initialization subscription");
  sim.train.NotifyDestroy();Check(sim.DestroyCalls==0,"unowned path adds no duplicate destruction subscription");
 }
 static void Owned(){
  Reset(true);var sim=Rig();int otherLogic=0,otherDestroy=0;sim.train.LogicCarInitialized+=()=>otherLogic++;sim.train.OnDestroyCar+=_=>otherDestroy++;
  var savedBody=sim.train.BodySaveState;var savedSim=sim.SavedSimulationState;var flow=sim.simFlow;string guid=sim.train.CarGUID,id=sim.train.ID;var type=sim.train.carType;
  bool runNative=LocoOwnership.Patches.OnLogicCarInitializedPatch.Invoke(sim);
  Check(!runNative,"owned car skips only the patched native debt-init callback");
  Check(SingletonBehaviour<OwnedLocosManager>.Instance.Events.SequenceEqual(new[]{"assign:owned-guid","query:owned-guid"}),"owned assignment precedes decision");
  Check(sim.gameObject.PitStop!=null&&ReferenceEquals(sim.gameObject.PitStop.Resources,sim.resourceContainerController.resourceContainers)&&ReferenceEquals(sim.gameObject.PitStop.Damage,sim.Damage),"owned pitstop uses actual supplied resources and damage");
  Check(sim.debt!=null&&ReferenceEquals(sim.debt.Damage,sim.Damage)&&ReferenceEquals(sim.debt.Resources,sim.resourceContainerController),"owned debt uses supplied car damage and resource controller");
  Check(ReferenceEquals(sim.debt.Environment,sim.environmentDamageController)&&ReferenceEquals(sim.debt.Flow,flow)&&sim.debt.Id==id&&ReferenceEquals(sim.debt.CarType,type),"owned debt uses unchanged flow environment ID and type");
  var registry=SingletonBehaviour<OwnedCarsStateController>.Instance;Check(registry.Registrations==1&&ReferenceEquals(registry.Car,sim.train)&&ReferenceEquals(registry.Debt,sim.debt),"owned state registers exact car and new debt once");
  sim.train.NotifyLogic();Check(sim.NativeInitCalls==0&&otherLogic==1,"only own native init subscription removed");
  sim.train.NotifyDestroy();Check(sim.DestroyCalls==1&&otherDestroy==1,"destroy handler installed and other subscribers preserved");
  Check(sim.train.CarGUID==guid&&sim.train.ID==id&&ReferenceEquals(sim.train.carType,type),"ownership debt path preserves vehicle identity");
  Check(ReferenceEquals(sim.train.BodySaveState,savedBody)&&ReferenceEquals(sim.SavedSimulationState,savedSim)&&ReferenceEquals(sim.simFlow,flow),"debt callback does not consume or replace body/simulation save state");
 }
 static void AssignedDuringCallback(){
  Reset(false,true);var sim=Rig();bool native=LocoOwnership.Patches.OnLogicCarInitializedPatch.Invoke(sim);
  Check(!native&&sim.debt!=null,"newly assigned ownership affects decision in same callback");
  Check(SingletonBehaviour<OwnedLocosManager>.Instance.Events.Count==2,"assignment and ownership query each run once");
 }
 public static int Main(string[] args){try{Unowned();Owned();AssignedDuringCallback();var report=new{passed=true,checks,limitations="Installed LO1.7.0 decompiled Prefix source with controlled TrainCar, simulation, debt, pitstop, manager and event boundaries. Does not execute Unity lifecycle, native debt/economy, car save restoration or gameplay."};File.WriteAllText(Path.Combine(args[0],"validation.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("LO logic-init contract passed: "+checks+" assertions");return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
