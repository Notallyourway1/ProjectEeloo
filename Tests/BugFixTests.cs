using System;

namespace ProjectEeloo.Tests
{
    public static class BugFixTests
    {
        // At high time warp one step can run far past the end of a crash site's radiation.
        public static void Dose_FullStepBeforeExpiry()
        {
            Assert.Equal(0.1, EelooRadiation.ExposureSeconds(100, 0.1, 600), 1e-9, "well before the end");
        }

        public static void Dose_CountsOnlyThePartOfAStepBeforeExpiry()
        {
            // A step from t = 500 to t = 2500 when the site expires at 600 counts 100 s.
            Assert.Equal(100, EelooRadiation.ExposureSeconds(2500, 2000, 600), 1e-9, "part of the step");
            Assert.Equal(0, EelooRadiation.ExposureSeconds(2500, 100, 600), 1e-9, "expired before the step");
        }

        // A sonic boom that has spread past its own range is dropped, not kept for the blast range.
        public static void Sound_SonicBoomExpiresAtItsOwnRange()
        {
            Assert.True(!EelooSoundModel.BoomExpired(10, 340, EelooSoundModel.SonicRangeM), "still travelling");
            Assert.True(EelooSoundModel.BoomExpired(20, 340, EelooSoundModel.SonicRangeM), "past 6 km");
            Assert.True(!EelooSoundModel.BoomExpired(20, 340), "a warhead blast carries much farther");
        }
    }
}
