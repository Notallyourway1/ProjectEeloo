namespace ProjectEeloo.Tests
{
    public static class ReactorDemandTests
    {
        public static void Demand_BoostWarmupIsFullPower()
        {
            Assert.Equal(1, EelooReactorModel.Demand(EelooReactorState.Warming, true, 0, 0), 1e-12, "boost warm-up");
        }

        public static void Demand_RestartFollowsThrottleAndAir()
        {
            Assert.Equal(0, EelooReactorModel.Demand(EelooReactorState.Warming, false, 0, 1), 1e-12, "throttle closed");
            Assert.Equal(0.3, EelooReactorModel.Demand(EelooReactorState.Warming, false, 1, 0.3), 1e-12, "air-limited");
            Assert.Equal(0.5, EelooReactorModel.Demand(EelooReactorState.Running, true, 0.5, 1), 1e-12, "running");
        }

        // A restart at closed throttle must still reach Running (not stay Warming forever).
        public static void Restart_AtClosedThrottleReachesRunning()
        {
            var m = new EelooReactorModel();
            m.Start();
            m.Update(0.02, 1, 1);
            m.Scram();
            for (int i = 0; i < 5000 && m.CoreTempC >= EelooConstants.RestartTempC; i++)
                m.Update(0.02, 0, 1);
            m.Restart();
            m.Update(0.02, EelooReactorModel.Demand(m.State, false, 0, 1), 1);
            Assert.True(m.State == EelooReactorState.Running, "running at zero demand");
            Assert.Equal(0, m.PowerFraction, 1e-12, "no power at closed throttle");
        }
    }
}
