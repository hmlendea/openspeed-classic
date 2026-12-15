using System;

namespace OpenSpeed.Classic.Physics
{
    /// <summary>
    /// Updates the route speed limit scratch value used by the scheduled surface callback.
    /// </summary>
    public static class RouteSpeedLimit
    {
        private static int ApproachOffset => 0xBC;

        private static int SurfaceOffset => 0x184;

        private static int RuntimeTypeOffset => 0x21C;

        private static int SpeedLimitOffset => 0x67C;

        private static int SpeedShift => 5;

        private static int ApproachCap => 0x430000;

        private static int ApproachCapShift => 7;

        /// <summary>
        /// Applies the source's state-table, surface-table, and high-approach clamp in order.
        /// </summary>
        public static void Update(
            CarMemory car,
            CarRuntimeType runtimeType,
            ReadOnlySpan<int> runtimeLimits,
            ReadOnlySpan<int> surfaceLimits)
        {
            ArgumentNullException.ThrowIfNull(car);
            ArgumentNullException.ThrowIfNull(runtimeType);

            int speed = X86Math.TruncatePowerOfTwo(car[ApproachOffset], SpeedShift);
            int stateIndex = runtimeType[0] * 8;
            int stateLimit = runtimeLimits[stateIndex];
            int surfaceLimit = surfaceLimits[car[SurfaceOffset]];
            int selected = speed;

            if (speed >= stateLimit)
            {
                selected = stateLimit;
            }

            if (selected >= surfaceLimit)
            {
                selected = surfaceLimit;
            }

            car[SpeedLimitOffset] = selected;
            int approach = car[ApproachOffset];

            if (approach > ApproachCap)
            {
                int cap = X86Math.TruncatePowerOfTwo(
                    unchecked(approach - ApproachCap), ApproachCapShift);
                car[SpeedLimitOffset] = Math.Max(car[SpeedLimitOffset], cap);
            }
        }
    }
}