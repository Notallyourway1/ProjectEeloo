namespace ProjectEeloo.Tests
{
    public static class PeerReviewTests
    {
        // A target up a hill is not a side miss: only the miss along the ground counts.
        public static void Toss_IgnoresTheTargetsHeight()
        {
            var trigger = new EelooTossTrigger();
            var target = new EelooVec(5000, 600, 0);
            int fired = 0;
            for (double x = 4000; x <= 6000; x += 100)
            {
                if (trigger.ShouldRelease(new EelooVec(x, 0, 0), target, new EelooVec(1, 0, 0), new EelooVec(0, 1, 0)))
                    fired++;
            }
            Assert.Equal(1, fired, 0, "fires although the target is 600 m higher");
        }

        public static void TargetWatch_TellsLostAndChangedApart()
        {
            var watch = new EelooTargetWatch();
            Assert.True(watch.Update(null) == EelooTargetChange.Same, "none, still none");
            Assert.True(watch.Update("base") == EelooTargetChange.Changed, "picked");
            Assert.True(watch.Update("base") == EelooTargetChange.Same, "kept");
            Assert.True(watch.Update("flag") == EelooTargetChange.Changed, "swapped");
            Assert.True(watch.Update(null) == EelooTargetChange.Lost, "gone");
            watch.Update("base");
            watch.Reset();
            Assert.True(watch.Update(null) == EelooTargetChange.Same, "forgotten after a reset");
        }

        private static readonly System.Func<EelooVec, EelooVec> Down = p => new EelooVec(0, -10, 0);
        private static readonly System.Func<EelooVec, double> FlatGround = p => p.Y;

        // Time warp hands over a whole minute at once: the fall must still end at the ground.
        public static void Fall_LongStepStopsAtTheGround()
        {
            EelooVec pos = new EelooVec(0, 1000, 0), vel = new EelooVec(100, 0, 0);
            double height = EelooBallistics.Fall(ref pos, ref vel, Down, 0, 60, FlatGround);
            Assert.True(height <= 0 && height > -100, "stops just below the ground, not 17 km under it");
            Assert.Equal(100 * System.Math.Sqrt(200), pos.X, 60, "and about where it should land");
        }

        public static void Fall_ShortStepIsUnchanged()
        {
            EelooVec a = new EelooVec(0, 1000, 0), va = new EelooVec(100, 5, 0), b = a, vb = va;
            EelooBallistics.Step(ref a, ref va, new EelooVec(0, -10, 0), 1e-4, 0.02);
            double height = EelooBallistics.Fall(ref b, ref vb, Down, 1e-4, 0.02, FlatGround);
            Assert.Equal(a.Y, b.Y, 1e-12, "same position");
            Assert.Equal(va.X, vb.X, 1e-12, "same velocity");
            Assert.Equal(a.Y, height, 1e-12, "height returned");
        }

        public static void Inlet_UnstartSurvivesALoad()
        {
            var inlet = new EelooInlet();
            inlet.Restore(false);
            Assert.True(!inlet.Started, "still unstarted");
            inlet.Update(0.1, 4.2);
            Assert.True(!inlet.Started, "too fast to restart");
            for (int i = 0; i < 30; i++)
                inlet.Update(0.1, 3.5);
            Assert.True(inlet.Started, "restarts once slow");
        }
    }
}
