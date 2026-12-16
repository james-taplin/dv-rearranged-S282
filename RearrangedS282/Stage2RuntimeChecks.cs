#if B99_STAGE2 || B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DV.ECS.Train;
using DV.ThingTypes;
using DV.Wheels;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Explicitly invoked development test; never runs on load or writes a save.
    internal static partial class Stage2RuntimeChecks
    {
        internal static bool Running;
        internal static string Status = "Runtime smoke test has not run.";
        internal static JObject LastReport {get;private set;}
        private static string reportWriteError;
        private static WheelRearranger activeRunner;
        private static IEnumerator activeRun;

        private static void WriteReport(JObject report)
        {
            LastReport=report;
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(Main.ModPath,ReportFileName),report.ToString());
                reportWriteError=null;
            }
            catch(Exception ex) when(ex is System.IO.IOException||ex is UnauthorizedAccessException)
            {
                reportWriteError=ex.Message;
                report["reportWriteError"]=ex.ToString();
                Main.Logger.Warning("Structural report remains in memory; could not write it: "+ex.Message);
            }
        }

        private static void StartRun(WheelRearranger runner,IEnumerator run)
        {
            activeRunner=runner;activeRun=GuardRun(run);
            try{runner.StartCoroutine(activeRun);}
            catch{Cancel(runner);throw;}
        }

        // Advance child iterators here so their exceptions and disposal share
        // the same guaranteed cleanup, including report I/O and cancellation.
        private static IEnumerator GuardRun(IEnumerator run)
        {
            var stack=new Stack<IEnumerator>();stack.Push(run);bool completed=false;
            try
            {
                while(stack.Count>0)
                {
                    bool more;object current=null;
                    try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}
                    catch(Exception ex)
                    {
                        Status="Structural test stopped unexpectedly: "+ex.Message;
                        Main.Logger.LogException(Status,ex);yield break;
                    }
                    if(!more){(stack.Pop() as IDisposable)?.Dispose();continue;}
                    if(current is IEnumerator child){stack.Push(child);continue;}
                    yield return current;
                }
                completed=true;
            }
            finally
            {
                try
                {
                    while(stack.Count>0)
                        try{(stack.Pop() as IDisposable)?.Dispose();}
                        catch(Exception ex){Main.Logger.LogException("Structural iterator cleanup failed; restoration is unverified",ex);}
                }
                finally
                {
                    Running=false;activeRun=null;activeRunner=null;
                    if(reportWriteError!=null)Status="Structural report could not be saved: "+reportWriteError+". Result retained in memory.";
                    else if(!completed&&!Status.StartsWith("Structural test stopped",StringComparison.Ordinal))Status="Structural test cancelled; gameplay state restoration is unverified.";
                }
            }
        }

        internal static void Cancel(WheelRearranger runner)
        {
            if(!ReferenceEquals(activeRunner,runner))return;
            var run=activeRun;
            try{if(run!=null)runner.StopCoroutine(run);}
            finally
            {
                try{(run as IDisposable)?.Dispose();}
                finally{Running=false;activeRun=null;activeRunner=null;}
            }
        }

        // The settings buttons choose the scope; Begin itself is unchanged.
        internal static void BeginFull() { if (Running) return; ArticulatedOnly = false; TenderSweepOnly = false; Begin(); }
        internal static void BeginArticulatedOnly() { if (Running) return; ArticulatedOnly = true; TenderSweepOnly = false; Begin(); }
        internal static void BeginTenderSweep() { if (Running) return; ArticulatedOnly = false; TenderSweepOnly = true; Begin(); }
        internal static void Begin()
        {
            if (Running) return;
            reportWriteError=null;LastReport=null;
#if B99_ALL_STANDARD && B99_DIAGNOSTICS
            if (PowerDiagnostics.Recording)
            {
                Status = "Stop power diagnostics before running the structural test.";
                return;
            }
#endif
            var cars = UnityEngine.Object.FindObjectsOfType<TrainCar>()
                .Where(c => S282Target.CanModify(c) && !c.derailed && !c.isExploded &&
                    c.entity != null && c.entity.IsConverted && Mathf.Abs(c.GetForwardSpeed()) <= .01f &&
                    true)
                .OrderBy(c => c.ID, StringComparer.Ordinal).ToArray();
            var readyCars = cars.Where(c => c.loadedExternalInteractables != null).ToArray();
#if B99_ALL_STANDARD
            readyCars=readyCars.OrderByDescending(c=>c.GetComponent<BodyMassPhysics>()?.Enabled==true).ToArray();
#endif
            // The control is compared with its own captured baseline. Spawn
            // assignment may change its arrangement; stock identity is unnecessary.
            var pair=SelectStructuralPair(readyCars.Select(HasTestTender).ToArray(),
                readyCars.Select(StructuralControlEligible).ToArray());
            var subject=pair.Subject>=0?readyCars[pair.Subject]:null;
            var control=pair.Control>=0?readyCars[pair.Control]:null;
            if (subject == null || control == null)
            {
                Status = "Need two stationary S282s with exterior interactions loaded. Stay near both locomotives; couple a regular S282 tender behind the test loco and keep the control unpowered. Close both regulators and use a disposable sandbox.";
                Main.Logger.Warning(Status);
                WriteReport(new JObject { ["passed"] = false, ["started"] = false, ["error"] = Status, ["eligibleCars"] = cars.Length, ["loadedEligibleCars"] = readyCars.Length,
                        ["subjectFound"] = subject != null, ["controlFound"] = control != null,
                        ["candidates"] = new JArray(readyCars.Select(c => new JObject {
                            ["id"] = c.ID, ["hasTestTender"] = HasTestTender(c),
                            ["arrangement"] = c.GetComponent<WheelRearranger>()?.currentWA.ToString(),
                            ["poweredTender"] = !StructuralControlEligible(c) })) });
                return;
            }
            var runner = subject.GetComponent<WheelRearranger>() ?? subject.gameObject.AddComponent<WheelRearranger>();
            Running = true;
            Status = "Test running on " + subject.ID + " (control " + control.ID + "). Stay near both; close the mod manager so the native simulation can tick.";
#if B99_ALL_STANDARD
            if(TenderSweepOnly)StartRun(runner,RunTenderSuite(runner,subject,control));
            else if(subject.GetComponent<BodyMassPhysics>()?.Enabled==true)StartRun(runner,RunBodySuite(runner,subject,control));
            else StartRun(runner,RunAll(runner, subject, control));
#else
            StartRun(runner,Run(runner, subject, control));
#endif
        }

        internal static (int Subject,int Control) SelectStructuralPair(bool[] subjects,bool[] controls)
        {
            if(subjects==null||controls==null||subjects.Length!=controls.Length)
                throw new ArgumentException("Structural candidate lists differ.");
            for(int subject=0;subject<subjects.Length;subject++)
                if(subjects[subject])for(int control=0;control<controls.Length;control++)
                    if(control!=subject&&controls[control])return(subject,control);
            return(-1,-1);
        }

        private static bool StructuralControlEligible(TrainCar car)
        {
#if B99_ALL_STANDARD
            return car.GetComponent<WheelRearranger>()?.PoweredTenderSelected!=true;
#else
            return true;
#endif
        }

        private static bool HasTestTender(TrainCar car)
        {
            var tender = car?.rearCoupler?.coupledTo?.train;
            return tender != null && !tender.derailed && tender.carType == TrainCarType.Tender && CarTypes.IsTender(tender.carLivery);
        }

