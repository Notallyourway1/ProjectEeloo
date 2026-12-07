using System;

namespace ProjectEeloo.Tests
{
    // A bad number from the game (a terrain query with nothing loaded yet, a speed reported as NaN for a
    // frame) must not stop the autopilot with an exception on every physics step, or steer it with NaN.
    public static class NanGuardTests
    {
        private const double Step = 250;
        private const double ClimbDeg = 10;

        // The ground ahead is read in steps; one unreadable step must not hide the rest.
        public static void Lookahead_SkipsUnreadableSamples()
        {
            double withGap = EelooTerrainLookahead.DesiredAltitudeAsl(
                new[] { 100, double.NaN, 120 }, 150, Step, ClimbDeg);
            // Sample 0 asks for 100 + 150 = 250; sample 2 asks for 120 + 150 - 2 × 250 × tan 10° = 181.8.
            Assert.Equal(250, withGap, 1e-6, "the readable samples still decide");
        }

        public static void Lookahead_SkipsInfiniteSamples()
        {
            double result = EelooTerrainLookahead.DesiredAltitudeAsl(
                new[] { 100, double.PositiveInfinity, double.NegativeInfinity, 120 }, 150, Step, ClimbDeg);
            Assert.Equal(250, result, 1e-6, "infinite samples are not terrain");
        }

        public static void Lookahead_NothingReadableFallsBackToRunHeight()
        {
            Assert.Equal(150, EelooTerrainLookahead.DesiredAltitudeAsl(
                new[] { double.NaN, double.NaN }, 150, Step, ClimbDeg), 1e-6, "no terrain known");
        }

        public static void FlightPath_NanHeightErrorHoldsLevel() =>
            Assert.Equal(0, EelooRunController.FlightPathFor(double.NaN, 300), 1e-9, "no pitch from nothing");

        public static void FlightPath_NanSpeedStaysFinite()
        {
            double angle = EelooRunController.FlightPathFor(200, double.NaN);
            Assert.True(!double.IsNaN(angle) && !double.IsInfinity(angle), "angle " + angle);
            Assert.True(angle <= EelooConstants.MaxClimbDeg && angle >= -EelooConstants.MaxDiveDeg, "within limits");
        }

        public static void FlightPath_InfiniteErrorStaysWithinLimits()
        {
            double up = EelooRunController.FlightPathFor(double.PositiveInfinity, 300);
            double down = EelooRunController.FlightPathFor(double.NegativeInfinity, 300);
            Assert.Equal(EelooConstants.MaxClimbDeg, up, 1e-9, "climbs as hard as allowed");
            Assert.Equal(-EelooConstants.MaxDiveDeg, down, 1e-9, "dives as hard as allowed");
        }

        // The ordinary case is untouched.
        public static void FlightPath_OrdinaryErrorUnchanged()
        {
            double angle = EelooRunController.FlightPathFor(100, 300);
            Assert.True(angle > 0 && angle < EelooConstants.MaxClimbDeg + 1e-9, "climbs toward a height above");
            Assert.Equal(-angle, EelooRunController.FlightPathFor(-100, 300), 1e-9, "symmetrical");
        }
    }
}

namespace ProjectEeloo.Tests
{
    // One bad frame of input must not leave a lasting NaN: the reactor's state is saved with the game, and
    // a NaN there would come back on every load.
    public static class NanPoisonTests
    {
        private static bool Finite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);

        private static EelooReactorModel Running()
        {
            var model = new EelooReactorModel();
            model.Start();
            for (int i = 0; i < 400; i++)
                model.Update(0.02, 1, 1);
            return model;
        }

        public static void Reactor_NanDemandLeavesPowerFinite()
        {
            EelooReactorModel model = Running();
            model.Update(0.02, double.NaN, 1);
            model.Update(0.02, 1, 1);
            Assert.True(Finite(model.PowerFraction) && Finite(model.CoreTempC),
                "power " + model.PowerFraction + ", core " + model.CoreTempC);
        }

        public static void Reactor_NanAirflowLeavesCoreFinite()
        {
            EelooReactorModel model = Running();
            model.Update(0.02, 1, double.NaN);
            model.Update(0.02, 1, 1);
            Assert.True(Finite(model.PowerFraction) && Finite(model.CoreTempC),
                "power " + model.PowerFraction + ", core " + model.CoreTempC);
        }

        public static void Reactor_NanStepLeavesCoreFinite()
        {
            EelooReactorModel model = Running();
            model.Update(double.NaN, 1, 1);
            model.Update(0.02, 1, 1);
            Assert.True(Finite(model.PowerFraction) && Finite(model.CoreTempC), "finite");
        }

        public static void Reactor_SavedNanIsNotLoaded()
        {
            EelooReactorModel model = EelooReactorModel.Load("Running;NaN;NaN");
            Assert.True(Finite(model.PowerFraction) && Finite(model.CoreTempC), "a poisoned save loads clean");
            model = EelooReactorModel.Load("Running;0.5;Infinity");
            Assert.True(Finite(model.CoreTempC), "infinite temperature");
        }

        public static void Reactor_OrdinarySaveStillLoads()
        {
            EelooReactorModel saved = Running();
            EelooReactorModel loaded = EelooReactorModel.Load(saved.Save());
            Assert.Equal(saved.PowerFraction, loaded.PowerFraction, 1e-9, "power");
            Assert.Equal(saved.CoreTempC, loaded.CoreTempC, 1e-6, "core temperature");
        }

        public static void Pid_NanErrorGivesNoNanOutput()
        {
            var pid = new EelooPid(0.06, 0.02, 0.02, -1, 1);
            pid.Update(5, 0.02);
            double bad = pid.Update(double.NaN, 0.02);
            double after = pid.Update(5, 0.02);
            Assert.True(Finite(bad), "output on the bad frame " + bad);
            Assert.True(Finite(after), "output on the frame after " + after);
        }

        public static void Pid_NanStepGivesNoNanOutput()
        {
            var pid = new EelooPid(0.06, 0.02, 0.02, -1, 1);
            pid.Update(5, 0.02);
            Assert.True(Finite(pid.Update(5, double.NaN)), "bad step");
            Assert.True(Finite(pid.Update(5, 0.02)), "next step");
        }

        // An unreadable density, speed or temperature must give no thrust: a NaN handed to the engine would
        // go into the physics.
        public static void Ramjet_UnreadableAirGivesNoThrust()
        {
            Assert.Equal(0, EelooRamjet.Compute(6e8, double.NaN, 900, 288).ThrustN, 0, "density");
            Assert.Equal(0, EelooRamjet.Compute(6e8, 1.2, double.NaN, 288).ThrustN, 0, "speed");
            Assert.Equal(0, EelooRamjet.Compute(6e8, 1.2, 900, double.NaN).ThrustN, 0, "temperature");
            Assert.Equal(0, EelooRamjet.Compute(6e8, 1.2, 900, double.NaN).CoolingFraction, 0, "cooling");
            Assert.True(!double.IsNaN(EelooRamjet.Compute(6e8, 1.2, 900, double.NaN).ExitTempK), "exhaust reading");
        }
    }
}
