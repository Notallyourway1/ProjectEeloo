namespace ProjectPluto
{
    // What a warhead's blast destroys. With destruction switched off in the game settings it destroys
    // nothing. Loaded craft are judged part by part; an unloaded one only has a position, and goes whole.
    public static class PlutoBlastRule
    {
        public static bool Reaches(bool destructionOn, double distanceM, double radiusM) =>
            destructionOn && distanceM <= radiusM;

        public static bool DestroysUnloaded(bool destructionOn, bool loaded, bool sameBody, bool alreadyDead,
            double distanceM, double radiusM) =>
            !loaded && sameBody && !alreadyDead && Reaches(destructionOn, distanceM, radiusM);
    }
}
