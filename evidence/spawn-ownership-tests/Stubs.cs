// Managed train/lifecycle stand-ins. No Unity or native save dispatch is claimed.
using System;
using System.Collections;
using System.Collections.Generic;
namespace UnityEngine {
    public class Object { public static void Destroy(Object value) {} }
    public class GameObject : Object {
        private readonly Dictionary<Type,Component> components = new();
        public T AddComponent<T>() where T:Component,new() { var c=new T { gameObject=this }; components[typeof(T)]=c; return c; }
        public T GetComponent<T>() where T:class => components.TryGetValue(typeof(T),out var c)?c as T:null;
    }
    public class Component : Object { public GameObject gameObject; public Transform transform=new(); public T GetComponent<T>() where T:class => gameObject.GetComponent<T>(); }
    public class Transform { public object Find(string path)=>this; }
    public sealed class Coroutine { public IEnumerator Routine; }
    public class MonoBehaviour : Component {
        public bool isActiveAndEnabled=true;
        public readonly List<Coroutine> Started=new(); public int Stopped;
        public Coroutine StartCoroutine(IEnumerator routine) { var c=new Coroutine{Routine=routine}; Started.Add(c); return c; }
        public void StopCoroutine(Coroutine coroutine) { Stopped++; }
    }
    public sealed class WaitForSecondsRealtime { public WaitForSecondsRealtime(float seconds) {} }
    public static class Time { public static float realtimeSinceStartup; }
    public static class Mathf { public static float Abs(float value)=>Math.Abs(value); }
}
namespace DV.ThingTypes {
    public enum TrainCarType { Other,LocoSteamHeavy }
    public sealed class TrainCarLivery { public string id; }
    public sealed class DVObjectModel {
        public TrainCarLivery Normal=new(){id="LocoS282A"}; public bool Available=true;
        public bool TryGetLivery(string id,out TrainCarLivery livery) { livery=Available&&id=="LocoS282A"?Normal:null; return livery!=null; }
    }
}
namespace DV { public sealed class Globals { public static Globals G=new(); public DV.ThingTypes.DVObjectModel Types=new(); } }
public sealed class TrainCar : UnityEngine.Component {
    public bool uniqueCar,derailed,isExploded; public float Speed; public object logicCar=new(); public string CarGUID="A",ID="S282";
    public DV.ThingTypes.TrainCarType carType=DV.ThingTypes.TrainCarType.LocoSteamHeavy;
    public DV.ThingTypes.TrainCarLivery carLivery=DV.Globals.G.Types.Normal;
    public Entity entity=new(); public Adhesion adhesionController=new(); public DV.Simulation.Cars.SimController SimController=new();
    public UnityEngine.Component interior;
    public Coupler rearCoupler=new();
    public bool AreBogiesFullyInitialized()=>true; public float GetForwardSpeed()=>Speed; public void PrepareForDestroy() {}
    public void InitializeNewLogicCar() {} public void ReturnCarToPool() {}
}
public sealed class Coupler { public TrainCar train; public Coupler coupledTo; }
public sealed class Entity { public bool IsConverted=true; }
public sealed class Adhesion { public bool IsWheelSliding; }
public sealed class SimFlow { public bool TryGetPort(string id,out Port value) { value=new(); return true; } }
public sealed class Port { public float Value; }
public sealed class DrivingForce { public float generatedForce; }
public sealed class Slip { public bool IsWheelslipping; }
namespace DV.Simulation.Cars { public sealed class SimController { public SimFlow simFlow=new(); public DrivingForce drivingForce=new(); public Slip wheelslipController=new(); } }
public sealed class SimCarStateSave : UnityEngine.Component { public void GetStateSaveData() {} }
public static class CarsSaveManager { public static void RestoreCarState() {} }
public sealed class CarSpawner {
    private void BaseSpawn(bool uniqueCar) {} public void SpawnLoadedCar(bool uniqueCar) {} public void SpawnLoadedCarAtNearestAvailableSpace(bool uniqueCar) {}
}
namespace LocoMeshSplitter.MeshLoaders { public sealed class S282AMeshLoader : UnityEngine.Component {} }
namespace HarmonyLib {
    public static class Priority {public const int First=800;}
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyPriority : Attribute {public HarmonyPriority(int value){}}
    [AttributeUsage(AttributeTargets.Class)] public sealed class HarmonyPatch : Attribute { public HarmonyPatch(Type type,string method) {} }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyAfter : Attribute { public HarmonyAfter(params string[] owners) {} }
    public sealed class HarmonyMethod { public HarmonyMethod(Type type,string name) {} }
    public static class AccessTools { public static System.Reflection.MethodInfo Method(Type type,string name)=>type.GetMethod(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic); }
    public sealed class Harmony {
        public int SpawnTargets;
        public Harmony CreateClassProcessor(Type type)=>this; public void Patch() {}
        public void Patch(System.Reflection.MethodBase method,HarmonyMethod prefix=null,HarmonyMethod finalizer=null) { if(method==null)throw new Exception("Missing spawn target"); SpawnTargets++; }
    }
}
namespace RearrangedS282 {
    internal static class LocoOwnershipCompatibility {internal static void Register(HarmonyLib.Harmony h){}}
    internal static class UniqueCarRecall {internal static void Register(HarmonyLib.Harmony h){}}
    internal static class BodyLengthNativePlacement {internal static void Register(HarmonyLib.Harmony h){}}
    internal static class BodyLengthCab {internal static void Register(HarmonyLib.Harmony h){}}
    internal static class TenderPaint {internal static void Register(HarmonyLib.Harmony h){}}
    internal static class PowerBoost { internal static bool ResetForPool(TrainCar car)=>true; }
    internal static class BoilerWaterUse { internal static bool ResetForPool(TrainCar car)=>true; }
    internal static class BodyBoilerPhysics {internal const string SaveMember="bodyBoiler";internal static bool FailSave;internal static bool ResetForPool(TrainCar c)=>true;internal static void RestoreBeforeNative(TrainCar c,Newtonsoft.Json.Linq.JObject p){}
        // FailSave stands in for an identity refusal after the body recipe was already written.
        internal static Newtonsoft.Json.Linq.JToken Save(TrainCar c,Newtonsoft.Json.Linq.JToken p){if(!FailSave)return p;p[BodyLengthRecipe.SaveMember]=new Newtonsoft.Json.Linq.JObject();throw new InvalidOperationException("Boiler and saved arrangement identities disagree.");}}
    internal static class BodyMassPhysics {internal const string SaveMember="bodyMass";internal static bool ResetForPool(TrainCar c)=>true;internal static void RestoreSelection(TrainCar c,Newtonsoft.Json.Linq.JObject p){}internal static Newtonsoft.Json.Linq.JToken Save(TrainCar c,Newtonsoft.Json.Linq.JToken p)=>p;}
    internal static class BodyLengthRecipe {internal const string SaveMember="bodyLength";}
    // This suite checks legacy ownership. Physical load transactions are
    // exercised separately against the original game in the native fixture.
    internal static class BodyLengthLoad { internal static void Register(HarmonyLib.Harmony h){} internal static bool RestoreEarly(TrainCar c,Newtonsoft.Json.Linq.JObject p)=>true;
        // Cars whose saved body could not be restored in this world load.
        internal static readonly HashSet<TrainCar> Native=new();
        internal static bool IsNative(TrainCar c)=>Native.Contains(c);
        internal static void RestoreProfiles(TrainCar c,Newtonsoft.Json.Linq.JObject p){} }
    internal static class TankVehicle {
        internal static bool Is(TrainCar car) => car?.carLivery?.id == "RearrangedS282_TankEngine";
        internal static void Register(object harmony) {}
    }
    internal static class TankExchange {
        internal static void Register(object harmony) {}
        internal static void Started(TrainCar car) {}
    }
    internal static class TankLinks { internal static class Supplies { } }
    internal static class TankFees {
        internal static void SaveTender(TrainCar c, Newtonsoft.Json.Linq.JObject d) { }
        internal static void LoadTender(TrainCar c, Newtonsoft.Json.Linq.JObject d) { }
    }
    internal static class TankHandbrake {
        internal static void Register(HarmonyLib.Harmony h) { }
        internal static void Prepare(TrainCar c, Newtonsoft.Json.Linq.JObject d) { }
        internal static void Set(TrainCar c, bool on) { }
    }
    internal sealed class TankSupplies : UnityEngine.Component {
        internal const string Key="tankSupplies";
        internal static class AutoCouple {}
        internal Newtonsoft.Json.Linq.JObject Stored;
        internal static TankSupplies For(TrainCar c)=>c.GetComponent<TankSupplies>()??c.gameObject.AddComponent<TankSupplies>();
        internal void Load(Newtonsoft.Json.Linq.JObject data)=>Stored=data;
        internal void Save(Newtonsoft.Json.Linq.JObject data){if(Stored!=null)data[Key]=Stored.DeepClone();}
        internal void ResetCar()=>Stored=null;
    }
    internal static class BodyPhysicsProfile { internal static int? LayoutWithBodyChange; internal static bool NeedsBody(int id)=>id==LayoutWithBodyChange; }
    internal static class BodyLengthTender {
        internal const string LongLivery="RearrangedS282_ExtendedTender", ShortLivery="RearrangedS282_ShortenedTender";
        internal static string NotReady;
        internal static string SpawnReadiness(TrainCar car)=>NotReady;
    }
    internal sealed class BodyLengthRestoration : UnityEngine.Component {
        internal bool Committed=>false;
        internal int Arrangement=>10;
        internal static void CompletePresentation(TrainCar c,int id){}
        internal static bool ResetForPool(TrainCar c)=>true;
        internal static Newtonsoft.Json.Linq.JToken SaveApplied(TrainCar c,Newtonsoft.Json.Linq.JToken p)=>p;
    }
    internal sealed class Settings {
        internal enum TenderChoice { Powered, Short, Regular, Venti }
        internal bool spawnRandomWA,RemoveStockTruck;
        internal int Choice=34;
        internal TenderChoice SelectedTender=TenderChoice.Regular;
        internal int PickRandomArrangement(Random random)=>Choice;
        internal bool PoweredTenderEnabled(int id)=>false;
        internal bool RemoveTrailingTruck(int id)=>id==10&&RemoveStockTruck;
        internal TenderChoice TenderFor(int id)=>SelectedTender;
    }
    internal static class Main { internal static Settings settings=new(); internal static Logger Logger=new(); }
    internal static class MultiplayerSync {
        internal static bool Guest, InSession;
        internal static readonly List<TrainCar> Forgotten=new();
        internal static bool DeferAutomatic(TrainCar car)=>Guest;
        internal static void Forget(TrainCar car)=>Forgotten.Add(car);
    }
    internal sealed class Logger { internal void Log(string message) {} internal void Warning(string message) {} internal void Error(string message) {} internal void LogException(string message,Exception error) {} }
    internal sealed class WheelRearranger : UnityEngine.Component {
        internal WheelArrangementType currentWA=WheelArrangementType.s282; internal int Applied,Reset;
        internal bool LocomotiveTrailingTruckRemoved;
        internal bool AllowSwitch=true, AllowTenderSwap=true;
        internal readonly List<bool> BodyTransactions=new();
        internal bool TrySwitchStage2(int id) { Applied++; if(!AllowSwitch)return false; currentWA=(WheelArrangementType)id;LocomotiveTrailingTruckRemoved=Main.settings.RemoveTrailingTruck(id); return true; }
        internal bool ConventionalSetupBlocked=>false; internal string LastConventionalError=>null;
        internal bool TrySwitchBodyLength(int id, bool selectTender=false)
        {
            BodyTransactions.Add(selectTender);
            return (!selectTender || AllowTenderSwap) && TrySwitchStage2(id);
        }
        internal int NativeTenderSwaps;
        internal bool TrySwitchNativeTender() { NativeTenderSwaps++; return AllowTenderSwap; }
        internal bool ResetConventionalForPool() { Reset++; currentWA=WheelArrangementType.s282; return true; }
    }
}
