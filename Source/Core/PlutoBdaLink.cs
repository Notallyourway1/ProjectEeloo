namespace ProjectEeloo
{
    // When the missile takes BDArmory's weapon manager. A weapon manager on the missile from the start
    // lights the boosters at once: BDArmory calls Part.force_activate when it starts, and the missile is
    // one part. So it is added at launch, after staging has lit them.
    public static class EelooBdaLink
    {
        public static bool ShouldAttach(bool bdaInstalled, bool boostersLit, bool hasManager, bool alreadyTried) =>
            bdaInstalled && boostersLit && !hasManager && !alreadyTried;
    }
}
