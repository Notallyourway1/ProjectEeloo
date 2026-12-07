namespace ProjectEeloo.Tests
{
    // Many bursts at once: each new one gets a share of the usual smoke, so the frame rate does not fall
    // with every warhead.
    public static class SmokeCrowdTests
    {
        public static void Smoke_FirstTwoBurstsAreFull()
        {
            Assert.Equal(1, EelooBlastRule.SmokeShare(0), 1e-9, "alone");
            Assert.Equal(1, EelooBlastRule.SmokeShare(1), 1e-9, "second");
        }

        public static void Smoke_ThinsAsTheyCrowd()
        {
            double last = EelooBlastRule.SmokeShare(1);
            for (int already = 2; already <= 8; already++)
            {
                double share = EelooBlastRule.SmokeShare(already);
                Assert.True(share < last, "burst " + (already + 1) + " gets less: " + share);
                last = share;
            }
        }

        // Never so thin that a cloud looks like nothing.
        public static void Smoke_NeverBelowAQuarter()
        {
            Assert.Equal(0.25, EelooBlastRule.SmokeShare(15), 1e-9, "sixteenth warhead");
            Assert.Equal(0.25, EelooBlastRule.SmokeShare(1000), 1e-9, "absurd");
        }

        public static void Smoke_ASalvoCostsLessThanHalf()
        {
            double total = 0;
            for (int already = 0; already < 16; already++)
                total += EelooBlastRule.SmokeShare(already);
            Assert.True(total < 8, "sixteen bursts cost as much smoke as " + total);
        }

        public static void Smoke_BadCountIsFull() =>
            Assert.Equal(1, EelooBlastRule.SmokeShare(-3), 1e-9, "negative");
    }
}
