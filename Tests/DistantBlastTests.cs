namespace ProjectPluto.Tests
{
    public static class DistantBlastTests
    {
        // A craft too far from the player to be loaded is still destroyed if a warhead lands on it.
        public static void Blast_ReachesUnloadedCraftInRange()
        {
            Assert.True(PlutoBlastRule.DestroysUnloaded(false, true, false, 0, 500), "direct hit");
            Assert.True(PlutoBlastRule.DestroysUnloaded(false, true, false, 500, 500), "at the edge");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(false, true, false, 501, 500), "out of range");
        }

        public static void Blast_LeavesOtherCraftAlone()
        {
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, true, false, 0, 500), "loaded: handled part by part");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(false, false, false, 0, 500), "another planet or moon");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(false, true, true, 0, 500), "already gone");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(false, true, false, double.NaN, 500), "position unknown");
        }
    }
}
