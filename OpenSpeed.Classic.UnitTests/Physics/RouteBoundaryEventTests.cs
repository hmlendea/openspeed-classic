using System;

using NUnit.Framework;

using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class RouteBoundaryEventTests
    {
        private const int Approach = 0x1000;
        private const int BoundarySurface = 6;
        private const int SevereApproach = 0xF0000;

        [Test]
        public void GivenNoReactionFlag_WhenApplying_ThenNothingIsRecorded()
        {
            CarMemory car = BuildCar();
            FixedVector direction = Direction(0x10000, 0, 0);
            car[0x160] = 0x1234;
            car[0x168] = 0x5678;

            bool applied = RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, direction);

            Assert.Multiple(() =>
            {
                Assert.That(applied, Is.False);
                Assert.That(car[0x160], Is.EqualTo(0x1234));
                Assert.That(car[0x168], Is.EqualTo(0x5678));
                Assert.That(car[0xE8], Is.Zero);
            });
        }

        [Test]
        public void GivenTheReactionFlag_WhenApplying_ThenTheEventHeaderAndMagnitudeAreRecorded()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            car[0x164] = 0x99;

            RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, Direction(0x10000, 0, 0));

            Assert.Multiple(() =>
            {
                Assert.That(car[0x160], Is.EqualTo(Approach * 6));
                Assert.That(car[0x164], Is.Zero);
                Assert.That(car[0x168], Is.EqualTo(BoundarySurface | 0x40000));
            });
        }

        [Test]
        public void GivenAPerpendicularDirection_WhenApplying_ThenTheCrossProductImpulseIsAdded()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);

            RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, Direction(0x10000, 0, 0));

            Assert.Multiple(() =>
            {
                Assert.That(car[0xE8], Is.Zero);
                Assert.That(car[0xEC], Is.EqualTo(-0x10000));
                Assert.That(car[0xF0], Is.Zero);
            });
        }

        [Test]
        public void GivenADirectionFacingTheBasisRow_WhenApplying_ThenTheImpulseIsNegated()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            FixedMatrix basis = FixedMatrices.Identity();
            basis[2, 0] = 0x10000;
            basis[2, 1] = 0;
            basis[2, 2] = 0;
            FixedMatrices.Write(car, 0x188, basis);

            RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, Direction(0x10000, 0x8000, 0));

            Assert.Multiple(() =>
            {
                Assert.That(car[0xE8], Is.Zero);
                Assert.That(car[0xEC], Is.Zero);
                Assert.That(car[0xF0], Is.EqualTo(0x8000));
            });
        }

        [Test]
        public void GivenTheImpulse_WhenApplying_ThenItIsAddedToTheExistingAngularState()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            car[0xEC] = 0x10000;

            RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, Direction(0x10000, 0, 0));

            Assert.That(car[0xEC], Is.Zero);
        }

        [Test]
        public void GivenASevereApproachAndFastNormal_WhenApplying_ThenTheEventSkipsTheImpulse()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            car[0x2B8] = 0x140001;

            bool applied = RouteBoundaryEvent.Apply(car, SevereApproach, BoundarySurface, Direction(0x10000, 0, 0));

            Assert.Multiple(() =>
            {
                Assert.That(applied, Is.True);
                Assert.That(car[0x160], Is.EqualTo(SevereApproach * 6));
                Assert.That(car[0x168], Is.EqualTo(BoundarySurface | 0x40000));
                Assert.That(car[0xE8], Is.Zero);
                Assert.That(car[0xEC], Is.Zero);
                Assert.That(car[0xF0], Is.Zero);
            });
        }

        [Test]
        public void GivenASevereApproachWithTheNormalAtItsThreshold_WhenApplying_ThenTheImpulseStillRuns()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            car[0x2B8] = 0x140000;

            RouteBoundaryEvent.Apply(car, SevereApproach, BoundarySurface, Direction(0x10000, 0, 0));

            Assert.That(car[0xEC], Is.EqualTo(-0x10000));
        }

        [Test]
        public void GivenFastNormalButSlowApproach_WhenApplying_ThenTheImpulseRuns()
        {
            CarMemory car = BuildCar();
            car.WriteByte(0x1F4, 0x04);
            car[0x2B8] = 0x140001;

            RouteBoundaryEvent.Apply(car, unchecked(SevereApproach - 1), BoundarySurface, Direction(0x10000, 0, 0));

            Assert.That(car[0xEC], Is.EqualTo(-0x10000));
        }

        [Test]
        public void GivenMissingInputs_WhenApplying_ThenDependenciesAreRejected()
        {
            CarMemory car = BuildCar();
            FixedVector direction = Direction(0x10000, 0, 0);

            Assert.Multiple(() =>
            {
                Assert.That(() => RouteBoundaryEvent.Apply(null!, Approach, BoundarySurface, direction), Throws.ArgumentNullException);
                Assert.That(() => RouteBoundaryEvent.Apply(car, Approach, BoundarySurface, null!), Throws.ArgumentNullException);
            });
        }

        private static CarMemory BuildCar()
        {
            CarMemory car = new();
            PlayerStateInitialiser.Initialise(car);
            FixedMatrices.Write(car, 0x188, FixedMatrices.Identity());

            return car;
        }

        private static FixedVector Direction(int first, int second, int third) => new()
        {
            First = first,
            Second = second,
            Third = third
        };
    }
}