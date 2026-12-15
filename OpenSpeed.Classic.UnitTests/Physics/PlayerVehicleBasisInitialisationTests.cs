using System;
using System.Buffers.Binary;

using NUnit.Framework;

using OpenSpeed.Classic.Cars;
using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class PlayerVehicleBasisInitialisationTests
    {
        [Test]
        public void GivenAnOrthogonalRoute_WhenCreatingThePlayer_ThenMotionBasesAreOrthogonal()
        {
            CarSpecifications descriptor = CreateDescriptor();
            PlayerVehicleSimulation simulation = new(descriptor, CreateRoute());
            FixedMatrix primary = FixedMatrices.Read(simulation.State, 0xC4);
            FixedMatrix secondary = FixedMatrices.Read(simulation.State, 0x188);

            Assert.Multiple(() =>
            {
                Assert.That(FixedVectors.Dot(Row(primary, 0), Row(primary, 1)), Is.Zero);
                Assert.That(FixedVectors.Dot(Row(primary, 1), Row(primary, 2)), Is.Zero);
                Assert.That(FixedVectors.Dot(Row(secondary, 0), Row(secondary, 1)), Is.Zero);
                Assert.That(FixedVectors.Dot(Row(secondary, 1), Row(secondary, 2)), Is.Zero);
            });
        }

        private static CarSpecifications CreateDescriptor()
        {
            CarSpecifications descriptor = new();
            descriptor[0xF0] = 0x3000;
            descriptor[0xF4] = X86Math.One;
            descriptor[0x124] = X86Math.One;
            descriptor[0x138] = X86Math.One;

            return descriptor;
        }

        private static FixedVector Row(FixedMatrix matrix, int row) => new()
        {
            First = matrix[row, 0],
            Second = matrix[row, 1],
            Third = matrix[row, 2]
        };

        private static PhysicsRoute CreateRoute()
        {
            byte[] records = new byte[PhysicsRoute.RecordSize * 4];
            int[] first = [0, 0, 100, 100];
            int[] third = [0, 100, 100, 0];

            for (int index = 0; index < first.Length; index += 1)
            {
                int offset = index * PhysicsRoute.RecordSize;
                BinaryPrimitives.WriteInt32LittleEndian(records.AsSpan(offset), first[index] * X86Math.One);
                BinaryPrimitives.WriteInt32LittleEndian(records.AsSpan(offset + 8), third[index] * X86Math.One);
                records[offset + 0x0D] = 127;
                records[offset + 0x11] = 127;
                records[offset + 0x12] = 127;
                BinaryPrimitives.WriteInt16LittleEndian(records.AsSpan(offset + 0x1A), 0x4000);
                BinaryPrimitives.WriteInt16LittleEndian(records.AsSpan(offset + 0x1C), 0x4000);
            }

            return new PhysicsRoute(records);
        }
    }
}