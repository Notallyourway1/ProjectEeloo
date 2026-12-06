namespace ProjectEeloo.Tests
{
    public static class TrailLookTests
    {
        public static void TrailLook_SpreadsWithAge()
        {
            Assert.Equal(EelooTrailLook.NozzleWidthM, EelooTrailLook.WidthM(0), 1e-9, "thin at the nozzle");
            Assert.True(EelooTrailLook.WidthM(60) > EelooTrailLook.WidthM(10), "wider when older");
            Assert.Equal(EelooTrailLook.SpreadWidthM, EelooTrailLook.WidthM(1e6), 1e-9, "capped");
        }

        public static void TrailLook_FadesInThenOut()
        {
            Assert.Equal(0, EelooTrailLook.Alpha(0), 1e-9, "no hard edge at the nozzle");
            Assert.True(EelooTrailLook.Alpha(1) > EelooTrailLook.Alpha(0.1), "thickens into view");
            Assert.True(EelooTrailLook.Alpha(120) < EelooTrailLook.Alpha(5), "fades with age");
            Assert.Equal(0, EelooTrailLook.Alpha(EelooConstants.TrailLifeSeconds), 1e-9, "gone at end of life");
            Assert.True(EelooTrailLook.Alpha(1) <= EelooTrailLook.PeakAlpha, "never above peak");
        }

        public static void TrailLook_CoolsToBlueGrey()
        {
            EelooTrailLook.Colour(0, out double r0, out _, out double b0);
            EelooTrailLook.Colour(120, out double r1, out _, out double b1);
            Assert.True(r0 > b0, "warm when fresh");
            Assert.True(b1 > r1, "blue-grey when old");
        }
    }
}
