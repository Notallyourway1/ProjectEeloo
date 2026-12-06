using System;

namespace ProjectEeloo.Tests
{
    // The bombing run dives to run height and must level off there. The missile does not turn its flight
    // path at once: the controls move it, the nose swings, and only then does the path follow. This models
    // that as a first-order lag with a limit on how fast the path can turn (the g the missile can pull).
    public static class PullOutTests
    {
        private const double Speed = 1000;          // about Mach 3 at sea level
        private const double LagSeconds = 1.5;      // time for the flight path to follow the command
        private const double PullG = 3;             // what the airframe really delivers when pulling out
        private const double Dt = 0.02;

        // Starts level, heightAbove metres over the height the run wants; returns how far below that
        // height the missile sinks at worst, and the steepest dive it used.
        private static void Fly(double heightAbove, out double worstUndershoot, out double steepestDiveDeg)
        {
            double altitude = heightAbove, gamma = 0;
            worstUndershoot = 0;
            steepestDiveDeg = 0;
            double maxRate = PullG * 9.81 / Speed;
            for (double t = 0; t < 120; t += Dt)
            {
                double commanded = EelooRunController.FlightPathFor(0 - altitude, Speed) * Math.PI / 180;
                double rate = (commanded - gamma) / LagSeconds;
                gamma += Math.Max(-maxRate, Math.Min(maxRate, rate)) * Dt;
                altitude += Speed * Math.Sin(gamma) * Dt;
                worstUndershoot = Math.Max(worstUndershoot, -altitude);
                steepestDiveDeg = Math.Max(steepestDiveDeg, -gamma * 180 / Math.PI);
            }
        }

        public static void Dive_LevelsOffAtRunHeightFromAnyStartingHeight()
        {
            foreach (double above in new[] { 300.0, 1000, 2500, 5000, 10000 })
            {
                Fly(above, out double under, out _);
                // The capture band is 30 m; sinking more than that at Mach 3 is how it ends up in the sea.
                Assert.True(under <= 20, $"from {above} m up it sank {under:0} m below run height");
            }
        }

        // "A bit steep": a missile at Mach 3 needs no more than this to lose its height.
        public static void Dive_IsNotSteeperThanTenDegrees()
        {
            Fly(10000, out _, out double steepest);
            Assert.True(steepest <= 10.5, $"dived at {steepest:0.0}°");
        }

        // It still comes down: a gentler dive must not be one that never gets there. A 10° dive at Mach 3
        // loses 5 km in about 38 s, so the limit is set a little above that.
        public static void Dive_ReachesRunHeightWithinThreeQuartersOfAMinute()
        {
            double altitude = 5000, gamma = 0, maxRate = PullG * 9.81 / Speed;
            double t = 0;
            for (; t < 120 && altitude > 30; t += Dt)
            {
                double commanded = EelooRunController.FlightPathFor(0 - altitude, Speed) * Math.PI / 180;
                gamma += Math.Max(-maxRate, Math.Min(maxRate, (commanded - gamma) / LagSeconds)) * Dt;
                altitude += Speed * Math.Sin(gamma) * Dt;
            }
            Assert.True(t < 45, $"took {t:0} s to come within 30 m of run height from 5 km up");
        }
    }
}
