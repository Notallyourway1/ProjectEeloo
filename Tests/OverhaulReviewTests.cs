using System;

namespace ProjectEeloo.Tests
{
    public static class OverhaulReviewTests
    {
        // Critical 1: whatever throttle KSP applies, delivered thrust (rating × throttle) never exceeds
        // the physics thrust, and no throttle means no thrust.
        public static void Rating_NeverDeliversMoreThanPhysics()
        {
            foreach (double throttle in new[] { 0.0, 0.004, 0.01, 0.05, 0.1, 0.5, 1.0 })
            {
                double delivered = EelooRamjet.EngineRatingKN(150e3, throttle) * throttle;
                Assert.True(delivered <= 150 + 1e-9, $"throttle {throttle}: {delivered:0.0} kN ≤ 150 kN");
            }
            Assert.Equal(0, EelooRamjet.EngineRatingKN(150e3, 0), 1e-9, "zero throttle, zero rating");
        }

        // Critical 2: an inlet unstart at governed power must not SCRAM the reactor.
        public static void Unstart_AtGovernedPowerDoesNotScram()
        {
            var r = new EelooReactorModel();
            r.Start();
            double cooling = 0.6;
            for (int i = 0; i < 6000; i++)
                r.Update(0.02, EelooReactorModel.GovernedDemand(1, cooling), cooling);
            Assert.True(r.State == EelooReactorState.Running, "running before unstart");
            cooling *= EelooConstants.UnstartCapture;
            for (int i = 0; i < 500; i++)
                r.Update(0.02, EelooReactorModel.GovernedDemand(1, cooling), cooling);
            Assert.True(r.State == EelooReactorState.Running, "survives the unstart");
        }

        // Critical 2 (same cause): booster burnout with only partial cooling must not SCRAM either.
        public static void Burnout_WithPartialCoolingDoesNotScram()
        {
            var r = new EelooReactorModel();
            r.Start();
            for (int i = 0; i < 1000; i++)
                r.Update(0.02, 1, 0.5);   // warming ignores airflow
            Assert.True(r.State == EelooReactorState.Running, "warm");
            for (int i = 0; i < 1000; i++)
                r.Update(0.02, EelooReactorModel.GovernedDemand(1, 0.5), 0.5);
            Assert.True(r.State == EelooReactorState.Running, "governor catches the handover");
        }

        // Important 4: no −273 °C readout at rest or in vacuum.
        public static void Exhaust_AmbientWhenNotFlowing()
        {
            Assert.Equal(288.15, EelooRamjet.Compute(600e6, 1.225, 0, 288.15).ExitTempK, 1e-9, "at rest");
            Assert.Equal(200, EelooRamjet.Compute(600e6, 0, 1500, 200).ExitTempK, 1e-9, "vacuum");
        }

        // Improvement: other atmospheres (Kopernicus) use the body's own gas properties.
        public static void Ramjet_UsesGivenGasProperties()
        {
            double air = EelooRamjet.Compute(600e6, 1.225, 1020, 288.15).ThrustN;
            double sameGas = EelooRamjet.Compute(600e6, 1.225, 1020, 288.15, EelooConstants.IntakeAreaM2,
                1.4, 287.05).ThrustN;
            double co2 = EelooRamjet.Compute(600e6, 1.225, 1020, 288.15, EelooConstants.IntakeAreaM2,
                1.29, 188.9).ThrustN;
            Assert.Equal(air, sameGas, 1e-6, "defaults are air");
            Assert.True(Math.Abs(co2 - air) > 1000, "different gas, different thrust");
        }
    }
}
