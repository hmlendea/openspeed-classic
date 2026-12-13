using System;

namespace OpenSpeed.Classic.Physics
{
    /// <summary>
    /// Writes the wrapped 16-bit route-record index kept in the car header words, translating
    /// <c>sub_450DF0</c>.
    /// <para>
    /// A positive counter at <c>+0x1FC</c> clears the index. Otherwise the index is the word at
    /// <c>+0x1F8</c> multiplied by the route count and offset by the route word <c>+0x14</c>. The
    /// race-direction flag selects a reversed offset (<c>count - route</c>) instead of the direct
    /// route word. Every operation is 16-bit and wraps, matching the source's byte/word registers.
    /// </para>
    /// </summary>
    public static class RouteRecordIndex
    {
        private static int CounterOffset => 0x1FC;

        private static int MultiplierOffset => 0x1F8;

        private static int RouteOffset => 0x14;

        private static int HeaderIndexOffset => 0x06;

        /// <summary>
        /// Writes the wrapped record index for the supplied route count and race-direction flag.
        /// </summary>
        public static void Update(CarMemory car, int routeCount, int raceDirection)
        {
            ArgumentNullException.ThrowIfNull(car);

            if (car[CounterOffset] > 0)
            {
                car.WriteWord(HeaderIndexOffset, 0);

                return;
            }

            ushort count = unchecked((ushort)routeCount);
            ushort multiplier = car.ReadWord(MultiplierOffset);
            ushort route = car.ReadWord(RouteOffset);

            if (raceDirection != 0)
            {
                ushort reversed = unchecked((ushort)(count - route));
                car.WriteWord(HeaderIndexOffset, unchecked((ushort)(count * multiplier + reversed)));

                return;
            }

            car.WriteWord(HeaderIndexOffset, unchecked((ushort)(count * multiplier + route)));
        }
    }
}