using System;

namespace ProjectEeloo
{
    // What a warhead's blast destroys. With destruction switched off in the game settings it destroys
    // nothing. Loaded craft are judged part by part; an unloaded one only has a position, and goes whole.
    public static class EelooBlastRule
    {
        // The damage radius for a settings value, kept to the slider's range.
        public static double Radius(double settingM) =>
            Math.Max(EelooConstants.DamageRadiusMinM, Math.Min(EelooConstants.DamageRadiusMaxM, settingM));

        // Smoke for about this many bursts at full detail; past that each new one gets a smaller share, but
        // never less than the floor, below which a cloud looks like nothing.
        private const double FullSmokeBursts = 2.5;
        private const double LeastSmokeShare = 0.25;

        // The share (0..1] of the usual smoke puffs for a new burst while others are already smoking.
        public static double SmokeShare(int alreadySmoking) =>
            Math.Max(LeastSmokeShare, Math.Min(1, FullSmokeBursts / (Math.Max(0, alreadySmoking) + 1)));

        public static bool Reaches(bool destructionOn, double distanceM, double radiusM) =>
            destructionOn && distanceM <= radiusM;

        // Whether a release has to be held or warned about: only a blast that destroys can take the missile.
        public static bool EndangersMissile(bool destructionOn, bool insideBlast) => destructionOn && insideBlast;

        public static bool DestroysUnloaded(bool destructionOn, bool loaded, bool sameBody, bool alreadyDead,
            double distanceM, double radiusM) =>
            !loaded && sameBody && !alreadyDead && Reaches(destructionOn, distanceM, radiusM);
    }
}
