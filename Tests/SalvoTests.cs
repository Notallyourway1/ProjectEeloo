using System;

namespace ProjectEeloo.Tests
{
    // What goes wrong, or costs too much, when many warheads are in the air or going off at once.
    public static class SalvoTests
    {
        private static readonly Func<EelooVec, EelooVec> Down = p => new EelooVec(0, -10, 0);
        private static readonly Func<EelooVec, double> FlatGround = p => p.Y;

        // A warhead that meets a hillside before it is armed waits there: it used to fly on underground
        // until it armed, and went off hundreds of metres past where it hit.
        public static void Fall_AHitBeforeArmingStaysWhereItLanded()
        {
            EelooVec pos = new EelooVec(0, 5, 0), vel = new EelooVec(900, -100, 0);
            for (int i = 0; i < 100; i++)
                EelooBallistics.Fall(ref pos, ref vel, Down, 0, 0.02, FlatGround);
            Assert.True(pos.X < 100, "went on to " + pos.X);
            Assert.True(pos.Y > -5, "sank to " + pos.Y);
        }

        // Blasts still on their way cost nothing. A cap on the whole queue lost all but the last few of a
        // salvo before they reached a distant listener.
        public static void Voices_BoomsStillOnTheirWayAreNeverCut()
        {
            Assert.Equal(-1, EelooSoundModel.VoiceToCut(new bool[16], 6), 0, "sixteen queued, none sounding");
        }

        public static void Voices_RoomForAnother() =>
            Assert.Equal(-1, EelooSoundModel.VoiceToCut(new[] { true, false, true, false }, 3), 0, "two of three");

        public static void Voices_WhenFullTheOldestSoundingGoes() =>
            Assert.Equal(1, EelooSoundModel.VoiceToCut(new[] { false, true, false, true, true }, 3), 0, "oldest");

        // The cheaper way of laying the shock front on the planet's curve gives the same places.
        public static void ShockCurve_MatchesTheSphere()
        {
            foreach (double radius in new[] { 50000.0, 320000.0, 600000.0, 6000000.0 })
            {
                for (double arc = 0; arc <= 8000; arc += 250)
                {
                    EelooShockLook.OnCurve(arc, radius, out double along, out double drop);
                    Assert.Equal(Math.Sin(arc / radius) * radius, along, 0.005, "out at " + arc + " on " + radius);
                    Assert.Equal((Math.Cos(arc / radius) - 1) * radius, drop, 0.005, "down at " + arc + " on " + radius);
                }
            }
        }
    }
}
