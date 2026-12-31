#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private bool requestBodyLength;
        private bool? restorePoweredTender;
        private BodyLengthLayout BodyLayout => loco?.GetComponent<BodyLengthRestoration>()?.Layout;
        internal bool TrySwitchBodyLength(int id, bool selectTender = false) => ApplyBodyLength(id, selectTender);
        // The native 2-8-2 and native tender whatever the settings say.
        internal bool TrySwitchNativeTender() => ApplyBodyLength((int)WheelArrangementType.s282, true, true);
        internal bool TrySwitchRadioArrangement(int id) => ApplyBodyLength(id, true);

        private bool ApplyBodyLength(int id, bool selectTender, bool nativeTender = false)
        {
            requestBodyLength=true;
            if(nativeTender)restorePoweredTender=false;
            BodyLengthTender tender=null;
            TenderReplacement replacement=null;
            BodyBoilerPhysics.Change physics=null;
            int previous=(int)currentWA;
            bool previousPoweredTender=PoweredTenderSelected;
            bool switched=false;
            bool independent=false;
            bool hadBody=GetComponent<BodyLengthRestoration>()?.Committed==true;
            bool hadMass=GetComponent<BodyMassPhysics>()?.Enabled==true;
            var controls=CabControlTrace.Take(GetComponent<TrainCar>());
            try
            {
                var car=GetComponent<TrainCar>();
                if(!S282Target.CanModify(car)||MultiplayerSync.IsClient)throw new InvalidOperationException("Body/physics conversion requires an eligible S282 and host authority.");
                string networkReadiness=MultiplayerSync.PhysicalChangeReadiness(car);
                if(networkReadiness!=null)throw new InvalidOperationException(networkReadiness);
                // Reject broken required contacts before tender relocation, mass
                // activation or restoration of the previously usable body.
                BodyLengthPhysical.Preflight(car);
                if(BodyPhysicsProfile.PilotOffset(id)!=BodyPhysicsProfile.PilotOffset(previous)&&
                    (car.frontCoupler.IsCoupled()||car.frontCoupler.rigidCJ!=null||car.frontCoupler.hoseAndCock?.IsHoseConnected==true))
                    throw new InvalidOperationException("Keep the locomotive's front coupling free when changing to or from a layout with its pilot moved.");
                physics=BodyBoilerPhysics.Prepare(car,id);
                var recipe=BodyLengthLayout.ForManual(id);
                float delta=recipe?.DeltaM??0f;
                bool tank=WheelArrangement.IsTank(id);
                bool wasTank=WheelArrangement.IsTank(previous) || WheelArrangement.IsTank(BodyLayout?.Arrangement ?? -1);
                if((tank||wasTank)&&MultiplayerSync.InSession)
                    throw new InvalidOperationException("The tank engine requires single player.");
                independent=wasTank && BodyLengthDimensions.IsUncoupled(car);
                if(wasTank&&!independent)throw new InvalidOperationException("Detach both ends and hoses before changing a tank engine.");
                if(!independent)tender=BodyLengthTender.Begin(car,delta);
                var source=tank&&!wasTank?car.rearCoupler.coupledTo.train:null;
                if(tank)TankSupplies.For(car).Check(source);
                if(selectTender&&!tank&&!independent)
                {
                    var choice=Main.settings?.TenderFor(id)??Settings.TenderChoice.Regular;
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
                    if(Stage2RuntimeChecks.Running&&structuralTenderChoice.HasValue)choice=structuralTenderChoice.Value;
#endif
                    if(nativeTender)choice=Settings.TenderChoice.Regular;
                    replacement=TenderReplacement.Prepare(car,choice,tender,delta);
                }
                BodyMassPhysics.For(car).Enable();
                switched=TrySwitchStage2(id);
                if(!switched)throw new InvalidOperationException(string.IsNullOrWhiteSpace(LastConventionalError)?"Arrangement "+id+" could not be applied; inspect the preceding conversion exception.":LastConventionalError);
                physics?.Apply();
                tender?.Commit();
                replacement?.Apply();
                MultiplayerSync.OnApplied(car,id);
                MultiplayerSync.PhysicalCommitted(car);
                replacement?.Complete();
                if(tank)TankSupplies.For(car).Activate(source);
                else if(wasTank)car.GetComponent<TankSupplies>()?.Suspend();
                return true;
            }
            catch(Exception ex)
            {
                // Attempt every independent rollback, retaining the initiating
                // exception even when cleanup itself fails.
                var failures=new List<Exception>{ex};
                void Rollback(Action action){try{action();}catch(Exception failure){failures.Add(failure);}}
                Rollback(()=>replacement?.RemoveReplacement());
                Rollback(()=>physics?.Rollback());Rollback(()=>tender?.Rollback());
                Rollback(()=>replacement?.RestoreConnection(tender));
                Rollback(()=>GetComponent<BodyMassPhysics>()?.SetEnabled(hadMass));
                if((tender!=null||independent)&&((int)currentWA!=previous||(GetComponent<BodyLengthRestoration>()?.Committed==true)!=hadBody||
                    switched&&replacement!=null))
                {
                    requestBodyLength=hadBody;
                    restorePoweredTender=previousPoweredTender;
                    Rollback(()=>{if(!TrySwitchStage2(previous))throw new InvalidOperationException("Original body/arrangement restoration failed: "+LastConventionalError);
                        if(WheelArrangement.IsTank(previous))TankSupplies.For(GetComponent<TrainCar>()).Activate(null);});
                }
                Exception failure=failures.Count==1?ex:new AggregateException("Body conversion and rollback failed; reload before further conversion.",failures);
                if(failures.Count>1)conventionalFault=true;
                LastConventionalError=ConversionErrorMessage(failure);
                Main.Logger.LogException("Attached-tender body conversion "+previous+" -> "+id+" refused",failure);return false;
            }
            finally
            {
                tender?.Dispose();requestBodyLength=false;restorePoweredTender=null;
                var traced=GetComponent<TrainCar>();
                string context=$"body conversion {(WheelArrangementType)previous} -> {(WheelArrangementType)id}";
                CabControlTrace.Report(traced,controls,context,false);
                BodyLengthCab.MarkConversion(traced);
                if(isActiveAndEnabled&&traced!=null)StartCoroutine(CabControlTrace.Follow(traced,controls,context));
            }
        }
        // The cab's move on a lengthened/shortened boiler, for the reach rod's cab end (HiddenLinkages).
        partial void ReadCabShift(ref float shift) { shift = BodyLayout?.RearShift ?? 0f; }
        private void FinishBodyFittings(BodyLengthPresentation owner,BodyLengthLayout layout)
        {
            owner.Finish(loco,layout);
            BodyLengthRestoration.CompletePresentation(loco,layout.Arrangement);
        }
    }
}
#endif
