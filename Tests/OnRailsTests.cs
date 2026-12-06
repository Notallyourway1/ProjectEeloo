namespace ProjectEeloo.Tests
{
    public static class OnRailsTests
    {
        // Under on-rails time warp a shut-down core must keep cooling, or it is still too hot to restart
        // however far the clock is run on.
        public static void Reactor_ShutDownCoreCoolsOnRails()
        {
            EelooReactorModel hot = EelooReactorModel.Load("Scrammed;0;1500");
            hot.CoolOnRails(600);
            Assert.Equal(EelooConstants.AmbientC, hot.CoreTempC, 0.01, "cooled after ten minutes");
            Assert.True(hot.State == EelooReactorState.Scrammed, "still shut down");
            hot.Restart();
            Assert.True(hot.State == EelooReactorState.Warming, "can be restarted");
        }

        public static void Reactor_RunningCoreIsLeftAloneOnRails()
        {
            EelooReactorModel running = EelooReactorModel.Load("Running;1;1277");
            running.CoolOnRails(600);
            Assert.Equal(1277, running.CoreTempC, 1e-9, "temperature held");
            Assert.Equal(1, running.PowerFraction, 1e-9, "power held");
        }
    }
}
