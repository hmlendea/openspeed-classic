using System;
using System.Buffers.Binary;

using NUnit.Framework;

using OpenSpeed.Classic.Cars;
using OpenSpeed.Classic.Physics;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    public sealed class StraightLineStabilityTests
    {
        [Test]
        public void GivenAStraightRoute_WhenAccelerating_ThenTheCarStaysGroundedAndTracksForward()
        {
            PlayerVehicleSimulation simulation = new(CreateDescriptor(), CreateStraightRoute());
            int peakLateral = 0;

            for (int tick = 0; tick < 64; tick += 1)
            {
                simulation.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 64), 1, 0, false);
                CarMemory state = simulation.State;
                int lateral = Math.Abs(FixedVectors.Dot(
                    FixedVectors.Read(state, 0xA8), FixedVectors.Read(state, 0xC4)));
                peakLateral = Math.Max(peakLateral, lateral);
            }

            Assert.That(peakLateral, Is.LessThan(0x20000));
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

        private static PhysicsRoute CreateStraightRoute()
        {
            byte[] records = new byte[PhysicsRoute.RecordSize * 8];

            for (int index = 0; index < 8; index += 1)
            {
                int offset = index * PhysicsRoute.RecordSize;
                BinaryPrimitives.WriteInt32LittleEndian(records.AsSpan(offset + 8), index * 1000 * X86Math.One / 4);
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