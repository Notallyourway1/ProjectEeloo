namespace ProjectEeloo.Tests
{
    public static class CradleTests
    {
        private static readonly EelooVec Nose = new EelooVec(0, 1, 0), Belly = new EelooVec(0, 0, 1);

        private static void Same(EelooVec expected, EelooVec actual, string what)
        {
            Assert.Equal(expected.X, actual.X, 1e-6, what + " x");
            Assert.Equal(expected.Y, actual.Y, 1e-6, what + " y");
            Assert.Equal(expected.Z, actual.Z, 1e-6, what + " z");
        }

        // The player's craft: launcher clicked 15° round from the belly, 1.42 m out, 5.26 m aft.
        public static void Cradle_NearTheBellyGoesStraightUnderIt()
        {
            var offset = new EelooVec(1.42 * System.Math.Sin(15 * System.Math.PI / 180), -5.26,
                1.42 * System.Math.Cos(15 * System.Math.PI / 180));
            Same(Belly, EelooLaunchGeometry.CradleSide(Nose, Belly, offset), "side");
            Same(new EelooVec(0, -5.26, 1.42), EelooLaunchGeometry.CradleOrigin(Nose, Belly, offset), "place");
        }

        // Clicked on the thin body, the cradle still sits clear of the intake and the booster under it.
        public static void Cradle_StaysClearOfTheMissile() =>
            Same(new EelooVec(0, -8, EelooLaunchGeometry.CradleRadiusM),
                EelooLaunchGeometry.CradleOrigin(Nose, Belly, new EelooVec(0, -8, 0.75)), "pushed out");

        public static void Cradle_OnASideStaysOnThatSide() =>
            Same(new EelooVec(1, 0, 0), EelooLaunchGeometry.CradleSide(Nose, Belly, new EelooVec(1.5, 3, 0)), "side");

        public static void Cradle_OnTheCentreLineGoesUnderTheBelly() =>
            Same(Belly, EelooLaunchGeometry.CradleSide(Nose, Belly, new EelooVec(0, -13, 0)), "side");
    }
}
