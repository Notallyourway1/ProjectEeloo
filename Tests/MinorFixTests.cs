using System;

namespace ProjectEeloo.Tests
{
    public static class MinorFixTests
    {
        // Spec: warheads are thrown up and backward from the hatch.
        public static void Toss_IsUpAndBackward()
        {
            var v = new EelooVec(1000, 0, 0);
            var up = new EelooVec(0, 1, 0);
            EelooVec toss = EelooBallistics.TossVelocity(v, up);
            Assert.Equal(EelooConstants.TossUpMs, toss.Y, 1e-9, "up");
            Assert.Equal(1000 - EelooConstants.TossBackMs, toss.X, 1e-9, "back");
        }

        public static void Toss_AtRestIsStraightUp()
        {
            EelooVec toss = EelooBallistics.TossVelocity(new EelooVec(0, 0, 0), new EelooVec(0, 1, 0));
            Assert.Equal(EelooConstants.TossUpMs, toss.Y, 1e-9, "up");
            Assert.Equal(0, toss.X, 1e-9, "no back without motion");
        }

        public static void Predict_ReportsFallTime()
        {
            EelooBallistics.PredictImpact(new EelooVec(0, 150, 0), new EelooVec(1000, 30, 0),
                new EelooVec(0, -9.81, 0), 0, p => p.Y, out double fallTime, 0.5, 60);
            double t = (30 + Math.Sqrt(30 * 30 + 2 * 9.81 * 150)) / 9.81;
            Assert.Equal(t, fallTime, 0.05, "fall time");
        }

        // Slow and low: the missile is still inside the blast when the warhead lands.
        public static void SelfDamage_SlowLowReleaseIsRisky()
        {
            var release = new EelooVec(0, 150, 0);
            var v = new EelooVec(300, 0, 0);
            var g = new EelooVec(0, -9.81, 0);
            EelooVec impact = EelooBallistics.PredictImpact(release, EelooBallistics.TossVelocity(v, new EelooVec(0, 1, 0)),
                g, 0, p => p.Y, out double t, 0.5, 60);
            Assert.True(EelooBallistics.MissileInsideBlast(release, v, impact, t, EelooConstants.DamageRadiusM), "risky");
        }

        public static void SelfDamage_Mach3ReleaseIsSafe()
        {
            var release = new EelooVec(0, 150, 0);
            var v = new EelooVec(1020, 0, 0);
            var g = new EelooVec(0, -9.81, 0);
            EelooVec impact = EelooBallistics.PredictImpact(release, EelooBallistics.TossVelocity(v, new EelooVec(0, 1, 0)),
                g, 7e-5, p => p.Y, out double t, 0.5, 60);
            Assert.True(!EelooBallistics.MissileInsideBlast(release, v, impact, t, EelooConstants.DamageRadiusM), "safe");
        }
    }
}
