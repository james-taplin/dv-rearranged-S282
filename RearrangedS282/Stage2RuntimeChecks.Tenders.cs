#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.ThingTypes;
using LocoSim.Resources;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace RearrangedS282
{
    // Tender sweep (James, 5 Dec 2026): every arrangement through every tender
    // choice on the radio's body path, as a player applies them: Short, Venti,
    // Powered where the arrangement supports it, then Regular. Swaps replace the
    // tender vehicle. It has its own settings button and report
    // (stage2-runtime-checks-tenders.json), apart from the full structural test,
    // and restores the starting arrangement and tender choice at the end (the
    // tender car gets a new ID).
    internal static partial class Stage2RuntimeChecks
    {
        internal static Settings.TenderChoice[] TenderSweepChoices(int id)
        {
            var choices=new List<Settings.TenderChoice>{Settings.TenderChoice.Short,Settings.TenderChoice.Venti};
            if(PoweredTenderPolicy.Supports(id))choices.Add(Settings.TenderChoice.Powered);
            choices.Add(Settings.TenderChoice.Regular);
            return choices.ToArray();
        }

        // James, 16 Dec 2026: after every tender swap the sweep waits until the locomotive and the
        // new tender have both stopped (ReadinessError's 0.01 m/s and 0.01 rad/s) and stayed stopped
        // for half a second, up to 30 s, before anything is measured. The conversion wait's 3 s
        // deadline let a heavy Venti still be rolling when the oil cups were read.
        private const float TenderRestSeconds=.5f,TenderRestTimeoutSeconds=30f;
        private static IEnumerator WaitForTenderRest(TrainCar subject,TrainCar control)
        {
            float deadline=Time.realtimeSinceStartup+TenderRestTimeoutSeconds,still=0f;
            while(still<TenderRestSeconds&&Time.realtimeSinceStartup<deadline&&StructuralReadinessError(subject,control)==null)
            {
                yield return new WaitForFixedUpdate();
                still=BodyLengthTender.ReadinessError(subject)==null&&!BodyLengthTender.CouplingSettling(subject)?still+Time.fixedDeltaTime:0f;
            }
        }

        internal static string ExpectedTenderLivery(Settings.TenderChoice choice)=>
            choice==Settings.TenderChoice.Short?BodyLengthTender.ShortLivery:
            choice==Settings.TenderChoice.Venti?BodyLengthTender.LongLivery:BodyLengthTender.RegularLivery;

        private static Settings.TenderChoice CurrentTenderChoice(TrainCar subject,WheelRearranger runner)
        {
            if(runner.PoweredTenderSelected)return Settings.TenderChoice.Powered;
            string livery=subject.rearCoupler?.coupledTo?.train?.carLivery?.id;
            return livery==BodyLengthTender.ShortLivery?Settings.TenderChoice.Short:
                livery==BodyLengthTender.LongLivery?Settings.TenderChoice.Venti:Settings.TenderChoice.Regular;
        }

        private static float? TenderAmount(TrainCar tender,ResourceContainerType type)
        {
            var container=tender?.SimController?.resourceContainerController?.GetResourceContainer(type);
            return container==null?(float?)null:container.amountReadOut.Value;
        }

        private static float? TenderCapacity(TrainCar tender,ResourceContainerType type)=>
            tender?.SimController?.resourceContainerController?.GetResourceContainer(type)?.capacity;

        private static JObject CaptureTenderVehicle(TrainCar subject)
        {
            var near=subject.rearCoupler?.coupledTo;var tender=near?.train;
            if(tender==null)return new JObject{["attached"]=false};
            return new JObject{["attached"]=true,["id"]=tender.ID,["livery"]=tender.carLivery?.id,
                ["frontCoupled"]=near==tender.frontCoupler,
                ["hose"]=subject.rearCoupler.GetAirHoseConnectedTo()==near&&near.GetAirHoseConnectedTo()==subject.rearCoupler,
                ["rearFree"]=!tender.rearCoupler.IsCoupled()&&tender.rearCoupler.rigidCJ==null,
                ["derailed"]=tender.derailed,
                ["bogiesReady"]=tender.Bogies.Length==2&&tender.Bogies.All(b=>b!=null&&b.fullyInitialized&&b.rb!=null&&b.track!=null&&!b.HasDerailed),
                ["water"]=TenderAmount(tender,ResourceContainerType.WATER),["waterCapacity"]=TenderCapacity(tender,ResourceContainerType.WATER),
                ["coal"]=TenderAmount(tender,ResourceContainerType.COAL),["coalCapacity"]=TenderCapacity(tender,ResourceContainerType.COAL)};
        }

        internal static void ValidateTenderVehicle(Settings.TenderChoice choice,JObject before,JObject after)
        {
            if((bool?)after["attached"]!=true||(bool?)after["frontCoupled"]!=true)
                throw new InvalidOperationException("No tender is coupled front-first behind the locomotive.");
            if((string)after["livery"]!=ExpectedTenderLivery(choice))
                throw new InvalidOperationException("The attached tender is "+(string)after["livery"]+", expected "+ExpectedTenderLivery(choice)+".");
            if((bool?)after["hose"]!=true)throw new InvalidOperationException("The locomotive-tender air hoses are not connected.");
            if((bool?)after["rearFree"]!=true)throw new InvalidOperationException("The tender's rear coupler is not free.");
            if((bool?)after["derailed"]!=false||(bool?)after["bogiesReady"]!=true)
                throw new InvalidOperationException("The tender's bogies are derailed, off the track or not initialised.");
            bool swapped=(string)before["livery"]!=(string)after["livery"];
            if(swapped==((string)before["id"]==(string)after["id"]))
                throw new InvalidOperationException(swapped?"The tender livery changed but the vehicle did not.":"The tender vehicle changed without a livery change.");
            if(!swapped)return;
            foreach(var (amount,capacity) in new[]{("water","waterCapacity"),("coal","coalCapacity")})
            {
                float? was=(float?)before[amount],now=(float?)after[amount],cap=(float?)after[capacity];
                if(!was.HasValue||!now.HasValue||!cap.HasValue)throw new InvalidOperationException("Tender "+amount+" readout is missing.");
                float expected=cap.Value; // mod-supplied tenders arrive full
                if(Mathf.Abs(now.Value-expected)>Mathf.Max(1f,expected*.01f))
                    throw new InvalidOperationException($"Tender {amount} {now.Value:F1} after the swap; expected {expected:F1} (was {was.Value:F1}, capacity {cap.Value:F1}).");
            }
        }

        internal static string TenderSweepCount(JObject report)
        {
            var sweep=report["tenderSweep"] as JObject;
            int done=(sweep?["changes"] as JArray)?.Count(r=>(bool?)r["passed"]==true)??0;
            return done+"/"+((int?)sweep?["expectedChanges"]??0);
        }

        private static IEnumerator RunTenderSuite(WheelRearranger runner,TrainCar subject,TrainCar control)
        {
            var report=new JObject{["version"]=Main.RunningVersion,["mode"]="tender sweep",["subject"]=subject.ID,["control"]=control.ID,["passed"]=false};
            yield return RunTenderSweep(runner,subject,control,report);
            report["passed"]=(bool?)report["aborted"]!=true&&(bool?)report["tenderSweep"]?["verified"]==true;
            WriteReport(report);
            Running=false;
            Status=((bool)report["passed"]?"Tender sweep passed":(bool?)report["aborted"]==true?"Tender sweep stopped: "+(string)report["error"]:
                "Tender sweep failed; see stage2-runtime-checks-tenders.json and the game log")+" ("+TenderSweepCount(report)+" changes).";
            Main.Logger.Log(Status);
        }

        private static IEnumerator RunTenderSweep(WheelRearranger runner,TrainCar subject,TrainCar control,JObject report)
        {
            var sweep=new JObject{["ran"]=true,["verified"]=false};report["tenderSweep"]=sweep;
            var rows=new JArray();sweep["changes"]=rows;
            var ids=Enumerable.Range(0,WheelArrangement.SupportedCount).Where(InRun).ToArray();
            int expected=ids.Sum(id=>TenderSweepChoices(id).Length);sweep["expectedChanges"]=expected;
            sweep["sequence"]="Each arrangement ascending through Short, Venti, Powered (where supported) and Regular on the radio body path; then the starting arrangement and tender.";
            int original=(int)runner.currentWA;var originalChoice=CurrentTenderChoice(subject,runner);
            sweep["original"]=new JObject{["arrangement"]=original,["tender"]=originalChoice.ToString(),["vehicle"]=CaptureTenderVehicle(subject)};
            JObject controlBefore=null;bool prepared=false;
            try
            {
                var types=Globals.G?.Types;
                foreach(var livery in new[]{BodyLengthTender.ShortLivery,BodyLengthTender.LongLivery})
                    if(types==null||!types.TryGetLivery(livery,out _))throw new InvalidOperationException("Tender pack "+livery+" is not loaded; install S282T Short and S282T Long.");
                if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                controlBefore=Capture(control);prepared=true;
            }
            catch(Exception ex){sweep["preflightError"]=ex.ToString();}
            bool stop=!prepared;
            foreach(int id in ids)
            {
                if(stop)break;
                foreach(var choice in TenderSweepChoices(id))
                {
                    Status="Tender sweep "+(rows.Count+1)+"/"+expected+": "+WheelArrangement.WheelArrangementNames[id]+" + "+choice;
                    var row=new JObject{["from"]=(int)runner.currentWA,["id"]=id,["tender"]=choice.ToString(),["passed"]=false};rows.Add(row);
                    var ready=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                    while(ready.MoveNext())yield return ready.Current;
                    bool switched=false;
                    try
                    {
                        if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                        row["before"]=CaptureTenderVehicle(subject);
                        switched=runner.TrySwitchStructuralBodyTender(id,choice);
                        if(!switched)throw new InvalidOperationException(runner.LastConventionalError??"Tender sweep conversion refused.");
                    }
                    catch(Exception ex){row["error"]=ex.ToString();}
                    if(switched)
                    {
                        // Fresh bogies set up their rigidbodies in Bogie.Start; let the car settle.
                        yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                        for(int frame=0;frame<120&&StructuralReadinessError(subject,control)==null&&
                            (!runner.BigEndCupsReady||(bool?)CaptureTenderVehicle(subject)["bogiesReady"]!=true||
                             choice==Settings.TenderChoice.Powered&&runner.TenderEffectsRoot==null);frame++)yield return null;
                        for(float until=Time.realtimeSinceStartup+15f;BodyLengthTender.CouplingSettling(subject)&&Time.realtimeSinceStartup<until&&
                            StructuralReadinessError(subject,control)==null;)yield return null;
                        var settled=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                        while(settled.MoveNext())yield return settled.Current;
                        var rest=WaitForTenderRest(subject,control);
                        while(rest.MoveNext())yield return rest.Current;
                        try
                        {
                            if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                            if((int)runner.currentWA!=id)throw new InvalidOperationException("The arrangement is "+(int)runner.currentWA+" after the tender sweep conversion.");
                            row["after"]=CaptureTenderVehicle(subject);ValidateTenderVehicle(choice,(JObject)row["before"],(JObject)row["after"]);
                            // Newtonsoft stores a null string as a String-typed JValue, so test the string itself.
                            var tenderReadiness=BodyLengthTender.ReadinessError(subject);row["tenderReadiness"]=tenderReadiness;
                            if(tenderReadiness!=null)throw new InvalidOperationException("Tender has not come to rest: "+tenderReadiness);
                            row["bodyPhysics"]=runner.CaptureBodyPhysics();ValidateBodyPhysics(id,(JObject)row["bodyPhysics"]);
                            row["presentation"]=CapturePresentation(subject,runner,id);
                            ValidatePresentation(id,choice==Settings.TenderChoice.Powered,(JObject)row["presentation"]);
                            if(!JToken.DeepEquals(controlBefore,Capture(control)))throw new InvalidOperationException("The tender sweep changed the control locomotive.");
                            row["passed"]=true;
                        }
                        catch(Exception ex){row["error"]=ex.ToString();}
                    }
                    WriteReport(report);
                    if((bool?)row["passed"]!=true){stop=true;break;}
                }
            }
            // Restore the starting arrangement and tender choice, including after a failure.
            bool restored=false;
            if(prepared)
            {
                var restoreReady=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                while(restoreReady.MoveNext())yield return restoreReady.Current;
                try
                {
                    if(!runner.TrySwitchStructuralBodyTender(original,originalChoice))throw new InvalidOperationException(runner.LastConventionalError??"Tender sweep restoration refused.");
                }
                catch(Exception ex){sweep["restoreError"]=ex.ToString();}
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                for(int frame=0;frame<120&&StructuralReadinessError(subject,control)==null&&(bool?)CaptureTenderVehicle(subject)["bogiesReady"]!=true;frame++)yield return null;
                var settled=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                while(settled.MoveNext())yield return settled.Current;
                var restoreRest=WaitForTenderRest(subject,control);
                while(restoreRest.MoveNext())yield return restoreRest.Current;
                try
                {
                    var vehicle=CaptureTenderVehicle(subject);sweep["restored"]=vehicle;
                    if(sweep["restoreError"]==null)
                    {
                        ValidateBodyPhysics(original,runner.CaptureBodyPhysics());
                        restored=(int)runner.currentWA==original&&CurrentTenderChoice(subject,runner)==originalChoice&&
                            (string)vehicle["livery"]==(string)sweep["original"]["vehicle"]["livery"]&&(bool?)vehicle["hose"]==true&&
                            (bool?)vehicle["bogiesReady"]==true&&JToken.DeepEquals(controlBefore,Capture(control));
                    }
                }
                catch(Exception ex){if(sweep["restoreError"]==null)sweep["restoreError"]=ex.ToString();}
            }
            sweep["restoredStart"]=restored;
            sweep["verified"]=prepared&&rows.Count==expected&&rows.All(r=>(bool?)r["passed"]==true)&&restored;
            sweep["limitations"]="Stationary radio body path only. A swapped tender is a new vehicle with a new ID; the original tender car is not kept. Driving, the rear lamp and save/reload need manual checks.";
            WriteReport(report);
        }
    }
}
#endif
