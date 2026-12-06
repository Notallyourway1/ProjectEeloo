namespace ProjectEeloo.Tests
{
    public static class CloudScaleTests
    {
        // Kundial's cloud is 11 km tall; Eeloo's is 3 km, so heights and sizes from its layers shrink to this.
        public static void Scale_ShrinksTheSundialCloudToEeloosHeight()
        {
            Assert.Equal(3000.0 / 11000.0, EelooCloudScale.Factor(3000), 1e-12, "factor");
            Assert.Equal(10500 * 3000.0 / 11000.0, EelooCloudScale.Scaled(10500, 3000), 1e-9, "a layer height");
        }

        // The cloud mod paints on a grid about 460 m across: a stem thinner than a cell or two shows as nothing.
        public static void Scale_StemIsAlwaysAFewCellsWide()
        {
            Assert.True(EelooCloudScale.StemRadius(0) >= 1.4 * EelooCloudScale.GridCellM, "grid cells at the start");
            Assert.True(EelooCloudScale.StemRadius(1) > EelooCloudScale.StemRadius(0), "grows");
            Assert.True(EelooCloudScale.StemRadius(1) < 0.3 * 3750, "still narrower than the cap");
        }

        // The first seconds of a burst: the built-in cap is only 135 m across, but the stem is kept a few
        // grid cells wide. Painted as they were, a wide stem under a tiny cap showed as a pillar. The cap is
        // always at least this much wider than the stem, so it reads as a mushroom from the start.
        public static void Scale_CapIsAlwaysWiderThanTheStem()
        {
            for (double grow = 0; grow <= 1.0001; grow += 0.05)
                Assert.True(EelooCloudScale.CapBrushRadius(135, 3750, grow)
                    >= EelooCloudScale.CapOverStem * EelooCloudScale.StemRadius(grow) - 1e-9,
                    "the cap is too narrow at growth " + grow);
        }

        // Eeloo's own cap goes from 135 m to 3,750 m across its growth; the brush is a little wider than it.
        // Early on the stem sets a floor under it (see above).
        public static void Scale_CapBrushFollowsTheBuiltInCap()
        {
            Assert.True(EelooCloudScale.CapBrushRadius(135, 3750, 0) >= 135 * EelooCloudScale.BrushToVisible, "start");
            Assert.Equal(3750 * EelooCloudScale.BrushToVisible, EelooCloudScale.CapBrushRadius(135, 3750, 1), 1e-9, "end");
            Assert.Equal((135 + 3750) / 2.0 * EelooCloudScale.BrushToVisible, EelooCloudScale.CapBrushRadius(135, 3750, 0.5), 1e-9, "middle");
        }

        // Only a ground burst under a full-height cloud on low ground fits the layers.
        public static void Scale_OnlyFittingBurstsGetTheVolumetricCloud()
        {
            Assert.True(EelooCloudScale.Fits(3000, 70, 0), "a burst at the space centre");
            Assert.True(!EelooCloudScale.Fits(3000, 70, 0.5), "an air burst");
            Assert.True(!EelooCloudScale.Fits(3000, 1500, 0), "ground too high for the layers' heights");
            Assert.True(!EelooCloudScale.Fits(900, 70, 0), "a cloud cut short by the top of the air");
        }
    }
}
