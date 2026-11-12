#if B99_ALL_STANDARD
using System.Collections.Generic;
using LocoSim.Implementations;
using UnityEngine;
namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Final authored barrel-height scale, recorded by the existing casing
        // mapper. Covers/cap lengths do not establish a different piston stroke.
        private readonly Dictionary<Transform,float> workingBoreScales=new Dictionary<Transform,float>();
        private void RecordWorkingBoreScale(MeshFilter filter,float scale)
        {
            Transform root=articulatedFrontRoot??transform;
            if(articulatedMiddleRoot!=null&&filter.transform.IsChildOf(articulatedMiddleRoot))root=articulatedMiddleRoot;
            if(articulatedRearRoot!=null&&filter.transform.IsChildOf(articulatedRearRoot))root=articulatedRearRoot;
            workingBoreScales[root]=scale;
        }
        private float WorkingBoreScale(ReciprocatingSteamEngine engine)
        {
            Transform root=articulatedFrontRoot??transform;
            if(engine==articulatedSimulation?.RearEngine)root=articulatedRearRoot;
            else if(engine==articulatedSimulation?.MiddleEngine)root=articulatedMiddleRoot;
            return root!=null&&workingBoreScales.TryGetValue(root,out var scale)?scale:1f;
        }
    }
}
#endif
