namespace ProjectPluto
{
    // When a released launcher blows itself up: once the missile is well clear of it, or, if the
    // missile cannot be found (destroyed, or out of loading range), after a longer wait.
    public static class PlutoPadRule
    {
        public const double MinSeconds = 1;
        public const double GoneSeconds = 3;

        // clearDistanceM of 0 or less turns self-destruct off.
        public static bool SelfDestructs(double secondsSinceRelease, bool missileFound, double missileDistanceM,
            double clearDistanceM)
        {
            if (clearDistanceM <= 0)
                return false;
            if (!missileFound)
                return secondsSinceRelease >= GoneSeconds;
            return secondsSinceRelease >= MinSeconds && missileDistanceM >= clearDistanceM;
        }
    }
}
