using System;
using System.Collections.Generic;

namespace ProjectEeloo
{
    public sealed class EelooPid
    {
        private readonly double kp, ki, kd, min, max;
        private double integral, lastError;
        private bool hasLast;

        public EelooPid(double kp, double ki, double kd, double min, double max)
        {
            this.kp = kp;
            this.ki = ki;
            this.kd = kd;
            this.min = min;
            this.max = max;
        }

        public double Update(double error, double dt)
        {
            // An unreadable error or step (NaN or infinite) changes nothing and asks for no new correction: it
            // would otherwise leave NaN in the stored error and in the output, which goes to the controls.
            if (double.IsNaN(error) || double.IsInfinity(error) || double.IsNaN(dt) || double.IsInfinity(dt))
                return Clamp(ki * integral);
            if (dt <= 0)
                return Clamp(kp * error + ki * integral);
            double derivative = hasLast ? (error - lastError) / dt : 0;
            lastError = error;
            hasLast = true;

            double candidate = integral + error * dt;
            double output = kp * error + ki * candidate + kd * derivative;
            // Anti-windup: only keep integrating while the output is not pinned at a limit.
            if (output <= max && output >= min)
                integral = candidate;
            return Clamp(kp * error + ki * integral + kd * derivative);
        }

        private double Clamp(double v) => v < min ? min : v > max ? max : v;
    }

    public static class EelooTerrainLookahead
    {
        // Lowest altitude above sea level that keeps runHeight over every sample, assuming the missile
        // can climb no steeper than climbDeg toward samples further ahead. Sample i lies i × stepM ahead
        // (sample 0 is the ground directly below); pass 0 for water.
        public static double DesiredAltitudeAsl(IList<double> terrainAheadAsl, double runHeight, double stepM,
            double climbDeg)
        {
            double slope = Math.Tan(climbDeg * Math.PI / 180);
            double desired = double.NegativeInfinity;
            for (int i = 0; i < terrainAheadAsl.Count; i++)
            {
                // A step the game could not read (NaN, or infinite) is skipped: one bad sample must not
                // turn the whole answer into NaN, which Math.Max would pass on.
                double terrain = terrainAheadAsl[i];
                if (double.IsNaN(terrain) || double.IsInfinity(terrain))
                    continue;
                desired = Math.Max(desired, terrain + runHeight - i * stepM * slope);
            }
            return double.IsNegativeInfinity(desired) ? runHeight : desired;
        }
    }

    public enum EelooRunPhase { Idle, Dive, Follow, Done, Aborted }

    public enum EelooTargetChange { Same, Changed, Lost }

    // Notices the bombing target being swapped or disappearing. The key is anything that is equal for
    // the same target, and null for no target.
    public sealed class EelooTargetWatch
    {
        private object current;

        public EelooTargetChange Update(object key)
        {
            if (Equals(key, current))
                return EelooTargetChange.Same;
            current = key;
            return key == null ? EelooTargetChange.Lost : EelooTargetChange.Changed;
        }

        public void Reset() => current = null;
    }

    public sealed class EelooRunController
    {
        // Vertical acceleration the flight path may ask for when levelling off (1 g), the time the path
        // takes to follow a command, and the time constant for small height errors. Together they cap the
        // sink rate so a Mach 3 dive can pull out. The lag matters: the nose swings before the path turns,
        // so the pull-out has to begin that much sooner or the missile sinks below run height.
        private const double LevelOffAccel = 1.0 * 9.81;
        private const double ResponseLagSeconds = 1.5;
        private const double SmallErrorSeconds = 2;
        private const double MaxBankDeg = 60;

        private readonly double runHeight;

        public EelooRunPhase Phase { get; private set; } = EelooRunPhase.Idle;
        public string Message { get; private set; } = "";
        public double TargetFlightPathDeg { get; private set; }
        public bool Active => Phase == EelooRunPhase.Dive || Phase == EelooRunPhase.Follow;

        public EelooRunController(double runHeight)
        {
            this.runHeight = Math.Max(runHeight, EelooConstants.RunHeightMinM);
        }

        public bool TryEngage(double altitudeAsl, double atmosphereTop, int warheadsLeft)
        {
            if (Active)
                return true;
            if (warheadsLeft <= 0)
                return Refuse("No warheads left.");
            if (altitudeAsl >= atmosphereTop)
                return Refuse("Bombing run needs air: descend into the atmosphere first.");
            if (altitudeAsl > EelooConstants.RunMaxEngageAltM)
                return Refuse($"Descend below {EelooConstants.RunMaxEngageAltM / 1000:0} km to start the bombing run.");
            Phase = EelooRunPhase.Dive;
            Message = "Bombing run: diving to run height.";
            return true;
        }

