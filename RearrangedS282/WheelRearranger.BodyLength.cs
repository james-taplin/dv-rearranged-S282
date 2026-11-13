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
            int previous=(int)currentWA;
            bool hadBody=GetComponent<BodyLengthRestoration>()?.Committed==true;
            try
            {
                var car=GetComponent<TrainCar>();
                if(BodyLengthPresets.TryGetInitialTest(id,out _)||car.GetComponent<BodyLengthRestoration>()?.Committed==true)
                {var recipe=BodyLengthLayout.ForManual(id);tender=BodyLengthTender.Begin(car,recipe?.DeltaM??0f);}
                bool applied=TrySwitchStage2(id);
                tender?.Commit();return applied;
            }
            catch(Exception ex)
            {
                tender?.Rollback();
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
