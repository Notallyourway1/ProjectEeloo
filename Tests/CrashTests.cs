namespace ProjectPluto.Tests
{
    public static class CrashTests
    {
        public static void Crash_WithWarheadsAboardDetonates()
        {
            Assert.True(PlutoCrash.Detonates(16, false, false), "full load");
            Assert.True(PlutoCrash.Detonates(1, false, false), "last warhead");
        }

        public static void Crash_WithNoWarheadsDoesNot() =>
            Assert.True(!PlutoCrash.Detonates(0, false, false), "empty");

        public static void Crash_WithNoCrashDamageCheatDoesNot() =>
            Assert.True(!PlutoCrash.Detonates(16, true, false), "cheat on");

        public static void Crash_DetonatesOnlyOnce() =>
            Assert.True(!PlutoCrash.Detonates(16, false, true), "already gone off");
    }
}
