namespace ProjectEeloo.Tests
{
    public static class DistantBlastTests
    {
        // A craft too far from the player to be loaded is still destroyed if a warhead lands on it.
        public static void Blast_ReachesUnloadedCraftInRange()
        {
            Assert.True(EelooBlastRule.DestroysUnloaded(true, false, true, false, 0, 500), "direct hit");
            Assert.True(EelooBlastRule.DestroysUnloaded(true, false, true, false, 500, 500), "at the edge");
            Assert.True(!EelooBlastRule.DestroysUnloaded(true, false, true, false, 501, 500), "out of range");
        }

        public static void Blast_LeavesOtherCraftAlone()
        {
            Assert.True(!EelooBlastRule.DestroysUnloaded(true, true, true, false, 0, 500), "loaded: handled part by part");
            Assert.True(!EelooBlastRule.DestroysUnloaded(true, false, false, false, 0, 500), "another planet or moon");
            Assert.True(!EelooBlastRule.DestroysUnloaded(true, false, true, true, 0, 500), "already gone");
            Assert.True(!EelooBlastRule.DestroysUnloaded(true, false, true, false, double.NaN, 500), "position unknown");
        }

        // With destruction switched off in the settings, a blast is only looks and sound.
        public static void Blast_SwitchedOffDestroysNothing()
        {
            Assert.True(!EelooBlastRule.Reaches(false, 0, 500), "a loaded part at the centre");
            Assert.True(!EelooBlastRule.DestroysUnloaded(false, false, true, false, 0, 500), "a distant craft");
            Assert.True(EelooBlastRule.Reaches(true, 499, 500), "switched on");
        }
    }
}
