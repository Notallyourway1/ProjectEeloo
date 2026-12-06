namespace ProjectEeloo.Tests
{
    public static class SecondReviewTests
    {
        // As stock does with a part's crewRespawnTime: 0 means the difficulty setting's own time.
        public static void Respawn_ZeroMeansTheDefaultTime()
        {
            Assert.True(EelooRadiation.RespawnPeriod(0) == -1, "0 asks for the default, not for now");
            Assert.True(EelooRadiation.RespawnPeriod(600) == 600, "a part's own time");
            Assert.True(EelooRadiation.RespawnPeriod(-5) == null, "negative: no respawn");
        }

        public static void Toss_OnlyAtThingsNearTheGround()
        {
            Assert.True(EelooTossTrigger.CanBeHit(true, 0), "landed or floating");
            Assert.True(EelooTossTrigger.CanBeHit(false, 50), "a mast or a low hover");
            Assert.True(!EelooTossTrigger.CanBeHit(false, 5000), "a plane");
            Assert.True(!EelooTossTrigger.CanBeHit(false, 100000), "a station in orbit");
        }
    }
}