        public void Abort(string reason)
        {
            if (!Active)
                return;
            Phase = EelooRunPhase.Aborted;
            Message = reason;
        }

        public void Update(double dt, double agl, double desiredAsl, double altitudeAsl, double speedMs,
            bool manualInput, bool reactorRunning, bool inAtmosphere, int warheadsLeft)
        {
            if (!Active)
                return;
            if (manualInput)
            {
                Abort("Bombing run aborted: manual control.");
                return;
            }
            if (!reactorRunning)
            {
                Abort("Bombing run aborted: reactor not running.");
                return;
            }
            if (!inAtmosphere)
            {
                Abort("Bombing run aborted: left the atmosphere.");
                return;
            }
            if (warheadsLeft <= 0)
            {
                Phase = EelooRunPhase.Done;
                Message = "Bombing run complete: control returned.";
                return;
            }

            // The dive is over at run height above the ground below, or at the height the look-ahead asks
            // for: with ground rising ahead the missile holds that and never gets down to the first.
            if (Phase == EelooRunPhase.Dive && (Math.Abs(agl - runHeight) < EelooConstants.RunCaptureBandM
                    || Math.Abs(altitudeAsl - desiredAsl) < EelooConstants.RunCaptureBandM))
            {
                Phase = EelooRunPhase.Follow;
                Message = "Bombing run: following terrain.";
            }

            TargetFlightPathDeg = FlightPathFor(desiredAsl - altitudeAsl, speedMs);
        }

        // Flight-path angle for a height error: the vertical speed is limited so that it can be taken
        // out at LevelOffAccel by the time the error reaches zero, after the lag before the path starts to
        // turn (the distance needed is v·lag + v²/2a), and eases off for small errors.
        public static double FlightPathFor(double heightErrorM, double speedMs)
        {
            // No height error to read (NaN) means nothing to correct: hold level. Math.Sign would throw on it,
            // every physics step, from inside the flight controls. An unreadable speed counts as slow.
            if (double.IsNaN(heightErrorM))
                return 0;
            if (double.IsNaN(speedMs))
                speedMs = 1;
            double size = Math.Abs(heightErrorM);
            double lagged = LevelOffAccel * ResponseLagSeconds;
            double allowed = -lagged + Math.Sqrt(lagged * lagged + 2 * LevelOffAccel * size);
            double vertical = Math.Sign(heightErrorM) * Math.Min(allowed, size / SmallErrorSeconds);
            double ratio = Math.Max(-1, Math.Min(1, vertical / Math.Max(speedMs, 1)));
            double angle = Math.Asin(ratio) * 180 / Math.PI;
            return Math.Max(-EelooConstants.MaxDiveDeg, Math.Min(EelooConstants.MaxClimbDeg, angle));
        }

        // A warhead has been released on the target: the run is over.
        public void NotifyReleasedOnTarget()
        {
            if (!Active)
                return;
            Phase = EelooRunPhase.Done;
            Message = "Warhead released on target: control returned.";
        }

        // Bank wanted for a heading error (degrees, as EelooVec.SignedAngle(track, toTarget, up) gives it).
        // A bank measured about the forward axis has the opposite sign convention, hence the minus.
        public static double WantedBankDeg(double headingErrorDeg) =>
            -Math.Max(-MaxBankDeg, Math.Min(MaxBankDeg, headingErrorDeg * 2));

        // Whether the roll can be read from where "up" lies across the nose (levelTopSqr is that part of up,
        // squared). Near straight up it swings with the smallest lean, and a lean away from the belly reads as
        // upside down: a vertical launch would then roll round and pitch over the wrong way.
        public const double MinOffVerticalDeg = 10;

        public static bool BankReadable(double levelTopSqr) =>
            levelTopSqr >= Math.Pow(Math.Sin(MinOffVerticalDeg * Math.PI / 180), 2);

        // Pitch authority while banked: full when level, none at 90° or more (pulling would not lift the nose).
        public static double PitchScaleForBank(double bankDeg)
        {
            double wrapped = ((bankDeg + 180) % 360 + 360) % 360 - 180;
            return Math.Max(0, Math.Cos(wrapped * Math.PI / 180));
        }

        // What the roll controller should act on, the short way round. A positive roll command rolls right,
        // which lowers a bank measured this way, so the error is bank minus wanted, not wanted minus bank.
        public static double RollError(double wantedBankDeg, double bankDeg) =>
            ((bankDeg - wantedBankDeg + 180) % 360 + 360) % 360 - 180;

        public static double? HeadingToTarget(bool hasTarget, double bearing) => hasTarget ? bearing : (double?)null;

        private bool Refuse(string reason)
        {
            Message = reason;
            return false;
        }
    }
}
