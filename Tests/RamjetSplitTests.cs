namespace ProjectEeloo.Tests
{
    public static class RamjetSplitTests
    {
        public static void Ramjet_IntakeThenHeatMatchesOldSinglePass()
        {
            foreach (double speed in new[] { 0.0, 150, 400, 1000, 1600 })
            foreach (double power in new[] { 0.0, 1e8, 6e8 })
            {
                EelooRamjet.Result r = EelooRamjet.Intake(1.0, speed, 260);
                double cooling = r.CoolingFraction;
                EelooRamjet.Heat(ref r, power);
                // Reference: the original one-pass formula.
                double mach2 = speed * speed / (1.4 * 287.05 * 260);
                double tt0 = 260 * (1 + 0.2 * mach2);
                double flow = speed * EelooConstants.IntakeAreaM2;
                const double cp = 1.4 * 287.05 / 0.4;   // air
                double absorb = speed > 0 ? flow * cp * System.Math.Max(0, EelooRamjet.CoreTempK - tt0) : 0;
                double heat = System.Math.Min(power, absorb);
                double thrust = heat > 0
                    ? 0.85 * flow * (speed * System.Math.Sqrt((tt0 + heat / (flow * cp)) / tt0) - speed) : 0;
                Assert.Equal(thrust, r.ThrustN, 1e-6, $"thrust at {speed} m/s, {power} W");
                Assert.Equal(System.Math.Min(1, absorb / 6e8), cooling, 1e-12, "cooling independent of power");
            }
        }
    }
}
