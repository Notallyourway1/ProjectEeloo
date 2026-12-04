namespace ProjectPluto
{
    // Which craft KSP has not loaded a warhead's blast still destroys. Loaded craft are judged part by
    // part; an unloaded one only has a position, and goes whole.
    public static class PlutoBlastRule
    {
        public static bool DestroysUnloaded(bool loaded, bool sameBody, bool alreadyDead, double distanceM,
            double radiusM) =>
            !loaded && sameBody && !alreadyDead && distanceM <= radiusM;
    }
}
