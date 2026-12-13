using System;

namespace OpenSpeed.Classic.Physics
{
    /// <summary>
    /// Records the pending collision event produced by a route boundary crossing and adds the
    /// boundary angular impulse.
    /// <para>
    /// The event magnitude is six times the approach speed, the event type keeps the crossed
    /// boundary surface class below the world-contact marker, and the partner is cleared because a
    /// boundary contact has no other car. A very fast approach in a fast car keeps the event but
    /// skips the impulse. Cars without the reaction feature flag are handed back to the caller,
    /// which owns the alternative response.
    /// </para>
    /// </summary>
    public static class RouteBoundaryEvent
    {
        private static int EventMagnitudeOffset => 0x160;

        private static int EventPartnerOffset => 0x164;

        private static int EventTypeOffset => 0x168;

        private static int SecondaryBasisThirdRowOffset => 0x1A0;

        private static int AngularOffset => 0xE8;

        private static int ProjectedNormalOffset => 0x2B8;

        private static int FeatureFlagsOffset => 0x1F4;

        private static int FeatureFlagReaction => 0x04;

        private static int EventMagnitudeScale => 6;

        private static int EventSurfaceBase => 0x40000;

        private static int SevereApproachThreshold => 0xF0000;

        private static int SevereNormalThreshold => 0x140000;

        /// <summary>
        /// Applies the reaction-flagged boundary event. Returns <c>false</c> without writes when
        /// the car does not carry the reaction feature flag, in which case the caller owns the
        /// alternative response. <paramref name="approach"/> is the lateral approach speed,
        /// <paramref name="boundarySurface"/> is the crossed boundary surface class, and
        /// <paramref name="contactDirection"/> is the rotated contact direction the impulse uses.
        /// </summary>
        public static bool Apply(
            CarMemory car,
            int approach,
            int boundarySurface,
            FixedVector contactDirection)
        {
            ArgumentNullException.ThrowIfNull(car);
            ArgumentNullException.ThrowIfNull(contactDirection);

            if ((car.ReadByte(FeatureFlagsOffset) & FeatureFlagReaction) == 0)
            {
                return false;
            }

            car[EventMagnitudeOffset] = unchecked(approach * EventMagnitudeScale);
            car[EventPartnerOffset] = 0;
            car[EventTypeOffset] = boundarySurface | EventSurfaceBase;

            if (IsSevere(car, approach))
            {
                return true;
            }

            ApplyAngularImpulse(car, contactDirection);

            return true;
        }

        private static bool IsSevere(CarMemory car, int approach)
            => approach >= SevereApproachThreshold && car[ProjectedNormalOffset] > SevereNormalThreshold;

        /// <summary>
        /// Adds the cross product of the contact direction with the secondary basis's third row,
        /// negated when the row points the same way as the contact direction. The negation keeps the
        /// impulse pointing out of the crossed boundary rather than further inside it.
        /// </summary>
        private static void ApplyAngularImpulse(CarMemory car, FixedVector contactDirection)
        {
            FixedVector row = FixedVectors.Read(car, SecondaryBasisThirdRowOffset);
            int first = unchecked(X86Math.MultiplyQ16(contactDirection.Second, row.Third) -
                X86Math.MultiplyQ16(contactDirection.Third, row.Second));
            int second = unchecked(X86Math.MultiplyQ16(contactDirection.Third, row.First) -
                X86Math.MultiplyQ16(contactDirection.First, row.Third));
            int third = unchecked(X86Math.MultiplyQ16(contactDirection.First, row.Second) -
                X86Math.MultiplyQ16(contactDirection.Second, row.First));

            if (FixedVectors.Dot(contactDirection, row) > 0)
            {
                first = unchecked(-first);
                second = unchecked(-second);
                third = unchecked(-third);
            }

            car[AngularOffset] = unchecked(car[AngularOffset] + first);
            car[AngularOffset + sizeof(int)] = unchecked(car[AngularOffset + sizeof(int)] + second);
            car[AngularOffset + sizeof(int) * 2] = unchecked(car[AngularOffset + sizeof(int) * 2] + third);
        }
    }
}