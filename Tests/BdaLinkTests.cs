namespace ProjectEeloo.Tests
{
    public static class BdaLinkTests
    {
        // BDArmory's weapon manager calls Part.force_activate when it starts, which lit the boosters the
        // moment the flight scene loaded. It is only added once the boosters are lit by staging.
        public static void WeaponManager_NotAddedBeforeTheBoostersAreLit() =>
            Assert.True(!EelooBdaLink.ShouldAttach(bdaInstalled: true, boostersLit: false, hasManager: false,
                alreadyTried: false), "attached before launch");

        public static void WeaponManager_AddedOnceTheBoostersAreLit() =>
            Assert.True(EelooBdaLink.ShouldAttach(true, true, false, false), "not attached after launch");

        public static void WeaponManager_NotAddedWithoutBdArmory() =>
            Assert.True(!EelooBdaLink.ShouldAttach(false, true, false, false), "attached without BDArmory");

        public static void WeaponManager_NotAddedTwice() =>
            Assert.True(!EelooBdaLink.ShouldAttach(true, true, true, false), "attached over an existing one");

        // A failed attempt is not repeated every physics step.
        public static void WeaponManager_NotRetriedAfterAnAttempt() =>
            Assert.True(!EelooBdaLink.ShouldAttach(true, true, false, true), "retried after trying");
    }
}
