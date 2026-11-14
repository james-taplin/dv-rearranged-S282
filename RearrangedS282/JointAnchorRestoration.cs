#if B99_ALL_STANDARD
using UnityEngine;
namespace RearrangedS282
{
    internal static class JointAnchorRestoration
    {
        // PhysX recaptures the joint frame even when the auto-configure flag is
        // assigned its current value. Preserve the reference pose on no-op restores.
        internal static void Restore(Joint joint,Vector3 anchor,Vector3 connected,bool auto)
        {
            bool moveAnchor=(joint.anchor-anchor).sqrMagnitude>1e-12f;
            bool moveConnected=(joint.connectedAnchor-connected).sqrMagnitude>1e-12f;
            if(moveAnchor||moveConnected)
            {
                if(joint.autoConfigureConnectedAnchor)joint.autoConfigureConnectedAnchor=false;
                if(moveAnchor)joint.anchor=anchor;
                if(moveConnected)joint.connectedAnchor=connected;
            }
            if(joint.autoConfigureConnectedAnchor!=auto)joint.autoConfigureConnectedAnchor=auto;
        }
    }
}
#endif
