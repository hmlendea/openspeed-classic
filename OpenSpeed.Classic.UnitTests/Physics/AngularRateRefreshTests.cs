using System;
using System.Buffers.Binary;

using NUnit.Framework;

using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class AngularRateRefreshTests
    {
        [Test]
        public void GivenIdentityBasis_WhenUpdating_ThenTheSimTuneAxesAreApplied()
        {
            CarMemory car = CreateCar();
            SimulationTuning tuning = CreateTuning(0x10000, 0x8000, 0x10000, 0x10000);
            car[0xE8] = 0x20000;
            car[0xEC] = 0x30000;
            car[0xF0] = 0x40000;

            AngularRateRefresh.Update(car, tuning, 0);

            Assert.Multiple(() =>
            {
                Assert.That(car[0xE8], Is.EqualTo(0x20000));
                Assert.That(car[0xEC], Is.EqualTo(0x30000));
                Assert.That(car[0xF0], Is.EqualTo(0x20000));
                Assert.That(car[0x2BC], Is.EqualTo(0x20000));
                Assert.That(car[0x2C4], Is.EqualTo(0x20000));
            });
        }

        [Test]
        public void GivenTheCrossTermFeature_WhenUpdating_ThenLocalForcesAreAddedInOrder()
        {
            CarMemory car = CreateCar();
            SimulationTuning tuning = CreateTuning(0x10000, 0x10000, 0x10000, 0x10000);
            car.WriteByte(0x1F4, 4);
            car[0x2A4] = 0x20000;
            car[0x2AC] = 0x40000;

            AngularRateRefresh.Update(car, tuning, 0);

            Assert.Multiple(() =>
            {
                Assert.That(car[0xE8], Is.EqualTo(0x20000));
                Assert.That(car[0xF0], Is.EqualTo(-0x10000));
            });
        }

        [Test]
        public void GivenMissingInputs_WhenUpdating_ThenDependenciesAreRejected()
        {
            CarMemory car = CreateCar();
            SimulationTuning tuning = CreateTuning(0x10000, 0x10000, 0x10000, 0x10000);

            Assert.Multiple(() =>
            {
                Assert.That(() => AngularRateRefresh.Update(null!, tuning, 0), Throws.ArgumentNullException);
                Assert.That(() => AngularRateRefresh.Update(car, null!, 0), Throws.ArgumentNullException);
            });
        }

        private static CarMemory CreateCar()
        {
            CarMemory car = new();
            PlayerStateInitialiser.Initialise(car);
            FixedMatrices.Write(car, 0xC4, FixedMatrices.Identity());

            return car;
        }

        private static SimulationTuning CreateTuning(int field1, int field2, int field3, int field4)
        {
            byte[] data = new byte[SimulationTuning.RowCount * SimulationTuning.ValuesPerRow * sizeof(int)];
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(3 * sizeof(int)), field1);
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(1 * sizeof(int)), field2);
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4 * sizeof(int)), field3);
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(2 * sizeof(int)), field4);

            return SimulationTuning.Decode(data);
        }
    }
}