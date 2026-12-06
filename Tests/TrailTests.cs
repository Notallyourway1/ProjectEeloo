using System;

namespace ProjectEeloo.Tests
{
    public static class TrailTests
    {
        private static readonly EelooVec Origin = new EelooVec(0, 0, 0);

        public static void Trail_AddsOnePointPerInterval()
        {
            var trail = new EelooTrailModel();
            for (int i = 0; i < 500; i++)
                trail.AddIfDue(Origin, 600, i * 0.02);
            Assert.Equal(10, trail.Count, 0, "one point per second");
        }

        public static void Trail_NoPointsWithoutPower()
        {
            var trail = new EelooTrailModel();
            trail.AddIfDue(Origin, 0, 0);
            Assert.Equal(0, trail.Count, 0, "cold reactor leaves no trail");
        }

        public static void Trail_StrengthDecays()
        {
            var trail = new EelooTrailModel();
            trail.AddIfDue(Origin, 600, 0);
            double fresh = trail.StrengthMW(0, 0);
            Assert.Equal(600 * EelooConstants.TrailFraction, fresh, 1e-9, "fresh strength");
            Assert.Equal(fresh / 2, trail.StrengthMW(0, EelooConstants.TrailDecaySeconds * Math.Log(2)), 1e-6, "half-life");
        }

        public static void Trail_PointsExpire()
        {
            var trail = new EelooTrailModel();
            trail.AddIfDue(Origin, 600, 0);
            trail.Prune(EelooConstants.TrailLifeSeconds + 1);
            Assert.Equal(0, trail.Count, 0, "expired");
        }

        public static void Trail_CappedLength()
        {
            var trail = new EelooTrailModel();
            for (double t = 0; t < 10000; t += 1)
                trail.AddIfDue(Origin, 600, t);
            Assert.True(trail.Count <= EelooTrailModel.MaxPoints, "capped");
        }
    }
}
