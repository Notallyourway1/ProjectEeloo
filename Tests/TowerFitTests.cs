using System;

namespace ProjectPluto.Tests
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
                double footBottom = pivot - length - PlutoLaunchGeometry.FootThicknessM;
                double lowest = double.PositiveInfinity;
                lowest = PlutoLaunchGeometry.LowestPoint(lowest, missileBottom, false);
                lowest = PlutoLaunchGeometry.LowestPoint(lowest, footBottom, true);
                length = PlutoLaunchGeometry.EditorTowerLength(pivot, lowest);
            }
            Assert.Equal(pivot - missileBottom + PlutoLaunchGeometry.GroundClearanceM
                - PlutoLaunchGeometry.FootThicknessM, length, 1e-9, "set by the missile alone");
        }

        // Craft saved while the tower was running away must not load hundreds of metres tall.
        public static void Tower_SavedRunawayLengthIsCutDown()
        {
            Assert.Equal(PlutoLaunchGeometry.MaxLoadedTowerM, PlutoLaunchGeometry.LoadedTowerLength(221.9), 1e-9, "cut");
            Assert.Equal(14, PlutoLaunchGeometry.LoadedTowerLength(14), 1e-9, "a normal length is kept");
            Assert.Equal(PlutoLaunchGeometry.MinTowerM, PlutoLaunchGeometry.LoadedTowerLength(0), 1e-9, "not nothing");
        }
    }
}
