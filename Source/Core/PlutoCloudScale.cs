using System;

namespace ProjectPluto
{
    // Sizes for the optional volumetric mushroom cloud, scaled down from Project Kundial's, whose cloud is
    // 11 km tall against Pluto's 3 km.
    public static class PlutoCloudScale
    {
        // Height of the cloud the volumetric layers were first made for.
        public const double SundialTopM = 11000;
        // The cloud mod paints its maps on a grid about this far across (an 8,192 pixel map round Kerbin).
        public const double GridCellM = 460;
        // The stem is kept at least a cell or two wide however small the cloud: thinner would not show.
        public const double StemRadiusStartM = 650;
        public const double StemRadiusEndM = 900;
        // The brush fades out toward its edge, so it is painted this much wider than the cloud should look.
        public const double BrushToVisible = 1.3;
        // Highest ground the layers' heights (measured from sea level) leave a tall enough cloud on.
        public const double HighestGroundM = 600;
        // A cloud shorter than this share of the layers' height would not fill them.
        public const double MinFullHeightShare = 0.8;
        // The cap's brush is never narrower than this many times the stem's: a wide stem under a small cap
        // is a pillar, not a mushroom.
        public const double CapOverStem = 2;
        // How clear of the ground a burst may be and still make a mushroom (0 is on the ground, 1 well clear).
        public const double MaxAirburst = 0.25;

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
            cloudTopM >= MinFullHeightShare * PlutoConstants.CloudTopM && groundAltitudeM <= HighestGroundM
            && airburst < MaxAirburst;

        private static double Clamp01(double x) => Math.Max(0, Math.Min(1, x));
    }
}
