namespace ProjectEeloo
{
    // Whether a missile being destroyed sets off a nuclear blast: however it is destroyed in flight
    // (hitting anything, overheating, breaking up), but not when it is only removed on rails, nor when
    // another warhead's blast is what took it.
    public static class EelooCrash
    {
        public static bool Detonates(bool packed, bool noCrashDamage, bool alreadyDetonated, bool caughtInBlast) =>
            !packed && !noCrashDamage && !alreadyDetonated && !caughtInBlast;
    }
}
