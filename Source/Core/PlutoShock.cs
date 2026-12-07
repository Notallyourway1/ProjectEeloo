using System;

namespace ProjectEeloo
{
    // Notices the missile speeding up through Mach 1, once each time.
    public sealed class EelooMachCrossing
    {
        // It must fall below this before it can count again.
        public const double RearmMach = 0.95;

        // KSP can report no speed for a moment after a load or time warp: wait this long before looking.
        public const double SettleSeconds = 1;

        // Starts unarmed, so a craft first seen already supersonic (a loaded save) does not count.
        private bool armed;
        private double watched;

        public void Reset()
        {
            armed = false;
            watched = 0;
        }

        public bool Update(double mach, double airDensity, double dt)
        {
            watched += dt;
            if (watched < SettleSeconds)
                return false;
            if (mach < RearmMach)
                armed = true;
            if (!armed || !(mach >= 1))
                return false;
            // Crossing in very thin air uses up the arming too: no late bang on diving into thick air.
            armed = false;
            return airDensity >= EelooShockLook.MinDensity;
        }
    }

    // Shapes, sizes and strengths of the shock effects (gameplay estimates).
    public static class EelooShockLook
    {
        // Below this air density (kg/m³) there is no shock to see or hear.
        public const double MinDensity = 0.05;
        // Air this dense or denser gives the full vapour cloud.
        public const double FullVapourDensity = 0.8;
        // The condensation cloud forms between these Mach numbers.
        public const double ConeStartMach = 0.92;
        public const double ConeFullMach = 0.99;
        public const double ConeFadeMach = 1.04;
        public const double ConeEndMach = 1.12;

        // The vapour ring left where the missile crossed Mach 1.
        public const double RingSeconds = 1.2;
        public const double RingStartM = 1.5;
        public const double RingEndM = 45;
        // The light-bending ripple spreads at the speed of sound for this long.
        public const double WaveSeconds = 1.5;

        // The cloud is only a few metres across: from further away than this it is too small to see, so it
        // is not worked out or drawn.
        public const double VapourSeenToM = 4000;

        public static bool VapourVisibleFrom(double distanceM) => distanceM >= 0 && distanceM <= VapourSeenToM;

        public static double VapourStrength(double mach, double airDensity)
        {
            double speed = Smooth((mach - ConeStartMach) / (ConeFullMach - ConeStartMach))
                * (1 - Smooth((mach - ConeFadeMach) / (ConeEndMach - ConeFadeMach)));
            double air = Clamp((airDensity - MinDensity) / (FullVapourDensity - MinDensity));
            return speed * air;
        }

        // The Mach angle asin(1/M), held just short of a flat disc around Mach 1.
        public static double ConeHalfAngleDeg(double mach) => Math.Asin(1 / Math.Max(mach, 1.02)) * 180 / Math.PI;

        // Opacity of a thin cloudy shell: seen edge-on the sight line runs further through it.
        public static double ShellAlpha(double depth, double cosView) =>
            1 - Math.Exp(-Math.Max(0, depth) / Math.Max(Math.Abs(cosView), 0.12));

        // Brightness of the unlit vapour from the sun's height (cosine of its angle from straight up).
        public static double Daylight(double sunUpCos) => 0.15 + 0.85 * Smooth((sunUpCos + 0.15) / 0.45);

        // Where a point arcM round a sphere of this radius is: how far out from under the burst, and how far
        // below (negative) the curve has taken it. The first terms of sine and cosine give the same places to
        // within millimetres over the few kilometres a front covers, and it is asked 2,500 times a frame for
        // every burst on screen.
        public static void OnCurve(double arcM, double radiusM, out double alongM, out double dropM)
        {
            double angle = arcM / radiusM, square = angle * angle;
            alongM = arcM * (1 - square / 6 * (1 - square / 20));
            dropM = -0.5 * arcM * angle * (1 - square / 12);
        }

        public static double RingRadiusM(double age)
        {
            double left = 1 - Clamp(age / RingSeconds);
            return RingStartM + (RingEndM - RingStartM) * (1 - left * left);
        }

        // 1 at the start of a life of this many seconds, falling to 0 at its end.
        public static double Fade(double age, double life)
        {
            double left = 1 - Clamp(age / life);
            return left * left;
        }

        // The vapour is drawn as this many thin shells inside each other, to give it depth.
        public const int Layers = 8;

        private static double Clamp(double x) => x > 0 ? Math.Min(1, x) : 0;

        private static double Smooth(double x)
        {
            double t = Clamp(x);
            return t * t * (3 - 2 * t);
        }
    }
}
