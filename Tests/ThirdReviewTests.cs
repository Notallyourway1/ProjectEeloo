namespace ProjectEeloo.Tests
{
    public static class ThirdReviewTests
    {
        // Something under the craft that reaches for the floor by itself (a stock launch clamp) keeps the
        // base under it however far the craft is raised. The craft must not climb for ever.
        public static void Floor_GivesUpWhenRaisingDoesNotRaiseTheBase()
        {
            var lift = new EelooFloorLift();
            Assert.Equal(1, lift.Update(-1), 1e-9, "first try");
            Assert.Equal(0, lift.Update(-1), 1e-9, "the base did not move: stop");
            Assert.Equal(0, lift.Update(-1), 1e-9, "and stay stopped");
        }

        public static void Floor_KeepsWorkingAfterALiftThatWorked()
        {
            var lift = new EelooFloorLift();
            Assert.Equal(3, lift.Update(-3), 1e-9, "lift");
            Assert.Equal(0, lift.Update(0), 1e-9, "resting");
            Assert.Equal(3, lift.Update(-3), 1e-9, "tilted under again");
        }

        // A new tilt is a new situation, even before the next look at the floor.
        public static void Floor_TriesAgainAfterTheCraftIsTilted()
        {
            var lift = new EelooFloorLift();
            lift.Update(-1);
            lift.Update(-1);
            lift.Reset();
            Assert.Equal(5, lift.Update(-5), 1e-9, "tries again");
        }

        // With destruction switched off the missile cannot be caught, so nothing should be held back.
        public static void Release_IsOnlyUnsafeWhenBlastsDestroy()
        {
            Assert.True(EelooBlastRule.EndangersMissile(true, true), "inside a real blast");
            Assert.True(!EelooBlastRule.EndangersMissile(false, true), "looks only");
            Assert.True(!EelooBlastRule.EndangersMissile(true, false), "clear of it");
        }
    }
}