#if B99_ALL_STANDARD
        internal static string StructuralReadinessError(TrainCar subject, TrainCar control)
        {
            if (subject == null || subject.loadedExternalInteractables == null)
                return "Test locomotive " + (subject != null ? subject.ID : "(missing)") + " exterior interactions are not loaded. Stay near both locomotives and rerun the structural test.";
            if (control == null || control.loadedExternalInteractables == null)
                return "Control locomotive " + (control != null ? control.ID : "(missing)") + " exterior interactions are not loaded. Stay near both locomotives and rerun the structural test.";
            return null;
        }

        internal static bool AbortForReadiness(JObject report, TrainCar subject, TrainCar control)
        {
            string error = StructuralReadinessError(subject, control);
            if (error == null) return false;
            report["aborted"] = true;
            report["abortReason"] = "exterior-interactions-unloaded";
            report["error"] = error;
            return true;
        }

        // Articulated-only run: the same suites and checks, restricted to the
        // articulated layouts (plus the stock returns) to shorten a test pass.
        internal static bool ArticulatedOnly;
        // Offline validators extract StructuralCases/BodyTransitionCases as
        // written, so the restriction is applied where the runs consume them.
        internal static bool InRun(int id) => !ArticulatedOnly || id == 10 || WheelArrangement.IsArticulatedId(id);
        // Tender sweep only: its own button and report, separate from the full and articulated runs.
        internal static bool TenderSweepOnly;
        internal static string ReportFileName => TenderSweepOnly ? "stage2-runtime-checks-tenders.json" :
            ArticulatedOnly ? "stage2-runtime-checks-articulated.json" : "stage2-runtime-checks.json";
        internal static (int Id, bool Tender)[] StructuralCases() => Enumerable.Range(0, WheelArrangement.SupportedCount)
            .SelectMany(id => PoweredTenderPolicy.Supports(id) ? new[] { (id, false), (id, true) } : new[] { (id, false) }).ToArray();

        private static JObject CaptureTenderBogies(TrainCar car)
        {
            var tender = car.rearCoupler?.coupledTo?.train;
            return tender == null ? new JObject { ["missing"] = true } : new JObject {
                ["id"] = tender.ID,
                ["parts"] = new JArray(tender.Bogies.SelectMany(b => b.GetComponentsInChildren<Transform>(true))
                    .OrderBy(t => t.GetInstanceID()).Select(t => new JArray(t.GetInstanceID(), t.gameObject.activeSelf)))
            };
        }

        internal static string FramePiecePrefix(int id, string label)
        {
            // Little Boy reuses ApplyMalletGeometry, including its ID37 frame
            // cache. Its selected arrangement remains ID50; only this mesh tag
            // identifies the shared geometry rather than the selected layout.
            int geometryId = id == (int)WheelArrangementType.s4664LittleBoy ? (int)WheelArrangementType.s2662 : id;
            return "[Rearranged " + label + " frame " + geometryId + "] ";
        }

        private static JObject CapturePresentation(TrainCar car, WheelRearranger owner, int id)
        {
            int Pieces(string label) => car.GetComponentsInChildren<MeshFilter>(true)
                .Count(f => f.gameObject.activeInHierarchy && f.name.StartsWith(FramePiecePrefix(id, label), StringComparison.Ordinal) &&
                    f.sharedMesh != null && f.sharedMesh.triangles.Length != 0);
            return new JObject {
                ["arrangementId"] = (int)owner.currentWA,
                ["frontFramePieces"] = Pieces("front"), ["middleFramePieces"] = Pieces("middle"), ["rearFramePieces"] = Pieces("rear"),
                ["activeLocomotiveEngines"] = car.SimController.simFlow.OrderedSimComps.OfType<ReciprocatingSteamEngine>()
                    .Count(e => !(e is ArticulatedRearEngine aux) || aux.Active && !aux.TenderMode),
                ["tenderSelected"] = owner.PoweredTenderSelected,
                ["malletDriverPitch"] = owner.MalletDriverPitchReport(),
                ["franklinLinkages"] = owner.FranklinLinkageReport(),
                ["animationOwnership"] = owner.AnimationOwnershipReport(),
                ["independentDrive"] = car.GetComponent<IndependentDrive>()?.Report(),
                ["effectiveSettings"] = MultiplayerSync.SettingsFor(car) != null ? JObject.FromObject(MultiplayerSync.SettingsFor(car)) : null,
                ["franklinClearanceMeshes"] = owner.FranklinRearNoseClearanceCasings,
                ["tender"] = owner.TenderEngineReport(),
                ["hasSupportedTender"] = HasTestTender(car),
                ["compactFrameEndAllowanceM"] = ArticulatedFrameClipper.AllowedFrameEndGap(id),
                // Body conversion stretches the native bar frame with the body;
                // the frame is then cut at the same hinges.
                ["bodyFrameStretchM"] = car.GetComponent<BodyLengthRestoration>()?.Layout?.Delta ?? 0f,
                ["pipeOverlapPolicy"] = "Small local fitting overlaps allowed; pipe socket gaps and presentation errors remain failures. Clipping appearance is a manual check."
            };
        }

        internal static void ValidatePresentation(int id, bool tender, JObject row)
        {
            if ((int?)row["arrangementId"] != id) throw new InvalidOperationException("Selected arrangement fell back or was replaced.");
            bool articulated = WheelArrangement.IsArticulatedId(id), triplex = ArticulatedSimulation.IsTriplexId(id);
            // On a stock-length body the bar frame ends ahead of the rear hinge of
            // the compact triplex (47, ~5 cm) and the 2-10-10-2 (46, ~56 cm since
            // 1d218ef), so the rear engine has no bar slice
            // (ArticulatedFrameClipper.AllowedFrameEndGap). A lengthened body
            // stretches the frame past the hinge, giving the normal rear slice.
            bool compactStockFrame = (id == 47 || id == 46) && ((float?)row["bodyFrameStretchM"] ?? 0f) <= 0f;
            // Girder layouts still give that empty rear slice its fork on the left rail
            // (4d28280a, ArticulatedFrameClipper.FitJoints donorOnly): one piece, not none.
#if B99_TURBINE_TRIAL
            int compactRearPieces = WheelArrangement.UsesArticulatedGirder(id) ? 1 : 0;
#else
            int compactRearPieces = 0;
#endif
            if ((int?)row["frontFramePieces"] != (articulated ? 2 : 0) ||
                (int?)row["middleFramePieces"] != (triplex ? 2 : 0) ||
                (int?)row["rearFramePieces"] != (!articulated ? 0 : compactStockFrame ? compactRearPieces : 2))
                throw new InvalidOperationException("Visible bar-frame pieces disagree with the selected engine groups.");
            if (id != 33 && (int?)row["activeLocomotiveEngines"] != (triplex ? 3 : articulated ? 2 : 1))
                throw new InvalidOperationException("Active locomotive engine count disagrees with the selected arrangement.");
            if ((bool?)row["tenderSelected"] != tender || tender && !PoweredTenderPolicy.Supports(id))
                throw new InvalidOperationException("Powered-tender selection disagrees with the structural test case.");
            var animation = row["animationOwnership"] as JObject;
            int expectedDrives = id == 33 ? 0 : 2 * (triplex ? 3 : articulated ? 2 : 1);
            var locoDrives = animation?["locomotive"] as JArray;
            var tenderDrives = animation?["tender"] as JArray;
            if (locoDrives == null || tenderDrives == null || locoDrives.Count != expectedDrives ||
                tenderDrives.Count != (tender ? 2 : 0) || locoDrives.Concat(tenderDrives).Any(d => (bool?)d["passed"] != true))
                throw new InvalidOperationException("Animation ownership is invalid; inspect active mirrors, Animator speed and phase ownership (stationary check only).");
            if (row["effectiveSettings"] is not JObject)
                throw new InvalidOperationException("Effective per-car settings were not captured.");
            if (articulated && ((bool?)row["independentDrive"]?["active"] != true ||
                (bool?)row["independentDrive"]?["ready"] != true || locoDrives.Any(d => (bool?)d["phaseOwned"] != true)))
                throw new InvalidOperationException("Independent wheelslip never acquired every active mechanism; native fallback is not independent-slip validation. Close UMM so simulation can tick and inspect the game log.");
            var state = row["tender"] as JObject;
            int franklinCount = id == 31 || id == 32 ? 4 : id == 38 || id == 40 || id == 47 ? 6 : 0;
            var linkages = row["franklinLinkages"] as JArray;
            if (linkages == null || linkages.Count != franklinCount)
                throw new InvalidOperationException("Franklin linkage inventory disagrees with the selected engine groups.");
            var expectedPins = id == 38 || id == 40 ? new[] { 2 } : new[] { 1, 2 };
            foreach (var link in linkages)
            {
                var pins = link["driverPins"] as JArray;
                if (new[] { "enabled", "mesh", "detailLod" }.Any(field => (bool?)link["mainRod"]?[field] != true) ||
                    pins == null || pins.Count != expectedPins.Length ||
                    !pins.Select(p => (int?)p["wheel"] ?? 0).OrderBy(n => n).SequenceEqual(expectedPins) ||
                    pins.Any(pin => new[] { "enabled", "mesh", "detailLod" }.Any(field => (bool?)pin[field] != true)))
                    throw new InvalidOperationException("Franklin engines need visible main rods and actual native driver pins in detail LODs.");
                if (new[] { "boneActive", "mesh", "detailHidden", "coarseHidden", "connectingRodHidden" }
                    .Any(field => (bool?)link["unusedEccentric"]?[field] != true))
                    throw new InvalidOperationException("Unused Franklin Walschaerts eccentric must remain animated with its detail/coarse renderers and connecting rod hidden.");
            }
            if ((int?)row["franklinClearanceMeshes"] != (id == 32 ? 2 : 0))
                throw new InvalidOperationException("Franklin rear cylinder clearance treatment is missing or applied to the wrong arrangement.");
            int heldDrivers = WheelArrangement.IsArticulatedId(id)
                ? 2 * WheelArrangement.LocomotiveWheels(id).Skip(1).Take(WheelArrangement.LocomotiveWheels(id).Length - 2).Count(n => n == 6) : 0;
            var pitch = row["malletDriverPitch"] as JArray;
            if (pitch == null || pitch.Count != heldDrivers || pitch.Any(p => (bool?)p["passed"] != true))
                throw new InvalidOperationException("Mallet first driver position is not held at its coupling-rod pitch after animation.");
            if (tender && ((bool?)row["hasSupportedTender"] != true || (bool?)state?["attached"] != true ||
                (bool?)state?["sourceReady"] != true || ((int?)state?["sourceStaticCount"] ?? 0) <= 0 ||
                (bool?)state?["undercarriagePresentationReady"] != true ||
                (bool?)state?["underframeSteamConnection"]?["trailingSupportRegistered"] != true ||
                ((int?)state?["unexpectedFranklinAssemblies"] ?? -1) != 0 ||
                (bool?)state?["exhaustOutlet"] != true || (bool?)state?["visualEffects"] != true || (bool?)state?["audioEffects"] != true))
                throw new InvalidOperationException("Powered tender geometry, source cache, exhaust, particle or audio bindings are missing.");
            if (!tender && state != null) throw new InvalidOperationException("Ordinary-tender case retained a powered engine.");
        }

        internal static void ValidateOilCupPresentation(JObject row)
        {
            bool ValidGap(JObject data,string key,float limit)=>data[key]!=null&&data[key].Type!=JTokenType.Null&&float.TryParse(data[key].ToString(),out var value)&&!float.IsNaN(value)&&!float.IsInfinity(value)&&value>=0f&&value<=limit;
            if ((bool?)row["ready"] != true)
                throw new InvalidOperationException("Oilcup presentation did not finish initializing.");
            if ((int?)row["uncoveredBigEnds"] != 0 || (bool?)row["coverageComplete"] != true)
                throw new InvalidOperationException("Driven-wheel bearings lack dedicated oiling points.");
            if ((bool?)row["countsMatch"] != true)
                throw new InvalidOperationException("Oilcup count or unique refill-port ownership disagrees with the active bearings.");
            if ((bool?)row["lidControlsBound"] != true)
                throw new InvalidOperationException("Visible oilcup lid has no native control bound to its own door port.");
            if (!ValidGap(row,"maximumProviderGapM",.002f))
                throw new InvalidOperationException("Visible oilcup has drifted away from its provider.");
            if (!ValidGap(row,"maximumGuideGapM",.035f))
                throw new InvalidOperationException("Fixed guide oilcup has no nearby guide mounting surface.");
            if (!ValidGap(row,"maximumCouplingSeatGapM",.002f))
                throw new InvalidOperationException("Oilcup is floating away from its coupling-rod bearing.");
            if ((bool?)row["nativeLubricatorAnimationBound"] != true)
                throw new InvalidOperationException("Native lubricator ratchet has no active animation reference.");
        }

        // A live boiler cannot conserve one water charge across both the slim
        // Single and the longest barrel while keeping its crown sheet covered.
        // Validate the deliberately selected fleet conversion in place. The
        // legacy matrix remains available on an unconverted stock test subject.
        internal static bool InspectRotation(TrainCar subject,JObject baseline,JObject row)
        {
            try{RecordRotation(subject,baseline,row);return true;}
            catch(Exception ex){row["rotationPassed"]=false;row["rotationError"]=ex.ToString();return false;}
        }
        internal static bool StopForRotation(JObject report,JObject row)
        {
            if((bool?)row["rotationPassed"]!=false)return false;
            report["stoppedForRotation"]=true;
            report["stopReason"]="Rotation inspection failed; stopped further arrangement changes and attempted restoration.";
            return true;
        }
        internal static bool CanRunBodySuite(JObject report)
        {
            bool run=(bool?)report["aborted"]!=true&&(bool?)report["stoppedForRotation"]!=true&&report["restoreError"]==null&&(bool?)report["finalStockRestored"]==true;
            report["bodySuite"]=new JObject{["ran"]=run,["skipReason"]=run?null:
                "Running-gear sweep did not finish with verified mechanical and attitude restoration. "+(string)(report["stopReason"]??report["restoreError"]??report["error"])};
            return run;
        }

        internal static int[] BodyTransitionCases()=>new[]{10,11,11,14,0,36,39,19,19,20,20,20,6,6,7,7,8,8,18,18,27,27,20,10,4,46,10,
            11,14,0,36,39,6,20,4,46,11,10}
            .Concat(Enumerable.Range(0,WheelArrangement.SupportedCount))
            .Concat(new[]{10}).Concat(Enumerable.Range(0,WheelArrangement.SupportedCount).Reverse())
            .Concat(new[]{10}).ToArray();

        private static IEnumerator RunBodySuite(WheelRearranger runner,TrainCar subject,TrainCar control)
        {
            var report=new JObject{["version"]=Main.RunningVersion,["mode"]="repeated manual body conversions",["articulatedOnly"]=ArticulatedOnly,["suiteSelectionReason"]="Subject already has body/mass selection enabled",
                ["subject"]=subject.ID,["control"]=control.ID,["passed"]=false};
            yield return RunBodyChanges(runner,subject,control,report);
            if((bool?)report["manualBodyConversionVerified"]==true)yield return RunDynamoOn(runner,subject,control,report);
            report["passed"]=(bool?)report["manualBodyConversionVerified"]==true;
            WriteReport(report);
            Running=false;Status=(bool)report["passed"]?"Repeated body-length, boiler, tender and structural checks passed; see report.":"Repeated body conversion checks failed; see report.";
            Status+=DynamoOnStatus(report);
            Main.Logger.Log(Status);
        }

        private static IEnumerator RunBodyChanges(WheelRearranger runner,TrainCar subject,TrainCar control,JObject report)
        {
            report["bodySuite"]=new JObject{["ran"]=true,["skipReason"]=null};
            report["bodySequence"]=ArticulatedOnly?"Articulated special cases, articulated layouts ascending, return to stock, articulated layouts descending, return to stock; manual body mode enabled.":"Existing special cases, full ascending catalogue, return to stock, full descending catalogue, return to stock; manual body mode enabled.";
            var cases=BodyTransitionCases().Where(InRun).ToArray();var rows=new JArray();report["bodyChanges"]=rows;
            report["manualBodyConversionVerified"]=false;
            int original=(int)runner.currentWA;bool originalTender=runner.PoweredTenderSelected;
            var originalChoice=CurrentTenderChoice(subject,runner);report["bodyOriginalTender"]=originalChoice.ToString();
            JObject controlBefore=null,rotationBaseline=null;bool prepared=false,restored=false;
            // Drive readiness here: yielding the child IEnumerator lets Unity
            // reschedule this parent after the child has observed a ready pair.
            // Its final check and the guarded operation must share one step.
            var preflightReady=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
            while(preflightReady.MoveNext())yield return preflightReady.Current;
            try
            {
                if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                controlBefore=Capture(control);
                rotationBaseline=CaptureRotation(subject);report["bodyRotationBaseline"]=rotationBaseline;
                report["bodyDynamoBaseline"]=CaptureDynamo(subject);
                // Validate the attached tender and free rear before any test
                // mutation; the real conversion checks the swept path each time.
                using(BodyLengthTender.Begin(subject,subject.GetComponent<BodyLengthRestoration>()?.Layout?.Delta??0f)){}
                prepared=true;
            }
            catch(Exception ex){report["bodyPreflightError"]=ex.ToString();}
            foreach(int id in prepared?cases:Array.Empty<int>())
            {
                Status="Body conversion "+(rows.Count+1)+"/"+cases.Length+": "+WheelArrangement.WheelArrangementNames[id];
                var choice=SettingsTender(id);
                var row=new JObject{["from"]=(int)runner.currentWA,["id"]=id,["tender"]=choice.ToString(),["passed"]=false,["mechanicalPassed"]=false};rows.Add(row);
                bool switched=false;
                var conversionReady=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                while(conversionReady.MoveNext())yield return conversionReady.Current;
                try
                {
                    if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                    row["rotationBefore"]=CaptureRotation(subject);
                    row["dynamoBefore"]=CaptureDynamo(subject);
                    switched=runner.TrySwitchStructuralBodyTender(id,choice);
                    if(!switched)throw new InvalidOperationException(runner.LastConventionalError??"Manual body conversion refused.");
                }
                catch(Exception ex){row["error"]=ex.ToString();}
                if(!switched)break;
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                for(int frame=0;frame<120&&StructuralReadinessError(subject,control)==null&&!runner.BigEndCupsReady;frame++)yield return null;
                yield return SettleTender(runner,subject,control,choice);
                yield return new WaitForEndOfFrame();
                // Evidence only: never changes the case result.
                row["dynamoAfter"]=CaptureDynamo(subject);
                row["dynamoComparison"]=CompareDynamo((JObject)report["bodyDynamoBaseline"],(JObject)row["dynamoAfter"]);
                try
                {
                    if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                    InspectRotation(subject,rotationBaseline,row);
                    row["bodyPhysics"]=runner.CaptureBodyPhysics();ValidateBodyPhysics(id,(JObject)row["bodyPhysics"]);
                    ValidateOilCupPresentation((JObject)row["bodyPhysics"]["oilcups"]);
                    var mechanics=Capture(subject);mechanics["quartering"]=runner.QuarteringReport();
                    mechanics["rearDriverFollowers"]=runner.RearDriverFollowerReport();mechanics["physicsCalibration"]=runner.PreliminaryPhysicsReport();
                    row["mechanics"]=mechanics;ValidateSelectedMechanics(id,mechanics);
                    row["tenderVehicle"]=CaptureTenderVehicle(subject);
                    if(CurrentTenderChoice(subject,runner)!=choice)throw new InvalidOperationException("Settings tender "+choice+" was not fitted; found "+CurrentTenderChoice(subject,runner)+".");
                    row["presentation"]=CapturePresentation(subject,runner,id);ValidatePresentation(id,choice==Settings.TenderChoice.Powered,(JObject)row["presentation"]);
                    ValidateSteamConnections(runner.SteamConnectionReport());
                }
                catch(Exception ex){row["error"]=ex.ToString();}
                if(row["error"]==null)
                {
                    // Preserve the immediate rotation/mechanical evidence above.
                    // Tender relocation can still be settling when oilcups are ready;
                    // await the same preflight gate before checking the next scope.
                    row["tenderReadinessAfterConversion"]=BodyLengthTender.ReadinessError(subject);
                    var postflightReady=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                    while(postflightReady.MoveNext())yield return postflightReady.Current;
                    try
                    {
                        if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                        var settled=new JObject{["rotationBefore"]=row["rotationAfter"]?.DeepClone()};row["settledRotation"]=settled;
                        if(!InspectRotation(subject,rotationBaseline,settled))row["rotationPassed"]=false;
                        using(BodyLengthTender.Begin(subject,BodyPhysicsProfile.Delta(id))){}
                        if(!JToken.DeepEquals(controlBefore,Capture(control)))throw new InvalidOperationException("Body switching changed the control locomotive.");
                        row["mechanicalPassed"]=true;row["passed"]=(bool?)row["rotationPassed"]==true;
                    }
                    catch(Exception ex){row["error"]=ex.ToString();}
                }
                bool stopForRotation=StopForRotation(report,row);
                WriteReport(report);
                if(stopForRotation||(bool?)row["passed"]!=true)break;
            }
            if(prepared)
            {
                var restoreReady=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                while(restoreReady.MoveNext())yield return restoreReady.Current;
                bool restoreApplied=false;var rotationRestore=new JObject();report["bodyRestoreRotation"]=rotationRestore;
                try{rotationRestore["rotationBefore"]=CaptureRotation(subject);}
                catch(Exception ex){rotationRestore["rotationBeforeError"]=ex.ToString();}
                try
                {
                    if(!runner.TrySwitchStructuralBodyTender(original,originalChoice))throw new InvalidOperationException(runner.LastConventionalError??"Body test restoration refused.");
                    restoreApplied=true;
                }
                catch(Exception ex){report["bodyRestoreError"]=ex.ToString();}
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                for(int frame=0;frame<120&&StructuralReadinessError(subject,control)==null&&!runner.BigEndCupsReady;frame++)yield return null;
                if(restoreApplied)yield return SettleTender(runner,subject,control,originalChoice);
                yield return new WaitForEndOfFrame();
                report["bodyFinalAttitudeRestored"]=InspectRotation(subject,rotationBaseline,rotationRestore);
                try
                {
                    if(!restoreApplied)throw new InvalidOperationException("Final body arrangement was not restored.");
                    var state=runner.CaptureBodyPhysics();ValidateBodyPhysics(original,state);
                    restored=(int)runner.currentWA==original&&runner.PoweredTenderSelected==originalTender&&CurrentTenderChoice(subject,runner)==originalChoice&&JToken.DeepEquals(controlBefore,Capture(control));
                }
                catch(Exception ex){if(report["bodyRestoreError"]==null)report["bodyRestoreError"]=ex.ToString();}
            }
            report["bodyFinalMechanicalRestored"]=restored;
            restored=restored&&(bool?)report["bodyFinalAttitudeRestored"]==true;
            report["bodyFinalArrangementRestored"]=restored;
            report["manualBodyConversionVerified"]=prepared&&rows.Count==cases.Length&&rows.All(r=>(bool?)r["passed"]==true)&&restored;
            report["bodyLimitations"]="Actual manual body/boiler/tender path, stationary only. Test normalizes contents and enables the current mass model; restores the starting arrangement and tender mode, not elapsed simulation or absolute water inventory. Driving, rotation and visual acceptance remain manual.";
        }

        internal static void ValidateSelectedMechanics(int id,JObject row)
        {
            var wheels=WheelArrangement.LocomotiveWheels(id);
            int total=wheels.Sum()/2, powered=wheels.Skip(1).Take(wheels.Length-2).Sum()/2;
            if((int?)row["axles"]!=total||(int?)row["entityAxles"]!=total||
                (int?)row["powered"]!=powered||(int?)row["poweredPort"]!=powered)
                throw new InvalidOperationException("Selected-body axle counts disagree with the arrangement.");
            if((bool?)row["articulated"]!=WheelArrangement.IsArticulatedId(id))
                throw new InvalidOperationException("Selected-body articulated constraints disagree with the arrangement.");
            if((bool?)row["quartering"]?["passed"]!=true)
                throw new InvalidOperationException("Selected-body drivetrain quartering is incorrect or missing.");
            if((bool?)row["rearDriverFollowers"]?["passed"]!=true)
                throw new InvalidOperationException("Selected-body rear driver followers are unbound or out of phase.");
            if((bool?)row["physicsCalibration"]?["dimensionsConsistent"]!=true)
                throw new InvalidOperationException("Selected-body cylinder bore, area, volume, stroke or count are inconsistent.");
            if(powered==0&&((bool?)row["tractionEnabled"]!=false||(bool?)row["engineBrakingReaderBound"]!=false))
                throw new InvalidOperationException("Unpowered arrangement retained traction or engine braking.");
        }
        internal static void ValidateBodyPhysics(int id,JObject row)
        {
            bool Needs(float? actual,float expected,float tolerance=.002f)=>!actual.HasValue||float.IsNaN(expected)||float.IsInfinity(expected)||float.IsNaN(actual.Value)||float.IsInfinity(actual.Value)||Math.Abs(actual.Value-expected)>tolerance;
            if((int?)row["arrangementId"]!=id||(bool?)row["massEnabled"]!=true||(int?)row["massArrangement"]!=id)
                throw new InvalidOperationException("Body mass ownership/selection is missing.");
            float delta=BodyPhysicsProfile.Delta(id),pilot=BodyPhysicsProfile.PilotOffset(id);
            bool physical=BodyPhysicsProfile.NeedsBody(id);
            if((bool?)row["physicalRecipe"]!=physical||physical&&(bool?)row["presentationComplete"]!=true||Needs((float?)row["deltaM"],delta)||Needs((float?)row["pilotM"],pilot))
                throw new InvalidOperationException("Physical body recipe or presentation does not match the fleet profile.");
            var boiler=row["boiler"];
            if(boiler==null||Needs((float?)boiler["stockDiameterM"],1.7f)||Needs((float?)boiler["stockLengthM"],8.8f)||Needs((float?)boiler["capacityMultiplier"],.85f))
                throw new InvalidOperationException("Native boiler baseline is missing or changed.");
            float diameter=BodyPhysicsProfile.Diameter(id,1.7f),length=8.8f+delta;
            if(Needs((float?)boiler["diameterM"],diameter)||Needs((float?)boiler["lengthM"],length)||Needs((float?)boiler["volumeLitres"],BodyPhysicsProfile.VolumeLitres(diameter,length,.85f),.05f))
                throw new InvalidOperationException("Native boiler cache disagrees with the selected dimensions.");
            foreach(string key in new[]{"dryMassKg","ratedMassKg"})
                if(!(row[key]?.Value<float>() is float mass)||float.IsNaN(mass)||float.IsInfinity(mass)||mass<=0f)
                    throw new InvalidOperationException("Derived mass is invalid.");
            if(Needs((float?)row["dryMassKg"],111000f+((float?)row["geometryDeltaKg"]??float.NaN),.25f))
                throw new InvalidOperationException("Native dry mass disagrees with the component ledger.");
#if B99_STIRLING_SINGLE
            bool single=WheelArrangement.IsSingleDriver(id);
            if((bool?)row["superSingle"]!=single||(int?)row["singleMotions"]!=(single?2:0)||
                single&&(((int?)row["singleRenderers"]??0)<2||Needs((float?)row["driverDiameterM"],2f*StirlingLayout.DriverRadius)))
                throw new InvalidOperationException("Super Single motion/driver ownership is incomplete.");
#endif
        }

        // A previous conversion can briefly leave native force/slip state busy.
        // Wait before mutation; never relax the manual conversion safety gates.
        private static IEnumerator WaitForConversionReady(WheelRearranger runner,Func<bool> additionalReady=null)
        {
            float deadline=Time.realtimeSinceStartup+3f;
            while((!runner.CanAutomaticallyReapply||additionalReady!=null&&!additionalReady())&&!runner.ConventionalSetupBlocked&&Time.realtimeSinceStartup<deadline)
                yield return new WaitForFixedUpdate();
        }

        private static IEnumerator RunAll(WheelRearranger runner, TrainCar subject, TrainCar control)
        {
            var results = new JArray();
            var cases = StructuralCases().Where(c => InRun(c.Id) && (!ArticulatedOnly || c.Id != 10)
#if B99_TURBINE_TRIAL
                && c.Id != (int)WheelArrangementType.s686Turbine && !WheelArrangement.IsFatFellow(c.Id)
#endif
                ).ToArray();
            var tenderPreferences = Main.settings?.poweredTenderArrangements?.ToArray() ?? Array.Empty<int>();
            var report = new JObject { ["build"] = "articulated-trial", ["version"] = Main.RunningVersion, ["subject"] = subject.ID,
                ["control"] = control.ID, ["passed"] = false, ["started"] = true, ["expectedCases"] = cases.Length,
                ["supportedArrangements"] = WheelArrangement.SupportedCount, ["arrangements"] = results };
            report["mode"]="running gear then manual body conversions";
            report["articulatedOnly"]=ArticulatedOnly;
            report["suiteSelectionReason"]="Stock subject without body/mass selection enabled";
            report["bodySuite"]=new JObject{["ran"]=false,["skipReason"]="Running-gear preparation/restoration has not completed"};
            report["localSettings"] = Main.settings != null ? JObject.FromObject(Main.settings) : null;
            report["motionVerified"] = false;
            report["clearanceVerified"] = false;
            report["tractiveReference"] = TractiveDiagnostics.ReferenceInfo();
            JObject rotationBaseline=null;
            try{rotationBaseline=CaptureRotation(subject);report["rotationBaseline"]=rotationBaseline;}
            catch(Exception ex){report["error"]=ex.ToString();}
            // This override is local to the subject and never writes settings or saves.
            bool prepared = false;
            yield return WaitForConversionReady(runner);
            try { if (rotationBaseline!=null&&!AbortForReadiness(report, subject, control)) prepared = runner.TrySwitchStructural(10, false, nativeStock: true); }
            catch (Exception ex) { report["error"] = ex.ToString(); }
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            JObject tenderBaseline = null;
            JObject before = null, controlBefore = null;
            try
            {
                if (AbortForReadiness(report, subject, control)) throw new InvalidOperationException((string)report["error"]);
                if (!prepared) throw new InvalidOperationException("Could not prepare unpowered stock reference.");
                tenderBaseline = CaptureTenderBogies(subject);
                before = Capture(subject); controlBefore = Capture(control);
                report["dynamoBaseline"] = CaptureDynamo(subject);
                report["linkageFramesStock"] = runner.LinkageFrameReport();
            }
            catch (Exception ex) { report["error"] = ex.ToString(); }
            if (before != null && controlBefore != null)
            {
                report["before"] = before; report["controlBefore"] = controlBefore;
                foreach (var test in cases)
                {
                    if (AbortForReadiness(report, subject, control)) break;
                    int id = test.Id;
                    Status = "Structural test " + (results.Count + 1) + "/" + cases.Length + ": " + WheelArrangement.WheelArrangementNames[id] + (test.Tender ? " + powered tender" : " + ordinary tender");
                    var result = new JObject { ["id"] = id, ["name"] = WheelArrangement.WheelArrangementNames[id], ["poweredTender"] = test.Tender, ["passed"] = false };
                    results.Add(result);
                    if (runner.ConventionalSetupBlocked)
                    {
                        result["status"] = "blocked-by-initialization";
                        result["error"] = runner.LastConventionalError;
                        continue;
                    }
                    bool switched = false;
                    yield return WaitForConversionReady(runner);
                    if (AbortForReadiness(report, subject, control)) break;
                    result["dynamoBefore"] = CaptureDynamo(subject);
                    try { result["rotationBefore"]=CaptureRotation(subject);switched = runner.TrySwitchStructural(id, test.Tender); }
                    catch (Exception ex) { result["error"] = ex.ToString(); }
                    yield return new WaitForFixedUpdate();
                    yield return new WaitForFixedUpdate();
                    for (int frame = 0; frame < 120 && StructuralReadinessError(subject, control) == null && (!runner.BigEndCupsReady || test.Tender && runner.TenderEffectsRoot == null); frame++) yield return null;
                    yield return new WaitForEndOfFrame();
                    // Evidence only: never changes the case result.
                    result["dynamoAfter"] = CaptureDynamo(subject);
                    result["dynamoComparison"] = CompareDynamo((JObject)report["dynamoBaseline"], (JObject)result["dynamoAfter"]);
                    if (switched) { try { result["linkageFrames"] = runner.LinkageFrameReport(); } catch (Exception ex) { result["linkageFramesError"] = ex.ToString(); } }
                    if (AbortForReadiness(report, subject, control))
                    {
                        result["status"] = "aborted-readiness";
                        result["error"] = (string)report["error"];
                        break; // Final stock restoration below still runs.
                    }
                    try
                    {
                        if (!switched) throw new InvalidOperationException(runner.LastConventionalError ?? "Conversion refused; check the game log.");
                        InspectRotation(subject,rotationBaseline,result);
                        result["quartering"] = runner.QuarteringReport();
                        if ((bool)result["quartering"]["passed"] != true)
                            throw new InvalidOperationException("Left/right drivetrain quartering is incorrect; see quartering pairs and wheel angles.");
                        var changed = Capture(subject); result["converted"] = changed;
                        result["steamConnections"] = runner.SteamConnectionReport();
                        var connections = (JObject)result["steamConnections"];
                        ValidateSteamConnections(connections);
                        result["rearDriverFollowers"] = runner.RearDriverFollowerReport();
                        if ((bool)result["rearDriverFollowers"]["passed"] != true)
                            throw new InvalidOperationException("Rear five-axle engine driver followers are unbound or out of phase.");
                        result["physicsCalibration"] = runner.PreliminaryPhysicsReport();
                        if ((bool)result["physicsCalibration"]["dimensionsConsistent"] != true)
                            throw new InvalidOperationException("Cylinder bore, cached area/volume, stroke or count are inconsistent.");
                        result["measurements"] = TractiveDiagnostics.Capture(subject);
                        result["presentation"] = CapturePresentation(subject, runner, id);
                        ValidatePresentation(id, test.Tender, (JObject)result["presentation"]);
                        var calibration = (JObject)result["physicsCalibration"];
                        // 3.x sizes cylinders from casings only; simple articulateds share capacity equally.
                        int expectedEqual = WheelArrangement.IsArticulatedId(id) && !CompoundSteamCircuit.Supports(id)
                            ? (ArticulatedSimulation.IsTriplexId(id) ? 3 : 2) : 0;
                        if ((int)calibration["equalisedEngines"] != expectedEqual)
                            throw new InvalidOperationException($"Equal articulated engine sizing is {(int)calibration["equalisedEngines"]} engines; expected {expectedEqual}.");
                        var cupPresentation = runner.CaptureOilCupPresentation();
                        result["oilcupPresentation"] = cupPresentation;
                        ValidateOilCupPresentation(cupPresentation);
                        if (!JToken.DeepEquals(before["oilcups"], changed["oilcups"]))
                            throw new InvalidOperationException("Native oilcup circuit or position binding changed.");
                        var wheels = runner.EffectiveLocomotiveWheels(id);
                        int total = wheels.Sum() / 2;
                        int powered = WheelArrangement.IsArticulatedId(id) ? wheels.Skip(1).Take(wheels.Length - 2).Sum() / 2 : wheels[1] / 2;
                        bool pitched = DriverLayout.Supports(id);
                        if ((int)changed["driverPitchPresentations"] != (pitched ? powered * 2 : 0))
                            throw new InvalidOperationException("Driver pitch presentation count disagrees with the selected arrangement.");
                        float expectedPitch = pitched ? DriverLayout.ClampExtraPitch(WheelRearranger.RequestedDriverPitchM(id), id) : 0f;
                        if (Mathf.Abs((float)changed["extraCoupledPitchM"] - expectedPitch) > .00001f)
                            throw new InvalidOperationException("Driver pitch does not match the selected setting.");
                        float expectedRearward = pitched ? WheelRearranger.ClampDriverGroupRearwardMetres(WheelRearranger.RequestedDriverRearwardM(id)) : 0f;
                        // Mirrors ApplyConnectingRodSpacing: both drives are retargeted for stock
                        // cylinders (2-6-0/2-6-2), a rearward driver group, or a cylinder advance
                        // (4-4-x cylinders centred on their lead bogie, be8dc9fb).
                        float cylinderAdvance = (float)changed["connectingRodCylinderAdvanceM"];
                        bool centred = id == (int)WheelArrangementType.s440 || id == (int)WheelArrangementType.s442 || id == (int)WheelArrangementType.s444;
                        bool stockCylinderRods = id == (int)WheelArrangementType.s262 || id == (int)WheelArrangementType.s260;
                        if ((bool)changed["connectingRodSpacingActive"] != pitched ||
                            Mathf.Abs((float)changed["driverGroupRearwardM"] - expectedRearward) > .00001f ||
                            centred != (pitched && cylinderAdvance != 0f) ||
                            (int)changed["precisionRodRetargets"] != (pitched && (stockCylinderRods || expectedRearward != 0f || cylinderAdvance != 0f) ? 2 : 0))
                            throw new InvalidOperationException("Main connecting-rod spacing does not match the selected setting.");
                        if ((int)changed["axles"] != total || (int)changed["entityAxles"] != total ||
                            (int)changed["powered"] != powered || (int)changed["poweredPort"] != powered)
                            throw new InvalidOperationException("Axle counts disagree with the selected arrangement.");
                        if ((bool)changed["articulated"] != WheelArrangement.IsArticulatedId(id))
                            throw new InvalidOperationException("Articulated frame or native constraints do not match the selected arrangement.");
                        if (powered == 0 && ((bool)changed["tractionEnabled"] ||
                            (bool)changed["engineBrakingReaderBound"] || subject.SimController.drivingForce.generatedForce != 0f))
                            throw new InvalidOperationException("The zero-driver novelty retained traction or engine braking.");
                        result["explosionMaterialRenderers"] = runner.ExplosionMaterialRendererCount;
                        if (WheelArrangement.IsSingleDriver(id))
                        {
                            result["prototypeDriverDiameterMetres"] = runner.GiantSingleDriverDiameter;
                            result["prototypeDriverColliderCount"] = runner.GiantSingleDriverColliderCount;
                            float expectedDiameter = 2.8f;
                            if (Mathf.Abs(runner.GiantSingleDriverDiameter - expectedDiameter) > .001f ||
                                runner.GiantSingleDriverColliderCount != 0 ||
                                Mathf.Abs(2f * subject.SimController.drivingForce.wheelRadius - expectedDiameter) > .001f)
                                throw new InvalidOperationException("Clearance prototype radius or collider-free geometry is inconsistent.");
                        }
                        if (id != 10 && runner.ExplosionMaterialRendererCount == 0)
                            throw new InvalidOperationException("Added running gear has no native explosion material registration.");
                        // The three-cylinder test option changes only the count, on its eligible
                        // 2-8-2 cases; it must apply there and nowhere else.
                        bool threeCylinder = runner.ThreeCylinderExpected(id);
                        if (threeCylinder != runner.ThreeCylinderActive)
                            throw new InvalidOperationException(threeCylinder ? "Three-cylinder test option did not apply." : "Three-cylinder conversion outside its eligible arrangements.");
                        if ((int)changed["steam"][0] != (threeCylinder ? ThreeCylinderEngine.Cylinders : (int)before["steam"][0]))
                            throw new InvalidOperationException("Cylinder count changed.");
                        foreach (int index in new[] { 2, 3, 4 })
                            if (!JToken.DeepEquals(before["steam"][index], changed["steam"][index]))
                                throw new InvalidOperationException("Stroke or cutoff limits changed.");
                        if (!JToken.DeepEquals(before["type"], changed["type"]) || !JToken.DeepEquals(before["mass"], changed["mass"]))
                            throw new InvalidOperationException("Shared type or base mass changed.");
                        if (!JToken.DeepEquals(controlBefore, Capture(control))) throw new InvalidOperationException("Control locomotive changed.");
                        result["mechanicalPassed"]=true;result["passed"]=(bool?)result["rotationPassed"]==true;
                    }
                    catch (Exception ex) { result["error"] = ex.ToString(); }
                    // Always attempt stock restoration, including after a failed conversion.
                    yield return WaitForConversionReady(runner);
                    try { if(!runner.TrySwitchStructural(10, false, nativeStock: true)) throw new InvalidOperationException(runner.LastConventionalError??"Return to stock refused."); }
                    catch (Exception ex) { result["error"] = ex.ToString(); result["passed"] = false; }
                    yield return new WaitForFixedUpdate();
                    yield return new WaitForFixedUpdate();
                    try
                    {
                        result["restored"] = Capture(subject);
                        result["tenderRestored"] = CaptureTenderBogies(subject);
                        result["dynamoRestored"] = CaptureDynamo(subject);
                        result["dynamoRestoredComparison"] = CompareDynamo((JObject)report["dynamoBaseline"], (JObject)result["dynamoRestored"]);
                        if (!JToken.DeepEquals(before, result["restored"]) || !JToken.DeepEquals(controlBefore, Capture(control)) ||
                            !JToken.DeepEquals(tenderBaseline, result["tenderRestored"]) || runner.PoweredTenderSelected || runner.TenderEffectsRoot != null)
                            throw new InvalidOperationException("Stock restoration or second-car isolation failed.");
                    }
                    catch (Exception ex) { result["error"] = ex.ToString(); result["passed"] = false; }
                    // Save progress after every arrangement so an interrupted run has evidence.
                    StopForRotation(report,result);
                    WriteReport(report);
                    if((bool?)report["stoppedForRotation"]==true)break;
                }
                var returns = new JArray(); report["returnToErie"] = returns;
                foreach (int id in (bool?)report["aborted"] == true || (bool?)report["stoppedForRotation"]==true ? Array.Empty<int>() : new[] { 43, 46, 47, 43, 0, 43 })
                {
                    if (AbortForReadiness(report, subject, control)) break;
                    Status = "Structural return-to-Erie check: " + WheelArrangement.WheelArrangementNames[id];
                    bool tender = id == 43, switched = false;
                    var row = new JObject { ["id"] = id, ["poweredTender"] = tender, ["passed"] = false }; returns.Add(row);
                    yield return WaitForConversionReady(runner);
                    if (AbortForReadiness(report, subject, control)) break;
                    try { row["rotationBefore"]=CaptureRotation(subject);switched = runner.TrySwitchStructural(id, tender); }
                    catch (Exception ex) { row["error"] = ex.ToString(); }
                    yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                    for (int frame = 0; frame < 120 && StructuralReadinessError(subject, control) == null && (!runner.BigEndCupsReady || tender && runner.TenderEffectsRoot == null); frame++) yield return null;
                    yield return new WaitForEndOfFrame();
                    if (AbortForReadiness(report, subject, control)) { row["error"] = (string)report["error"]; break; }
                    try
                    {
                        if (!switched) throw new InvalidOperationException(runner.LastConventionalError ?? "Repeated conversion refused.");
                        InspectRotation(subject,rotationBaseline,row);
                        row["presentation"] = CapturePresentation(subject, runner, id);
                        ValidatePresentation(id, tender, (JObject)row["presentation"]);
                        ValidateSteamConnections(runner.SteamConnectionReport());
                        if (!JToken.DeepEquals(controlBefore, Capture(control))) throw new InvalidOperationException("Repeated switching changed the control locomotive.");
                        row["mechanicalPassed"]=true;row["passed"]=(bool?)row["rotationPassed"]==true;
                    }
                    catch (Exception ex) { row["error"] = ex.ToString(); }
                    if(StopForRotation(report,row))break;
                }
                yield return WaitForConversionReady(runner);
                var finalRotation=new JObject();report["finalRotation"]=finalRotation;
                try{finalRotation["rotationBefore"]=CaptureRotation(subject);}
                catch(Exception ex){finalRotation["rotationBeforeError"]=ex.ToString();}
                try { if (!runner.TrySwitchStructural(10, false, nativeStock: true)) throw new InvalidOperationException("Final stock restoration refused."); }
                catch (Exception ex) { report["restoreError"] = ex.ToString(); }
                yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                bool restored = false;
                try { restored = JToken.DeepEquals(before, Capture(subject)) && JToken.DeepEquals(controlBefore, Capture(control)) && JToken.DeepEquals(tenderBaseline, CaptureTenderBogies(subject)); }
                catch (Exception ex) { report["restoreError"] = ex.ToString(); }
                report["finalMechanicalRestored"]=restored;
                bool attitude=InspectRotation(subject,rotationBaseline,finalRotation);
                report["finalAttitudeRestored"]=attitude;
                if(!attitude&&report["restoreError"]==null)report["restoreError"]=report["finalRotation"]["rotationError"];
                restored=restored&&attitude;
                report["finalStockRestored"] = restored;
                bool preferencesUnchanged = tenderPreferences.SequenceEqual(Main.settings?.poweredTenderArrangements ?? Array.Empty<int>());
                report["tenderPreferencesUnchanged"] = preferencesUnchanged;
                report["passed"] = (bool?)report["aborted"] != true && results.Count == cases.Length && results.All(r => (bool)r["passed"]) && returns.All(r => (bool)r["passed"]) && restored && preferencesUnchanged && report["restoreError"] == null;
            }
            if(CanRunBodySuite(report))
            {
                yield return RunBodyChanges(runner,subject,control,report);
                if((bool?)report["manualBodyConversionVerified"]==true)yield return RunDynamoOn(runner,subject,control,report);
            }
            report["passed"]=(bool?)report["passed"]==true&&(bool?)report["manualBodyConversionVerified"]==true;
            report["limitations"] = "Running-gear matrix plus repeated manual body conversions when preparation succeeds. Stationary only; driving, loaded pull, slip onset, audio, particles, rotation and distant/unload behaviour need manual testing.";
            WriteReport(report);
            Running = false;
            Status = (bool)report["passed"] ? "All " + cases.Length + " stationary running-gear cases, repeated Erie and manual body conversions passed. See stage2-runtime-checks.json."
                : (bool?)report["aborted"] == true ? "Structural test stopped: " + (string)report["error"] : "Structural checks failed. See stage2-runtime-checks.json and the game log.";
            Status += DynamoOnStatus(report);
            Main.Logger.Log(Status);
        }
