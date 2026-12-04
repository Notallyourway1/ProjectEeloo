namespace ProjectPluto
{
    // Whether a hard impact sets off a nuclear blast. KSP can report one crash more than once.
    public static class PlutoCrash
    {
        public static bool Detonates(int warheadsLeft, bool noCrashDamage, bool alreadyDetonated) =>
            warheadsLeft > 0 && !noCrashDamage && !alreadyDetonated;
    }
}
