using System;

namespace ProjectPluto.Tests
{
    public static class SonicShockTests
    {
        private const double Air = 1.2;

        private static int Crossings(params double[] machs)
        {
            var crossing = new PlutoMachCrossing();
            int fired = 0;
            foreach (double mach in machs)
                if (crossing.Update(mach, Air, 1))
                    fired++;
            return fired;
        }

        public static void Shock_FiresOnceSpeedingThroughMachOne() =>
            Assert.Equal(1, Crossings(0, 0.5, 0.99, 1.0, 1.2, 3), 0, "one crossing");

        public static void Shock_HoveringAtMachOneDoesNotRepeat() =>
            Assert.Equal(1, Crossings(0.9, 1.01, 0.97, 1.01, 0.96, 1.02), 0, "needs to drop below 0.95");

        public static void Shock_FiresAgainAfterSlowingWellBelow() =>
            Assert.Equal(2, Crossings(0.9, 1.05, 0.8, 1.05), 0, "re-armed");

        public static void Shock_NothingWhenFirstSeenSupersonic() =>
            Assert.Equal(0, Crossings(2.5, 2.6, 1.5, 0.98, 1.1), 0, "loaded already supersonic, never below 0.95");

        public static void Shock_NothingInThinAir()
        {
            var crossing = new PlutoMachCrossing();
            crossing.Update(0.5, 0.001, 1);
            Assert.True(!crossing.Update(1.1, 0.001, 1), "too thin");
            Assert.True(!crossing.Update(1.2, Air, 1), "no late bang on reaching thick air");
        }

        // KSP can report no speed for a moment after a save is loaded or time warp ends.
        public static void Shock_IgnoresTheFirstMomentAfterLoading()
        {
            var crossing = new PlutoMachCrossing();
            crossing.Update(0, Air, 0.02);
            Assert.True(!crossing.Update(3, Air, 0.02), "not a real crossing");
            crossing.Update(0.5, Air, 2);
            Assert.True(crossing.Update(1.01, Air, 0.02), "works once settled");
            crossing.Reset();
            crossing.Update(0, Air, 0.02);
            Assert.True(!crossing.Update(3, Air, 0.02), "settles again after a reset");
        }

        public static void Shock_VapourOnlyNearMachOne()
        {
            Assert.Equal(0, PlutoShockLook.VapourStrength(0.9, Air), 1e-9, "subsonic");
            Assert.Equal(1, PlutoShockLook.VapourStrength(1.0, Air), 1e-9, "at the barrier");
            Assert.Equal(0, PlutoShockLook.VapourStrength(1.15, Air), 1e-9, "past it");
            double rising = PlutoShockLook.VapourStrength(0.955, Air);
            Assert.True(rising > 0 && rising < 1, "builds up");
            double thin = PlutoShockLook.VapourStrength(1.0, 0.2);
            Assert.True(thin > 0 && thin < 0.5, "fainter in thin air");
            Assert.Equal(0, PlutoShockLook.VapourStrength(1.0, 0.01), 1e-9, "none in very thin air");
        }

        public static void Shock_ConeSweepsBackWithSpeed()
        {
            Assert.Equal(PlutoShockLook.ConeHalfAngleDeg(0.95), PlutoShockLook.ConeHalfAngleDeg(1.0), 1e-9,
                "same below Mach 1");
            Assert.Equal(30, PlutoShockLook.ConeHalfAngleDeg(2), 1e-6, "asin(1/M)");
            Assert.True(PlutoShockLook.ConeHalfAngleDeg(1.1) < PlutoShockLook.ConeHalfAngleDeg(1.03), "sweeps back");
        }

        public static void Shock_ShellLooksThickerEdgeOn()
        {
            double face = PlutoShockLook.ShellAlpha(0.1, 1);
            double edge = PlutoShockLook.ShellAlpha(0.1, 0);
            Assert.True(edge > face * 3, "longer path through the cloud");
            Assert.True(edge < 1, "never solid");
            Assert.Equal(face, PlutoShockLook.ShellAlpha(0.1, -1), 1e-9, "same from either side");
            Assert.Equal(0, PlutoShockLook.ShellAlpha(0, 0), 1e-9, "nothing there");
        }

        public static void Shock_VapourDimsAtNightButStaysVisible()
        {
            Assert.Equal(1, PlutoShockLook.Daylight(1), 1e-9, "noon");
            double night = PlutoShockLook.Daylight(-1);
            Assert.True(night > 0.05 && night < 0.3, "night");
            Assert.True(PlutoShockLook.Daylight(0) > night && PlutoShockLook.Daylight(0) < 1, "dusk");
        }

