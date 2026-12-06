using System;

namespace ProjectEeloo
{
    // Unshielded-reactor dose: falls off with the square of distance, scales with reactor power.
    public static class EelooRadiation
    {
        public enum Threshold { None, Warn1, Warn2, Lethal }

        // Sv/s at distanceM metres from a reactor producing powerMW.
        public static double DoseRate(double powerMW, double distanceM) =>
            EelooConstants.DoseK * (powerMW / EelooConstants.ReactorMaxMW) / Math.Max(distanceM * distanceM, 1);

        // How much of a step of dt seconds ending at now came before a source expired.
        public static double ExposureSeconds(double now, double dt, double expiresUT) =>
            Math.Max(0, Math.Min(now, expiresUT) - (now - dt));

        // What to start a respawn with, from a part's crewRespawnTime, as stock reads it: positive is the
        // part's own time, 0 (the usual) the difficulty setting's time (-1), negative no respawn (null).
        public static double? RespawnPeriod(double partRespawnTime) =>
            partRespawnTime > 0 ? partRespawnTime : partRespawnTime == 0 ? -1 : (double?)null;

        // The highest threshold passed when a total dose goes from `before` to `after`.
        public static Threshold Crossed(double before, double after)
        {
            if (before < EelooConstants.DoseLethal && after >= EelooConstants.DoseLethal)
                return Threshold.Lethal;
            if (before < EelooConstants.DoseWarn2 && after >= EelooConstants.DoseWarn2)
                return Threshold.Warn2;
            if (before < EelooConstants.DoseWarn1 && after >= EelooConstants.DoseWarn1)
                return Threshold.Warn1;
            return Threshold.None;
        }
    }
}
