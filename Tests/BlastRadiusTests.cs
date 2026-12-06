namespace ProjectEeloo.Tests
{
    public static class BlastRadiusTests
    {
        // 1.5 km unless the player moves the slider, which runs from 500 m to 5 km.
        public static void Radius_DefaultsAndStaysOnTheSlider()
        {
            Assert.Equal(1500, EelooConstants.DamageRadiusM, 0, "default");
            Assert.Equal(1500, EelooBlastRule.Radius(1500), 0, "kept");
            Assert.Equal(500, EelooBlastRule.Radius(0), 0, "not below the slider");
            Assert.Equal(5000, EelooBlastRule.Radius(100000), 0, "not above it");
        }

        // The craft the player's test crash left standing, 1,014 m away.
        public static void Radius_DefaultReachesAKilometre() =>
            Assert.True(EelooBlastRule.Reaches(true, 1014, EelooBlastRule.Radius(EelooConstants.DamageRadiusM)),
                "destroyed");
    }
}
