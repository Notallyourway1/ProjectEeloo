namespace ProjectPluto.Tests
{
    public static class GasHeatTests
    {
        // Each atmosphere soaks up heat by its own specific heat, gamma × R / (gamma − 1), not air's.
        public static void Ramjet_HeatsEachGasByItsOwnSpecificHeat()
        {
            // gamma, gas constant: a heavy CO2-like air, and a light hydrogen-like one.
            foreach (double[] gas in new[] { new[] { 1.2, 197.96 }, new[] { 1.45, 3779.0 } })
            {
                double cp = gas[0] * gas[1] / (gas[0] - 1);
                PlutoRamjet.Result r = PlutoRamjet.Compute(100e6, 1.0, 600, 250, PlutoConstants.IntakeAreaM2,
                    gas[0], gas[1]);
                Assert.Equal(r.MassFlowKgS * cp * (PlutoRamjet.CoreTempK - r.StagnationTempK), r.AbsorbableW, 1,
                    $"heat the air can carry, gamma {gas[0]}");
                Assert.Equal(100e6 / (r.MassFlowKgS * cp), r.ExitTempK - r.StagnationTempK, 1e-6,
                    $"temperature rise, gamma {gas[0]}");
            }
        }
    }
}
