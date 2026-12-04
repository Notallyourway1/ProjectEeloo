using System;

namespace ProjectPluto
{
    // Notices the missile speeding up through Mach 1, once each time.
    public sealed class PlutoMachCrossing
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
            return airDensity >= PlutoShockLook.MinDensity;
        }
    }

    // Shapes, sizes and strengths of the shock effects (gameplay estimates).
    public static class PlutoShockLook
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

        // A point on a cone that starts as a circle of innerRadius at y = 0 and flares back (toward -y)
        // out to radius, with the surface normal there. A half angle of 90° gives a flat ring.
        public static void ShellPoint(double angle, double innerRadius, double radius, double halfAngleDeg,
            out PlutoVec position, out PlutoVec normal)
        {
            double half = halfAngleDeg * Math.PI / 180;
            double cot = Math.Cos(half) / Math.Max(Math.Sin(half), 1e-6);
            double x = Math.Cos(angle), z = Math.Sin(angle);
            position = new PlutoVec(x * radius, -(radius - innerRadius) * cot, z * radius);
            double scale = 1 / Math.Sqrt(1 + cot * cot);
            normal = new PlutoVec(x * cot * scale, scale, z * cot * scale);
        }

        // The vapour is drawn as this many thin shells inside each other, to give it depth.
        public const int Layers = 8;
        // How far the rim trails behind, as a share of the radius.
        public const double BellDepth = 0.75;

        // One point of the vapour cloud and how opaque it is there. across runs from the body (0) to the
        // rim (1), angle goes round the body, depth is the whole cloud's thickness, and viewer is in the
        // same frame (y along the flight path).
        public static void CloudVertex(double innerRadius, double outerRadius, double halfAngleDeg, double depth,
            int layer, double across, double angle, double time, PlutoVec viewer, out PlutoVec position,
            out double alpha)
        {
            double offset = layer - (Layers - 1) * 0.5;
            // A ragged, slowly shifting rim. The layers fan out from the body at slightly different sweeps and
            // sizes, so together they fill a volume rather than looking like separate sheets.
            double ragged = 1 + 0.05 * Math.Sin(5 * angle + 6 * time + 2.1 * layer)
                + 0.03 * Math.Sin(11 * angle - 8 * time + 4.3 * layer);
            double rim = outerRadius * (1 - 0.025 * offset) * ragged;
            ShellPoint(angle, innerRadius, innerRadius + (rim - innerRadius) * across, halfAngleDeg - 3.2 * offset,
                out position, out PlutoVec normal);

            // Bend the cone into a bell: the further out, the further the cloud trails back along the body.
            // (The flat ring, at 90°, stays flat.)
            double bell = halfAngleDeg < 90 ? outerRadius * BellDepth * (1 - 0.06 * offset) : 0;
            position.Y += offset * outerRadius * 0.012 - bell * across * across;
            double cosA = Math.Cos(angle), sinA = Math.Sin(angle);
            double slope = (normal.X * cosA + normal.Z * sinA) / Math.Max(normal.Y, 1e-6)
                + 2 * bell * across / Math.Max(rim - innerRadius, 1e-6);
            double scale = 1 / Math.Sqrt(1 + slope * slope);
            normal = new PlutoVec(cosA * slope * scale, scale, sinA * slope * scale);

            double profile = Smooth(across / 0.2) * (1 - Smooth((across - 0.4) / 0.6));
            double patchy = 0.8 + 0.38 * Math.Sin(2 * angle + 13 * across - 7 * time + 1.7 * layer)
                * Math.Sin(3 * angle - 5 * across + 3 * time + 2.9 * layer)
                + 0.18 * Math.Sin(angle * (4 + layer % 3) + 19 * across - 11 * time + layer);
            PlutoVec view = viewer - position;
            double cos = PlutoVec.Dot(normal, view) / Math.Max(view.Length, 1e-6);
            alpha = ShellAlpha(depth / Layers * profile * Math.Max(0, patchy), cos);
        }

        private static double Clamp(double x) => x > 0 ? Math.Min(1, x) : 0;

        private static double Smooth(double x)
        {
            double t = Clamp(x);
            return t * t * (3 - 2 * t);
        }
    }
}
