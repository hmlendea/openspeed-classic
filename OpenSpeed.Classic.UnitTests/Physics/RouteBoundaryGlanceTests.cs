using NUnit.Framework;

using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class RouteBoundaryGlanceTests
    {
        private const int Penetration = 0x10000;

        [Test]
        public void GivenAUnitBasis_WhenApplying_ThenTheCarIsDisplacedAlongTheFirstColumn()
        {
            CarMemory car = BuildCar(0x20000, 0x10000, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.Multiple(() =>
            {
                Assert.That(car[0x9C], Is.EqualTo(-Penetration));
                Assert.That(car[0xA0], Is.Zero);
                Assert.That(car[0xA4], Is.Zero);
            });
        }

        [Test]
        public void GivenAnUpwardVelocity_WhenApplying_ThenTheVerticalComponentIsCleared()
        {
            CarMemory car = BuildCar(0x20000, 0x10000, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.That(car[0xAC], Is.Zero);
        }

        [Test]
        public void GivenADownwardVelocity_WhenApplying_ThenTheVerticalComponentIsPreserved()
        {
            CarMemory car = BuildCar(0x20000, -0x10000, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.That(car[0xAC], Is.EqualTo(-0x10000));
        }

        [Test]
        public void GivenAnUnreducedLongitudinalProjection_WhenApplying_ThenTheVelocityIsRebuilt()
        {
            CarMemory car = BuildCar(0x20000, 0x10000, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.Multiple(() =>
            {
                Assert.That(car[0xA8], Is.Zero);
                Assert.That(car[0xB0], Is.EqualTo(0x10000));
            });
        }

        [Test]
        public void GivenAFastLongitudinalProjection_WhenApplying_ThenItIsReducedTowardZero()
        {
            CarMemory car = BuildCar(0x20000, 0, 0x60000);

            RouteBoundaryGlance.Apply(car, Penetration, 0x10000);

            Assert.That(car[0xB0], Is.EqualTo(0x5C000));
        }

        [Test]
        public void GivenAReductionBelowTheThreshold_WhenApplying_ThenTheProjectionIsUnchanged()
        {
            CarMemory car = BuildCar(0x20000, 0, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0x10000);

            Assert.That(car[0xB0], Is.EqualTo(0x10000));
        }

        [Test]
        public void GivenAFirstRowProjection_WhenApplying_ThenTheHalvedMagnitudeIsReturned()
        {
            CarMemory car = BuildCar(0x20000, 0, 0x10000);

            int half = RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.That(half, Is.EqualTo(0x10000));
        }

        [Test]
        public void GivenARebuiltVelocity_WhenApplying_ThenTheApproachMeasureAndProjectionAreWritten()
        {
            CarMemory car = BuildCar(0x20000, 0, 0x10000);

            RouteBoundaryGlance.Apply(car, Penetration, 0);

            Assert.Multiple(() =>
            {
                Assert.That(car[0xBC], Is.EqualTo(0x10000));
                Assert.That(car[0x2B0], Is.Zero);
                Assert.That(car[0x2B4], Is.Zero);
                Assert.That(car[0x2B8], Is.EqualTo(0x10000));
            });
        }

        [Test]
        public void GivenMissingInputs_WhenApplying_ThenDependenciesAreRejected()
        {
            Assert.That(() => RouteBoundaryGlance.Apply(null!, Penetration, 0), Throws.ArgumentNullException);
        }

        private static CarMemory BuildCar(int velocityX, int velocityY, int velocityZ)
        {
            CarMemory car = new();
            PlayerStateInitialiser.Initialise(car);
            FixedMatrices.Write(car, 0x118, FixedMatrices.Identity());
            FixedMatrices.Write(car, 0xC4, FixedMatrices.Identity());
            car[0xA8] = velocityX;
            car[0xAC] = velocityY;
            car[0xB0] = velocityZ;

            return car;
        }
    }
}