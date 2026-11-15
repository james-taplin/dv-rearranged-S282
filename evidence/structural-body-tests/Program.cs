using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
namespace UnityEngine {class WaitForFixedUpdate{} class WaitForEndOfFrame{} static class Time {internal static float realtimeSinceStartup;}}
namespace RearrangedS282
{
 class Coupler {internal bool IsCoupled()=>false;internal object rigidCJ=null;internal Hose hoseAndCock=null;}
 class Hose {internal bool IsHoseConnected=false;}
 class TrainCar {internal int state,tenderTicks;internal double roll,rollOnSettled;internal string ID="fixture";internal Coupler frontCoupler=new Coupler();internal T GetComponent<T>()where T:class=>null;}
 class BodyLengthRestoration {internal Layout Layout=null;internal bool Committed=false;}
 class Layout {internal float Delta;}
 static class BodyLengthPhysical {internal static void Preflight(TrainCar car){}}
 static class BodyPhysicsProfile {internal static float Delta(int id)=>0;internal static float PilotOffset(int id)=>0;}
 static class S282Target {internal static bool IsNormal(TrainCar car)=>true;}
 static class MultiplayerSync {internal static bool InSession=false;}
 class BodyLengthLayout {internal float DeltaM=0;internal static BodyLengthLayout ForManual(int id)=>new BodyLengthLayout();}
 class BodyMassPhysics {internal bool Enabled;internal static BodyMassPhysics For(TrainCar c)=>new BodyMassPhysics();internal void Enable(){Enabled=true;}internal void SetEnabled(bool v){Enabled=v;}}
 class BodyBoilerPhysics {
  internal static bool failApply,failRollback;
  internal sealed class Change {internal void Apply(){if(failApply)throw new Exception("");}internal void Rollback(){if(failRollback)throw new InvalidOperationException("rollback failure");}}
  internal static Change Prepare(TrainCar c,int id)=>new Change();
 }
 class Logger {internal Exception last;internal void LogException(string context,Exception ex){last=ex;}}
 static class Main {internal static string ModPath;internal static Logger Logger=new Logger();}
 static class WheelArrangement {internal const int SupportedCount=51;internal static string[] WheelArrangementNames=Enumerable.Range(0,51).Select(i=>i.ToString()).ToArray();}
 class BodyLengthTender:IDisposable {
  internal static bool fail;
  internal static string ReadinessError(TrainCar car)=>car.tenderTicks>0?"Tender still moving":null;
  internal static BodyLengthTender Begin(TrainCar car,float delta){if(fail)throw new Exception("Rear occupied");var error=ReadinessError(car);if(error!=null)throw new InvalidOperationException(error);return new BodyLengthTender();}
  internal void Commit(){}internal void Rollback(){}
  public void Dispose(){}
 }
 internal partial class WheelRearranger {
  internal bool requestBodyLength,conventionalFault;internal TrainCar car=new TrainCar();
  internal T GetComponent<T>()where T:class=>typeof(T)==typeof(TrainCar)?car as T:null;
  internal bool stageRefusal;
  internal bool CanAutomaticallyReapply=>true;internal bool ConventionalSetupBlocked=>conventionalFault;internal int tenderTicksOnSwitch;
  internal bool TrySwitchStage2(int id){if(stageRefusal){LastConventionalError="";return false;}currentWA=id;return true;}
  internal int currentWA=11;internal bool PoweredTenderSelected=true,BigEndCupsReady=true;
  internal string LastConventionalError="fixture refusal";internal int calls,failAt=-1;internal bool invalid,mutateControl,failRestore;
  internal double rollStep;
  internal TrainCar control;internal readonly List<int> visited=new List<int>();
  internal bool TrySwitchStructuralBody(int id,bool tender){calls++;visited.Add(id);if(calls==failAt||failRestore&&tender||BodyLengthTender.ReadinessError(car)!=null)return false;currentWA=id;PoweredTenderSelected=tender;car.roll+=rollStep;car.tenderTicks=tenderTicksOnSwitch;if(mutateControl)control.state++;return true;}
  internal JObject CaptureBodyPhysics()=>new JObject{["valid"]=!invalid,["id"]=currentWA,["oilcups"]=new JObject()};
  internal JObject QuarteringReport()=>new JObject();internal JObject RearDriverFollowerReport()=>new JObject();
  internal JObject PreliminaryPhysicsReport()=>new JObject();internal JObject SteamConnectionReport()=>new JObject();
 }
 internal static partial class Stage2RuntimeChecks {
  internal static string Status;internal static bool unloaded;
  static void WriteReport(JObject report){File.WriteAllText(Path.Combine(Main.ModPath,"stage2-runtime-checks.json"),report.ToString());}
  internal static IEnumerator Run(WheelRearranger r,TrainCar s,TrainCar c,JObject report)=>RunBodyChanges(r,s,c,report);
  static bool AbortForReadiness(JObject report,TrainCar s,TrainCar c){if(unloaded){report["error"]="Unloaded";return true;}return false;}
  static string StructuralReadinessError(TrainCar s,TrainCar c)=>unloaded?"Unloaded":null;
  static JObject Capture(TrainCar car)=>new JObject{["state"]=car.state};
  internal static JArray Roll(double degrees)=>new JArray(0,0,Math.Sin(degrees*Math.PI/360),Math.Cos(degrees*Math.PI/360));
  static JObject CaptureRotation(TrainCar car)=>new JObject{["rootRotation"]=Roll(car.roll)};
  static void RecordRotation(TrainCar car,JObject baseline,JObject row){var after=CaptureRotation(car);row["rotationAfter"]=after;ValidateRotation(baseline,(JObject)row["rotationBefore"],after,row);}
  static void ValidateBodyPhysics(int id,JObject row){if((bool?)row["valid"]!=true||(int?)row["id"]!=id)throw new Exception("Body mismatch");}
  static void ValidateOilCupPresentation(JObject row){}static void ValidateSelectedMechanics(int id,JObject row){}
  static JObject CapturePresentation(TrainCar c,WheelRearranger r,int id)=>new JObject();
  static void ValidatePresentation(int id,bool tender,JObject row){}static void ValidateSteamConnections(JObject row){}
 }
 static class Program {
  static int checks;static void Check(bool v,string s){if(!v)throw new Exception(s);checks++;}
  static TrainCar activeCar;
  static WheelRearranger activeRunner;static bool injectHandoffMotion;static int handoffs;
  static void Run(IEnumerator run){while(run.MoveNext()){if(run.Current is IEnumerator child){Run(child);handoffs++;if(injectHandoffMotion&&activeRunner.calls==24&&Stage2RuntimeChecks.Status.StartsWith("Body conversion 25/")){activeCar.tenderTicks=2;injectHandoffMotion=false;}}else if(run.Current is UnityEngine.WaitForFixedUpdate){UnityEngine.Time.realtimeSinceStartup+=.1f;if(activeCar.tenderTicks>0&&--activeCar.tenderTicks==0)activeCar.roll+=activeCar.rollOnSettled;}}}
  static JObject Exercise(Action<WheelRearranger> setup,out WheelRearranger runner){
   BodyLengthTender.fail=false;Stage2RuntimeChecks.unloaded=false;
   var subject=new TrainCar();var control=new TrainCar();activeCar=subject;handoffs=0;UnityEngine.Time.realtimeSinceStartup=0;runner=new WheelRearranger{control=control,car=subject};activeRunner=runner;setup(runner);
   var report=new JObject();Run(Stage2RuntimeChecks.Run(runner,subject,control,report));return report;
  }
  static void Main(string[] args){
   RearrangedS282.Main.ModPath=args[0];
   var good=Exercise(r=>{},out var runner);var cases=Stage2RuntimeChecks.BodyTransitionCases();
   Check((bool?)good["manualBodyConversionVerified"]==true,"Complete real coroutine route passes");
   Check(runner.visited.Take(cases.Length).SequenceEqual(cases),"Every ordered transition executed");
   Check(cases.Skip(38).Take(51).SequenceEqual(Enumerable.Range(0,51)),"Ascending catalogue includes the failed 11 -> 12 -> 13 chain");
   Check(cases.Skip(90).Take(51).SequenceEqual(Enumerable.Range(0,51).Reverse()),"Full descending catalogue exercised");
   Check(cases.Contains(36)&&cases.Contains(39)&&cases.Contains(46)&&cases.Contains(6)&&cases.Contains(20)&&cases.Contains(4),"Extremes, pilot and intermediate profiles exercised");
   Check(cases.Zip(cases.Skip(1),(a,b)=>a==11&&b==11).Any(x=>x),"Berkshire reapply is exercised");
   Check(new[]{6,7,8,18,19,20,27}.All(id=>cases.Zip(cases.Skip(1),(a,b)=>a==id&&b==id).Any(x=>x)),"Every pilot-offset profile has an immediate reselect");
   Check(cases.Zip(cases.Skip(1),(a,b)=>a==20&&b==10).Any(x=>x),"Stock restoration directly after 0-10-4 is exercised");
   Check((bool?)good["bodySuite"]["ran"]==true&&good["bodySuite"]["skipReason"].Type==JTokenType.Null,"Body phase execution is explicit");
   Check((bool?)good["bodyFinalMechanicalRestored"]==true&&(bool?)good["bodyFinalAttitudeRestored"]==true,"Mechanical and attitude restoration independently pass");
   Check(runner.currentWA==11&&runner.PoweredTenderSelected,"Starting arrangement and tender mode restored");
   injectHandoffMotion=true;
   var resumed=Exercise(r=>{},out runner);
   Check((bool?)resumed["manualBodyConversionVerified"]==true,"Readiness completion cannot reschedule the parent before the stock-to-Pacific conversion");
   Check(handoffs==0,"Body preflight, conversion, postflight and restoration use readiness in the same coroutine step");
   injectHandoffMotion=false;
   var settling=Exercise(r=>r.tenderTicksOnSwitch=5,out runner);
   Check((bool?)settling["manualBodyConversionVerified"]==true,"Transient tender motion after a successful conversion settles before postflight and the next conversion");
   Check(runner.visited.Take(cases.Length).SequenceEqual(cases),"Tender settling never skips body cases");
   var moving=Exercise(r=>r.tenderTicksOnSwitch=1000,out runner);
   Check((bool?)moving["manualBodyConversionVerified"]==false&&((JArray)moving["bodyChanges"]).Count==1,"Persistent tender movement still fails and stops the sweep");
   Check(((string)moving["bodyChanges"][0]["error"]).Contains("Tender still moving"),"Persistent tender refusal remains visible");
   Check(UnityEngine.Time.realtimeSinceStartup<8f,"Persistent tender wait and restoration wait are bounded");
   var lateTilt=Exercise(r=>{r.tenderTicksOnSwitch=5;r.car.rollOnSettled=2;},out runner);
   Check((bool?)lateTilt["manualBodyConversionVerified"]==false&&(bool?)lateTilt["bodyChanges"][0]["settledRotation"]["rotationPassed"]==false,"A tilt arising during settling remains a failure");
   Check((bool?)lateTilt["stoppedForRotation"]==true&&((JArray)lateTilt["bodyChanges"]).Count==1,"Settling cannot hide a late roll failure or allow another conversion");
   var refused=Exercise(r=>r.failAt=3,out runner);
   Check((bool?)refused["manualBodyConversionVerified"]==false&&((JArray)refused["bodyChanges"]).Count==3,"Refused repeated conversion stops and cannot pass");
   Check((bool?)refused["bodyFinalArrangementRestored"]==true&&runner.currentWA==11,"Refusal still attempts restoration");
   var invalid=Exercise(r=>r.invalid=true,out runner);
   Check((bool?)invalid["manualBodyConversionVerified"]==false&&invalid["bodyRestoreError"]!=null,"Invalid body and failed restoration cannot pass");
   var changed=Exercise(r=>r.mutateControl=true,out runner);
   Check((bool?)changed["manualBodyConversionVerified"]==false&&((string)changed["bodyChanges"][0]["error"]).Contains("control"),"Control contamination fails");
   var restore=Exercise(r=>r.failRestore=true,out runner);
   Check((bool?)restore["manualBodyConversionVerified"]==false&&restore["bodyRestoreError"]!=null,"Final restoration refusal fails whole run");
   var occupied=Exercise(r=>BodyLengthTender.fail=true,out runner);
   Check(runner.calls==0&&(bool?)occupied["manualBodyConversionVerified"]==false,"Rear occupancy refuses before mutation");
   var unloaded=Exercise(r=>Stage2RuntimeChecks.unloaded=true,out runner);
   Check(runner.calls==0&&(bool?)unloaded["manualBodyConversionVerified"]==false,"Unloaded prerequisite refuses before mutation");
   var tilted=Exercise(r=>r.rollStep=-2,out runner);
   Check((bool?)tilted["manualBodyConversionVerified"]==false&&(bool?)tilted["bodyChanges"][0]["rotationPassed"]==false,"Rigid held two-degree tilt fails regardless of zero speed");
   Check((bool?)tilted["bodyChanges"][0]["mechanicalPassed"]==true&&tilted["bodyChanges"][0]["mechanics"]!=null&&tilted["bodyChanges"][0]["presentation"]!=null,"Roll failure still collects and validates body, oilcups, mechanics and presentation");
   Check(((string)tilted["bodyChanges"][0]["rotationError"]).Contains("InvalidOperationException"),"Full rotation exception retained separately");
   Check((bool?)tilted["stoppedForRotation"]==true&&((JArray)tilted["bodyChanges"]).Count==1&&runner.calls==2,"First roll failure stops the sweep with one restoration attempt");
   Check((bool?)tilted["bodyFinalMechanicalRestored"]==true&&(bool?)tilted["bodyFinalAttitudeRestored"]==false&&(bool?)tilted["bodyFinalArrangementRestored"]==false,"Successful mechanical restoration does not conceal failed attitude restoration");
   var gate=new JObject{["finalStockRestored"]=true};
   Check(Stage2RuntimeChecks.CanRunBodySuite(gate)&&(bool?)gate["bodySuite"]["ran"]==true,"Verified stock restoration allows the body suite");
   foreach(string reason in new[]{"aborted","stoppedForRotation","restoreError","finalStockRestored"}){
    gate=new JObject{["finalStockRestored"]=true};
    if(reason=="restoreError")gate[reason]="fixture restoration error";else gate[reason]=reason!="finalStockRestored";
    Check(!Stage2RuntimeChecks.CanRunBodySuite(gate)&&(bool?)gate["bodySuite"]["ran"]==false&&!string.IsNullOrWhiteSpace((string)gate["bodySuite"]["skipReason"]),"Explicit body skip reason for "+reason);
   }
   var damaged=Exercise(r=>{r.rollStep=-2;r.invalid=true;},out runner);
   Check((bool?)damaged["bodyChanges"][0]["rotationPassed"]==false&&(bool?)damaged["bodyChanges"][0]["mechanicalPassed"]==false&&damaged["bodyChanges"][0]["error"]!=null&&damaged["bodyChanges"][0]["rotationError"]!=null,"Concurrent rotation and mechanical failures are both retained");
   var drift=Exercise(r=>r.rollStep=-.2,out runner);
   Check((bool?)drift["manualBodyConversionVerified"]==false&&((JArray)drift["bodyChanges"]).Count<23,"Cumulative subthreshold roll is detected against initial pose");
   Check(Math.Abs(Stage2RuntimeChecks.RelativeRoll(Stage2RuntimeChecks.Roll(25),Stage2RuntimeChecks.Roll(27))-2)<1e-6,"Cant baseline and relative roll computed correctly");
   Check(Math.Abs(Stage2RuntimeChecks.RelativeRoll(new JArray(0,0,0,1),new JArray(0,.5,0,Math.Sqrt(.75))))<1e-6,"Heading change does not masquerade as roll");
   Check(Math.Abs(Stage2RuntimeChecks.RelativeRoll(Stage2RuntimeChecks.Roll(10),new JArray(Stage2RuntimeChecks.Roll(10).Select(t=>-(double)t))))<1e-6,"Quaternion sign change is same orientation");
   bool invalidPose=false;try{Stage2RuntimeChecks.RelativeRoll(new JArray(0,0,0,0),Stage2RuntimeChecks.Roll(0));}catch(InvalidOperationException){invalidPose=true;}Check(invalidPose,"Invalid pose cannot pass rotation checks");
   BodyLengthTender.fail=false;
   runner=new WheelRearranger{stageRefusal=true};
   Check(!runner.TrySwitchBodyLength(14)&&!string.IsNullOrWhiteSpace(runner.LastConventionalError),"Blank refusal never reaches radio as empty text");
   BodyBoilerPhysics.failApply=true;BodyBoilerPhysics.failRollback=false;runner=new WheelRearranger();
   Check(!runner.TrySwitchBodyLength(14)&&runner.LastConventionalError.Contains("Exception"),"Empty exception retains type and usable diagnostic");
   Check(MainLogger().GetType()==typeof(Exception),"Original empty exception object reaches logger");
   BodyBoilerPhysics.failRollback=true;runner=new WheelRearranger();
   Check(!runner.TrySwitchBodyLength(14)&&runner.conventionalFault,"Rollback failure blocks further conversion");
   var aggregate=MainLogger() as AggregateException;
   Check(aggregate!=null&&aggregate.InnerExceptions.Count==2&&aggregate.InnerExceptions[0].Message==""&&aggregate.InnerExceptions[1].Message=="rollback failure","Initiating exception and rollback failure both retained");
   Check(!runner.requestBodyLength,"Failure always releases request scope");
   var result=new JObject{["passed"]=true,["checks"]=checks,["transitions"]=cases.Length,["scope"]="Source-extracted production repeated-body coroutine; controlled conversion/readiness/validator boundaries. Checks ordering, restoration, preflight and failure propagation, not native geometry or gameplay."};
   File.WriteAllText(Path.Combine(args[0],"validation.json"),result.ToString());Console.WriteLine(result);
  }
  static Exception MainLogger()=>RearrangedS282.Main.Logger.last;
 }
}
