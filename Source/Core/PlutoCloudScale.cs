using System;

namespace ProjectEeloo
{
    // Sizes for the optional volumetric mushroom cloud, scaled down from Project Kundial's, whose cloud is
    // 11 km tall against Eeloo's 3 km.
    public static class EelooCloudScale
    {
        // Height of the cloud the volumetric layers were first made for.
        public const double SundialTopM = 11000;
        // The cloud mod paints its maps on a grid about this far across (an 8,192 pixel map round Kerbin).
        public const double GridCellM = 460;
        // The stem is kept at least a cell or two wide however small the cloud: thinner would not show.
        public const double StemRadiusStartM = 650;
        public const double StemRadiusEndM = 900;
        // In game the volumetric cloud looks about as wide as the area painted; the smoke cap's billows reach
        // a little past its radius.
        public const double BrushToVisible = 1.1;
        // Highest ground the layers' heights (measured from sea level) leave a tall enough cloud on.
        public const double HighestGroundM = 600;
        // A cloud shorter than this share of the layers' height would not fill them.
        public const double MinFullHeightShare = 0.8;
        // The cap's brush is never narrower than this many times the stem's: a wide stem under a small cap
        // is a pillar, not a mushroom.
        public const double CapOverStem = 2;
        // How clear of the ground a burst may be and still make a mushroom (0 is on the ground, 1 well clear).
        public const double MaxAirburst = 0.25;

        // Heights above sea level of the tops of each layer's two cloud types, as in PlutoMushroom.cfg.
        public const double CapLowTopM = 982;
        public const double CapHighTopM = 3136;
        public const double StemShortTopM = 764;
        public const double StemTallTopM = 2864;
        // The smoke cloud's cap is never wider than this many times the cloud's height.
        public const double CapRadiusRatio = 1.25;

        // The smoke cloud's cap at this growth (0 to 1): its top above the burst, radius and thickness.
        public static void Cap(double grow, double earlyTopM, double earlyRadiusM, double cloudTopM, double endRadiusM,
            out double topM, out double radiusM, out double depthM)
        {
            double startTop = Math.Min(earlyTopM, cloudTopM);
            topM = startTop + (cloudTopM - startTop) * Clamp01(grow);
            radiusM = Math.Min(earlyRadiusM + (endRadiusM - earlyRadiusM) * Clamp01(grow), topM * CapRadiusRatio);
            depthM = Math.Min(radiusM * 0.55, topM * 0.5);
        }

        // The growth from which the volumetric cap is no wider than the smoke one looks: before it the
        // stem's floor under the cap (see CapOverStem) holds the volumetric cloud wider.
        public static double FitGrowth(double capStartM, double capEndM)
        {
            double short0 = CapOverStem * StemRadiusStartM - BrushToVisible * capStartM;
            double gain = BrushToVisible * (capEndM - capStartM) - CapOverStem * (StemRadiusEndM - StemRadiusStartM);
            return gain > 0 ? Clamp01(short0 / gain) : 1;
        }

        // Seconds after the burst at which a cloud growing smoothly from growStart over growSeconds reaches this.
        public static double AgeAtGrowth(double grow, double growStart, double growSeconds) =>
            growStart + growSeconds * (0.5 - Math.Sin(Math.Asin(1 - 2 * Clamp01(grow)) / 3));

        // A layer's type, 0 its shorter and 1 its taller, that puts its top at this height.
        public static double TypeFor(double topM, double shortTopM, double tallTopM) =>
            Clamp01((topM - shortTopM) / (tallTopM - shortTopM));

        public static double Factor(double cloudTopM) => cloudTopM / SundialTopM;

        // A height or length from the Sundial layers, shrunk to a cloud of this height.
        public static double Scaled(double sundialValue, double cloudTopM) => sundialValue * Factor(cloudTopM);

        public static double StemRadius(double grow) =>
            StemRadiusStartM + (StemRadiusEndM - StemRadiusStartM) * Clamp01(grow);

        // Radius to paint the cap with, given the built-in cloud's cap radius at the start and the end. Early
        // on the stem is wider than the built-in cap, so the stem sets a floor under it.
        public static double CapBrushRadius(double startM, double endM, double grow) =>
            Math.Max((startM + (endM - startM) * Clamp01(grow)) * BrushToVisible, CapOverStem * StemRadius(grow));

        // Whether this burst fits the volumetric layers.
        public static bool Fits(double cloudTopM, double groundAltitudeM, double airburst) =>
            cloudTopM >= MinFullHeightShare * EelooConstants.CloudTopM && groundAltitudeM <= HighestGroundM
            && airburst < MaxAirburst;

        private static double Clamp01(double x) => Math.Max(0, Math.Min(1, x));
    }
}
