using NUnit.Framework;

using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class RouteSpeedLimitTests
    {
        [Test]
        public void GivenStateAndSurfaceLimits_WhenUpdating_ThenTheSmallerLimitIsSelected()
        {
            CarMemory car = CreateCar(0x100000);
            CarRuntimeType runtimeType = new();
            runtimeType[0] = 0;

            RouteSpeedLimit.Update(car, runtimeType, [0x5000], [0x7000]);

            Assert.That(car[0x67C], Is.EqualTo(0x5000));
        }

        [Test]
        public void GivenAHighApproach_WhenUpdating_ThenTheApproachClampIsApplied()
        {
            CarMemory car = CreateCar(0x830000);
            CarRuntimeType runtimeType = new();
            runtimeType[0] = 0;

            RouteSpeedLimit.Update(car, runtimeType, [0], [0]);

            Assert.That(car[0x67C], Is.EqualTo(0x8000));
        }

        [Test]
        public void GivenAnApproachBelowBothLimits_WhenUpdating_ThenTheSpeedIsClampedDown()
        {
            CarMemory car = CreateCar(0x20000);
            CarRuntimeType runtimeType = new();
            runtimeType[0] = 0;

            RouteSpeedLimit.Update(car, runtimeType, [0x5000], [0x3000]);

            Assert.That(car[0x67C], Is.EqualTo(0x1000));
        }

        [Test]
        public void GivenMissingDependencies_WhenUpdating_ThenNullArgumentsAreRejected()
        {
            CarMemory car = CreateCar(0);
            CarRuntimeType runtimeType = new();

            Assert.Multiple(() =>
            {
                Assert.That(() => RouteSpeedLimit.Update(null!, runtimeType, [0], [0]), Throws.ArgumentNullException);
                Assert.That(() => RouteSpeedLimit.Update(car, null!, [0], [0]), Throws.ArgumentNullException);
            });
        }

        private static CarMemory CreateCar(int approach)
        {
            CarMemory car = new();
            PlayerStateInitialiser.Initialise(car);
            car[0xBC] = approach;
            car[0x184] = 0;

            return car;
        }
    }
}