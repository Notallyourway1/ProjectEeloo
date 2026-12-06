namespace ProjectEeloo.Tests
{
    public static class HeatTests
    {
        public static void Heat_NoneWhenCold()
        {
            Assert.Equal(0, EelooReactorModel.StructureHeatKW(0, EelooConstants.AmbientC), 1e-9, "cold");
        }

        public static void Heat_SmallLeakAtDesignTemperature()
        {
            Assert.Equal(1200, EelooReactorModel.StructureHeatKW(600, EelooConstants.CoreTempFullC), 1e-6, "0.2% of 600 MW");
        }

        public static void Heat_OverheatedCoreSoaksAirframe()
        {
            double normal = EelooReactorModel.StructureHeatKW(600, EelooConstants.CoreTempFullC);
            double hot = EelooReactorModel.StructureHeatKW(600, EelooConstants.CoreTempFullC + 100);
            Assert.Equal(normal + 100 * EelooConstants.HotCoreKWPerK, hot, 1e-6, "extra per degree");
        }

        public static void Heat_ScrammedHotCoreStillHeats()
        {
            Assert.True(EelooReactorModel.StructureHeatKW(0, 1400) > 0, "decay of a hot core");
        }
    }
}
