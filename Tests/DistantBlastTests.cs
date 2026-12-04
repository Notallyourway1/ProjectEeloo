namespace ProjectPluto.Tests
{
    public static class DistantBlastTests
    {
        // A craft too far from the player to be loaded is still destroyed if a warhead lands on it.
        public static void Blast_ReachesUnloadedCraftInRange()
        {
            Assert.True(PlutoBlastRule.DestroysUnloaded(true, false, true, false, 0, 500), "direct hit");
            Assert.True(PlutoBlastRule.DestroysUnloaded(true, false, true, false, 500, 500), "at the edge");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, false, true, false, 501, 500), "out of range");
        }

        public static void Blast_LeavesOtherCraftAlone()
        {
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, true, true, false, 0, 500), "loaded: handled part by part");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, false, false, false, 0, 500), "another planet or moon");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, false, true, true, 0, 500), "already gone");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(true, false, true, false, double.NaN, 500), "position unknown");
        }

        // With destruction switched off in the settings, a blast is only looks and sound.
        public static void Blast_SwitchedOffDestroysNothing()
        {
            Assert.True(!PlutoBlastRule.Reaches(false, 0, 500), "a loaded part at the centre");
            Assert.True(!PlutoBlastRule.DestroysUnloaded(false, false, true, false, 0, 500), "a distant craft");
            Assert.True(PlutoBlastRule.Reaches(true, 499, 500), "switched on");
        }
    }
}
