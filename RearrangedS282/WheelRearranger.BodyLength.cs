#if B99_ALL_STANDARD
using System;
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
                if(!S282Target.IsNormal(car)||MultiplayerSync.InSession)throw new InvalidOperationException("Fleet body/physics conversion requires a normal S282 in single player.");
                if(BodyPhysicsProfile.PilotOffset(id)!=BodyPhysicsProfile.PilotOffset(previous)&&
                    (car.frontCoupler.IsCoupled()||car.frontCoupler.rigidCJ!=null||car.frontCoupler.hoseAndCock?.IsHoseConnected==true))
                    throw new InvalidOperationException("Keep the locomotive's front coupling free when changing to or from a layout with its pilot moved.");
                physics=BodyBoilerPhysics.Prepare(car,id);
                var recipe=BodyLengthLayout.ForManual(id);tender=BodyLengthTender.Begin(car,recipe?.DeltaM??0f);
                BodyMassPhysics.For(car).Enable();
                bool applied=TrySwitchStage2(id);
                if(!applied)throw new InvalidOperationException(LastConventionalError??"The arrangement could not be applied.");
                physics?.Apply();
                tender?.Commit();return applied;
            }
            catch(Exception ex)
            {
                physics?.Rollback();tender?.Rollback();GetComponent<BodyMassPhysics>()?.SetEnabled(hadMass);
                if(tender!=null&&((int)currentWA!=previous||(GetComponent<BodyLengthRestoration>()?.Committed==true)!=hadBody))
                {
                    requestBodyLength=hadBody;
                    if(!TrySwitchStage2(previous))
                    {conventionalFault=true;Main.Logger.Error("The original body/arrangement could not be restored after a tender placement failure; reload before further conversion.");}
                }
                LastConventionalError=ex.Message;Main.Logger.LogException("Attached-tender body conversion refused",ex);return false;
            }
            finally{tender?.Dispose();requestBodyLength=false;}
        }
        private void FinishBodyFittings(BodyLengthPresentation owner,BodyLengthLayout layout)
        {
            owner.Finish(loco,layout);
            BodyLengthRestoration.CompletePresentation(loco,layout.Arrangement);
        }
    }
}
#endif
