using System;

namespace ProjectEeloo
{
    // Double-precision vector so positions can be kept relative to a planet without float error.
    public struct EelooVec
    {
        public double X, Y, Z;

        public EelooVec(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public static EelooVec operator +(EelooVec a, EelooVec b) => new EelooVec(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static EelooVec operator -(EelooVec a, EelooVec b) => new EelooVec(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static EelooVec operator *(EelooVec a, double s) => new EelooVec(a.X * s, a.Y * s, a.Z * s);
        public static double Dot(EelooVec a, EelooVec b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static EelooVec Cross(EelooVec a, EelooVec b) =>
            new EelooVec(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        // Angle from a to b in degrees, signed by the direction of a × b along axis.
        public static double SignedAngle(EelooVec a, EelooVec b, EelooVec axis)
        {
            double cos = Dot(a, b) / Math.Max(a.Length * b.Length, 1e-12);
            double angle = Math.Acos(Math.Max(-1, Math.Min(1, cos))) * 180 / Math.PI;
            return Dot(axis, Cross(a, b)) < 0 ? -angle : angle;
        }
    }

    public static class EelooBallistics
    {
        // Constant-acceleration step with quadratic drag: a = g − dragPerM·|v|·v. Exact for gravity alone,
        // so prediction can use coarse steps (and few terrain lookups) without losing accuracy.
        public static void Step(ref EelooVec pos, ref EelooVec vel, EelooVec gravity, double dragPerM, double dt)
        {
            EelooVec accel = gravity - vel * (dragPerM * vel.Length);
            pos = pos + vel * dt + accel * (0.5 * dt * dt);
            vel = vel + accel * dt;
        }

        // A falling object's whole physics step. Time warp can hand over minutes at once, so a long step is
        // taken in short ones that stop at the ground. Returns the height above ground at the end.
        public const double MaxFallStepSeconds = 0.5;
        private const int MaxFallSteps = 400;

        public static double Fall(ref EelooVec pos, ref EelooVec vel, Func<EelooVec, EelooVec> gravity,
            double dragPerM, double dt, Func<EelooVec, double> heightAboveGround)
        {
            int steps = (int)Math.Max(1, Math.Min(MaxFallSteps, Math.Ceiling(dt / MaxFallStepSeconds)));
            double height = double.PositiveInfinity;
            for (int i = 0; i < steps && height > 0; i++)
            {
                Step(ref pos, ref vel, gravity(pos), dragPerM, dt / steps);
                height = heightAboveGround(pos);
            }
            // It has hit: it stays there. A warhead that is not armed yet is still in the air as far as the game
            // is concerned, and would otherwise fly on underground and go off well past where it landed.
            if (height <= 0)
                vel = new EelooVec();
            return height;
        }

        // Warhead velocity at release: the missile's velocity plus a toss up and backward from the hatch.
        public static EelooVec TossVelocity(EelooVec missileVelocity, EelooVec up)
        {
            EelooVec toss = missileVelocity + up * EelooConstants.TossUpMs;
            double speed = missileVelocity.Length;
            if (speed > 1)
                toss = toss - missileVelocity * (EelooConstants.TossBackMs / speed);
            return toss;
        }

        // True when the missile, flying on at missileVelocity, is still within radius of the impact point
        // when a warhead released from releasePos lands after fallTime.
        public static bool MissileInsideBlast(EelooVec releasePos, EelooVec missileVelocity, EelooVec impact,
            double fallTime, double radius) =>
            (releasePos + missileVelocity * fallTime - impact).Length < radius;

        // Where a warhead released with this state would hit the ground (or where it is after maxT).
        public static EelooVec PredictImpact(EelooVec pos, EelooVec vel, EelooVec gravity, double dragPerM,
            Func<EelooVec, double> heightAboveGround, double dt = 0.05, double maxT = 120) =>
            PredictImpact(pos, vel, gravity, dragPerM, heightAboveGround, out _, dt, maxT);

        public static EelooVec PredictImpact(EelooVec pos, EelooVec vel, EelooVec gravity, double dragPerM,
            Func<EelooVec, double> heightAboveGround, out double fallTime, double dt = 0.05, double maxT = 120)
        {
            fallTime = maxT;
            double hBefore = heightAboveGround(pos);
            for (double t = 0; t < maxT; t += dt)
            {
                EelooVec before = pos;
                Step(ref pos, ref vel, gravity, dragPerM, dt);
                double hAfter = heightAboveGround(pos);
                if (hAfter <= 0)
                {
                    // Interpolate to the ground crossing within the step.
                    double f = Math.Max(0, Math.Min(1, hBefore > hAfter ? hBefore / (hBefore - hAfter) : 1));
                    fallTime = t + f * dt;
                    return before + (pos - before) * f;
                }
                hBefore = hAfter;
            }
            return pos;
        }
    }

    // Fires once, when the predicted impact first reaches the target along the track and the
    // cross-track miss is small enough.
    public sealed class EelooTossTrigger
    {
        private bool hasPrevious;
        private double previousAlong;
        private bool fired;

        // A warhead lands on the ground, so only a target on it or just above it is worth throwing at; not
        // the spot under a plane or a station.
        public static bool CanBeHit(bool landedOrSplashed, double heightAboveGroundM) =>
            landedOrSplashed || heightAboveGroundM < EelooConstants.TossMaxCrossTrackM;

        public bool ShouldRelease(EelooVec predictedImpact, EelooVec target, EelooVec trackDir, EelooVec up)
        {
            if (fired)
                return false;

            EelooVec offset = target - predictedImpact;
            // Only the miss along the ground counts: a target up a hill or mast is not off to one side.
            offset = offset - up * EelooVec.Dot(offset, up);
            double along = EelooVec.Dot(offset, trackDir);
            double cross = (offset - trackDir * along).Length;
            bool crossed = hasPrevious && previousAlong > 0 && along <= 0;
            hasPrevious = true;
            previousAlong = along;

            if (crossed && cross < EelooConstants.TossMaxCrossTrackM)
            {
                fired = true;
                return true;
            }
            return false;
        }

        public void Reset()
        {
            hasPrevious = false;
            fired = false;
        }
    }

    public sealed class EelooWarheadFuse
    {
        public double Age { get; private set; }

        // True when the warhead should detonate this step.
        public bool Update(double dt, double heightAboveGround)
        {
            Age += dt;
            if (Age >= EelooConstants.WarheadSafetySeconds - 1e-6)
                return true;
            return Age >= EelooConstants.WarheadArmSeconds && heightAboveGround <= 0;
        }
    }
}
