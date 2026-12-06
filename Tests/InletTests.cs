namespace ProjectEeloo.Tests
{
    public static class InletTests
    {
        private static void Fly(EelooInlet inlet, double mach, double seconds)
        {
            for (int i = 0; i < (int)(seconds / 0.02); i++)
                inlet.Update(0.02, mach);
        }

        public static void Inlet_StartedAtDesignSpeed()
        {
            var inlet = new EelooInlet();
            Fly(inlet, 4.2, 5);
            Assert.True(inlet.Started, "started at Mach 4.2");
            Assert.Equal(1, inlet.CaptureFactor, 1e-9, "full capture");
        }

        public static void Inlet_UnstartsAboveLimit()
        {
            var inlet = new EelooInlet();
            Assert.True(inlet.Update(0.02, 4.6) == EelooInlet.Change.Unstarted, "reports the unstart");
            Assert.True(!inlet.Started, "unstarted");
            Assert.Equal(EelooConstants.UnstartCapture, inlet.CaptureFactor, 1e-9, "capture collapses");
        }

        public static void Inlet_StaysUnstartedUntilSlowEnough()
        {
            var inlet = new EelooInlet();
            inlet.Update(0.02, 4.6);
            Fly(inlet, 4.2, 10);
            Assert.True(!inlet.Started, "Mach 4.2 is not slow enough to restart");
        }

        public static void Inlet_RestartsAfterSlowingDown()
        {
            var inlet = new EelooInlet();
            inlet.Update(0.02, 4.6);
            Fly(inlet, 3.8, 1);
            Assert.True(!inlet.Started, "needs 2 s below the restart speed");
            Fly(inlet, 3.8, 1.5);
            Assert.True(inlet.Started, "restarted");
        }

        public static void Inlet_UnstartedCaptureCutsThrust()
        {
            double full = EelooRamjet.Compute(600e6, 0.4, 1350, 230).ThrustN;
            double unstarted = EelooRamjet.Compute(600e6, 0.4, 1350, 230,
                EelooConstants.IntakeAreaM2 * EelooConstants.UnstartCapture).ThrustN;
            Assert.True(unstarted < 0.3 * full, "unstart costs most of the thrust");
        }
    }
}
