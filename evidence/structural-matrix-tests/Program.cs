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
  ["arrangementId"]=id,["frontFramePieces"]=a?2:0,["middleFramePieces"]=t?2:0,["rearFramePieces"]=!a?0:id==47||id==46?1:2,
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
  BigBerkshireTruckGap(args[0]);
  // Saved physical bodies load by recipe key: every arrangement that shipped
  // with a body recipe (3.0.7.4/3.0.7.5) must keep one.
  foreach(int id in Enumerable.Range(0,WheelArrangement.SupportedCount).Where(i=>i!=10&&i!=15&&i!=31&&i!=33&&i!=38&&i!=40))
   Check(BodyPhysicsProfile.NeedsBody(id),"Shipped body recipe retained for saves: "+WheelArrangement.WheelArrangementNames[id]);
  {
   var dir=new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(args[0])));
   while(dir!=null&&!File.Exists(Path.Combine(dir.FullName,"RearrangedS282","WheelRearranger.cs")))dir=dir.Parent;
   string sourceDirectory=Path.Combine(dir.FullName,"RearrangedS282");
   string all=string.Join("\n",Directory.GetFiles(sourceDirectory,"WheelRearranger*.cs")
    .Append(Path.Combine(sourceDirectory,"EasyRiderBogiePlacement.cs")).OrderBy(f=>f).Select(File.ReadAllText));
   Check(all.Contains("ReservoirClearDriverScale = 1.11f")&&all.Contains("ScotchDriverScale = 1.335f"),"Fleet model scale constants match production");
   // 3 Dec 2026 (3.1.2): FleetRules models every UsesNativeCylinders layout at the native face. From 23 Nov a
   // DriverLayout guard in ApplyNativeCylinders silently excluded the 4-6-0, which the model could not see.
   Check(all.Contains("if (!UsesNativeCylinders(id)) return;")&&!all.Contains("UsesNativeCylinders(id) || DriverLayout.Supports(id)"),
    "Native cylinders apply to every UsesNativeCylinders layout, including the DriverLayout 4-6-0");
   // James, 21 Nov 2026: Hudson main rod drives the last (rearmost) coupled axle; the model cannot see rod pins.
   Check(all.Contains("MainRodOnLastAxle(int id) => id == (int)WheelArrangementType.s464")&&all.Contains("fourthLeftDriveWheel.localPosition.z - thirdLeftDriveWheel.localPosition.z")&&all.Contains("transform, pivot, MeshFinder.Instance.ReadableRetargetMesh);"),"Hudson main rod wheel end moves to the last driven axle");
   // The Mogul/Prairie rod spacing literals must equal their old values plus the constants that move the cab.
   Check(all.Contains("case WheelArrangementType.s260: return "+(-.22f+BodyPhysicsProfile.MogulDriversBackM).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture).Replace("-0.","-.")+"f;")&&all.Contains("case WheelArrangementType.s262: return "+(.20f+BodyPhysicsProfile.PrairieDriversBackM).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture).TrimStart('0')+"f;"),"Mogul/Prairie driver rearward matches the body delta shift");
   FleetRules.StirlingSource=File.ReadAllText(Path.Combine(sourceDirectory,"StirlingLayout.cs"));
   var fleet=FleetRules.Run(all);
   // James, 23 Nov 2026: 2-12-0/2-12-2 cylinders 10 cm forward (tyre-to-casing .075 -> .175), drivers and lead axle fixed.
   foreach(int tw in new[]{28,29}){var twRow=fleet.Cast<JObject>().Single(r=>(int)r["id"]==tw);
    Check(Math.Abs((float)twRow["tyreToCylinder"]-.175f)<.001f&&Math.Abs((float)((JArray)twRow["leadZ"])[0]-10.55f)<.0005f,WheelArrangement.WheelArrangementNames[tw]+" cylinders are 10 cm forward with the lead axle unchanged");}
   Check(Math.Abs((float)((JArray)fleet.Cast<JObject>().Single(r=>(int)r["id"]==37)["leadZ"])[0]-10.60f)<.0005f,"2-6-6-2 lead axle is 5 cm forward of the stock pony position (z10.60)");
   Check(Math.Abs((float)((JArray)fleet.Cast<JObject>().Single(r=>(int)r["id"]==43)["leadZ"])[0]-10.62f)<.0005f,"Erie lead axle is 7 cm forward of the stock pony position (z10.62)");
   int truckless = (int)WheelArrangementType.s0660;
   var added=fleet.OfType<JObject>().Single(row=>(int)row["id"]==truckless);
   var angus=fleet.OfType<JObject>().Single(row=>(int)row["id"]==(int)WheelArrangementType.s08880);
   Check(WheelArrangement.WheelArrangementNames[truckless]=="0-6-6-0" &&
    WheelArrangement.NextRuntimeId(truckless-1,1)==truckless &&
    WheelArrangement.LocomotiveWheels(truckless).SequenceEqual(new[]{0,6,6,0}),"Truckless Mallet radio identity and wheel groups");
   Check(Math.Abs((float)added["driverCabGap"]-(float)angus["driverCabGap"])<.003f,"Truckless Mallet retains the Angus cab gap");
   int inspection=(int)WheelArrangementType.s686;
   var easyRider=fleet.OfType<JObject>().Single(row=>(int)row["id"]==inspection);
   Check(WheelArrangement.LocomotiveWheels(inspection).SequenceEqual(new[]{6,8,6}) &&
    ((JArray)easyRider["axles"]).Count==10 && ((JArray)easyRider["bogiePivots"]).Count==2,
    "Easy Rider has ten axle positions and two carrying bogie pivots");
   Check(((JArray)easyRider["bogiePivots"]).Values<float>().SequenceEqual(new[]{7.73f,-.88f}) &&
    ((JArray)easyRider["axles"]).Values<float>().Take(3).SequenceEqual(new[]{10.603f,8.42f,7.04f}),
    "Easy Rider's front bogie moves aft 50 mm and its front single sits at Z10.603 (as far ahead of the cylinders as the near pony wheel is behind them)");
   int stirling=(int)WheelArrangementType.s422;
   var stirlingRow=fleet.OfType<JObject>().Single(row=>(int)row["id"]==stirling);
   Check(WheelArrangement.LocomotiveWheels(stirling).SequenceEqual(new[]{4,2,2}) && WheelArrangement.IsSingleDriver(stirling) &&
    !PoweredTenderPolicy.Supports(stirling) && ((JArray)stirlingRow["axles"]).Values<float>().SequenceEqual(new[]{10.2f,8.55f,5.526f,2.9f}),
    "4-2-2 Stirling Single: front axle under the authored front axle box (z10.20, 3 Dec 2026); second lead axle 1.1 m back at z8.55; driver and trailing axle unchanged");
   Check(BodyPhysicsProfile.Delta(stirling)==BodyPhysicsProfile.Delta((int)WheelArrangementType.s222),"4-2-2 uses the Super Single body recipe length");
   var tenWheeler=fleet.OfType<JObject>().Single(row=>(int)row["id"]==3);
   Check(Math.Abs((float)tenWheeler["guideRear"]-7.005f)<.002f && Math.Abs((float)tenWheeler["guideLength"]-1.938f)<.003f,
    $"Ten-Wheeler guide shortens at the cylinder end and holds its rear plate: rear {tenWheeler["guideRear"]}, length {tenWheeler["guideLength"]}");
   Check(Math.Abs((float)tenWheeler["frontDriverZ"]-6.017f)<.001f,"Ten-Wheeler front driver holds its longitudinal datum");
   var hudson=fleet.OfType<JObject>().Single(row=>(int)row["id"]==5);
   Check(Math.Abs((float)hudson["frontDriverZ"]-6.017f)<.001f,"Hudson front driver holds its longitudinal datum");
   Check(((JArray)hudson["leadZ"]).Values<float>().SequenceEqual(new[]{8.3f,10.723f}),"Hudson front lead axle mirrors the retained rear axle about the casing");
   Check(Math.Abs((float)hudson["cabOverLastTrailingAxle"]+.004f)<.001f,"Hudson cab maintains its offset from the rear trailing axle");
   var fourteen=fleet.OfType<JObject>().Single(row=>(int)row["id"]==39);
   // James, 23 Nov 2026: the 4-14-4 cylinders' middle is placed midway between its two lead axles (computed from the layout at run time).
   Check(all.Contains("layout.Offset = stockOffset + (layout.Lead1 + layout.Lead2) * .5f - cylinderMiddle")&&Math.Abs((float)fourteen["cylMiddleVsAxleMiddle"])<.003f,"4-14-4 cylinders sit midway between the lead axles");
   Check(Math.Abs(BodyPhysicsProfile.Delta(39)-3.77f)<.001f,"4-14-4 body delta stays at 3.77 m");
   Check(((JArray)fourteen["leadZ"]).Values<float>().SequenceEqual(new[]{8.747f,10.795f}),"4-14-4 front lead axle is 7 cm back, rear lead axle retained");
   Check(Math.Abs((float)fourteen["cabVsTrailingMid"])<.001f,"4-14-4 trailing truck stays centred under its cab");
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"fleet-rules.json"),fleet.ToString());
   foreach(JObject row in fleet)foreach(var fault in (JArray)row["faults"])Console.WriteLine("FLEET "+row["id"]+" "+row["name"]+": "+fault);
   // Enforced: James's fleet rules (18 Nov 2026) hold for every modelled arrangement.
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
   // High-speed 2-8-0 (James, 20 Nov 2026): 1.2765 drivers (15% bigger), group set back 1.75 m (HighSpeedSetbackM).
   const float hsScale=1.2765f,hsBack=0f;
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
   foreach(var (id,centre,radius,target) in new[]{(6,3.2f+BodyPhysicsProfile.ZeroLeadingAdvanceM-BodyPhysicsProfile.ZeroDriverSetback(6),.7121f,.28f),(12,-1.5f+(1.198f-hsScale)*8.0019f-hsBack+hsScale*3.1960f,hsScale*.7121f,.3f),
    (21,1.65f,.7121f,.3f),(28,1.1f+.84f*.1f,.84f*.7121f,.3f),(35,-3.935f+1.42f*4.7495f+.36f,1.42f*.7121f,.2f),
    (45,3.2f-3.7f-.355f+.63f,.63f,.19f),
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
  foreach(int id in Enumerable.Range(0,WheelArrangement.SupportedCount))foreach(string label in new[]{"front","middle","rear"}){
   int geometryId=id==50?37:id;
   Check(Stage2RuntimeChecks.FramePiecePrefix(id,label)=="[Rearranged "+label+" frame "+geometryId+"] ","Frame tags match the actual shared geometry cache");
  }
  Check("[Rearranged front frame 37] frame_LOD0".StartsWith(Stage2RuntimeChecks.FramePiecePrefix(50,"front"),StringComparison.Ordinal),"Little Boy discovers its reused Mallet frame");
  Check(!"[Rearranged front frame 50] frame_LOD0".StartsWith(Stage2RuntimeChecks.FramePiecePrefix(50,"front"),StringComparison.Ordinal),"Unrelated frame cache cannot hide the shared-geometry contract");
  var matrix=Stage2RuntimeChecks.StructuralCases();Check(matrix.Length==112,"112 matrix cases");Check(matrix.Count(c=>!c.Tender)==61,"All61 ordinary-tender cases");Check(matrix.Count(c=>c.Tender)==51,"All51 supported powered cases (3.1.1 adds the 4-0-4, 3.3.4 the 2-6-4; the 4-2-2, like the 2-2-2, has none; nor have the two tank engines)");Check(matrix.Distinct().Count()==112,"No duplicate modes");
  // The tank engines park their tenders, which every in-game suite needs attached, so only those layouts are left out.
  foreach(bool articulated in new[]{false,true}){Stage2RuntimeChecks.ArticulatedOnly=articulated;foreach(int id in Enumerable.Range(0,WheelArrangement.SupportedCount))
   Check(Stage2RuntimeChecks.InRun(id)==(!WheelArrangement.IsTank(id)&&(!articulated||id==10||WheelArrangement.IsArticulatedId(id))),"In-game runs cover every layout except the tank engines: "+id);}
  foreach(int id in Enumerable.Range(0,WheelArrangement.SupportedCount)){Check(matrix.Count(c=>c.Id==id&&!c.Tender)==1,"Every arrangement tested ordinary");Check(matrix.Count(c=>c.Id==id&&c.Tender)==(PoweredTenderPolicy.Supports(id)?1:0),"Powered exclusions match runtime policy");}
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
   // 3.0.8.3 structural run (21 Nov 2026): the stock-body 2-10-10-2 (46) hinge is
   // 561 mm behind the bar end since 1d218ef, so it has no rear slice either.
   foreach(bool powered in new[]{false,true}){
    var tenStock=Good(46,powered);tenStock["bodyFrameStretchM"]=0f;
    Check(Accept(46,powered,tenStock)&&(int)tenStock["rearFramePieces"]==1,"Stock-length 2-10-10-2 accepts only the girder's left-rail fork as its rear piece");
    tenStock["rearFramePieces"]=2;Check(!Accept(46,powered,tenStock),"Stock-length 2-10-10-2 cannot gain a rear bar slice");
    var tenLong=Good(46,powered);tenLong["bodyFrameStretchM"]=BodyPhysicsProfile.Delta(46);tenLong["rearFramePieces"]=2;
    Check(Accept(46,powered,tenLong),"Lengthened 2-10-10-2 requires its rear bar slice");
    tenLong["rearFramePieces"]=0;Check(!Accept(46,powered,tenLong),"Lengthened 2-10-10-2 cannot lose its rear bar slice");
   }
   var other=Good(45,false);other["bodyFrameStretchM"]=BodyPhysicsProfile.Delta(45);
   Check(Accept(45,false,other),"Stretch does not change other articulated frame counts");
   other["rearFramePieces"]=0;Check(!Accept(45,false,other),"Other articulated layouts still need rear slices");
   var otherStock=Good(45,false);otherStock["bodyFrameStretchM"]=0f;otherStock["rearFramePieces"]=0;
   Check(!Accept(45,false,otherStock),"Other stock-length articulated layouts still need rear slices");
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
 // The Hudson-firebox, Reading and Pacific cab-front checks of 18 Nov were
 // superseded the same day by James's fleet rules (FleetRules.cs).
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
}
