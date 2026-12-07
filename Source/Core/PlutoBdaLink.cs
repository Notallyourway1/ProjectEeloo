namespace ProjectEeloo
{
    // When the missile takes BDArmory's weapon manager, and which team it is on.
    public static class EelooBdaLink
    {
        // A weapon manager on the missile from the start lights the boosters at once: BDArmory calls
        // Part.force_activate when it starts, and the missile is one part. So it is added at launch, after
        // staging has lit them, and again whenever a launched missile is loaded without one.
        public static bool ShouldAttach(bool bdaInstalled, bool boostersLit, bool boostersGone,
            bool vesselHasManager, bool alreadyTried) =>
            bdaInstalled && (boostersLit || boostersGone) && !vesselHasManager && !alreadyTried;

        // The team the player last chose for this missile, else the configured one, else B (the other side
        // from a new weapon manager's A, so defenders shoot at it).
        // The team to keep for a missile riding on a craft with a weapon manager of its own: that craft's,
        // so that its guns do not take the missile for an enemy as it leaves.
        public static string Remember(string chosen, string carrier) =>
            !string.IsNullOrWhiteSpace(carrier) ? carrier.Trim() : chosen;

        public static string Team(string chosen, string configured) =>
            !string.IsNullOrWhiteSpace(chosen) ? chosen.Trim()
            : !string.IsNullOrWhiteSpace(configured) ? configured.Trim()
            : "B";
    }
}
