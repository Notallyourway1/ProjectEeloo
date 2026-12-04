namespace ProjectPluto.Tests
{
    public static class CradleTests
    {
        private static readonly PlutoVec Nose = new PlutoVec(0, 1, 0), Belly = new PlutoVec(0, 0, 1);

        private static void Same(PlutoVec expected, PlutoVec actual, string what)
        {
            Assert.Equal(expected.X, actual.X, 1e-6, what + " x");
            Assert.Equal(expected.Y, actual.Y, 1e-6, what + " y");
            Assert.Equal(expected.Z, actual.Z, 1e-6, what + " z");
        }

        // The player's craft: launcher clicked 15° round from the belly, 1.42 m out, 5.26 m aft.
        public static void Cradle_NearTheBellyGoesStraightUnderIt()
        {
            var offset = new PlutoVec(1.42 * System.Math.Sin(15 * System.Math.PI / 180), -5.26,
                1.42 * System.Math.Cos(15 * System.Math.PI / 180));
            Same(Belly, PlutoLaunchGeometry.CradleSide(Nose, Belly, offset), "side");
            Same(new PlutoVec(0, -5.26, 1.42), PlutoLaunchGeometry.CradleOrigin(Nose, Belly, offset), "place");
        }

        // Clicked on the thin body, the cradle still sits clear of the intake and the booster under it.
        public static void Cradle_StaysClearOfTheMissile() =>
            Same(new PlutoVec(0, -8, PlutoLaunchGeometry.CradleRadiusM),
                PlutoLaunchGeometry.CradleOrigin(Nose, Belly, new PlutoVec(0, -8, 0.75)), "pushed out");

        public static void Cradle_OnASideStaysOnThatSide() =>
            Same(new PlutoVec(1, 0, 0), PlutoLaunchGeometry.CradleSide(Nose, Belly, new PlutoVec(1.5, 3, 0)), "side");

        public static void Cradle_OnTheCentreLineGoesUnderTheBelly() =>
            Same(Belly, PlutoLaunchGeometry.CradleSide(Nose, Belly, new PlutoVec(0, -13, 0)), "side");
    }
}
