namespace ProjectEeloo.Tests
{
    public static class SoundTests
    {
        public static void Boom_LouderCloser()
        {
            Assert.True(EelooSoundModel.BoomLoudness(500) > EelooSoundModel.BoomLoudness(5000), "closer is louder");
            Assert.Equal(0.5, EelooSoundModel.BoomLoudness(EelooSoundModel.HalfLoudnessM), 1e-9, "half loudness");
            Assert.Equal(0, EelooSoundModel.BoomLoudness(EelooSoundModel.MaxHearRangeM), 1e-12, "silent at range");
            Assert.True(EelooSoundModel.BoomLoudness(EelooSoundModel.MaxHearRangeM - 1) < 0.001, "fades to the edge");
        }

        public static void Boom_FarIsMuffled()
        {
            Assert.True(EelooSoundModel.BoomCutoffHz(0, false) > 20000, "open close by");
            Assert.True(EelooSoundModel.BoomCutoffHz(30000, false) < 1000, "rumble far away");
            Assert.True(EelooSoundModel.BoomCutoffHz(0, true) <= EelooSoundModel.CabinCutoffHz, "muffled in the cabin");
        }

        public static void Boom_ArrivesAtSpeedOfSound()
        {
            Assert.True(!EelooSoundModel.BoomArrived(3400, 9.9, 340), "not yet at 9.9 s");
            Assert.True(EelooSoundModel.BoomArrived(3400, 10.1, 340), "arrived at 10.1 s");
            Assert.True(EelooSoundModel.BoomArrived(3400, 10.1, 0), "fallback speed when unknown");
            Assert.True(EelooSoundModel.BoomExpired(200, 340), "front past hearing range");
        }

        // A camera on a Mach 3 missile flying away from the burst never hears it.
        public static void Boom_OutrunBySupersonicListener()
        {
            bool heard = false;
            for (double t = 0; t < 170; t += 0.5)
                heard |= EelooSoundModel.BoomArrived(500 + 1020 * t, t, 340);
            Assert.True(!heard, "outran the sound");
        }

        public static void Geiger_ClicksRiseWithDose()
        {
            Assert.Equal(0, EelooSoundModel.GeigerClicksPerSecond(1e-7), 1e-12, "quiet below threshold");
            Assert.Equal(0, EelooSoundModel.GeigerClicksPerSecond(double.NaN), 1e-12, "NaN is quiet");
            Assert.Equal(20, EelooSoundModel.GeigerClicksPerSecond(1e-4), 1e-9, "two decades up");
            Assert.Equal(EelooSoundModel.GeigerMaxClicks, EelooSoundModel.GeigerClicksPerSecond(1e9), 1e-9, "capped");
        }

        public static void Ramjet_SoundFollowsThrust()
        {
            Assert.Equal(0, EelooSoundModel.RamjetLevel(0, 1.5), 1e-12, "no thrust, no sound");
            Assert.Equal(0, EelooSoundModel.RamjetLevel(-5, 1.5), 1e-12, "never negative");
            Assert.Equal(0.5, EelooSoundModel.RamjetLevel(150e3, 1), 1e-9, "half");
            Assert.Equal(1, EelooSoundModel.RamjetLevel(1e9, 1), 1e-12, "capped");
        }
    }
}
