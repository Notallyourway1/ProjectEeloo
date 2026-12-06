using System;

namespace ProjectEeloo
{
    // Raises the craft off the hangar floor, giving up if that does not raise the launcher's base: something
    // that reaches for the floor by itself would otherwise have the craft climbing for ever.
    public sealed class EelooFloorLift
    {
        private const double MovedM = 0.01;
        private double liftedFrom = double.NaN;
        private bool stuck;

        public double Update(double footBottomY)
        {
            double lift = EelooLaunchGeometry.LiftAboveFloor(footBottomY);
            if (lift <= 0)
            {
                Reset();
                return 0;
            }
            // False while nothing has been lifted yet (NaN compares false).
            stuck |= footBottomY <= liftedFrom + MovedM;
            if (stuck)
                return 0;
            liftedFrom = footBottomY;
            return lift;
        }

        public void Reset()
        {
            liftedFrom = double.NaN;
            stuck = false;
        }
    }

    // Geometry for the Eeloo launch pad: where the missile's nose and belly point at a launch elevation,
    // and how long the pad's support tower must be to reach the ground.
    public static class EelooLaunchGeometry
    {
        public const double MinElevationDeg = 15;
        public const double MaxElevationDeg = 90;
        public const double DefaultElevationDeg = 45;
        // The pad's foot hangs this far below the missile's lowest point, so the tail clears the ground.
        public const double GroundClearanceM = 1.0;
        // Thickness of the foot plate under the tower.
        public const double FootThicknessM = 0.4;
        public const double MinTowerM = 0.5;

        // Nose and belly directions for a launch at elevationDeg toward the horizontal heading.
        // The belly faces down the rail, so the pad sits underneath.
        public static void TargetAxes(double elevationDeg, EelooVec heading, EelooVec up,
            out EelooVec nose, out EelooVec belly)
        {
            double e = Math.PI / 180 * Math.Max(MinElevationDeg, Math.Min(MaxElevationDeg, elevationDeg));
            nose = heading * Math.Cos(e) + up * Math.Sin(e);
            belly = heading * Math.Sin(e) - up * Math.Cos(e);
        }

        // Horizontal heading the launch keeps: where the nose already points, or (missile upright) the
        // side the pad is on, so the missile tips over onto the pad.
        public static EelooVec Heading(EelooVec nose, EelooVec padSide, EelooVec up)
        {
            EelooVec flat = nose - up * EelooVec.Dot(nose, up);
            if (flat.Length < 0.05)
                flat = padSide - up * EelooVec.Dot(padSide, up);
            double length = flat.Length;
            return length < 1e-9 ? new EelooVec(1, 0, 0) : flat * (1 / length);
        }

        // From this far off the missile's centre line the cradle clears the intake pod, and a booster riding
        // between its rails.
        public const double CradleRadiusM = 1.34;
        // A launcher clicked within this angle of the belly is meant to go under it. Not a multiple of any
        // step the editor snaps to (5, 15, 22.5, 30, 45, 90°): a launcher exactly on the edge flips sides
        // as the last decimal wobbles.
        public const double BellySnapDeg = 57;
        // The tower's head hangs this far behind the cradle.
        public const double StandDropM = 0.6;

        // Which side of the missile the cradle goes: the belly if the launcher was put near it, otherwise
        // the side it was put on. nose and belly are the missile's own, offset runs from its centre to the
        // launcher.
        public static EelooVec CradleSide(EelooVec nose, EelooVec belly, EelooVec offset)
        {
            EelooVec radial = offset - nose * EelooVec.Dot(offset, nose);
            double length = radial.Length;
            if (length < 1e-6)
                return belly;
            radial = radial * (1 / length);
            return EelooVec.Dot(radial, belly) >= Math.Cos(BellySnapDeg * Math.PI / 180) ? belly : radial;
        }

        // Where the cradle sits, from the missile's centre: level with the launcher along the missile, on
        // that side, and far enough out to clear it.
        public static EelooVec CradleOrigin(EelooVec nose, EelooVec belly, EelooVec offset)
        {
            double along = EelooVec.Dot(offset, nose);
            double out_ = Math.Max((offset - nose * along).Length, CradleRadiusM);
            return nose * along + CradleSide(nose, belly, offset) * out_;
        }

        // Editor: tower length so the foot sits GroundClearanceM below the craft's lowest point.
        public static double EditorTowerLength(double pivotHeight, double craftLowest) =>
            Math.Max(MinTowerM, pivotHeight - craftLowest + GroundClearanceM - FootThicknessM);

        // World height of the VAB and SPH floor (the stock launch clamp reaches down to it too).
        public const double EditorFloorY = 0;
        private const double FloorSlackM = 0.01;

        // Editor: how far to raise the craft so the launcher's base is not under the floor.
        public static double LiftAboveFloor(double footBottomY)
        {
            double under = EditorFloorY - footBottomY;
            return under > FloorSlackM ? under : 0;
        }

        // Longer than any craft needs; a saved tower beyond this is damage and is cut to it.
        public const double MaxLoadedTowerM = 30;

        public static double LoadedTowerLength(double saved) =>
            Math.Max(MinTowerM, Math.Min(MaxLoadedTowerM, saved));

        // Adds one collider to the search for the craft's lowest point. The launcher's own colliders never
        // count: the tower would reach below its own foot and grow without end.
        public static double LowestPoint(double lowestSoFar, double colliderBottom, bool onLauncher) =>
            onLauncher ? lowestSoFar : Math.Min(lowestSoFar, colliderBottom);

        // Turning the craft about the missile moves its tail a few metres at most; a larger move means the
        // measurement is wrong.
        public const double MaxGroundFitShiftM = 15;

        // Flight, after the launcher is re-aimed: how far to move the craft up (positive) so that its lowest
        // point is GroundClearanceM above the ground, given how high above it that point is now.
        public static double GroundFitShiftM(double lowestAboveGround)
        {
            if (double.IsNaN(lowestAboveGround))
                return 0;
            double shift = GroundClearanceM - lowestAboveGround;
            return Math.Max(-MaxGroundFitShiftM, Math.Min(MaxGroundFitShiftM, shift));
        }

        // Flight: tower length for the measured distance from the pivot to the ground.
        public static double FlightTowerLength(double groundDistance) =>
            Math.Max(MinTowerM, groundDistance - FootThicknessM);
    }
}
