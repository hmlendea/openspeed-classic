using System;

namespace OpenSpeed.Classic.Physics
{
    /// <summary>
    /// Applies the glancing response taken when a car crosses a route boundary without a
    /// suppression or a centred world-contact response.
    /// <para>
    /// The car is displaced by the signed penetration projected through each row of the route
    /// contact basis, its horizontal velocity is rebuilt from the reduced longitudinal projection,
    /// an upward vertical component is zeroed, and the primary-basis projections and lateral
    /// approach measure are refreshed. The returned value is the halved row-zero projection of the
    /// incoming velocity, which the boundary event scales into its magnitude.
    /// </para>
    /// </summary>
    public static class RouteBoundaryGlance
    {
        private static int RouteBasisOffset => 0x118;

        private static int PositionOffset => 0x9C;

        private static int VelocityOffset => 0xA8;

        private static int PrimaryBasisOffset => 0xC4;

        private static int ProjectedVelocityOffset => 0x2B0;

        private static int ApproachOffset => 0xBC;

        private static int LongitudinalThreshold => 0x50000;
        /// <summary>
        /// Applies the glancing response. <paramref name="signedPenetration"/> carries the crossed
        /// boundary sign and the caller's doubled depth. <paramref name="reductionCoefficient"/> is
        /// the SimTune row's forward-reduction field (row field 19), which the source divides by
        /// four before scaling the halved row-zero projection. Returns that halved projection.
        /// </summary>
        public static int Apply(CarMemory car, int signedPenetration, int reductionCoefficient)
        {
            ArgumentNullException.ThrowIfNull(car);

            FixedMatrix basis = FixedMatrices.Read(car, RouteBasisOffset);
            FixedVector velocity = FixedVectors.Read(car, VelocityOffset);
            int rowZero = FixedVectors.Dot(GetRow(basis, 0), velocity);
            int longitudinal = FixedVectors.Dot(GetRow(basis, 2), velocity);
            int half = X86Math.TruncatePowerOfTwo(X86Math.Abs(rowZero), 1);
            int reduced = ReduceLongitudinal(longitudinal, half, reductionCoefficient);
            ApplyDisplacement(car, basis, signedPenetration);
            ReplaceVelocity(car, basis, reduced);
            ProjectVelocity(car);
            car[ApproachOffset] = MeasureApproach(car);

            return half;
        }

        /// <summary>
        /// Displaces the car by the signed penetration taken from the first column of the route
        /// contact basis: the first world axis is subtracted and the other two are added, matching
        /// the source store order rather than a conventional vector translation.
        /// </summary>
        private static void ApplyDisplacement(CarMemory car, FixedMatrix basis, int signedPenetration)
        {
            car[PositionOffset] = unchecked(car[PositionOffset] -
                X86Math.MultiplyQ16(signedPenetration, basis[0, 0]));
            car[PositionOffset + sizeof(int)] = unchecked(car[PositionOffset + sizeof(int)] +
                X86Math.MultiplyQ16(signedPenetration, basis[1, 0]));
            car[PositionOffset + sizeof(int) * 2] = unchecked(car[PositionOffset + sizeof(int) * 2] +
                X86Math.MultiplyQ16(signedPenetration, basis[2, 0]));
        }

        /// <summary>
        /// Reduces a fast longitudinal projection toward zero by the scaled halved row-zero
        /// projection, using the race-profile coefficient divided by four, and clamps so the
        /// component never crosses zero.
        /// </summary>
        private static int ReduceLongitudinal(int longitudinal, int half, int reductionCoefficient)
        {
            int reduction = X86Math.MultiplyQ16(half, X86Math.TruncatePowerOfTwo(reductionCoefficient, 2));

            if (longitudinal > LongitudinalThreshold)
            {
                return Math.Max(unchecked(longitudinal - reduction), 0);
            }

            if (longitudinal < unchecked(-LongitudinalThreshold))
            {
                return Math.Min(unchecked(longitudinal + reduction), 0);
            }

            return longitudinal;
        }

        /// <summary>
        /// Rebuilds the horizontal velocity from the reduced longitudinal projection through the
        /// transposed basis. An upward vertical component is cleared and a downward one preserved.
        /// </summary>
        private static void ReplaceVelocity(CarMemory car, FixedMatrix basis, int longitudinal)
        {
            FixedMatrix transposed = FixedMatrices.Transpose(basis);
            int vertical = car[VelocityOffset + sizeof(int)];

            if (vertical > 0)
            {
                vertical = 0;
            }

            car[VelocityOffset] = X86Math.MultiplyQ16(longitudinal, transposed[0, 2]);
            car[VelocityOffset + sizeof(int)] = vertical;
            car[VelocityOffset + sizeof(int) * 2] = X86Math.MultiplyQ16(longitudinal, transposed[2, 2]);
        }

        /// <summary>
        /// Projects the rebuilt velocity through the primary basis into the projected-velocity
        /// scratch fields.
        /// </summary>
        private static void ProjectVelocity(CarMemory car)
        {
            FixedVector projected = FixedMatrices.Transform(
                FixedMatrices.Read(car, PrimaryBasisOffset),
                FixedVectors.Read(car, VelocityOffset));
            FixedVectors.Write(car, ProjectedVelocityOffset, projected);
        }

        /// <summary>
        /// Combines the two horizontal velocity magnitudes as the larger plus one quarter of the
        /// smaller.
        /// </summary>
        private static int MeasureApproach(CarMemory car)
        {
            int first = X86Math.Abs(car[VelocityOffset]);
            int third = X86Math.Abs(car[VelocityOffset + sizeof(int) * 2]);

            if (first <= third)
            {
                return unchecked(third + (first >> 2));
            }

            return unchecked(first + (third >> 2));
        }

        private static FixedVector GetRow(FixedMatrix basis, int row) => new()
        {
            First = basis[row, 0],
            Second = basis[row, 1],
            Third = basis[row, 2]
        };
    }
}