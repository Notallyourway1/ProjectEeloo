using System;

namespace ProjectEeloo
{
    // The launcher's cradle as a rail. A released missile is a free body, and the cradle has no collider
    // (it would snag), so gravity would take it down through the cradle and tower while its tail was
    // still passing them. Until the tail is clear the plugin supplies what the rail would: the part of
    // gravity that presses the missile onto it.
    public static class EelooRailGuide
    {
        // Half the length of the cradle in the model.
        public const double HalfLengthM = 7;
        // From the missile's middle to the booster nozzles.
        public const double MissileTailM = 13.7;
        // A missile that has not left by now is not leaving.
        public const double MaxSeconds = 3;
        public const double BackSlipM = 0.5;

        // How far the missile must travel to get its tail past the front of a cradle that sits this far
        // ahead of its middle.
        public static double ClearTravelM(double cradleAheadM) =>
            Math.Max(0, cradleAheadM + HalfLengthM + MissileTailM);

        public static bool Holds(double seconds, double travelM, double clearTravelM) =>
            seconds < MaxSeconds && travelM > -BackSlipM && travelM < clearTravelM;

        // Acceleration the rail adds: cancels gravity across the rail and leaves it along the rail alone.
        public static EelooVec Support(EelooVec gravity, EelooVec axis) =>
            axis * EelooVec.Dot(gravity, axis) - gravity;
    }
}
