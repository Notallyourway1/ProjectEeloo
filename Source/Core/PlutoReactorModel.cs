using System;
using System.Globalization;

namespace ProjectEeloo
{
    public enum EelooReactorState { Cold, Warming, Running, Scrammed, Breached }

    // Game-independent reactor: power ramps toward the throttle demand, the core temperature relaxes
    // toward a level set by power and airflow, and lost airflow while running overheats it into a SCRAM.
    public sealed class EelooReactorModel
    {
        public EelooReactorState State { get; private set; } = EelooReactorState.Cold;
        public double PowerFraction { get; private set; }
        public double CoreTempC { get; private set; } = EelooConstants.AmbientC;
        public double PowerMW => PowerFraction * EelooConstants.ReactorMaxMW;
        public bool IsPowered => State == EelooReactorState.Warming || State == EelooReactorState.Running;

        public void Start()
        {
            if (State == EelooReactorState.Cold)
                State = EelooReactorState.Warming;
        }

        public void Scram()
        {
            if (!IsPowered)
                return;
            State = EelooReactorState.Scrammed;
            PowerFraction = 0;
        }

        public void Restart()
        {
            if (State == EelooReactorState.Scrammed && CoreTempC < EelooConstants.RestartTempC)
                State = EelooReactorState.Warming;
        }

        public void Breach()
        {
            State = EelooReactorState.Breached;
            PowerFraction = 0;
        }

        public void Update(double dt, double demand, double airflowFraction)
        {
            // A step or reading the game gave as NaN is no information, not a command: it must not reach the
            // power and temperature, which are saved with the game and would stay NaN for good. An unreadable
            // demand holds the power as it is; unreadable airflow counts as adequate cooling.
            if (double.IsNaN(dt) || double.IsInfinity(dt) || dt <= 0)
                return;
            if (double.IsNaN(demand))
                demand = PowerFraction;
            if (double.IsNaN(airflowFraction))
                airflowFraction = 1;

            if (IsPowered)
            {
                double target = Clamp01(demand);
                PowerFraction = PowerFraction < target
                    ? Math.Min(target, PowerFraction + dt / EelooConstants.WarmupSeconds)
                    : Math.Max(target, PowerFraction - dt * EelooConstants.PowerDropPerSecond);
                if (State == EelooReactorState.Warming && PowerFraction >= target)
                    State = EelooReactorState.Running;
            }

            // While warming the boost phase has little airflow; treat cooling as adequate (design ruling).
            double cooling = State == EelooReactorState.Running ? Math.Max(Clamp01(airflowFraction), 0.05) : 1;
            double equilibrium = EelooConstants.AmbientC
                + (EelooConstants.CoreTempFullC - EelooConstants.AmbientC) * PowerFraction / cooling;
            CoreTempC += (equilibrium - CoreTempC) * (1 - Math.Exp(-dt / EelooConstants.TempTimeConstant));

            if (double.IsNaN(CoreTempC) || double.IsInfinity(CoreTempC))
                CoreTempC = EelooConstants.AmbientC;

            if (State == EelooReactorState.Running && CoreTempC > EelooConstants.ScramTempC)
                Scram();
        }

        // On-rails time warp has no airflow or thrust to work from: a core that is off still cools, and
        // one that is running is held as it was.
        public void CoolOnRails(double dt)
        {
            if (!IsPowered)
                Update(dt, 0, 0);
        }

        // Power wanted this frame. During the boost the reactor warms to full power whatever the throttle
        // (design ruling); a restart in flight follows the throttle and the airflow like normal running.
        public static double Demand(EelooReactorState state, bool boostersAttached, double throttle, double airflowFraction) =>
            state == EelooReactorState.Warming && boostersAttached ? 1 : GovernedDemand(throttle, airflowFraction);

        // Throttle demand limited to what the current airflow can cool at design temperature.
        public static double GovernedDemand(double throttle, double airflowFraction) =>
            Math.Min(Clamp01(throttle), Clamp01(airflowFraction));

        // Heat flowing into the missile's structure, in kW.
        public static double StructureHeatKW(double powerMW, double coreTempC) =>
            Math.Max(0, powerMW) * 1000 * EelooConstants.StructureLeakFraction
            + Math.Max(0, coreTempC - EelooConstants.CoreTempFullC) * EelooConstants.HotCoreKWPerK;

        public string Save() => string.Join(";",
            State.ToString(),
            PowerFraction.ToString("R", CultureInfo.InvariantCulture),
            CoreTempC.ToString("R", CultureInfo.InvariantCulture));

        public static EelooReactorModel Load(string saved)
        {
            var model = new EelooReactorModel();
            string[] parts = (saved ?? "").Split(';');
            if (parts.Length == 3
                && Enum.TryParse(parts[0], out EelooReactorState state)
                && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double power)
                && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double temp))
            {
                model.State = state;
                model.PowerFraction = Clamp01(power);
                model.CoreTempC = double.IsNaN(temp) || double.IsInfinity(temp) ? EelooConstants.AmbientC : temp;
            }
            return model;
        }

        // NaN counts as 0: the plain comparisons would pass it through.
        private static double Clamp01(double v) => v > 0 ? (v < 1 ? v : 1) : 0;
    }
}