#endif

        private static IEnumerator Run(WheelRearranger runner, TrainCar subject, TrainCar control)
        {
            var report = new JObject { ["subject"] = subject.ID, ["control"] = control.ID, ["passed"] = false };
            JObject before;
            JObject controlBefore;
            try
            {
                before = Capture(subject);
                controlBefore = Capture(control);
            }
            catch (Exception ex)
            {
                Status = "Could not capture runtime baseline: " + ex;
                Main.Logger.Log(Status);
                Running = false;
                WriteReport(new JObject { ["passed"] = false, ["error"] = Status });
                yield break;
            }
            report["before"] = before;
            report["controlBefore"] = controlBefore;
            string failure = null;
            bool converted = false;
            try { converted = runner.TrySwitchStage2((int)WheelArrangementType.s284); }
            catch (Exception ex) { failure = ex.ToString(); }
            if (!converted) failure = failure ?? "Conversion refused; check regulators, driving force and the mod log.";
            if (failure == null)
            {
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                try
                {
                    var changed = Capture(subject);
                    report["berkshire"] = changed;
                    if ((int)changed["axles"] != 7 || (int)changed["entityAxles"] != 7 ||
                        (int)changed["powered"] != 4 || (int)changed["poweredPort"] != 4)
                        throw new InvalidOperationException("Converted car/manager/port/entity axle counts disagree.");
                    if (!JToken.DeepEquals(controlBefore, Capture(control)))
                        throw new InvalidOperationException("The second locomotive's configuration changed.");
                    if (!JToken.DeepEquals(before["steam"],changed["steam"]) || !JToken.DeepEquals(before["type"],changed["type"]))
                        throw new InvalidOperationException("Steam engine or shared car type changed.");
                    if (!runner.TrySwitchStage2((int)WheelArrangementType.s282))
                        throw new InvalidOperationException("Return to stock was refused.");
                }
                catch (Exception ex) { failure = ex.ToString(); }
            }
            if (failure == null)
            {
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                try
                {
                    var restored = Capture(subject);
                    report["restored"] = restored;
                    report["controlAfter"] = Capture(control);
                    if (!JToken.DeepEquals(before, restored)) throw new InvalidOperationException("Stock configuration was not restored exactly.");
                    if (!JToken.DeepEquals(controlBefore, report["controlAfter"])) throw new InvalidOperationException("Control locomotive changed.");
                    // Repeated same-frame transitions test duplicate prevention and drift.
                    for (int i = 0; i < 10; i++)
                    {
                        if (!runner.TrySwitchStage2(11) || !runner.TrySwitchStage2(10))
                            throw new InvalidOperationException("Repeated transition failed.");
                    }
                    if (!JToken.DeepEquals(before, Capture(subject))) throw new InvalidOperationException("Repeated switching accumulated changes.");
                    if (!JToken.DeepEquals(controlBefore, Capture(control))) throw new InvalidOperationException("Repeated switching changed the control car.");
                    report["passed"] = true;
                }
                catch (Exception ex) { failure = ex.ToString(); }
            }
            try
            {
                if (runner.currentWA != WheelArrangementType.s282) runner.TrySwitchStage2(10);
                if (failure != null) report["error"] = failure;
                report["limitations"] = "Structural runtime regression only: no loaded pull, wheelslip onset, audio or visual inspection measured.";
                WriteReport(report);
                Status = failure == null ? "Runtime structural checks passed. See stage2-runtime-checks.json." : "Runtime checks failed: " + failure;
                Main.Logger.Log(Status);
            }
            finally { Running = false; }
        }

        private static JObject Capture(TrainCar car)
        {
            var sim = car.SimController;
            var shared = car.entity.GetComponentData<AdhesionControllerSystem.StaticSharedAdhesionCalculationData>();
            var friction = car.entity.GetComponentData<AdhesionControllerSystem.StaticAdhesionCalculationData>();
            var engines = sim.simFlow.OrderedSimComps.OfType<ReciprocatingSteamEngine>().ToArray();
            var engine = engines.First();
            var rotations = car.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true);
            return new JObject
            {
                ["axles"] = car.NumberOfAxles, ["entityAxles"] = shared.numOfAxles,
                ["bogies"] = new JArray(car.Bogies.Select(b => new JArray(b.Axles.Select(a => a.transform.GetInstanceID())))),
                ["powered"] = sim.poweredWheels.poweredWheels.Length, ["poweredPort"] = sim.wheelslipController.NumberOfPoweredAxles,
                ["poweredReferences"] = new JArray(sim.poweredWheels.poweredWheels.Select(w => w.GetInstanceID())),
                ["poweredStates"] = new JArray(sim.poweredWheels.poweredWheels.Select(w => (int)w.state)),
                ["forceRadius"] = sim.drivingForce.wheelRadius,
                ["tractionEnabled"] = sim.drivingForce.enabled,
                ["engineBrakingReaderBound"] = sim.wheelslipController.engineBrakingActivePort != null,
                ["rpmConstant"] = sim.tractionPortsFeeder.speedMsToWheelRpmConst,
                ["speedConstant"] = sim.tractionPortsFeeder.wheelRpmToSpeedKmhConst,
                ["animationRadii"] = new JArray(rotations.Select(r => r.wheelRadius)),
                ["circumferences"] = new JArray(rotations.Select(r => r.wheelCircumference)),
                ["slipCoefficient"] = friction.wheelslipFrictionCoef, ["slideCoefficient"] = friction.wheelSlideFrictionCoef,
                ["mass"] = car.massController.CarMass,
#if B99_ALL_STANDARD
                ["oilcups"] = CaptureOilcups(car),
                ["frontCouplingMounts"] = CaptureFrontCouplingMounts(car),
                ["cylinderCasingMeshes"] = car.GetComponent<WheelRearranger>()?.CylinderCasingMeshCount ?? 0,
                ["driverPitchPresentations"] = car.GetComponent<WheelRearranger>()?.DriverLayoutPresentationCount ?? 0,
                ["extraCoupledPitchM"] = car.GetComponent<WheelRearranger>()?.DriverLayoutExtraPitchM ?? 0f,
                ["connectingRodSpacingActive"] = car.GetComponent<WheelRearranger>()?.ConnectingRodSpacingActive == true,
                ["driverGroupRearwardM"] = car.GetComponent<WheelRearranger>()?.DriverGroupRearwardM ?? 0f,
                ["connectingRodCylinderAdvanceM"] = car.GetComponent<WheelRearranger>()?.ConnectingRodCylinderAdvanceM ?? 0f,
                ["precisionRodRetargets"] = car.GetComponent<WheelRearranger>()?.ConnectingRodSpacingRetargetCount ?? 0,
                ["articulated"] = car.GetComponent<WheelRearranger>()?.ArticulatedGeometryActive == true,
                ["engines"] = new JArray(engines.Select(e => new JObject {
                    ["eventPort"] = e.chuffEventReadOut.id, ["cylinders"] = e.numCylinders,
                    ["bore"] = e.cylinderBore, ["stroke"] = e.pistonStroke,
                    ["area"] = e.pistonArea, ["volumeLitres"] = e.cylinderVolume
                })),
#endif
                ["steam"] = new JArray(engine.numCylinders, engine.cylinderBore, engine.pistonStroke, engine.minCutoff, engine.maxCutoff),
                ["type"] = new JArray(car.carLivery.parentType.GetInstanceID(), car.carLivery.parentType.wheelRadius,
                    car.carLivery.parentType.mass, car.carLivery.parentType.WheelslipFrictionCoef)
            };
        }
