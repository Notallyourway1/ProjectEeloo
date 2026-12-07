using System;

namespace ProjectEeloo
{
    // Game-independent sound rules: how loud and how muffled a warhead's blast is with distance, when its
    // sound arrives, how fast the Geiger counter clicks, and how loud the ramjet is for its thrust.
    public static class EelooSoundModel
    {
        // Beyond this the blast is not heard at all.
        public const double MaxHearRangeM = 60000;
        // Distance at which the blast is at half loudness.
        public const double HalfLoudnessM = 3000;
        public const double FallbackSpeedOfSound = 340;
        // Low-pass cutoff: open close by, closing toward a deep rumble far away (and inside a cabin).
        public const double OpenCutoffHz = 22000;
        public const double FarCutoffHz = 350;
        public const double CutoffFalloffM = 6000;
        public const double CabinCutoffHz = 2500;

        // Geiger counter: no clicks below this dose rate; 10 more clicks a second for every tenfold rise.
        public const double GeigerThresholdSvPerS = 1e-6;
        public const double GeigerClicksPerDecade = 10;
        public const double GeigerMaxClicks = 80;

        // Ramjet sound and shock diamonds reach full strength at this many kN of physics thrust (before
        // the thrust multiplier).
        public const double RamjetFullSoundKN = 300;

        // The sonic boom: two sharp cracks (the bow and tail shocks), then a short rumble.
        public const double SecondCrackSeconds = 0.14;
        public const double SonicBoomSeconds = 0.6;
        public const double SonicRangeM = 6000;
        public const double SonicHalfLoudnessM = 600;

        // The boom's waveform at t seconds, given a noise value from -1 to 1.
        public static double SonicBoomSample(double t, double noise)
        {
            double sample = Crack(t, noise) + 0.85 * Crack(t - SecondCrackSeconds, noise);
            return Math.Max(-1, Math.Min(1, sample));
        }

        private static double Crack(double t, double noise)
        {
            if (t < 0)
                return 0;
            double snap = Math.Min(1, t / 0.001) * Math.Exp(-t / 0.018)
                * (0.75 * Math.Cos(2 * Math.PI * 55 * t) + 0.25 * noise);
            return snap + 0.25 * Math.Min(1, t / 0.01) * Math.Exp(-t / 0.09) * noise;
        }

        // Which boom to cut so that another can start: the oldest one sounding, once maxVoices are; -1 while
        // there is room. sounding is in the order the bursts happened. A boom still on its way costs nothing
        // and is never cut.
        public static int VoiceToCut(System.Collections.Generic.IList<bool> sounding, int maxVoices)
        {
            int count = 0, oldest = -1;
            for (int i = 0; i < sounding.Count; i++)
            {
                if (!sounding[i])
                    continue;
                if (oldest < 0)
                    oldest = i;
                count++;
            }
            return count >= maxVoices ? oldest : -1;
        }

        public static double SonicLoudness(double distanceM)
        {
            if (distanceM >= SonicRangeM)
                return 0;
            double near = 1 / (1 + Math.Pow(Math.Max(0, distanceM) / SonicHalfLoudnessM, 1.2));
            return near * Math.Min(1, (SonicRangeM - distanceM) / (0.2 * SonicRangeM));
        }

        // 0..1 loudness of a blast heard distanceM away.
        public static double BoomLoudness(double distanceM)
        {
            if (distanceM >= MaxHearRangeM)
                return 0;
            double near = 1 / (1 + Math.Pow(Math.Max(0, distanceM) / HalfLoudnessM, 1.3));
            // Fade the last fifth of the range to nothing so the cut-off is not heard.
            double edge = Math.Min(1, (MaxHearRangeM - distanceM) / (0.2 * MaxHearRangeM));
            return near * edge;
        }

        public static double BoomCutoffHz(double distanceM, bool inCabin)
        {
            double cutoff = Math.Max(FarCutoffHz, OpenCutoffHz * Math.Exp(-Math.Max(0, distanceM) / CutoffFalloffM));
            return inCabin ? Math.Min(cutoff, CabinCutoffHz) : cutoff;
        }

        // The blast's sound has reached a listener distanceM away once the front, spreading at the speed
        // of sound since the burst, is at least that far out. A listener flying away faster than sound
        // (a Mach 3 missile camera) can outrun it.
        public static bool BoomArrived(double distanceM, double secondsSinceBurst, double speedOfSound) =>
            distanceM <= Math.Max(0, secondsSinceBurst) * SpeedOfSound(speedOfSound);

        // The front has spread past hearing range: nobody can hear it any more.
        public static bool BoomExpired(double secondsSinceBurst, double speedOfSound, double rangeM = MaxHearRangeM) =>
            secondsSinceBurst * SpeedOfSound(speedOfSound) > rangeM;

        public static double SpeedOfSound(double measured) => measured > 1 ? measured : FallbackSpeedOfSound;

        public static double GeigerClicksPerSecond(double doseRateSvPerS)
        {
            if (!(doseRateSvPerS > GeigerThresholdSvPerS))
                return 0;
            return Math.Min(GeigerMaxClicks, GeigerClicksPerDecade * Math.Log10(doseRateSvPerS / GeigerThresholdSvPerS));
        }

        // 0..1 strength for the ramjet's running sound and exhaust from the thrust it is really making.
        public static double RamjetLevel(double thrustN, double thrustMultiplier)
        {
            double full = RamjetFullSoundKN * 1000 * Math.Max(thrustMultiplier, 0.01);
            double level = thrustN / full;
            return level > 0 ? Math.Min(1, level) : 0;
        }
    }
}
