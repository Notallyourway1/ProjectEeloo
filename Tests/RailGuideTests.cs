using System;

namespace ProjectPluto.Tests
{
    public static class RailGuideTests
    {
        // 35° launch: the rail points up and along x, gravity straight down.
        private static readonly PlutoVec Axis = new PlutoVec(
            Math.Cos(35 * Math.PI / 180), Math.Sin(35 * Math.PI / 180), 0);
        private static readonly PlutoVec Gravity = new PlutoVec(0, -9.81, 0);

        // The rail carries the weight across it, so what is left pulls only along it.
        public static void Rail_LeavesOnlyThePullAlongIt()
        {
            PlutoVec left = Gravity + PlutoRailGuide.Support(Gravity, Axis);
            Assert.Equal(0, (left - Axis * PlutoVec.Dot(left, Axis)).Length, 1e-9, "nothing across the rail");
            Assert.Equal(PlutoVec.Dot(Gravity, Axis), PlutoVec.Dot(left, Axis), 1e-9, "along the rail as before");
        }

        public static void Rail_UprightHasNothingToCarry() =>
            Assert.Equal(0, PlutoRailGuide.Support(Gravity, new PlutoVec(0, 1, 0)).Length, 1e-9, "no support");

        // The tail has to pass the front end of the cradle, from wherever along it the launcher sits.
        public static void Rail_HoldsUntilTheTailIsPastTheCradle()
        {
            double clear = PlutoRailGuide.ClearTravelM(0.25);
            Assert.Equal(0.25 + PlutoRailGuide.HalfLengthM + PlutoRailGuide.MissileTailM, clear, 1e-9, "travel");
            Assert.True(PlutoRailGuide.Holds(1, clear - 0.1, clear), "still over the cradle");
            Assert.True(!PlutoRailGuide.Holds(1, clear + 0.1, clear), "clear");
            Assert.Equal(0, PlutoRailGuide.ClearTravelM(-40), 1e-9, "a cradle behind the tail holds nothing");
        }

        // Released without the boosters lit, it must not be left hanging in the air.
        public static void Rail_LetsGoOfAMissileThatIsNotLeaving()
        {
            Assert.True(!PlutoRailGuide.Holds(1, -1, 20), "sliding back");
            Assert.True(!PlutoRailGuide.Holds(PlutoRailGuide.MaxSeconds + 0.1, 0, 20), "sitting there");
        }

        private static double Level(double offVerticalDeg) =>
            Math.Pow(Math.Sin(offVerticalDeg * Math.PI / 180), 2);

        // Near straight up the smallest lean away from the belly would read as flying upside down.
        public static void Steering_HoldsRollNearStraightUp()
        {
            Assert.True(!PlutoRunController.BankReadable(Level(0)), "straight up");
            Assert.True(!PlutoRunController.BankReadable(Level(5)), "nearly straight up");
            Assert.True(PlutoRunController.BankReadable(Level(15)), "steep climb");
            Assert.True(PlutoRunController.BankReadable(Level(90)), "level flight");
        }
    }
}
