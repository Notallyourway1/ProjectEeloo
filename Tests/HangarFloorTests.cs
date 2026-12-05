namespace ProjectPluto.Tests
{
    public static class HangarFloorTests
    {
        // Tilting steeply swings the tail down and takes the launcher's base under the hangar floor.
        public static void Floor_LiftsACraftWhoseBaseIsUnderIt()
        {
            Assert.Equal(3.7, PlutoLaunchGeometry.LiftAboveFloor(-3.7), 1e-9, "up by as much as it was under");
        }

        // A craft already clear of the floor stays where the player has it.
        public static void Floor_LeavesACraftAboveItAlone()
        {
            Assert.Equal(0, PlutoLaunchGeometry.LiftAboveFloor(1.2), 1e-9, "never lowered");
            Assert.Equal(0, PlutoLaunchGeometry.LiftAboveFloor(0), 1e-9, "resting on it");
            Assert.Equal(0, PlutoLaunchGeometry.LiftAboveFloor(-0.005), 1e-9, "no nudging over a few millimetres");
        }

        // The whole search: foot below the craft's lowest point, then the craft lifted so the foot rests on
        // the floor. Doing it again must change nothing, or the craft would climb for ever.
        public static void Floor_SettlesAfterOneLift()
        {
            double pivot = 8, missileBottom = -2.5, lift = 0;
            for (int refresh = 0; refresh < 5; refresh++)
            {
                double length = PlutoLaunchGeometry.EditorTowerLength(pivot, missileBottom);
                lift = PlutoLaunchGeometry.LiftAboveFloor(pivot - length - PlutoLaunchGeometry.FootThicknessM);
                pivot += lift;
                missileBottom += lift;
            }
            Assert.Equal(0, lift, 1e-9, "settled");
            Assert.Equal(PlutoLaunchGeometry.GroundClearanceM, missileBottom, 1e-9, "missile the clearance above the floor");
        }
    }
}
