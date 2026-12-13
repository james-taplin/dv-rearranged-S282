#if B99_ALL_STANDARD
using System;

namespace RearrangedS282
{
    // A straight line per engine in body (z,x), sharing one lateral coordinate
    // at each pin. Minimise squared rail error at the actual powered axles.
    // Each sample touches only two neighbouring nodes, so the normal equations
    // are tridiagonal. Reuse the storage across frames.
    internal sealed class ArticulatedRailFit
    {
        private readonly float[] z, diagonal, upper, x;

        internal ArticulatedRailFit(params float[] stations)
        {
            z = stations;
            diagonal = new float[z.Length];
            upper = new float[z.Length];
            x = new float[z.Length];
        }

        internal void Clear()
        {
            Array.Clear(diagonal, 0, z.Length);
            Array.Clear(upper, 0, z.Length);
            Array.Clear(x, 0, z.Length);
        }

        internal void Sample(int engine, float station, float lateral)
        {
            int i = engine;
            float b = (station - z[i]) / (z[i + 1] - z[i]);
            float a = 1f - b;
            diagonal[i] += a * a;
            diagonal[i + 1] += b * b;
            upper[i] += a * b;
            x[i] += a * lateral;
            x[i + 1] += b * lateral;
        }

        internal bool Solve()
        {
            for (int i = 0; i < z.Length; i++)
            {
                if (i > 0)
                {
                    float factor = upper[i - 1] / diagonal[i - 1];
                    diagonal[i] -= factor * upper[i - 1];
                    x[i] -= factor * x[i - 1];
                }
                if (!(diagonal[i] > 1e-6f)) return false;
            }
            for (int i = z.Length - 1; i >= 0; i--)
            {
                if (i + 1 < z.Length) x[i] -= upper[i] * x[i + 1];
                x[i] /= diagonal[i];
                // Reject incomplete track samples and discontinuities at switches.
                if (!(Math.Abs(x[i]) < 1.5f)) return false;
                if (i + 1 < z.Length && !(Math.Abs(Sine(i)) < .35f)) return false;
            }
            return true;
        }

        internal float Lateral(int node) => x[node];
        internal float Sine(int engine) => (x[engine + 1] - x[engine]) / (z[engine + 1] - z[engine]);
    }
}
#endif
