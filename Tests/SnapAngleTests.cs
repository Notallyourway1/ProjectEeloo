using System;

namespace ProjectEeloo.Tests
{
    public static class SnapAngleTests
    {
        private static readonly EelooVec Nose = new EelooVec(0, 1, 0), Belly = new EelooVec(0, 0, 1);

        // A launcher of this radius from the missile's axis, this many degrees round from its belly.
        private static EelooVec At(double degrees, double nudge = 0)
        {
            double a = (degrees + nudge) * Math.PI / 180;
            return new EelooVec(1.0 * Math.Sin(a), -1.5, 1.0 * Math.Cos(a));
        }

        private static bool UnderTheBelly(EelooVec side) => EelooVec.Dot(side, Belly) > 0.999999;

        // The editor snaps parts to 45° steps. A launcher put exactly 45° from the belly was on the edge of
        // "goes under the belly", and the cradle jumped between two sides as the last decimal wobbled.
        public static void Cradle_AtTheEditorsSnapAngleStaysUnderTheBelly()
        {
            foreach (double nudge in new[] { -1e-9, 0, 1e-9, -1e-4, 1e-4 })
                Assert.True(UnderTheBelly(EelooLaunchGeometry.CradleSide(Nose, Belly, At(45, nudge))),
                    "45° with a wobble of " + nudge);
        }

        // Every common snap step must be clear of the edge, so none of them can flip it.
        public static void Cradle_EdgeIsNotOnAnyCommonSnapStep()
        {
            foreach (double step in new double[] { 5, 10, 15, 22.5, 30, 45, 90 })
            {
                double remainder = EelooLaunchGeometry.BellySnapDeg % step;
                double clear = Math.Min(remainder, step - remainder);
                Assert.True(clear > 1, "a " + step + "° snap lands " + clear + "° from the edge");
            }
        }

        // A launcher clearly round the side stays on that side.
        public static void Cradle_WellRoundTheSideStaysThere() =>
            Assert.True(!UnderTheBelly(EelooLaunchGeometry.CradleSide(Nose, Belly, At(90))), "90° is a side mount");
    }
}
