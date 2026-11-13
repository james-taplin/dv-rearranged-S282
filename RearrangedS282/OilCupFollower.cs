#if B99_ALL_STANDARD
using DV.Util;
using UnityEngine;
namespace RearrangedS282
{
    // Native/Franklin/Stirling presentation can write the bearing after the
    // normal position-sync pass. Follow the final pose, including tender motion.
    [DefaultExecutionOrder(32030)]
    internal sealed class OilCupFollower : MonoBehaviour
    {
        internal PositionSyncConsumer Consumer;
        private void LateUpdate(){if(Consumer!=null&&Consumer.providerTransform!=null)Consumer.Sync();}
    }
}
#endif
