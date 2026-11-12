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
        private float BodyFrontExtension => BodyLayout?.Delta??0f;
        internal bool TrySwitchBodyLength(int id)
        {
            requestBodyLength=true;
            try{return TrySwitchStage2(id);}finally{requestBodyLength=false;}
        }
        private void ApplyShortBodyGear(int id)
        {
            float delta=BodyFrontExtension;
            if(delta==0||id==39)return;
            foreach(var part in new[]{firstFrontAxle,secondFrontAxle,firstFrontAxleSupport,firstFrontAxleSupportLOD,secondFrontAxleSupport,secondFrontAxleSupportLOD})
                if(part!=null)part.position+=transform.TransformVector(Vector3.forward*delta);
            if(id==46)return; // Engine groups already consume the extended front datum.
            foreach(string lod in new[]{"Static_LOD0","Static_LOD1"})
            {
                var root=transform.Find("LocoS282A_Body/"+lod)?.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                if(root==null)throw new InvalidOperationException("Short-body cylinder LOD is unavailable.");
                foreach(string name in new[]{"s282a_cylinder_l","s282a_cylinder_r","s282a_cylinder_cocks","s282a_crosshead_guide_l","s282a_crosshead_guide_r","s282a_dry_pipe_l","s282a_dry_pipe_r"})
                {
                    var part=root.Find(name);if(part==null)throw new InvalidOperationException("Short-body engine fitting is missing: "+name);
                    part.position+=transform.TransformVector(Vector3.forward*delta);
                    if(id==36&&(name.Contains("crosshead_guide")||name.Contains("dry_pipe")))part.gameObject.SetActive(false);
                }
            }
            foreach(string path in FourteenParticleHolders)
            {var part=transform.Find(path);if(part!=null)part.position+=transform.TransformVector(Vector3.forward*delta);}
        }
        private void FinishBodyFittings(BodyLengthPresentation owner,BodyLengthLayout layout)
        {
            foreach(string lod in new[]{"Static_LOD0","Static_LOD1"})
            {
                var root=transform.Find("LocoS282A_Body/"+lod).Cast<Transform>().First(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                if(layout.RaisedReservoirs){owner.RaisedReservoirs(loco,root,layout);owner.NormalizeShortCompressor(root);}
                foreach(string name in new[]{"s282a_air_pump","s282a_air_pump_input_pipe"})owner.Move(loco,root.Find(name),layout.Delta);
                owner.ReservoirPipe(loco,root.Find("s282a_air_pump_output_pipe"),layout.Delta);
            }
            owner.Finish(loco,layout);
            BodyLengthRestoration.CompletePresentation(loco,layout.Arrangement);
        }
    }
}
#endif
