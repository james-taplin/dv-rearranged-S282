using System;

namespace RearrangedS282
{
    // Approved 13 November fleet map. Dry-mass calibration awaits reference
    // measurements; these dimensions do not invent machinery or steel masses.
    internal static class BodyPhysicsProfile
    {
        internal const int Revision = 1;
        private static readonly float[] deltas = {
            -1f,-1f,-.5f,-1f,-.5f,0f,-.5f,0f,.5f,-.5f,0f,.5f,0f,.5f,1f,0f, // 0..15
            .5f,1f,.5f,1f,1.5f,1f,1f,1.5f,1f,1.5f,1.5f,2f,2f,2f,2f,0f,  // 16..31
            1f,0f,-1f,-1f,-2f,1f,0f,2f,0f,2f,1.5f,2f,-.5f,.5f,2f,1f,1f,-.5f,2f
        };
        internal static float Delta(int id)
        {
            if (!WheelArrangement.IsSupportedId(id) || id >= deltas.Length)
                throw new ArgumentOutOfRangeException(nameof(id));
            return deltas[id];
        }
        internal static float PilotOffset(int id)
            => id==6||id==7||id==8||id==18||id==19||id==20||id==27 ? -.47f : 0f;
        internal static bool NeedsBody(int id) => Delta(id)!=0f || PilotOffset(id)!=0f;
        internal static float VolumeLitres(float diameter,float length,float capacityMultiplier)
        {
            Positive(diameter);Positive(length);Positive(capacityMultiplier);
            float radius=diameter*.5f;
            return (float)Math.PI*radius*radius*length*capacityMultiplier*1000f;
        }
        private static void Positive(float value)
        {if(float.IsNaN(value)||float.IsInfinity(value)||value<=0f)throw new ArgumentOutOfRangeException(nameof(value));}
    }
}