        public static void Shock_RingGrowsAndFades()
        {
            Assert.True(PlutoShockLook.RingRadiusM(0) < 3, "starts at the body");
            Assert.Equal(PlutoShockLook.RingEndM, PlutoShockLook.RingRadiusM(PlutoShockLook.RingSeconds), 1e-9, "ends");
            Assert.True(PlutoShockLook.RingRadiusM(0.2) > PlutoShockLook.RingRadiusM(0.1), "grows");
            Assert.Equal(1, PlutoShockLook.Fade(0, 2), 1e-9, "full at first");
            Assert.Equal(0, PlutoShockLook.Fade(2, 2), 1e-9, "gone");
            Assert.Equal(0, PlutoShockLook.Fade(5, 2), 1e-9, "stays gone");
        }

        public static void Shock_ShellPointsFlareBackFromTheApex()
        {
            // A 45° cone: as far back as it is out.
            PlutoShockLook.ShellPoint(0, 1, 11, 45, out PlutoVec position, out PlutoVec normal);
            Assert.Equal(11, position.X, 1e-9, "radius");
            Assert.Equal(-10, position.Y, 1e-9, "swept back");
            Assert.Equal(0, position.Z, 1e-9, "angle 0 is +x");
            Assert.Equal(1, normal.Length, 1e-9, "unit normal");
            Assert.Equal(0, normal.X * 1 + normal.Y * -1, 1e-9, "square to the surface");
            // A flat ring: 90°.
            PlutoShockLook.ShellPoint(Math.PI / 2, 1, 11, 90, out position, out normal);
            Assert.Equal(11, position.Z, 1e-9, "radius round the other way");
            Assert.Equal(0, position.Y, 1e-9, "flat");
            Assert.Equal(1, Math.Abs(normal.Y), 1e-9, "faces along the flight path");
        }

        public static void Shock_CloudFadesOutAtBothEdges()
        {
            var viewer = new PlutoVec(40, 5, 0);
            for (int layer = 0; layer < PlutoShockLook.Layers; layer++)
            {
                PlutoShockLook.CloudVertex(1, 6, 70, 0.6, layer, 0, 0.7, 2, viewer, out _, out double inner);
                PlutoShockLook.CloudVertex(1, 6, 70, 0.6, layer, 1, 0.7, 2, viewer, out _, out double outer);
                PlutoShockLook.CloudVertex(1, 6, 70, 0.6, layer, 0.35, 0.7, 2, viewer, out PlutoVec mid, out double alpha);
                Assert.Equal(0, inner, 1e-9, "clear at the body");
                Assert.Equal(0, outer, 1e-9, "clear at the rim");
                Assert.True(alpha > 0 && alpha < 1, "cloud between");
                Assert.True(Math.Sqrt(mid.X * mid.X + mid.Z * mid.Z) < 8, "stays about the right size");
            }
        }

        public static void Shock_BangIsTwoSharpCracks()
        {
            const int rate = 44100;
            double[] energy = new double[4];
            double peak = 0;
            int length = (int)(rate * PlutoSoundModel.SonicBoomSeconds);
            for (int i = 0; i < length; i++)
            {
                double t = (double)i / rate;
                double s = PlutoSoundModel.SonicBoomSample(t, 0.3);
                peak = Math.Max(peak, Math.Abs(s));
                if (t < 0.04) energy[0] += s * s;
                else if (t >= 0.10 && t < 0.14) energy[1] += s * s;
                else if (t >= PlutoSoundModel.SecondCrackSeconds && t < PlutoSoundModel.SecondCrackSeconds + 0.04)
                    energy[2] += s * s;
                else if (t >= PlutoSoundModel.SonicBoomSeconds - 0.04) energy[3] += s * s;
            }
            Assert.True(peak <= 1 && peak > 0.5, "loud but not clipped");
            Assert.True(energy[0] > energy[1] * 4 && energy[2] > energy[1] * 4, "two separate cracks");
            Assert.True(energy[3] < energy[0] * 0.01, "dies away");
        }

        public static void Shock_BangFadesWithDistance()
        {
            Assert.Equal(1, PlutoSoundModel.SonicLoudness(0), 1e-9, "close");
            Assert.True(PlutoSoundModel.SonicLoudness(500) < 1 && PlutoSoundModel.SonicLoudness(500) > 0.3, "nearby");
            Assert.Equal(0, PlutoSoundModel.SonicLoudness(PlutoSoundModel.SonicRangeM), 1e-9, "out of range");
        }
    }
}