#if B99_ALL_STANDARD
        internal static void ValidateSteamConnections(JObject connections)
        {
            float gap = (float)connections["maximumEndpointGapM"];
            // Newtonsoft distinguishes a string-valued null from JTokenType.Null,
            // although both serialize as null. Test the error value, not its type.
            if ((int)connections["expectedCylinders"] != (int)connections["connectedCylinders"] ||
                (int)connections["colliders"] != 0 || float.IsNaN(gap) || float.IsInfinity(gap) || gap < 0f || gap > .003f ||
                !string.IsNullOrEmpty((string)connections["error"]))
                throw new InvalidOperationException("Steam-pipe sockets, endpoint gaps or collider-free presentation are inconsistent: " + connections);
            // 3.2.0 articulated route: fixed span lengths and engaged glands.
            if ((bool?)connections["articulatedRoute"] == true)
            {
                float span = (float)connections["spanLengthErrorM"];
                var engagement = connections["minimumGlandEngagementM"];
                if (float.IsNaN(span) || span > .003f || !(connections["spans"] is JArray spans) || spans.Count == 0 ||
                    engagement != null && engagement.Type != JTokenType.Null && (float)engagement <= 0f)
                    throw new InvalidOperationException("Articulated steam spans changed length or a gland disengaged: " + connections);
            }
        }

        private static JObject CaptureFrontCouplingMounts(TrainCar car)
        {
            var visual = car.frontCoupler?.visualCoupler;
            JToken Position(Transform mount) => mount == null ? JValue.CreateNull()
                : new JArray(mount.localPosition.x, mount.localPosition.y, mount.localPosition.z);
            return new JObject { ["chain"] = Position(visual?.chain), ["hoses"] = Position(visual?.hoses) };
        }

        private static JObject CaptureOilcups(TrainCar car)
        {
            var providers = car.GetComponent<DV.Util.PositionSyncProviderController>()?.entries;
            var external = car.loadedExternalInteractables;
            if (external == null) return new JObject { ["externalLoaded"] = false };
            // The native six only; big-end cups added by this mod are checked separately.
            var all = external.GetComponent<DV.Simulation.Controllers.OilingPointsPortController>()?.entries;
            var cups = all?.Where(c => c != null && !WheelRearranger.IsBigEndCup(c.transform)).ToArray();
            if (providers == null || cups == null || cups.Length != 6)
                throw new InvalidOperationException("Native six-cup oiling setup is missing.");
            return new JObject { ["externalLoaded"] = true, ["cups"] = new JArray(cups.Select(c => {
                var consumer = B99Oilcups.ConsumerFor(c);
                if (consumer == null || providers.Count(p => p != null && p.syncTag == consumer.syncTag && p.transform == consumer.providerTransform) != 1)
                    throw new InvalidOperationException("Oilcup has lost its unique native position binding.");
                return new JObject { ["id"] = c.GetInstanceID(), ["tag"] = consumer.syncTag,
                    ["provider"] = consumer.providerTransform.GetInstanceID(),
                    ["refillPort"] = c.refillPortId, ["flowPort"] = c.refillingFlowNormalizedPortId };
            })) };
        }
#endif
    }
}
#endif
