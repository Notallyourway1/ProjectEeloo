namespace ProjectPluto.Tests
{
    public static class WaterfallVersionTests
    {
        // Waterfall up to 0.9 hands out a controller's values itself.
        public sealed class OldModule
        {
            public float[] GetControllerValues(string name) => name == "throttle" ? new[] { 0.25f } : null;
        }

        // 0.11 only finds the controller, which is then asked.
        public sealed class Controller
        {
            public float[] Values;
            public float[] Get() => Values;
        }

        public sealed class NewModule
        {
            public Controller Throttle = new Controller();
            public Controller FindController(string name) => name == "throttle" ? Throttle : null;
        }

        public static void Reader_WorksWithOldWaterfall()
        {
            var read = PlutoPlumeLink.Reader(new OldModule());
            Assert.Equal(0.25, read("throttle")[0], 1e-9, "value");
            Assert.True(read("other") == null, "no such controller");
        }

        public static void Reader_WorksWithNewWaterfall()
        {
            var module = new NewModule();
            var read = PlutoPlumeLink.Reader(module);
            Assert.True(read("throttle") == null, "not set up yet");
            module.Throttle.Values = new[] { 0.5f };
            Assert.Equal(0.5, read("throttle")[0], 1e-9, "value");
            Assert.True(read("other") == null, "no such controller");
        }

        public static void Reader_SaysSoWhenThereIsNoWayIn() =>
            Assert.True(PlutoPlumeLink.Reader(new object()) == null, "unknown version");
    }
}
