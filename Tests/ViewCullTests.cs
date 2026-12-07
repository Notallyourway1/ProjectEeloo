namespace ProjectEeloo.Tests
{
    // Effects wholly off screen are not worked out or drawn; anything that could show at all still is.
    public static class ViewCullTests
    {
        // Signed distances of a sphere's centre from the view's side planes: positive is inside.
        public static void Cull_CentreInViewIsSeen() =>
            Assert.True(EelooViewCull.Sees(new double[] { 50, 20, 30, 10, 400 }, 5, 100), "in view");

        public static void Cull_WhollyOutsideOnePlaneIsNotSeen() =>
            Assert.True(!EelooViewCull.Sees(new double[] { 500, -300, 30, 10, 400 }, 5, 100), "off to one side");

        public static void Cull_PartlyOutsideIsStillSeen() =>
            Assert.True(EelooViewCull.Sees(new double[] { 500, -90, 30, 10, 400 }, 5, 100), "an edge shows");

        // The camera can still be turning this frame: a little beyond the edge is kept, so nothing pops in.
        public static void Cull_KeepsAMarginPastTheEdge() =>
            Assert.True(EelooViewCull.Sees(new double[] { 500, -110, 30, 10, 400 }, 5, 100), "just past the edge");

        // Only the planes asked about count (the far plane is left out).
        public static void Cull_IgnoresPlanesNotAskedAbout() =>
            Assert.True(EelooViewCull.Sees(new double[] { 50, 20, 30, 10, 400, -99999 }, 5, 100), "far plane");

        public static void Cull_UnreadableNumbersAreDrawn()
        {
            Assert.True(EelooViewCull.Sees(new double[] { double.NaN, 1, 1, 1, 1 }, 5, 100), "bad distance");
            Assert.True(EelooViewCull.Sees(new double[] { 1, 1, 1, 1, 1 }, 5, double.NaN), "bad radius");
        }
    }
}
