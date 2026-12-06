using System;

namespace ProjectPluto.Tests
{
    // Re-aiming the launcher on the pad: after the craft turns about the missile, it is moved up or down
    // so its lowest point is again GroundClearanceM above the ground, and the tower then reaches down.
    public static class FlightTiltTests
    {
        private static double Shift(double lowestAboveGround) => PlutoLaunchGeometry.GroundFitShiftM(lowestAboveGround);

        public static void GroundFit_CraftTooHighComesDown() =>
            Assert.True(Math.Abs(Shift(3.0) - (-(3.0 - PlutoLaunchGeometry.GroundClearanceM))) < 1e-9, "3 m up: " + Shift(3.0));

        public static void GroundFit_CraftTooLowGoesUp() =>
            Assert.True(Math.Abs(Shift(0.2) - (PlutoLaunchGeometry.GroundClearanceM - 0.2)) < 1e-9, "0.2 m up: " + Shift(0.2));

        public static void GroundFit_CraftBelowGroundGoesUp() =>
            Assert.True(Shift(-2.0) > 2.9, "2 m under the ground: " + Shift(-2.0));

        public static void GroundFit_AlreadyClearIsLeftAlone() =>
            Assert.True(Math.Abs(Shift(PlutoLaunchGeometry.GroundClearanceM)) < 1e-9, "at the clearance");

        // A measurement that went wrong must not fling the craft: the move has a limit.
        public static void GroundFit_NeverMovesFartherThanTheLimit()
        {
            foreach (double bad in new[] { 500.0, -500.0, double.PositiveInfinity, double.NegativeInfinity })
                Assert.True(Math.Abs(Shift(bad)) <= PlutoLaunchGeometry.MaxGroundFitShiftM + 1e-9, "from " + bad);
        }

        public static void GroundFit_NoMeasurementMeansNoMove() =>
            Assert.True(Shift(double.NaN) == 0, "NaN");
    }
}
