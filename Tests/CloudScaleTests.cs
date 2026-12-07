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

        // The smoke cloud's cap: a small flat dome at first, 3 km high and 3.75 km across when grown.
        public static void Cap_GrowsFromASmallDomeToFullSize()
        {
            EelooCloudScale.Cap(0, 280, 135, 3000, 3750, out double top, out double radius, out double depth);
            Assert.Equal(280, top, 1e-9, "top at the start");
            Assert.Equal(135, radius, 1e-9, "radius at the start");
            Assert.Equal(135 * 0.55, depth, 1e-9, "depth at the start");
            EelooCloudScale.Cap(1, 280, 135, 3000, 3750, out top, out radius, out depth);
            Assert.Equal(3000, top, 1e-9, "top when grown");
            Assert.Equal(3750, radius, 1e-9, "radius when grown");
            Assert.Equal(1500, depth, 1e-9, "depth when grown");
        }

        // Seen in game: while the smoke cap had a 430 m radius the volumetric one was painted at 1,350 m and
        // stood three times as wide. It now takes over only once it fits.
        public static void Handover_OnlyOnceTheVolumetricCapFits()
        {
            double grow = EelooCloudScale.FitGrowth(135, 3750);
            Assert.True(grow > 0 && grow < 0.6, "early in the cloud's growth: " + grow);
            double smoke = 135 + (3750 - 135) * grow;
            Assert.True(EelooCloudScale.CapBrushRadius(135, 3750, grow) <= smoke * EelooCloudScale.BrushToVisible + 1e-6,
                "fits");
            double before = grow - 0.05;
            Assert.True(EelooCloudScale.CapBrushRadius(135, 3750, before)
                > (135 + (3750 - 135) * before) * EelooCloudScale.BrushToVisible + 1, "and not before");
        }

        public static void Handover_AgeFollowsTheGrowthCurve()
        {
            foreach (double grow in new[] { 0.0, 0.1, 0.33, 0.5, 0.9, 1.0 })
            {
                double t = (EelooCloudScale.AgeAtGrowth(grow, 7, 40) - 7) / 40;
                Assert.Equal(grow, t * t * (3 - 2 * t), 1e-9, "growth " + grow);
            }
        }

        // A layer's type is chosen so that its top is where the smoke cloud's is.
        public static void Types_PutTheTopWhereTheSmokeIs()
        {
            Assert.Equal(0, EelooCloudScale.TypeFor(500, 982, 3136), 1e-9, "lower than the shorter type");
            Assert.Equal(0.5, EelooCloudScale.TypeFor((982 + 3136) / 2.0, 982, 3136), 1e-9, "half way");
            Assert.Equal(1, EelooCloudScale.TypeFor(5000, 982, 3136), 1e-9, "higher than the taller");
        }

        // The heights the code works with are copies of the cloud config's.
        public static void Types_HeightsMatchTheCloudConfig()
        {
            string config = System.IO.File.ReadAllText("GameData/ProjectPluto/PlutoMushroom.cfg");
            Assert.Equal(TopOf(config, "capLow"), EelooCloudScale.CapLowTopM, 0, "capLow");
            Assert.Equal(TopOf(config, "capHigh"), EelooCloudScale.CapHighTopM, 0, "capHigh");
            Assert.Equal(TopOf(config, "stemShort"), EelooCloudScale.StemShortTopM, 0, "stemShort");
            Assert.Equal(TopOf(config, "stemTall"), EelooCloudScale.StemTallTopM, 0, "stemTall");
        }

        private static double TopOf(string config, string type)
        {
            int at = config.IndexOf("typeName = " + type, System.StringComparison.Ordinal);
            var found = System.Text.RegularExpressions.Regex.Match(config.Substring(at), @"maxAltitude = (\d+)");
            return double.Parse(found.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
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
