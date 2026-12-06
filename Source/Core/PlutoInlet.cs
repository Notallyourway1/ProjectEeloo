namespace ProjectEeloo
{
    // The belly scoop's shock system. Too fast and it "unstarts": the shock is expelled, airflow collapses,
    // and it only restarts after the missile has been slowed well below the limit for a moment.
    public sealed class EelooInlet
    {
        public enum Change { None, Unstarted, Restarted }

        private double slowFor;

        public bool Started { get; private set; } = true;
        public double CaptureFactor => Started ? 1 : EelooConstants.UnstartCapture;

        // Puts back a saved state.
        public void Restore(bool started)
        {
            Started = started;
            slowFor = 0;
        }

        public Change Update(double dt, double mach)
        {
            if (Started)
            {
                if (mach <= EelooConstants.UnstartMach)
                    return Change.None;
                Started = false;
                slowFor = 0;
                return Change.Unstarted;
            }

            slowFor = mach < EelooConstants.RestartMach ? slowFor + dt : 0;
            if (slowFor < EelooConstants.RestartSeconds - 1e-9)
                return Change.None;
            Started = true;
            return Change.Restarted;
        }
    }
}
