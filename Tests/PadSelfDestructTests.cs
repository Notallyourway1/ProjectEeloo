namespace ProjectEeloo.Tests
{
    public static class PadSelfDestructTests
    {
        private static bool Blows(double seconds, bool there, double distance) =>
            EelooPadRule.SelfDestructs(seconds, there, distance, 60);

        public static void Pad_BlowsOnceTheMissileIsClear()
        {
            Assert.True(!Blows(2, true, 59), "still close");
            Assert.True(Blows(2, true, 61), "clear");
        }

        public static void Pad_NeverBlowsWhileTheMissileSitsOnIt() =>
            Assert.True(!Blows(600, true, 3), "missile still there");

        public static void Pad_NeverBlowsInTheFirstSecond() =>
            Assert.True(!Blows(0.5, true, 500), "too soon");

        // Destroyed or out of loading range; waits longer, as a reload brings craft back one by one.
        public static void Pad_BlowsAfterAWaitWhenTheMissileIsGone()
        {
            Assert.True(!Blows(2, false, 0), "not yet");
            Assert.True(Blows(3.1, false, 0), "gone");
        }

        public static void Pad_DistanceZeroTurnsSelfDestructOff() =>
            Assert.True(!EelooPadRule.SelfDestructs(600, false, 0, 0), "off");
    }
}
