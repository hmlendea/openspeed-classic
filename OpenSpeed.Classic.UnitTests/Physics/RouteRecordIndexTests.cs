using NUnit.Framework;

using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class RouteRecordIndexTests
    {
        private const int RouteCount = 0x100;

        [Test]
        public void GivenAPositiveCounter_WhenUpdating_ThenTheIndexIsCleared()
        {
            CarMemory car = CreateCar(multiplier: 3, route: 5);
            car[0x1FC] = 1;

            RouteRecordIndex.Update(car, RouteCount, raceDirection: 0);

            Assert.That(car.ReadWord(0x06), Is.Zero);
        }

        [Test]
        public void GivenNoRaceDirection_WhenUpdating_ThenTheDirectRouteOffsetIsAdded()
        {
            CarMemory car = CreateCar(multiplier: 1, route: 4);

            RouteRecordIndex.Update(car, RouteCount, raceDirection: 0);

            Assert.That(car.ReadWord(0x06), Is.EqualTo(0x104));
        }

        [Test]
        public void GivenARaceDirection_WhenUpdating_ThenTheReversedRouteOffsetIsAdded()
        {
            CarMemory car = CreateCar(multiplier: 1, route: 4);

            RouteRecordIndex.Update(car, RouteCount, raceDirection: 1);

            Assert.That(car.ReadWord(0x06), Is.EqualTo(unchecked((ushort)(0x100 + 0x100 - 4))));
        }

        [Test]
        public void GivenWrappingArithmetic_WhenUpdating_ThenTheResultIsTruncatedToAWord()
        {
            CarMemory car = CreateCar(multiplier: 0xFFFF, route: 1);

            RouteRecordIndex.Update(car, RouteCount, raceDirection: 0);

            Assert.That(car.ReadWord(0x06), Is.EqualTo(unchecked((ushort)(0xFFFF * 0x100 + 1))));
        }

        [Test]
        public void GivenMissingInputs_WhenUpdating_ThenDependenciesAreRejected()
        {
            Assert.That(() => RouteRecordIndex.Update(null!, RouteCount, 0), Throws.ArgumentNullException);
        }

        private static CarMemory CreateCar(int multiplier, int route)
        {
            CarMemory car = new();
            PlayerStateInitialiser.Initialise(car);
            car.WriteWord(0x1F8, unchecked((ushort)multiplier));
            car.WriteWord(0x14, unchecked((ushort)route));

            return car;
        }
    }
}