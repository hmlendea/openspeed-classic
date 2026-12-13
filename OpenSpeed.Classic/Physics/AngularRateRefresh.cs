using System;

namespace OpenSpeed.Classic.Physics
{
    /// <summary>
    /// Refreshes the angular rate through a SimTune-scaled local-frame round trip, translating
    /// <c>sub_450910</c>.
    /// <para>
    /// The angular rate is projected through the primary basis into the local frame, two of its
    /// axes are scaled by SimTune row fields, the second and third fields optionally receive a
    /// half-scaled local-force cross term, and the result is projected back through the transposed
    /// primary basis into the angular rate. This is an angular damping and mapping pass, not a
    /// torque integration.
    /// </para>
    /// </summary>
    public static class AngularRateRefresh
    {
        private static int PrimaryBasisOffset => 0xC4;

        private static int AngularOffset => 0xE8;

        private static int ProjectedAngularOffset => 0x2BC;

        private static int LocalForceOffset => 0x2A4;

        private static int FeatureFlagsOffset => 0x1F4;

        private static int FeatureFlagCrossTerm => 0x04;

        private static int FirstAxisField => 3;

        private static int ThirdAxisField => 1;

        private static int FirstCrossField => 4;

        private static int ThirdCrossField => 2;

        /// <summary>
        /// Applies the local-frame angular round trip for the supplied race mode. The SimTune row
        /// fields 3, 1, 4, and 2 scale the local angular axes and the local-force cross term.
        /// </summary>
        public static void Update(CarMemory car, SimulationTuning tuning, int mode)
        {
            ArgumentNullException.ThrowIfNull(car);
            ArgumentNullException.ThrowIfNull(tuning);

            FixedMatrix basis = FixedMatrices.Read(car, PrimaryBasisOffset);
            FixedVector projected = FixedMatrices.Transform(basis, FixedVectors.Read(car, AngularOffset));
            projected.First = X86Math.MultiplyQ16(projected.First, tuning[mode, FirstAxisField]);
            projected.Third = X86Math.MultiplyQ16(projected.Third, tuning[mode, ThirdAxisField]);

            if ((car.ReadByte(FeatureFlagsOffset) & FeatureFlagCrossTerm) != 0)
            {
                projected.First = unchecked(projected.First + X86Math.MultiplyQ16(
                    X86Math.TruncatePowerOfTwo(car[LocalForceOffset + sizeof(int) * 2], 1),
                    tuning[mode, FirstCrossField]));
                projected.Third = unchecked(projected.Third - X86Math.MultiplyQ16(
                    X86Math.TruncatePowerOfTwo(car[LocalForceOffset], 1),
                    tuning[mode, ThirdCrossField]));
            }

            FixedVectors.Write(car, ProjectedAngularOffset, projected);
            FixedVectors.Write(car, AngularOffset, FixedMatrices.Transform(FixedMatrices.Transpose(basis), projected));
        }
    }
}