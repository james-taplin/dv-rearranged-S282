using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DV.PointSet;
using UnityEngine;

namespace UnityEngine {
 public struct Vector3 {
  public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
  public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
  public float Magnitude=>(float)Math.Sqrt(x*x+y*y+z*z);
  public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
 }
 public struct Bounds {public Vector3 center,size;public Bounds(Vector3 c,Vector3 s){center=c;size=s;}}
 public static class Debug {public static void LogError(object message){throw new InvalidOperationException("Unexpected source rejection: "+message);}}
}
namespace DV.PointSet {public class EquiPointSet {public struct Point {public Vector3 position,forward;}}}
namespace DV.MultipleUnit {
 public static class MultipleUnitModule {
  public static void DisconnectCablesIfMultipleUnitSupported(TrainCar car){car.CableDisconnects++;}
  public static void ConnectCablesOfConnectedCouplersIfMultipleUnitSupported(Coupler a,Coupler b){a.train.CableConnects++;b.train.CableConnects++;}
 }
}
public static class WaitFor {public static readonly object FixedUpdate=new object();}
public static class WorldMover {public static Vector3 currentMove=new Vector3(0,0,0);}
public class RailTrack {}
public class TrainCarInteriorPhysics {public int Syncs;public void SyncPosition(){Syncs++;}}
public class BodyProfile {public float Delta,Pilot;}
public class TrainCar {
 public string name,ID,GUID;public bool derailed=false;public int Moves,Uncouples,CableDisconnects,CableConnects;
 public Vector3 Position,Forward;public Bounds Bounds;public float FrontAnchor,RearAnchor;public BodyProfile Profile;
 public Coupler rearCoupler,frontCoupler;public TrainCarInteriorPhysics Interior=new TrainCarInteriorPhysics();
 public TrainCar(string id){ID=GUID=name=id;rearCoupler=new Coupler{train=this};frontCoupler=new Coupler{train=this};}
 public void UncoupleSelf(bool playAudio){Uncouples++;rearCoupler.coupledTo=null;frontCoupler.coupledTo=null;}
 public void MoveToTrack(RailTrack track,Vector3 worldPos,Vector3 forward){Moves++;Position=worldPos;Forward=forward;}
 public T GetComponent<T>()where T:class=>Interior as T;
 public Vector3 FrontPoint=>Position+Forward*FrontAnchor;public Vector3 RearPoint=>Position+Forward*RearAnchor;
}
public class Coupler {
 public TrainCar train,Candidate;public Coupler coupledTo;
 public bool IsCoupled()=>coupledTo!=null;
 public void TryCouple(bool playAudio){if(Candidate!=null&&(train.RearPoint-Candidate.FrontPoint).Magnitude<=.01f){coupledTo=Candidate.frontCoupler;coupledTo.coupledTo=this;}}
}
internal static class Program {
 static int checks;
 static void Check(bool pass,string message){if(!pass)throw new Exception(message);checks++;}
 // Synthetic contract baseline, not measured S282/tender geometry. Stock rig
 // anchors are front12/rear-2. The tender is deliberately calibrated so the
 // unchanged LO formula aligns stock; resizing response is then isolated.
 // Bounds are inset .2m from each anchor, giving stock .4m body clearance.
 static TrainCar Loco(float delta,float pilot){float front=12+pilot,rear=-2-delta;return new TrainCar("loco-guid"){
  FrontAnchor=front,RearAnchor=rear,Bounds=new Bounds(new Vector3(0,2,(front+rear)/2),new Vector3(3,4,front-rear-.4f)),Profile=new BodyProfile{Delta=delta,Pilot=pilot}};}
 static TrainCar Tender()=>new TrainCar("tender-guid"){FrontAnchor=4.4f,RearAnchor=-4.4f,Bounds=new Bounds(new Vector3(0,2,0),new Vector3(3,4,8.4f)),Profile=new BodyProfile()};
 public static int Main(string[] args){try{
  var rows=new List<object>();int failures=0,total=0;
  foreach(var geometry in new[]{(Name:"short",Delta:-2f,Pilot:0f),(Name:"stock",Delta:0f,Pilot:0f),(Name:"long",Delta:2f,Pilot:0f),(Name:"pilot",Delta:0f,Pilot:-.47f)})
  foreach(bool pair in new[]{false,true})foreach(bool reverse in new[]{false,true}){
   var loco=Loco(geometry.Delta,geometry.Pilot);var tender=pair?Tender():null;var locoProfile=loco.Profile;var tenderProfile=tender?.Profile;
   loco.rearCoupler.Candidate=tender;var bounds=loco.Bounds;var front=loco.FrontAnchor;var rear=loco.RearAnchor;
   var point=new EquiPointSet.Point{position=new Vector3(25,0,100),forward=new Vector3(0,0,1)};
   var run=LocoOwnership.Shared.CarTeleporter.TeleportLocomotive(loco,tender,point,new RailTrack(),reverse);int waits=0;
   while(run.MoveNext()){if(!ReferenceEquals(run.Current,WaitFor.FixedUpdate))throw new Exception("Unexpected source wait");waits++;}
   Check(loco.ID=="loco-guid"&&loco.GUID=="loco-guid"&&ReferenceEquals(loco.Profile,locoProfile)&&loco.Bounds.Equals(bounds)&&loco.FrontAnchor==front&&loco.RearAnchor==rear&&
    loco.Moves==1&&loco.Uncouples==1&&loco.CableDisconnects==1&&loco.Interior.Syncs==1&&waits==1&&
    (tender==null||tender.ID=="tender-guid"&&tender.GUID=="tender-guid"&&ReferenceEquals(tender.Profile,tenderProfile)&&tender.Moves==1&&tender.Uncouples==1&&tender.CableDisconnects==1&&tender.Interior.Syncs==1),
    "same objects, identities, profiles and native movement boundaries preserved "+geometry.Name+" pair="+pair+" reverse="+reverse);
   float? gap=null,clearance=null;bool placement=true;
   if(tender!=null){
    gap=Vector3.Dot(loco.RearPoint-tender.FrontPoint,loco.Forward);
    float locoRear=Vector3.Dot(loco.Position,loco.Forward)+loco.Bounds.center.z-loco.Bounds.size.z/2;
    float tenderFront=Vector3.Dot(tender.Position,loco.Forward)+tender.Bounds.center.z+tender.Bounds.size.z/2;
    clearance=locoRear-tenderFront;
    placement=Math.Abs(gap.Value)<=.01f&&clearance.Value>=-.01f;
    if(!placement)failures++;
    if(geometry.Name=="stock")Check(placement&&loco.rearCoupler.IsCoupled()&&loco.CableConnects==1,"stock-calibrated synthetic pair baseline "+reverse);
   }
   rows.Add(new{geometry=geometry.Name,deltaM=geometry.Delta,pilotM=geometry.Pilot,pair,reverse,compatibilityPassed=placement,
    signedCouplerGapM=gap,signedBodyBoxClearanceM=clearance,coupled=loco.rearCoupler.IsCoupled(),locoRootTargetZ=loco.Position.z,tenderRootTargetZ=tender?.Position.z,
    locoRearTargetZ=loco.RearPoint.z,tenderFrontTargetZ=tender?.FrontPoint.z});total++;
  }
  Check(total==16,"all four synthetic profiles, both directions, solo and pair completed");
  var report=new{harnessCompleted=true,compatibilityPassed=failures==0,checks,casesTested=total,failedPairPlacementCases=failures,cases=rows,
   geometryBasis="Synthetic14m anchor-span loco(front12,rear-2), rearward body deltas -2/0/+2m, pilot-.47m; synthetic tender(front4.4,rear-4.4,Bounds center0), stock-calibrated to unchanged LO formula; collision boxes inset.2m from anchors. These are controlled examples, not measured S282/tender coordinates.",
   interpretation="Positive signed coupler gap separates endpoints; negative overlaps them along train forward. Positive body-box clearance separates boxes; negative overlaps synthetic boxes. Coupling stub succeeds only within.01m; no native coupler capture or rail physics simulated.",
   limitations="Source-extracted installed LO TeleportLocomotive placement contract, controlled native move/coupler/interior-sync/cable boundaries. Identity/profile preservation and target geometry only. No actual rail/physics/collision/coupling gameplay acceptance."};
  File.WriteAllText(Path.Combine(args[0],"validation.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("LO teleport contract completed: "+checks+" assertions; incompatible synthetic pair targets: "+failures);return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
