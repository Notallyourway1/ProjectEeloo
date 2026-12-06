namespace ProjectEeloo.Tests
{
    public static class CrashTests
    {
        // However the missile is destroyed in flight, with or without warheads left, it goes nuclear.
        public static void Crash_DestroyedInFlightDetonates() =>
            Assert.True(EelooCrash.Detonates(false, false, false, false), "destroyed in flight");

        // Time warp and saves remove craft without anything having crashed.
        public static void Crash_RemovedOnRailsDoesNot() =>
            Assert.True(!EelooCrash.Detonates(true, false, false, false), "on rails");

        public static void Crash_WithNoCrashDamageCheatDoesNot() =>
            Assert.True(!EelooCrash.Detonates(false, true, false, false), "cheat on");

        public static void Crash_DetonatesOnlyOnce() =>
            Assert.True(!EelooCrash.Detonates(false, false, true, false), "already gone off");

        // Or one warhead would set off every missile nearby in turn.
        public static void Crash_CaughtInAnotherBlastDoesNot() =>
            Assert.True(!EelooCrash.Detonates(false, false, false, true), "caught in a blast");
    }
}
