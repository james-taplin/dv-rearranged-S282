using System;

namespace RearrangedS282
{
    // Other mods' Car Changer body add-ons (Cruzer's Loco Tweaks 1.1.0/1.2.2, S282 Extra Lamps) are
    // modelled against the stock boiler. On the wide-boiler arrangements (Turbine, Fat Fellow) the
    // barrel grows WideBoilerBarrel.RadialGrowth, so parts that sit on it must follow that growth.
    // Bounds are the part's stock car-space bounds (before any carry). Plain floats keep this testable.
    internal static class AddOnFit
    {
        internal const float AxisY = 2.607f, Growth = .075f, RearJoinZ = .950f, FullRadiusZ = 2.680f, ShellRadius = .87f;

        internal enum Kind { None, Lift, SpreadX, Radial, ScaleAboutAxis }

        internal struct Fit
        {
            internal Kind Kind;
            internal float X, Y;      // car-space offset (Lift, Radial)
            internal float Scale;     // x scale about the centreline (SpreadX) or uniform about the boiler axis
        }

        // Same smoothstep taper as WideBoilerBarrel.Widen.
        internal static float GrowthAt(float z)
        {
            if (z <= RearJoinZ) return 0f;
            float t = Math.Min(1f, (z - RearJoinZ) / (FullRadiusZ - RearJoinZ));
            return Growth * t * t * (3f - 2f * t);
        }

        internal static Fit Classify(float minX, float minY, float minZ, float maxX, float maxY, float maxZ, bool wideBoiler, bool widenedDoor)
        {
            var none = new Fit { Kind = Kind.None, Scale = 1f };
            if (!wideBoiler) return none;
            float cx = (minX + maxX) * .5f, cy = (minY + maxY) * .5f, cz = (minZ + maxZ) * .5f;
            float g = GrowthAt(cz);
            if (g <= 0f) return none;
            bool straddles = minX < 0f && maxX > 0f;
            // Smokebox door replacements and their headlight housings, centred on the axis at the front face:
            // the Fat Fellow widens its native door to the barrel radius.
            if (widenedDoor && Math.Abs(cx) < .2f && Math.Abs(cy - AxisY) < .25f && cz > 10.4f)
                return new Fit { Kind = Kind.ScaleAboutAxis, Scale = (ShellRadius + g) / ShellRadius };
            // Funnels, ears, door nuts: on top of the barrel, lift with the crown and widen across the car
            // as the shell does circumferentially (1 + g/R), so a funnel base fills the widened opening.
            if (straddles && minY > AxisY + .5f)
                return new Fit { Kind = Kind.Lift, Y = g, Scale = (ShellRadius + g) / ShellRadius };
            // Two-sided plates in one mesh (smoke deflectors): each side moves out by the growth.
            float halfWidth = Math.Max(-minX, maxX);
            if (straddles && halfWidth > .9f && minY < AxisY + .6f && maxY > 1.9f)
                return new Fit { Kind = Kind.SpreadX, Scale = (halfWidth + g) / halfWidth };
            // One-sided parts on the barrel side, above the running boards.
            float rx = cx, ry = cy - AxisY, r = (float)Math.Sqrt(rx * rx + ry * ry);
            if (!straddles && cy > 1.9f && r > .6f)
                return new Fit { Kind = Kind.Radial, X = g * rx / r, Y = g * ry / r, Scale = 1f };
            // Pilots, steps, low lamps, cylinder mounts, frames: below the barrel.
            return none;
        }

        // A collider box is coarser than its mesh: a funnel's collider reaches down into the barrel
        // (Loco Tweaks short funnel, y from 3.079) though its mesh sits on the crown. A collider that
        // straddles the centreline with its centre above the crown band lifts with the crown.
        internal static Fit ClassifyCollider(float minX, float minY, float minZ, float maxX, float maxY, float maxZ, bool wideBoiler, bool widenedDoor)
        {
            var fit = Classify(minX, minY, minZ, maxX, maxY, maxZ, wideBoiler, widenedDoor);
            if (fit.Kind != Kind.None || !wideBoiler) return fit;
            float g = GrowthAt((minZ + maxZ) * .5f);
            if (g > 0f && minX < 0f && maxX > 0f && (minY + maxY) * .5f > AxisY + .5f)
                return new Fit { Kind = Kind.Lift, Y = g, Scale = (ShellRadius + g) / ShellRadius };
            return fit;
        }

        // Where a car-space point (x, y) of a part goes under its fit, as an offset. Add-on colliders
        // are carried by their own centre with the fit of their own bounds; they are not resized.
        internal static void PointOffset(Fit fit, float x, float y, out float dx, out float dy)
        {
            switch (fit.Kind)
            {
                case Kind.Lift: dx = x * (fit.Scale - 1f); dy = fit.Y; return;
                case Kind.Radial: dx = fit.X; dy = fit.Y; return;
                case Kind.SpreadX: dx = x * (fit.Scale - 1f); dy = 0f; return;
                case Kind.ScaleAboutAxis: dx = x * (fit.Scale - 1f); dy = (y - AxisY) * (fit.Scale - 1f); return;
                default: dx = 0f; dy = 0f; return;
            }
        }
    }
}
