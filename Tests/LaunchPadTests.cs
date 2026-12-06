namespace ProjectEeloo.Tests
{
    public static class LaunchPadTests
    {
        private static readonly EelooVec Up = new EelooVec(0, 1, 0);
        private static readonly EelooVec East = new EelooVec(1, 0, 0);

        public static void Launch_VerticalPointsNoseUp()
        {
            EelooLaunchGeometry.TargetAxes(90, East, Up, out EelooVec nose, out EelooVec belly);
            Assert.Equal(1, nose.Y, 1e-9, "nose straight up");
            Assert.Equal(1, belly.X, 1e-9, "belly faces the heading");
        }

        public static void Launch_ElevationSetsNoseAngle()
        {
            EelooLaunchGeometry.TargetAxes(45, East, Up, out EelooVec nose, out EelooVec belly);
            Assert.Equal(System.Math.Sqrt(0.5), nose.X, 1e-9, "nose forward");
            Assert.Equal(System.Math.Sqrt(0.5), nose.Y, 1e-9, "nose up 45°");
            Assert.True(belly.Y < 0, "belly faces down onto the pad");
            Assert.Equal(0, EelooVec.Dot(nose, belly), 1e-9, "nose and belly at right angles");
            Assert.Equal(1, belly.Length, 1e-9, "unit belly");
        }

        public static void Launch_ElevationIsClamped()
        {
            EelooLaunchGeometry.TargetAxes(0, East, Up, out EelooVec nose, out _);
            Assert.Equal(System.Math.Sin(System.Math.PI / 12), nose.Y, 1e-9, "no lower than 15°");
        }

        public static void Launch_UprightMissileTipsTowardPad()
        {
            EelooVec heading = EelooLaunchGeometry.Heading(Up, new EelooVec(0, 0, -1), Up);
            Assert.Equal(-1, heading.Z, 1e-9, "tips toward the pad side");
        }

        public static void Launch_TiltedMissileKeepsItsHeading()
        {
            EelooVec heading = EelooLaunchGeometry.Heading(new EelooVec(0.5, 0.5, 0), new EelooVec(0, 0, 1), Up);
            Assert.Equal(1, heading.X, 1e-9, "keeps the nose's heading");
        }

        public static void Launch_TowerReachesBelowCraft()
        {
            double length = EelooLaunchGeometry.EditorTowerLength(10, 2);
            Assert.Equal(10 - (2 - EelooLaunchGeometry.GroundClearanceM), length + EelooLaunchGeometry.FootThicknessM,
                1e-9, "foot bottom sits the clearance below the lowest part");
            Assert.Equal(EelooLaunchGeometry.MinTowerM, EelooLaunchGeometry.EditorTowerLength(1, 5), 1e-9, "minimum");
            Assert.Equal(EelooLaunchGeometry.MinTowerM, EelooLaunchGeometry.FlightTowerLength(0.1), 1e-9, "flight minimum");
            Assert.Equal(7.6, EelooLaunchGeometry.FlightTowerLength(8), 1e-9, "flight reaches the ground");
        }
    }
}
