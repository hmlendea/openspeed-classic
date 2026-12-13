using System;
using System.Collections.Generic;
using System.IO;

using Moq;

using NuciLog.Core;

using NUnit.Framework;

using OpenSpeed.Classic.Assets;
using OpenSpeed.Classic.Cars;
using OpenSpeed.Classic.Cars.NeedForSpeed2;
using OpenSpeed.Classic.Physics;
using OpenSpeed.Classic.Rendering.Cars;
using OpenSpeed.Classic.Tracks;
using OpenSpeed.Classic.Tracks.NeedForSpeed2;

namespace OpenSpeed.Classic.UnitTests.Physics
{
    [TestFixture]
    [Explicit("Diagnostic: requires OPENSPEED_TEST_ASSET_ROOT pointing to an original NFS II SE installation.")]
    public sealed class DrivingDiagnosticTests
    {
        [Test]
        public void ReportStraightLineBehaviour()
        {
            string root = Environment.GetEnvironmentVariable("OPENSPEED_TEST_ASSET_ROOT")!;
            NeedForSpeed2TrackLoader loader = new(new FilePathResolver(Mock.Of<ILogger>()));
            LoadedTrack track = loader.Load(root, "Outback");
            byte[] archive = File.ReadAllBytes(Path.Combine(root, "GameData", "Sim", "CarData", "CARDATA.VIV"));
            CarSpecifications descriptor = CarSpecifications.Decode(
                NeedForSpeed2CarArchiveReader.Read(archive, "pFF50.dat"));
            PlayerVehicleSimulation simulation = new(
                descriptor, track.PhysicsRoute!, CarIdentifier.FerrariF50,
                new TrackRoadGeometry(track.Blocks));

            List<string> lines = [];
            float peakSpeed = 0;

            for (int tick = 1; tick <= 640; tick += 1)
            {
                simulation.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 64), 1, 0, false);

                if (tick % 8 != 0)
                {
                    continue;
                }

                CarMemory state = simulation.State;
                FixedVector forward = FixedVectors.Read(state, 0xDC);
                FixedVector right = FixedVectors.Read(state, 0xC4);
                FixedVector velocity = FixedVectors.Read(state, 0xA8);
                int lateral = FixedVectors.Dot(velocity, right);
                int heading = FixedVectors.Dot(velocity, forward);
                float speed = PhysicsRenderAdapter.GetLongitudinalVelocity(state);
                peakSpeed = Math.Max(peakSpeed, speed);
                lines.Add($"tk={tick} idx={state[0x14]} vLong={heading} vLat={lateral} steer={state[0x2E4]} fwdY={forward.Second} angY={state[0xEC]} speed={speed:F2} g={simulation.IsGrounded}");
            }

            TestContext.Out.WriteLine(string.Join(Environment.NewLine, lines));
            TestContext.Out.WriteLine($"peak={peakSpeed:F2}");
            Assert.Pass();
        }
    }
}