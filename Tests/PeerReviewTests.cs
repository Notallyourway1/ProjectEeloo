namespace ProjectPluto.Tests
{
    public static class PeerReviewTests
    {
        // A target up a hill is not a side miss: only the miss along the ground counts.
        public static void Toss_IgnoresTheTargetsHeight()
        {
            var trigger = new PlutoTossTrigger();
            var target = new PlutoVec(5000, 600, 0);
            int fired = 0;
            for (double x = 4000; x <= 6000; x += 100)
            {
                if (trigger.ShouldRelease(new PlutoVec(x, 0, 0), target, new PlutoVec(1, 0, 0), new PlutoVec(0, 1, 0)))
                    fired++;
            }
            Assert.Equal(1, fired, 0, "fires although the target is 600 m higher");
        }

        public static void TargetWatch_TellsLostAndChangedApart()
        {
            var watch = new PlutoTargetWatch();
            Assert.True(watch.Update(null) == PlutoTargetChange.Same, "none, still none");
            Assert.True(watch.Update("base") == PlutoTargetChange.Changed, "picked");
            Assert.True(watch.Update("base") == PlutoTargetChange.Same, "kept");
            Assert.True(watch.Update("flag") == PlutoTargetChange.Changed, "swapped");
            Assert.True(watch.Update(null) == PlutoTargetChange.Lost, "gone");
            watch.Update("base");
            watch.Reset();
            Assert.True(watch.Update(null) == PlutoTargetChange.Same, "forgotten after a reset");
        }

        private static readonly System.Func<PlutoVec, PlutoVec> Down = p => new PlutoVec(0, -10, 0);
        private static readonly System.Func<PlutoVec, double> FlatGround = p => p.Y;

        // Time warp hands over a whole minute at once: the fall must still end at the ground.
        public static void Fall_LongStepStopsAtTheGround()
        {
            PlutoVec pos = new PlutoVec(0, 1000, 0), vel = new PlutoVec(100, 0, 0);
            double height = PlutoBallistics.Fall(ref pos, ref vel, Down, 0, 60, FlatGround);
            Assert.True(height <= 0 && height > -100, "stops just below the ground, not 17 km under it");
            Assert.Equal(100 * System.Math.Sqrt(200), pos.X, 60, "and about where it should land");
        }

        public static void Fall_ShortStepIsUnchanged()
        {
            PlutoVec a = new PlutoVec(0, 1000, 0), va = new PlutoVec(100, 5, 0), b = a, vb = va;
            PlutoBallistics.Step(ref a, ref va, new PlutoVec(0, -10, 0), 1e-4, 0.02);
            double height = PlutoBallistics.Fall(ref b, ref vb, Down, 1e-4, 0.02, FlatGround);
            Assert.Equal(a.Y, b.Y, 1e-12, "same position");
            Assert.Equal(va.X, vb.X, 1e-12, "same velocity");
            Assert.Equal(a.Y, height, 1e-12, "height returned");
        }

        public static void Inlet_UnstartSurvivesALoad()
        {
            var inlet = new PlutoInlet();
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
