namespace ProjectEeloo.Tests
{
    public static class BdaLinkTests
    {
        // BDArmory's weapon manager calls Part.force_activate when it starts, which lit the boosters the
        // moment the flight scene loaded. It is only added once the missile has been launched.
        public static void WeaponManager_NotAddedBeforeLaunch() =>
            Assert.True(!EelooBdaLink.ShouldAttach(bdaInstalled: true, boostersLit: false, boostersGone: false,
                vesselHasManager: false, alreadyTried: false), "attached before launch");

        public static void WeaponManager_AddedOnceTheBoostersAreLit() =>
            Assert.True(EelooBdaLink.ShouldAttach(true, true, false, false, false), "not attached at launch");

        // After a quickload, or switching back to it, the missile is cruising with its boosters long gone:
        // it must still be something BDArmory can target.
        public static void WeaponManager_AddedAgainAfterAReloadInFlight() =>
            Assert.True(EelooBdaLink.ShouldAttach(true, false, true, false, false), "not attached after a reload");

        public static void WeaponManager_NotAddedWithoutBdArmory() =>
            Assert.True(!EelooBdaLink.ShouldAttach(false, true, false, false, false), "attached without BDArmory");

        // A craft carrying the missile may have its own weapon manager: a second one would fight it.
        public static void WeaponManager_NotAddedWhenTheCraftHasOne() =>
            Assert.True(!EelooBdaLink.ShouldAttach(true, true, false, true, false), "added a second one");

        // A failed attempt is not repeated every physics step.
        public static void WeaponManager_NotRetriedAfterAnAttempt() =>
            Assert.True(!EelooBdaLink.ShouldAttach(true, true, false, false, true), "retried after trying");

        public static void Team_ConfiguredWhenThePlayerHasNotChosen() =>
            Assert.True(EelooBdaLink.Team("", "B") == "B", "configured team");

        public static void Team_ThePlayersChoiceSurvivesAReload() =>
            Assert.True(EelooBdaLink.Team("C", "B") == "C", "saved team");

        // A new weapon manager starts on team A, the defenders' usual team, which would not shoot at it.
        // A missile carried by a craft with its own weapon manager belongs to that side: put on team B
        // regardless, a team A carrier's own guns shot it as it left, and it went off beside them.
        public static void Team_TakesTheLaunchingCraftsSide() =>
            Assert.True(EelooBdaLink.Team(EelooBdaLink.Remember("", "A"), "B") == "A", "carrier's team");

        public static void Team_AnUnreadableCarrierTeamChangesNothing()
        {
            Assert.True(EelooBdaLink.Remember("C", null) == "C", "no team");
            Assert.True(EelooBdaLink.Remember("C", "  ") == "C", "blank team");
        }

        public static void Team_BWhenNothingIsSet()
        {
            Assert.True(EelooBdaLink.Team(null, null) == "B", "nothing at all");
            Assert.True(EelooBdaLink.Team("  ", "") == "B", "blank");
        }
    }
}
