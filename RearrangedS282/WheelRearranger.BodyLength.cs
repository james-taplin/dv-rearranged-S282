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
            try{return TrySwitchStage2(id);}finally{requestBodyLength=false;}
        }
        private void FinishBodyFittings(BodyLengthPresentation owner,BodyLengthLayout layout)
        {
            owner.Finish(loco,layout);
            BodyLengthRestoration.CompletePresentation(loco,layout.Arrangement);
        }
    }
}
#endif
