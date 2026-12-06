using System;

namespace ProjectEeloo.Tests
{
    public static class SonicShockTests
    {
        private const double Air = 1.2;

        private static int Crossings(params double[] machs)
        {
            var crossing = new EelooMachCrossing();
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
            var crossing = new EelooMachCrossing();
            crossing.Update(0.5, 0.001, 1);
            Assert.True(!crossing.Update(1.1, 0.001, 1), "too thin");
            Assert.True(!crossing.Update(1.2, Air, 1), "no late bang on reaching thick air");
        }

        // KSP can report no speed for a moment after a save is loaded or time warp ends.
        public static void Shock_IgnoresTheFirstMomentAfterLoading()
        {
            var crossing = new EelooMachCrossing();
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
            Assert.Equal(0, EelooShockLook.VapourStrength(0.9, Air), 1e-9, "subsonic");
            Assert.Equal(1, EelooShockLook.VapourStrength(1.0, Air), 1e-9, "at the barrier");
            Assert.Equal(0, EelooShockLook.VapourStrength(1.15, Air), 1e-9, "past it");
            double rising = EelooShockLook.VapourStrength(0.955, Air);
            Assert.True(rising > 0 && rising < 1, "builds up");
            double thin = EelooShockLook.VapourStrength(1.0, 0.2);
            Assert.True(thin > 0 && thin < 0.5, "fainter in thin air");
            Assert.Equal(0, EelooShockLook.VapourStrength(1.0, 0.01), 1e-9, "none in very thin air");
        }

        public static void Shock_ConeSweepsBackWithSpeed()
        {
            Assert.Equal(EelooShockLook.ConeHalfAngleDeg(0.95), EelooShockLook.ConeHalfAngleDeg(1.0), 1e-9,
                "same below Mach 1");
            Assert.Equal(30, EelooShockLook.ConeHalfAngleDeg(2), 1e-6, "asin(1/M)");
            Assert.True(EelooShockLook.ConeHalfAngleDeg(1.1) < EelooShockLook.ConeHalfAngleDeg(1.03), "sweeps back");
        }

        public static void Shock_ShellLooksThickerEdgeOn()
        {
            double face = EelooShockLook.ShellAlpha(0.1, 1);
            double edge = EelooShockLook.ShellAlpha(0.1, 0);
            Assert.True(edge > face * 3, "longer path through the cloud");
            Assert.True(edge < 1, "never solid");
            Assert.Equal(face, EelooShockLook.ShellAlpha(0.1, -1), 1e-9, "same from either side");
            Assert.Equal(0, EelooShockLook.ShellAlpha(0, 0), 1e-9, "nothing there");
        }

        public static void Shock_VapourDimsAtNightButStaysVisible()
        {
            Assert.Equal(1, EelooShockLook.Daylight(1), 1e-9, "noon");
            double night = EelooShockLook.Daylight(-1);
            Assert.True(night > 0.05 && night < 0.3, "night");
            Assert.True(EelooShockLook.Daylight(0) > night && EelooShockLook.Daylight(0) < 1, "dusk");
        }

        public static void Shock_RingGrowsAndFades()
        {
            Assert.True(EelooShockLook.RingRadiusM(0) < 3, "starts at the body");
            Assert.Equal(EelooShockLook.RingEndM, EelooShockLook.RingRadiusM(EelooShockLook.RingSeconds), 1e-9, "ends");
            Assert.True(EelooShockLook.RingRadiusM(0.2) > EelooShockLook.RingRadiusM(0.1), "grows");
            Assert.Equal(1, EelooShockLook.Fade(0, 2), 1e-9, "full at first");
            Assert.Equal(0, EelooShockLook.Fade(2, 2), 1e-9, "gone");
            Assert.Equal(0, EelooShockLook.Fade(5, 2), 1e-9, "stays gone");
        }

        public static void Shock_BangIsTwoSharpCracks()
        {
            const int rate = 44100;
            double[] energy = new double[4];
            double peak = 0;
            int length = (int)(rate * EelooSoundModel.SonicBoomSeconds);
            for (int i = 0; i < length; i++)
            {
                double t = (double)i / rate;
                double s = EelooSoundModel.SonicBoomSample(t, 0.3);
                peak = Math.Max(peak, Math.Abs(s));
                if (t < 0.04) energy[0] += s * s;
                else if (t >= 0.10 && t < 0.14) energy[1] += s * s;
                else if (t >= EelooSoundModel.SecondCrackSeconds && t < EelooSoundModel.SecondCrackSeconds + 0.04)
                    energy[2] += s * s;
                else if (t >= EelooSoundModel.SonicBoomSeconds - 0.04) energy[3] += s * s;
            }
            Assert.True(peak <= 1 && peak > 0.5, "loud but not clipped");
            Assert.True(energy[0] > energy[1] * 4 && energy[2] > energy[1] * 4, "two separate cracks");
            Assert.True(energy[3] < energy[0] * 0.01, "dies away");
        }

        public static void Shock_BangFadesWithDistance()
        {
            Assert.Equal(1, EelooSoundModel.SonicLoudness(0), 1e-9, "close");
            Assert.True(EelooSoundModel.SonicLoudness(500) < 1 && EelooSoundModel.SonicLoudness(500) > 0.3, "nearby");
            Assert.Equal(0, EelooSoundModel.SonicLoudness(EelooSoundModel.SonicRangeM), 1e-9, "out of range");
        }
    }
}
