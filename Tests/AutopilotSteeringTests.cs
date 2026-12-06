using System;

namespace ProjectEeloo.Tests
{
    public static class AutopilotSteeringTests
    {
        // KSP's convention: a positive roll command rolls right (KSP applies -roll as torque about the
        // nose). Banks here are measured as the autopilot measures them: negative to the right.
        private static double FlyRoll(double bank, double wanted)
        {
            var pid = new EelooPid(0.03, 0.005, 0.01, -1, 1);
            const double dt = 0.02, rollRateDegPerSec = 90;
            for (int i = 0; i < 1000; i++)
            {
                double command = pid.Update(EelooRunController.RollError(wanted, bank), dt);
                bank -= command * rollRateDegPerSec * dt;
                bank = ((bank + 180) % 360 + 360) % 360 - 180;
            }
            return bank;
        }

        public static void Roll_LevelsOutFromEitherBank()
        {
            Assert.Equal(0, FlyRoll(20, 0), 2, "from left bank");
            Assert.Equal(0, FlyRoll(-20, 0), 2, "from right bank");
        }

        public static void Roll_RightsItselfFromNearlyInverted() =>
            Assert.Equal(0, FlyRoll(170, 0), 2, "from 170 degrees");

        public static void Roll_ReachesAWantedBank()
        {
            Assert.Equal(-45, FlyRoll(0, -45), 2, "right");
            Assert.Equal(45, FlyRoll(0, 45), 2, "left");
        }

        public static void Roll_TakesTheShortWayRound() =>
            Assert.Equal(-20, EelooRunController.RollError(-170, 170), 1e-9, "across 180");

        // Rising ground ahead holds the missile well above run height over the ground below. Once it is
        // at the height the look-ahead asks for, the run must still start following (and releasing).
        public static void Run_FollowsWhenHoldingTheLookaheadHeight()
        {
            var run = new EelooRunController(150);
            run.TryEngage(5000, 70000, 16);
            run.Update(0.02, 600, 900, 905, 1000, false, true, true, 16);
            Assert.True(run.Phase == EelooRunPhase.Follow, "following");
        }

        public static void Run_StillDivingWhenFarFromBothHeights()
        {
            var run = new EelooRunController(150);
            run.TryEngage(5000, 70000, 16);
            run.Update(0.02, 3000, 900, 3300, 1000, false, true, true, 16);
            Assert.True(run.Phase == EelooRunPhase.Dive, "diving");
        }
    }
}
