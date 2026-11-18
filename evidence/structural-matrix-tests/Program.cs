using System;using System.Linq;using System.IO;using Newtonsoft.Json.Linq;using RearrangedS282;
internal static class Program {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static bool Accept(int id,bool tender,JObject row){try{Stage2RuntimeChecks.ValidatePresentation(id,tender,row);return true;}catch(InvalidOperationException){return false;}}
 static bool AcceptOil(JObject row){try{Stage2RuntimeChecks.ValidateOilCupPresentation(row);return true;}catch(InvalidOperationException){return false;}}
 static JObject GoodOil()=>new JObject{["ready"]=true,["countsMatch"]=true,["uncoveredBigEnds"]=0,["coverageComplete"]=true,["lidControlsBound"]=true,["maximumProviderGapM"]=0f,["maximumGuideGapM"]=0f,["maximumCouplingSeatGapM"]=0f,["nativeLubricatorAnimationBound"]=true};
 static JObject GoodLinkage(int id,int i)=>new JObject{
  ["drive"]="drive"+i,["mainRod"]=new JObject{["enabled"]=true,["mesh"]=true,["detailLod"]=true},
  ["unusedEccentric"]=new JObject{["boneActive"]=true,["mesh"]=true,["detailHidden"]=true,["coarseHidden"]=true,["connectingRodHidden"]=true},
  ["driverPins"]=new JArray((id==38||id==40?new[]{2}:new[]{1,2}).Select(w=>new JObject{["wheel"]=w,["enabled"]=true,["mesh"]=true,["detailLod"]=true}))};
 static JObject Good(int id,bool tender){bool a=WheelArrangement.IsArticulatedId(id),t=WheelArrangement.LocomotiveWheels(id).Length==5;return new JObject{
  ["arrangementId"]=id,["frontFramePieces"]=a?2:0,["middleFramePieces"]=t?2:0,["rearFramePieces"]=a&&id!=47?2:0,
  ["activeLocomotiveEngines"]=t?3:a?2:1,["tenderSelected"]=tender,["hasSupportedTender"]=true,
  ["effectiveSettings"]=new JObject{["show4CoupledValveGear"]=false},
  ["animationOwnership"]=new JObject{["locomotive"]=new JArray(Enumerable.Range(0,id==33?0:2*(t?3:a?2:1)).Select(i=>new JObject{["passed"]=true,["phaseOwned"]=a})),["tender"]=new JArray(Enumerable.Range(0,tender?2:0).Select(i=>new JObject{["passed"]=true}))},
  ["independentDrive"]=a?new JObject{["active"]=true,["ready"]=true}:null,
  ["franklinLinkages"]=new JArray(Enumerable.Range(0,id==31||id==32?4:id==38||id==40||id==47?6:0).Select(i=>GoodLinkage(id,i))),
  ["franklinClearanceMeshes"]=id==32?2:0,
  ["malletDriverPitch"]=new JArray(Enumerable.Range(0,a?2*WheelArrangement.LocomotiveWheels(id).Skip(1).Take(WheelArrangement.LocomotiveWheels(id).Length-2).Count(n=>n==6):0).Select(i=>new JObject{["passed"]=true})),
  ["tender"]=tender?new JObject{["attached"]=true,["sourceReady"]=true,["sourceStaticCount"]=16,["undercarriagePresentationReady"]=true,["underframeSteamConnection"]=new JObject{["trailingSupportRegistered"]=true},["unexpectedFranklinAssemblies"]=0,["exhaustOutlet"]=true,["visualEffects"]=true,["audioEffects"]=true}:null};}
 static void Main(string[] args){
  Fleet303.Run(Check);
  TrailingTruckUnderFirebox(args[0]);
  BigBerkshireTruckGap(args[0]);
  ReadingTruckAtCabFront(args[0]);
  {
   var dir=new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(args[0])));
   while(dir!=null&&!File.Exists(Path.Combine(dir.FullName,"RearrangedS282","WheelRearranger.cs")))dir=dir.Parent;
   string all=string.Join("\n",Directory.GetFiles(Path.Combine(dir.FullName,"RearrangedS282"),"WheelRearranger*.cs").OrderBy(f=>f).Select(File.ReadAllText));
   Check(all.Contains("ReservoirClearDriverScale = 1.11f")&&all.Contains("ScotchDriverScale = 1.335f"),"Fleet model scale constants match production");
   var fleet=FleetRules.Run(all);
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"fleet-rules.json"),fleet.ToString());
   foreach(JObject row in fleet)foreach(var fault in (JArray)row["faults"])Console.WriteLine("FLEET "+row["id"]+" "+row["name"]+": "+fault);
   if(Environment.GetEnvironmentVariable("FLEET_RULES_ENFORCE")=="1")
    foreach(JObject row in fleet)Check(((JArray)row["faults"]).Count==0,"Fleet rule: "+row["name"]+" - "+string.Join("; ",(JArray)row["faults"]));
  }
  {
   // James: the 0-8-0 body was too long; the cab should start just behind the
   // last driver. Measured native (build/body-length-real-0.3.0/measurement):
   // rear driver axle z3.2000, tyre radius .7121, cab collision front z.9558.
   // Body delta moves the cab forward by -Delta; the drivers stay put.
   // High-speed 2-8-0 (James, same day): cab about 30 cm behind the rear
   // driver. Show8BigDrivers then ApplyLargeDriverClearance leave the drive
   // group at scale 1.11 with the front driver retained (z-0.7958 offset),
   // so the native z3.1960 rear wheel lands at z2.7518, radius .7905.
   const float cabFront=.9558f,bigScale=1.11f,bigOffset=-1.5f+(1.198f-bigScale)*8.0019f;
   // 2-10-0 Decapod (James, same day): cab 30 cm behind the rear driver; its
   // fifth driver is the cloned fourth wheel at drive-group z1.65 (scale 1).
   // 2-12-0 (James, same day): same 30 cm gap. Show12SmallDrivers scales the
   // drive group .84 at z+1.1; its sixth driver is at group z.1.
   // 2-4-0 (James, same day): the cab clipped the rear driver; restore a 20 cm
   // gap. Show4Drivers scales the group 1.42 at z-3.935; driver 3 (native
   // z4.7495, unpitched main driver) then moves .36 m forward with the main-
   // rod spacing (RequestedDriverRearwardM -.36, shortened rods); body -1 m.
   // 2-6-6-0 Mallet (James, same day): cab overlapping the rearmost driver by
   // only 10 cm (negative target). MeasureBigMallet solves the scale so the
   // last tyre's rear edge lands exactly on rearEdge = rear bogie z3.2 +
   // TriplexOwnTrailingLimit -3.7 - MalletTrailingRadius .355 = -0.855
   // (logged in game: last driver -0.22, 1.26 m drivers). Centre/radius are
   // expressed as that edge plus an arbitrary radius.
   foreach(var (id,centre,radius,target) in new[]{(6,3.2f,.7121f,.28f),(12,bigOffset+bigScale*3.1960f,bigScale*.7121f,.3f),
    (21,1.65f,.7121f,.3f),(28,1.1f+.84f*.1f,.84f*.7121f,.3f),(35,-3.935f+1.42f*4.7495f+.36f,1.42f*.7121f,.2f),
    (45,3.2f-3.7f-.355f+.63f,.63f,-.1f),
    // 4-4-0 (James, same day): rear driver clipped the cab. Same Show4Drivers
    // layout as the 2-4-0 (no pitch), now also .36 m forward on shorter rods.
    (0,-3.935f+1.42f*4.7495f+.36f,1.42f*.7121f,.2f)})
   {
    float gap=centre-radius-(cabFront-BodyPhysicsProfile.Delta(id));
    string name=WheelArrangement.WheelArrangementNames[id];
    if(target>=0f)Check(gap>=0f,name+" cab front stays behind the rear driver tyre: gap "+gap);
    Check(Math.Abs(gap-target)<=.03f,name+" cab front sits "+target+" m after the last driver: gap "+gap+" m");
   }
  }
  foreach(int id in Enumerable.Range(0,51))foreach(string label in new[]{"front","middle","rear"}){
   int geometryId=id==50?37:id;
   Check(Stage2RuntimeChecks.FramePiecePrefix(id,label)=="[Rearranged "+label+" frame "+geometryId+"] ","Frame tags match the actual shared geometry cache");
  }
  Check("[Rearranged front frame 37] frame_LOD0".StartsWith(Stage2RuntimeChecks.FramePiecePrefix(50,"front"),StringComparison.Ordinal),"Little Boy discovers its reused Mallet frame");
  Check(!"[Rearranged front frame 50] frame_LOD0".StartsWith(Stage2RuntimeChecks.FramePiecePrefix(50,"front"),StringComparison.Ordinal),"Unrelated frame cache cannot hide the shared-geometry contract");
  var matrix=Stage2RuntimeChecks.StructuralCases();Check(matrix.Length==96,"96 matrix cases");Check(matrix.Count(c=>!c.Tender)==51,"All51 ordinary-tender cases");Check(matrix.Count(c=>c.Tender)==45,"All45 supported powered cases");Check(matrix.Distinct().Count()==96,"No duplicate modes");
  foreach(int id in Enumerable.Range(0,51)){Check(matrix.Count(c=>c.Id==id&&!c.Tender)==1,"Every arrangement tested ordinary");Check(matrix.Count(c=>c.Id==id&&c.Tender)==(PoweredTenderPolicy.Supports(id)?1:0),"Powered exclusions match runtime policy");}
  foreach(var c in matrix){
   Check(Accept(c.Id,c.Tender,Good(c.Id,c.Tender)),"Valid matrix presentation accepted");
   var animationBad=Good(c.Id,c.Tender);animationBad.Remove("animationOwnership");Check(!Accept(c.Id,c.Tender,animationBad),"Missing ownership cannot pass");
   animationBad=Good(c.Id,c.Tender);animationBad.Remove("effectiveSettings");Check(!Accept(c.Id,c.Tender,animationBad),"Missing effective settings cannot pass");
   foreach(string role in new[]{"locomotive","tender"}){
    animationBad=Good(c.Id,c.Tender);var drives=(JArray)animationBad["animationOwnership"][role];
    if(drives.Count>0){drives[0]["passed"]=false;Check(!Accept(c.Id,c.Tender,animationBad),"Invalid active speed/phase writer fails");}
    animationBad=Good(c.Id,c.Tender);((JArray)animationBad["animationOwnership"][role]).Add(new JObject{["passed"]=true});Check(!Accept(c.Id,c.Tender,animationBad),"Duplicate/unexpected animation drive fails");
   }
   if(WheelArrangement.IsArticulatedId(c.Id)){
    foreach(string field in new[]{"active","ready"}){animationBad=Good(c.Id,c.Tender);animationBad["independentDrive"][field]=false;Check(!Accept(c.Id,c.Tender,animationBad),"Native fallback cannot pass independent validation");}
    animationBad=Good(c.Id,c.Tender);animationBad["animationOwnership"]["locomotive"][0]["phaseOwned"]=false;Check(!Accept(c.Id,c.Tender,animationBad),"Unowned engine cannot hide behind other active groups");
   }
   Check(AcceptOil(GoodOil()),"Complete oilcup coverage accepted for every matrix case");
   var franklinBad=Good(c.Id,c.Tender);((JObject)franklinBad).Remove("franklinLinkages");Check(!Accept(c.Id,c.Tender,franklinBad),"Missing Franklin report cannot pass");
   franklinBad=Good(c.Id,c.Tender);((JArray)franklinBad["franklinLinkages"]).Add(new JObject());Check(!Accept(c.Id,c.Tender,franklinBad),"Unexpected or duplicate Franklin engine fails");
   franklinBad=Good(c.Id,c.Tender);franklinBad["franklinClearanceMeshes"]=(int)franklinBad["franklinClearanceMeshes"]+1;Check(!Accept(c.Id,c.Tender,franklinBad),"Missing or unexpected cylinder clearance correction fails");
   if(((JArray)Good(c.Id,c.Tender)["franklinLinkages"]).Count>0){
    foreach(string field in new[]{"enabled","mesh","detailLod"}){
     franklinBad=Good(c.Id,c.Tender);franklinBad["franklinLinkages"][0]["mainRod"][field]=false;Check(!Accept(c.Id,c.Tender,franklinBad),"Hidden/missing main rod fails: "+field);
    }
    foreach(string field in new[]{"boneActive","mesh","detailHidden","coarseHidden","connectingRodHidden"}){
     franklinBad=Good(c.Id,c.Tender);franklinBad["franklinLinkages"][0]["unusedEccentric"][field]=false;Check(!Accept(c.Id,c.Tender,franklinBad),"Missing bone or visible unused Walschaerts part fails: "+field);
     franklinBad=Good(c.Id,c.Tender);((JObject)franklinBad["franklinLinkages"][0]["unusedEccentric"]).Remove(field);Check(!Accept(c.Id,c.Tender,franklinBad),"Missing unused-eccentric status fails: "+field);
    }
    foreach(var link in Enumerable.Range(0,((JArray)Good(c.Id,c.Tender)["franklinLinkages"]).Count)){
     int pins=((JArray)Good(c.Id,c.Tender)["franklinLinkages"][link]["driverPins"]).Count;
     for(int pin=0;pin<pins;pin++)foreach(string field in new[]{"enabled","mesh","detailLod"}){
      franklinBad=Good(c.Id,c.Tender);franklinBad["franklinLinkages"][link]["driverPins"][pin][field]=false;Check(!Accept(c.Id,c.Tender,franklinBad),"Every actual driver pin retains visibility/mesh/LOD: "+link+" "+pin+" "+field);
     }
    }
    franklinBad=Good(c.Id,c.Tender);((JObject)franklinBad["franklinLinkages"][0]).Remove("driverPins");Check(!Accept(c.Id,c.Tender,franklinBad),"Missing actual driver-pin inventory fails");
    franklinBad=Good(c.Id,c.Tender);((JArray)franklinBad["franklinLinkages"][0]["driverPins"]).RemoveAt(0);Check(!Accept(c.Id,c.Tender,franklinBad),"Missing actual driver pin fails");
    franklinBad=Good(c.Id,c.Tender);((JArray)franklinBad["franklinLinkages"][0]["driverPins"]).Add(new JObject{["wheel"]=2,["enabled"]=true,["mesh"]=true,["detailLod"]=true});Check(!Accept(c.Id,c.Tender,franklinBad),"Extra actual driver pin fails");
    franklinBad=Good(c.Id,c.Tender);franklinBad["franklinLinkages"][0]["driverPins"][0]["wheel"]=0;Check(!Accept(c.Id,c.Tender,franklinBad),"Unidentified actual driver pin fails");
    if(c.Id==31||c.Id==32||c.Id==47){franklinBad=Good(c.Id,c.Tender);franklinBad["franklinLinkages"][0]["driverPins"][0]["wheel"]=2;Check(!Accept(c.Id,c.Tender,franklinBad),"Duplicate wheel2 pin cannot conceal missing wheel1 pin");}
   }
   var pitchBad=Good(c.Id,c.Tender);var pitchRows=(JArray)pitchBad["malletDriverPitch"];
   if(pitchRows.Count>0)pitchRows[0]["passed"]=false;else pitchRows.Add(new JObject{["passed"]=true});
   Check(!Accept(c.Id,c.Tender,pitchBad),"Missing/misaligned or unexpected Mallet pitch hold fails");
   foreach(string field in new[]{"arrangementId","frontFramePieces","middleFramePieces","rearFramePieces"}){var row=Good(c.Id,c.Tender);row[field]=(int)row[field]+1;Check(!Accept(c.Id,c.Tender,row),"Reject fallback/missing/wrong frame: "+field);}
   var bad=Good(c.Id,c.Tender);bad["tenderSelected"]=!c.Tender;Check(!Accept(c.Id,c.Tender,bad),"Wrong tender mode fails");
   if(c.Id!=33){bad=Good(c.Id,c.Tender);bad["activeLocomotiveEngines"]=(int)bad["activeLocomotiveEngines"]+1;Check(!Accept(c.Id,c.Tender,bad),"Wrong active engine count fails");}
   if(c.Tender){foreach(string field in new[]{"attached","sourceReady","undercarriagePresentationReady","exhaustOutlet","visualEffects","audioEffects"}){bad=Good(c.Id,true);bad["tender"][field]=false;Check(!Accept(c.Id,true,bad),"Missing tender binding fails: "+field);}
    bad=Good(c.Id,true);bad["hasSupportedTender"]=false;Check(!Accept(c.Id,true,bad),"Missing physical tender fails");bad=Good(c.Id,true);((JObject)bad["tender"]).Remove("sourceStaticCount");Check(!Accept(c.Id,true,bad),"Missing source count cannot silently pass");
    bad=Good(c.Id,true);bad["tender"]["unexpectedFranklinAssemblies"]=4;Check(!Accept(c.Id,true,bad),"Extra inherited Franklin cylinder assemblies fail");
    bad=Good(c.Id,true);bad["tender"]["underframeSteamConnection"]["trailingSupportRegistered"]=false;Check(!Accept(c.Id,true,bad),"Unregistered rear trailing-axle support fails");
   }
  }
  Check(Accept(47,false,Good(47,false)),"Compact triplex correctly permits no rear bar slice");
  {
   // Body conversion lengthens the 2-4-4-4-0 by BodyPhysicsProfile.Delta(47),
   // stretching its bar frame past the rear hinge.
   float stretch=BodyPhysicsProfile.Delta(47);Check(stretch>0f,"Compact triplex body recipe lengthens the frame");
   var stretched=Good(47,false);stretched["bodyFrameStretchM"]=stretch;stretched["rearFramePieces"]=2;
   Check(Accept(47,false,stretched),"Stretched compact triplex requires its rear bar slice");
   stretched["rearFramePieces"]=0;Check(!Accept(47,false,stretched),"Stretched compact triplex cannot lose its rear bar slice");
   var stock=Good(47,false);stock["bodyFrameStretchM"]=0f;stock["rearFramePieces"]=2;
   Check(!Accept(47,false,stock),"Stock-length compact triplex cannot gain a rear bar slice");
   var other=Good(46,false);other["bodyFrameStretchM"]=BodyPhysicsProfile.Delta(46);
   Check(Accept(46,false,other),"Stretch does not change other articulated frame counts");
   other["rearFramePieces"]=0;Check(!Accept(46,false,other),"Other articulated layouts still need rear slices");
  }
  foreach(string field in new[]{"ready","countsMatch","lidControlsBound","nativeLubricatorAnimationBound","coverageComplete"}){
   var cups=GoodOil();cups[field]=false;Check(!AcceptOil(cups),"Failed oilcup binding or coverage is rejected: "+field);
   cups=GoodOil();cups.Remove(field);Check(!AcceptOil(cups),"Missing oilcup binding or coverage cannot pass: "+field);
  }
  foreach(int dropped in new[]{1,4}){var cups=GoodOil();cups["uncoveredBigEnds"]=dropped;Check(!AcceptOil(cups),"Allocated cups matching counts cannot conceal uncovered bearings");}
  var missingCoverage=GoodOil();missingCoverage.Remove("uncoveredBigEnds");Check(!AcceptOil(missingCoverage),"Legacy report without oiling coverage cannot pass");
  foreach(var gap in new[]{("maximumProviderGapM",.002f),("maximumGuideGapM",.035f),("maximumCouplingSeatGapM",.002f)}){
   var cups=GoodOil();cups[gap.Item1]=gap.Item2;Check(AcceptOil(cups),"Oilcup tolerance boundary accepted");
   cups[gap.Item1]=gap.Item2+.0001f;Check(!AcceptOil(cups),"Oilcup beyond tolerance rejected");
  }
  var report=new JObject{["passed"]=true,["checks"]=checks,["matrixCases"]=matrix.Length,["poweredTenderCases"]=matrix.Count(c=>c.Tender),["ordinaryTenderCases"]=matrix.Count(c=>!c.Tender),["scope"]="Actual production matrix and pass/fail validators with current catalogue and powered policy. No game coroutine, effects or full-world execution."};
  File.WriteAllText(args[0],report.ToString());Console.WriteLine(report.ToString());
 }
 // James saw the stock-length 4-6-4 with its four-wheel trailing truck under
 // the cab. Body conversion moves the cab/firebox back by Delta while the truck
 // stays put, so the truck's rear axle relative to the firebox is z+Delta. The
 // native 2-8-2 trailing axle (z -2.53) sits under the firebox; allow the rear
 // axle of the shared x-10-4 truck at most 0.2 m behind that seat.
 static string RearrangerSource(string reportPath){
  var dir=new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(reportPath)));
  while(dir!=null&&!File.Exists(Path.Combine(dir.FullName,"RearrangedS282","WheelRearranger.cs")))dir=dir.Parent;
  Check(dir!=null,"Repository source located for trailing-truck geometry");
  return File.ReadAllText(Path.Combine(dir.FullName,"RearrangedS282","WheelRearranger.cs"));
 }
 static float AxleZ(string body,string axle){
  var m=System.Text.RegularExpressions.Regex.Match(body,axle+@"(?:\.transform)?\.localPosition = new Vector3\([^,]+,[^,]+,\s*(?<z>-?[0-9.]+)f\)");
  Check(m.Success,axle+" position found");
  return float.Parse(m.Groups["z"].Value,System.Globalization.CultureInfo.InvariantCulture);
 }
 // James asked for the high-speed 2-8-4's trailing truck 45 cm behind the
 // drivers (tyre to tyre). Measured native: rear bogie z3.2000, pony axle
 // radius .3536 (cloned front axle). Rear big driver after Show8BigDrivers +
 // 1.11 clearance scale: centre z2.7518, radius .7905 -> tyre rear z1.9613.
 // James: on the 4-4-4 Reading only the rear trailing axle should sit just
 // under the front of the cab (the whole truck was under the cab). The truck
 // cannot move forward (rear driver tyre z1.798 is 0.21 m from it), so the cab
 // moves back by the truck wheelbase: the rear axle takes the place the front
 // axle had (0.31 m behind the cab front) and the front wheel clears the cab.
 static void ReadingTruckAtCabFront(string reportPath){
  var body=System.Text.RegularExpressions.Regex.Match(RearrangerSource(reportPath),@"void ShowFourTrailingWheelsFor4Coupled\(\)\s*\{(?<b>[^}]*)\}");
  Check(body.Success,"4-4-4 trailing-truck method found");
  string b=body.Groups["b"].Value;
  float front=3.2f+AxleZ(b,"secondRearAxle"),rear=3.2f+AxleZ(b,"thirdRearAxle"),radius=1.25f*.3536f;
  float cab=.9558f-BodyPhysicsProfile.Delta(2);
  Check(Math.Abs(cab-rear-.306f)<=.03f,"4-4-4 rear trailing axle sits just under the cab front: "+(cab-rear)+" m behind it");
  Check(front-radius>cab,"4-4-4 front trailing wheel is clear ahead of the cab: rear edge "+(front-radius)+" vs cab "+cab);
  // 4-6-2 Pacific (James, same day): its single trailing axle just under the
  // front of the cab, the same 0.31 m as the Reading. Both truck options.
  string source=RearrangerSource(reportPath);
  foreach(var (method,axle) in new[]{("ShowTwoTrailingWheelsFor6Coupled","secondRearAxle"),("ShowTwoTrailingWheelsFor6CoupledVanilla","firstRearAxle")})
  {
   var m=System.Text.RegularExpressions.Regex.Match(source,"void "+method+@"\(\)\s*\{(?<b>[^}]*)\}");
   Check(m.Success,"Pacific trailing method found: "+method);
   float z=3.2f+AxleZ(m.Groups["b"].Value,axle),pacificCab=.9558f-BodyPhysicsProfile.Delta(4);
   Check(Math.Abs(pacificCab-z-.306f)<=.03f,"4-6-2 trailing axle sits just under the cab front ("+method+"): "+(pacificCab-z)+" m behind it");
  }
 }
 static void BigBerkshireTruckGap(string reportPath){
  var body=System.Text.RegularExpressions.Regex.Match(RearrangerSource(reportPath),@"void ShowFourTrailingWheelsForBig8Coupled\(\)\s*\{(?<b>[^}]*)\}");
  Check(body.Success,"High-speed 2-8-4 trailing-truck method found");
  string b=body.Groups["b"].Value;
  float front=AxleZ(b,"secondRearAxle"),rear=AxleZ(b,"thirdRearAxle"),frame=AxleZ(b,"secondRearAxleSupport");
  const float bigScale=1.11f,offset=-1.5f+(1.198f-bigScale)*8.0019f,tyreRear=offset+bigScale*3.1960f-bigScale*.7121f;
  float gap=tyreRear-(3.2f+front+.3536f);
  Check(Math.Abs(gap-.45f)<=.02f,"High-speed 2-8-4 trailing truck sits 45 cm behind the drivers: gap "+gap+" m");
  Check(Math.Abs(rear-front-(-1.18f))<.001f,"Trailing truck wheelbase unchanged (1.18 m)");
  Check(Math.Abs(frame-front-2.02f)<.001f,"Trailing truck frame moves with its axles");
 }
 static void TrailingTruckUnderFirebox(string reportPath){
  string source=RearrangerSource(reportPath);
  const string method="ShowFourTrailingWheelsFor10Coupled";
  var body=System.Text.RegularExpressions.Regex.Match(source,"void "+method+@"\(\)\s*\{(?<b>[^}]*)\}");
  Check(body.Success,"x-10-4 trailing-truck method found");
  var rear=System.Text.RegularExpressions.Regex.Match(body.Groups["b"].Value,@"thirdRearAxle\.transform\.localPosition = new Vector3\([^,]+,[^,]+,\s*(?<z>-?[0-9.]+)f\)");
  Check(rear.Success,"x-10-4 rear trailing axle position found");
  float rearZ=float.Parse(rear.Groups["z"].Value,System.Globalization.CultureInfo.InvariantCulture);
  var ids=new System.Collections.Generic.HashSet<int>();
  foreach(System.Text.RegularExpressions.Match call in System.Text.RegularExpressions.Regex.Matches(source,@"((?:\s*case WheelArrangementType\.\w+:)+)\s*"+method+@"\(\);"))
   foreach(System.Text.RegularExpressions.Match label in System.Text.RegularExpressions.Regex.Matches(call.Groups[1].Value,@"WheelArrangementType\.(\w+)"))
    ids.Add((int)Enum.Parse(typeof(WheelArrangementType),label.Groups[1].Value));
  Check(ids.Contains((int)WheelArrangementType.s464)&&ids.Contains((int)WheelArrangementType.s484),"Hudson and Northern share the x-10-4 trailing truck");
  const float nativeTrailingSeat=-2.53f,allowance=.2f;
  foreach(int id in ids)
   Check(rearZ+BodyPhysicsProfile.Delta(id)>=nativeTrailingSeat-allowance-.0001f,
    "Four-wheel trailing truck sits under the firebox, not the cab: "+WheelArrangement.WheelArrangementNames[id]+" rear axle "+(rearZ+BodyPhysicsProfile.Delta(id))+" m relative to native");
 }
}
