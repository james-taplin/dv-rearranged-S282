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
        private BodyLengthLayout BodyLayout => loco?.GetComponent<BodyLengthRestoration>()?.Layout;
        internal bool TrySwitchBodyLength(int id)
        {
            requestBodyLength=true;
            BodyLengthTender tender=null;
            BodyBoilerPhysics.Change physics=null;
            int previous=(int)currentWA;
            bool hadBody=GetComponent<BodyLengthRestoration>()?.Committed==true;
            bool hadMass=GetComponent<BodyMassPhysics>()?.Enabled==true;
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
                var recipe=BodyLengthLayout.ForManual(id);tender=BodyLengthTender.Begin(car,recipe?.DeltaM??0f);
                BodyMassPhysics.For(car).Enable();
                bool applied=TrySwitchStage2(id);
                if(!applied)throw new InvalidOperationException(string.IsNullOrWhiteSpace(LastConventionalError)?"Arrangement "+id+" could not be applied; inspect the preceding conversion exception.":LastConventionalError);
                physics?.Apply();
                tender?.Commit();
                MultiplayerSync.OnApplied(car,id);
                MultiplayerSync.PhysicalCommitted(car);
                return applied;
            }
            catch(Exception ex)
            {
                // Attempt every independent rollback, retaining the initiating
                // exception even when cleanup itself fails.
                var failures=new List<Exception>{ex};
                void Rollback(Action action){try{action();}catch(Exception failure){failures.Add(failure);}}
                Rollback(()=>physics?.Rollback());Rollback(()=>tender?.Rollback());
                Rollback(()=>GetComponent<BodyMassPhysics>()?.SetEnabled(hadMass));
                if(tender!=null&&((int)currentWA!=previous||(GetComponent<BodyLengthRestoration>()?.Committed==true)!=hadBody))
                {
                    requestBodyLength=hadBody;
                    Rollback(()=>{if(!TrySwitchStage2(previous))throw new InvalidOperationException("Original body/arrangement restoration failed: "+LastConventionalError);});
                }
                Exception failure=failures.Count==1?ex:new AggregateException("Body conversion and rollback failed; reload before further conversion.",failures);
                if(failures.Count>1)conventionalFault=true;
                LastConventionalError=ConversionErrorMessage(failure);
                Main.Logger.LogException("Attached-tender body conversion "+previous+" -> "+id+" refused",failure);return false;
            }
            finally{tender?.Dispose();requestBodyLength=false;}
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
