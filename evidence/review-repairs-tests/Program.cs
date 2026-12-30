using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using RearrangedS282;

namespace UnityEngine {
 public struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
 public static class Mathf { public static float Pow(float a,float b)=>(float)Math.Pow(a,b); }
 public class GameObject {
  internal InteractablePortFeedersController Controller=null;
  public T GetComponentInChildren<T>(bool inactive) where T:class=>Controller as T;
 }
}
namespace DV.CabControls { public class ControlImplBase {} namespace Spec {public class ControlSpec {internal InteractablePortFeeder Owner;}} }
namespace RearrangedS282 {
 internal class Logger {internal int errors; internal void Log(string s){}internal void Error(string s){errors++;}internal void Warning(string s){}internal void LogException(string s,Exception e){errors++;}}
 internal static class Main {internal static string ModPath,RunningVersion="fixture";internal static Logger Logger=new Logger();internal static Settings settings=new Settings();}
 internal class Settings {internal bool automaticCupOiling=false;}
 internal static class MultiplayerSync {internal static bool IsSimulationAuthority=true;}
 internal class Port {internal float Value;}
 internal class Point {internal Port oilLevelReadOut=new Port(),oilLevelNormalizedReadOut=new Port(),refillingFlowNormalizedReadOut=new Port(),pointDoorExtIn=new Port();}
 internal class ManualOilingPoints {internal float capacity=100;internal Point[] oilingPoints=Enumerable.Range(0,BigEndOilingPlan.TotalPoints).Select(_=>new Point()).ToArray();}
 internal class OilState {internal bool[] Active;internal Point[] Points;}
 internal class SimulationFlow {internal ManualOilingPoints Oil=new ManualOilingPoints();internal OilState State;internal bool TryGetPort(string id,out object port){port=new object();return true;}}
 internal class SimController {internal SimulationFlow simFlow=new SimulationFlow();}
 internal class TrainCar {internal SimController SimController=new SimController();internal string ID="fixture";}
 internal static partial class BigEndOiling {
  internal static SimulationFlow Current;
  internal static ManualOilingPoints Points(SimulationFlow flow){Current=flow;return flow?.Oil;}
  private static bool TryGetOwnedState(ManualOilingPoints points,out OilState state){state=Current?.State;return points!=null&&state!=null&&ReferenceEquals(points.oilingPoints,state.Points);}
 }
 internal class InteractablePortFeedersController {internal bool IsCurrentlySettingInitialValues=false;}
 internal class InteractablePortFeeder {
  internal string portId="extra",name="fixture";internal DV.CabControls.ControlImplBase Control;
  internal T GetComponent<T>()where T:class {if(typeof(T)==typeof(DV.CabControls.Spec.ControlSpec))return new DV.CabControls.Spec.ControlSpec{Owner=this} as T;return Control as T;}
  internal void Deinit(){}internal void Init(object port,object unused){if(WheelRearranger.Failure=="binding")throw new InvalidOperationException("injected binding");}internal void SetupControlChangedListeners(){}
 }
 internal class ControlsInstantiatorBase {
  internal static ControlsInstantiatorBase Instance=new ControlsInstantiatorBase();
  internal void Spawn(DV.CabControls.Spec.ControlSpec spec){if(WheelRearranger.Failure=="control")throw new InvalidOperationException("injected control");spec.Owner.Control=new DV.CabControls.ControlImplBase();}
 }
 internal partial class WheelRearranger {
  internal static string Failure;
  internal TrainCar loco=new TrainCar();internal int bigEndGeneration=1;internal string currentWA="fixture";internal bool BigEndCupsReady;
  internal int Clears,Stops;internal IEnumerator Scheduled;internal bool ThrowStart,ThrowStop;
  internal void StartCoroutine(IEnumerator run){if(ThrowStart)throw new InvalidOperationException("injected startup");Scheduled=run;}
  internal void StopCoroutine(IEnumerator run){Stops++;if(ThrowStop)throw new InvalidOperationException("injected stop");}
  private class Site {internal bool Left;}
  private (List<Site> sites,int[] allocation) PlanBigEnds(TrainCar car,out int dropped){dropped=0;return(new List<Site>{new Site{Left=true}},new[]{BigEndOilingPlan.NativePoints});}
  private (UnityEngine.GameObject cup,InteractablePortFeeder[] feeders) CreateBigEndCup(TrainCar car,UnityEngine.GameObject external,ManualOilingPoints points,Site site,int allocation){if(Failure=="creation")throw new InvalidOperationException("injected creation");return(new UnityEngine.GameObject(),new[]{new InteractablePortFeeder()});}
  private static void Append(InteractablePortFeedersController controller,InteractablePortFeeder item){}
  private void ClearBigEndCups(){Clears++;bigEndGeneration++;}
  internal IEnumerator CupRun(bool baseline=false)=>baseline?BaselineBuildBigEndCupsLater(loco,new UnityEngine.GameObject(),bigEndGeneration):BuildBigEndCupsLater(loco,new UnityEngine.GameObject(),bigEndGeneration);
 }
 internal static partial class Stage2RuntimeChecks {
  internal static bool Running;internal static string Status="fixture";internal static JObject LastReport{get;private set;}private static string reportWriteError;private static WheelRearranger activeRunner;private static IEnumerator activeRun;
  internal static void Start(WheelRearranger runner,IEnumerator run){Running=true;Status="fixture";reportWriteError=null;LastReport=null;StartRun(runner,run);}
  internal static void Save(JObject report)=>WriteReport(report);
 }
 internal static partial class BaselineStage {
  internal static bool Running;internal static string Status;
  private static IEnumerator RunBodyChanges(WheelRearranger r,TrainCar s,TrainCar c,JObject report){yield return null;report["manualBodyConversionVerified"]=true;}
  internal static IEnumerator Start(){Running=true;return RunBodySuite(new WheelRearranger(),new TrainCar(),new TrainCar());}
 }
 internal static class Program {
  static int checks,negativeControls;
  static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
  static void Drain(IEnumerator run){while(run.MoveNext()){if(run.Current is IEnumerator nested)Drain(nested);}}
  static Dummiesman.CharWordReader Reader(string value,int buffer=7)=>new Dummiesman.CharWordReader(new StreamReader(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(value))),buffer);
  static float OldFloat(string value){var r=new BaselineDummiesman.CharWordReader(new StreamReader(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(value))),7);return r.ReadFloat();}
  static void Parser(){
   foreach(var pair in new[]{("1.25",1.25f),("1e-05",.00001f),("1.0E+01",10f),("+1.0",1f),("-1e+2",-100f),(".5",.5f),("-.25",-.25f),("2.",2f),("1,25",1.25f)}){
    var r=Reader(pair.Item1+" next");Check(Math.Abs(r.ReadFloat()-pair.Item2)<=Math.Max(1e-7f,Math.Abs(pair.Item2)*1e-6f),"parser "+pair.Item1);Check(r.currentChar==' ',"parser consumes full token "+pair.Item1);
   }
   foreach(string token in new[]{"1e","--1","NaN","Infinity","1e999","1x","+"}){bool rejected=false;try{Reader(token).ReadFloat();}catch(InvalidDataException){rejected=true;}Check(rejected,"malformed/nonfinite "+token);}
   var vector=Reader("1e-5 +2.0 -3E+1\n").ReadVector();Check(Math.Abs(vector.x-.00001f)<1e-7&&vector.y==2&&vector.z==-30,"complete signed exponent vector");
   var saved=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");Check(Reader("1.25").ReadFloat()==1.25f,"invariant culture");}finally{CultureInfo.CurrentCulture=saved;}
   Check(OldFloat("1e-05")!=.00001f&&OldFloat("1.0E+01")!=10f&&OldFloat("+1.0")!=1f,"old parser negative controls reproduce");negativeControls+=3;
  }
  static bool innerDisposed,outerDisposed;
  static IEnumerator Child(bool fail){try{yield return "child";if(fail)throw new InvalidOperationException("injected child");}finally{innerDisposed=true;}}
  static IEnumerator Parent(bool fail){try{yield return Child(fail);yield return "parent";}finally{outerDisposed=true;}}
  sealed class ThrowOnDispose:IEnumerator,IDisposable {public object Current=>"throwing cleanup";public bool MoveNext()=>true;public void Reset(){}public void Dispose(){innerDisposed=true;throw new InvalidOperationException("injected cleanup");}}
  static IEnumerator CleanupParent(){try{yield return new ThrowOnDispose();}finally{outerDisposed=true;}}
  static IEnumerator Write(){yield return null;Stage2RuntimeChecks.Save(new JObject{["passed"]=true});}
  static void Diagnostics(string output){
   var runner=new WheelRearranger();innerDisposed=outerDisposed=false;Stage2RuntimeChecks.Start(runner,Parent(false));Drain(runner.Scheduled);Check(innerDisposed&&outerDisposed&&!Stage2RuntimeChecks.Running,"normal nested completion releases state");
   innerDisposed=outerDisposed=false;Stage2RuntimeChecks.Start(runner,Parent(true));Drain(runner.Scheduled);Check(innerDisposed&&outerDisposed&&!Stage2RuntimeChecks.Running,"child exception releases state and disposes parents");Check(Stage2RuntimeChecks.Status.Contains("stopped unexpectedly"),"child exception visible");
   innerDisposed=outerDisposed=false;Stage2RuntimeChecks.Start(runner,Parent(false));Check(runner.Scheduled.MoveNext(),"cancel entered nested child");Stage2RuntimeChecks.Cancel(new WheelRearranger());Check(Stage2RuntimeChecks.Running,"other runner cannot cancel");Stage2RuntimeChecks.Cancel(runner);Check(innerDisposed&&outerDisposed&&!Stage2RuntimeChecks.Running&&runner.Stops==1,"active cancel disposes child and parent");Stage2RuntimeChecks.Cancel(runner);Check(runner.Stops==1,"cancel idempotent");
   runner.ThrowStart=true;bool startupFailed=false;try{Stage2RuntimeChecks.Start(runner,Parent(false));}catch(InvalidOperationException){startupFailed=true;}Check(startupFailed&&!Stage2RuntimeChecks.Running,"startup error releases state");runner.ThrowStart=false;
   innerDisposed=outerDisposed=false;Stage2RuntimeChecks.Start(runner,CleanupParent());Check(runner.Scheduled.MoveNext(),"cancel enters cleanup-failure child");Stage2RuntimeChecks.Cancel(runner);Check(innerDisposed&&outerDisposed&&!Stage2RuntimeChecks.Running,"child disposal failure still disposes parent and clears running");
   innerDisposed=outerDisposed=false;Stage2RuntimeChecks.Start(runner,Parent(false));Check(runner.Scheduled.MoveNext(),"stop failure enters nested child");runner.ThrowStop=true;bool stopFailed=false;try{Stage2RuntimeChecks.Cancel(runner);}catch(InvalidOperationException){stopFailed=true;}runner.ThrowStop=false;Check(stopFailed&&innerDisposed&&outerDisposed&&!Stage2RuntimeChecks.Running,"StopCoroutine failure still disposes stack and clears running");
   string file=Path.Combine(output,"parent-is-file");File.WriteAllText(file,"fixture");global::RearrangedS282.Main.ModPath=file;
   Stage2RuntimeChecks.Start(runner,Write());Drain(runner.Scheduled);Check(!Stage2RuntimeChecks.Running&&Stage2RuntimeChecks.LastReport?["reportWriteError"]!=null,"write failure retains report and releases state");Check(Stage2RuntimeChecks.Status.Contains("retained in memory"),"write failure visible");
   bool oldWriteFailed=false;try{Drain(BaselineStage.Start());}catch(IOException){oldWriteFailed=true;}catch(UnauthorizedAccessException){oldWriteFailed=true;}Check(oldWriteFailed&&BaselineStage.Running,"old report write leaves runner busy");negativeControls++;
   global::RearrangedS282.Main.ModPath=output;Stage2RuntimeChecks.Start(runner,Write());Drain(runner.Scheduled);Check(File.Exists(Path.Combine(output,"stage2-runtime-checks.json"))&&!Stage2RuntimeChecks.Running,"later run succeeds after I/O failure");
  }
  static bool[] Mask()=>Enumerable.Range(0,BigEndOilingPlan.TotalPoints).Select(i=>i%2==0).ToArray();
  static WheelRearranger Rig(){var r=new WheelRearranger();var f=r.loco.SimController.simFlow;f.State=new OilState{Active=Mask(),Points=f.Oil.oilingPoints};foreach(var p in f.Oil.oilingPoints){p.oilLevelReadOut.Value=12;p.pointDoorExtIn.Value=1;}return r;}
  static void Oil(){
   Check(BigEndOilingPlan.TotalPoints==42&&Mask().Length==BigEndOilingPlan.TotalPoints,"current production oil plan defines all 42 points");
   foreach(string stage in new[]{"creation","control","binding"}){
    WheelRearranger.Failure=stage;var r=Rig();var f=r.loco.SimController.simFlow;bool[] native=f.State.Active.Take(BigEndOilingPlan.NativePoints).ToArray();Drain(r.CupRun());
    Check(!r.BigEndCupsReady&&r.Clears==1,"failed readiness/cleanup "+stage);Check(f.State.Active.Take(BigEndOilingPlan.NativePoints).SequenceEqual(native)&&f.State.Active.Skip(BigEndOilingPlan.NativePoints).All(a=>!a),"native mask preserved and extras inactive "+stage);
    Check(f.Oil.oilingPoints.Skip(BigEndOilingPlan.NativePoints).All(p=>p.oilLevelReadOut.Value==100&&p.pointDoorExtIn.Value==0),"inaccessible extras full/closed "+stage);
    Check(f.Oil.oilingPoints.Take(BigEndOilingPlan.NativePoints).Where((p,i)=>native[i]).All(p=>p.oilLevelReadOut.Value==12),"active native oil levels preserved "+stage);
    var old=Rig();Drain(old.CupRun(true));Check(old.loco.SimController.simFlow.State.Active.Skip(BigEndOilingPlan.NativePoints).Any(a=>a),"old failure leaves inaccessible extras active "+stage);negativeControls++;
   }
   WheelRearranger.Failure=null;var ok=Rig();Drain(ok.CupRun());Check(ok.BigEndCupsReady&&ok.Clears==0,"healthy cups ready without deactivation");
   foreach(int cancelAt in new[]{1,4,6}){
    var r=Rig();var run=r.CupRun();for(int i=0;i<cancelAt&&run.MoveNext();i++){}r.bigEndGeneration++;var newer=Mask();newer[7]=true;r.loco.SimController.simFlow.State.Active=newer;Drain(run);Check(ReferenceEquals(r.loco.SimController.simFlow.State.Active,newer)&&newer[7]&&r.Clears==0,"stale generation cannot mutate newer plan at yield "+cancelAt);
   }
  }
  public static int Main(string[] args){try{Parser();Diagnostics(args[0]);Oil();var report=new JObject{["passed"]=true,["checks"]=checks,["negativeControls"]=negativeControls,["oilPointCount"]=BigEndOilingPlan.TotalPoints,["limitations"]="Managed production-source methods and actual current BigEndOilingPlan with controlled coroutine, controller and oil-point boundaries. Supersedes the initial historical 24-point stub run. No Unity scheduler, native controls, gameplay or full diagnostic restoration acceptance."};File.WriteAllText(Path.Combine(args[0],"validation.json"),report.ToString());Console.WriteLine(report);return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
 }
}
