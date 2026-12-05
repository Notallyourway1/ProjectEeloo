using System;

namespace ProjectPluto
{
    // What a warhead's blast destroys. With destruction switched off in the game settings it destroys
    // nothing. Loaded craft are judged part by part; an unloaded one only has a position, and goes whole.
    public static class PlutoBlastRule
    {
        // The damage radius for a settings value, kept to the slider's range.
        public static double Radius(double settingM) =>
            Math.Max(PlutoConstants.DamageRadiusMinM, Math.Min(PlutoConstants.DamageRadiusMaxM, settingM));

        public static bool Reaches(bool destructionOn, double distanceM, double radiusM) =>
            destructionOn && distanceM <= radiusM;

        // Whether a release has to be held or warned about: only a blast that destroys can take the missile.
        public static bool EndangersMissile(bool destructionOn, bool insideBlast) => destructionOn && insideBlast;

        public static bool DestroysUnloaded(bool destructionOn, bool loaded, bool sameBody, bool alreadyDead,
            double distanceM, double radiusM) =>
            !loaded && sameBody && !alreadyDead && Reaches(destructionOn, distanceM, radiusM);
    }
}
