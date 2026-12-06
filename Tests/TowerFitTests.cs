using System;

namespace ProjectEeloo.Tests
{
    public static class TowerFitTests
    {
        // In the editor child parts hang under their parent, so asking the missile for its colliders also
        // hands back the launcher's own foot. Counting it made the tower grow without end.
        public static void Tower_DoesNotChaseItsOwnFoot()
        {
            const double pivot = 8, missileBottom = 2;
            double length = 4;
            for (int refresh = 0; refresh < 200; refresh++)
            {
                double footBottom = pivot - length - EelooLaunchGeometry.FootThicknessM;
                double lowest = double.PositiveInfinity;
                lowest = EelooLaunchGeometry.LowestPoint(lowest, missileBottom, false);
                lowest = EelooLaunchGeometry.LowestPoint(lowest, footBottom, true);
                length = EelooLaunchGeometry.EditorTowerLength(pivot, lowest);
            }
            Assert.Equal(pivot - missileBottom + EelooLaunchGeometry.GroundClearanceM
                - EelooLaunchGeometry.FootThicknessM, length, 1e-9, "set by the missile alone");
        }

        // Craft saved while the tower was running away must not load hundreds of metres tall.
        public static void Tower_SavedRunawayLengthIsCutDown()
        {
            Assert.Equal(EelooLaunchGeometry.MaxLoadedTowerM, EelooLaunchGeometry.LoadedTowerLength(221.9), 1e-9, "cut");
            Assert.Equal(14, EelooLaunchGeometry.LoadedTowerLength(14), 1e-9, "a normal length is kept");
            Assert.Equal(EelooLaunchGeometry.MinTowerM, EelooLaunchGeometry.LoadedTowerLength(0), 1e-9, "not nothing");
        }
    }
}
