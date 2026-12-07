using System;

namespace ProjectEeloo.Tests
{
    // The cloud-like detail of the vapour: a tileable noise texture, and the coordinates that lay it on the cone.
    public static class VapourTextureTests
    {
        private const int Size = 64;

        public static void VapourTexture_HasOneValuePerPixel() =>
            Assert.Equal(Size * Size, EelooVapourTexture.Density(Size, 7).Length, 0, "pixels");

        public static void VapourTexture_SameSeedSameCloud()
        {
            byte[] a = EelooVapourTexture.Density(Size, 7), b = EelooVapourTexture.Density(Size, 7);
            for (int i = 0; i < a.Length; i++)
                Assert.True(a[i] == b[i], "pixel " + i);
        }

        public static void VapourTexture_DifferentSeedDifferentCloud()
        {
            byte[] a = EelooVapourTexture.Density(Size, 7), b = EelooVapourTexture.Density(Size, 8);
            int different = 0;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    different++;
            Assert.True(different > a.Length / 2, "mostly different");
        }

        // Billows and gaps both: not flat, and neither all-solid nor all-clear.
        public static void VapourTexture_HasBillowsAndGaps()
        {
            byte[] d = EelooVapourTexture.Density(Size, 7);
            int min = 255, max = 0;
            double sum = 0;
            foreach (byte v in d)
            {
                min = Math.Min(min, v);
                max = Math.Max(max, v);
                sum += v;
            }
            Assert.True(min < 110, "has thin patches, min " + min);
            Assert.True(max > 220, "has thick patches, max " + max);
            double mean = sum / d.Length / 255;
            Assert.True(mean > 0.4 && mean < 0.85, "mean density " + mean);
        }

        // It repeats across the cone, so no pixel may jump from its neighbour across the edge more than
        // the pixels inside do.
        public static void VapourTexture_TilesWithoutASeam()
        {
            byte[] d = EelooVapourTexture.Density(Size, 7);
            double inside = 0, edge = 0;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size - 1; x++)
                    inside = Math.Max(inside, Math.Abs(d[y * Size + x] - d[y * Size + x + 1]));
                edge = Math.Max(edge, Math.Abs(d[y * Size + Size - 1] - d[y * Size]));
            }
            Assert.True(edge <= inside + 1, "edge step " + edge + " vs inside " + inside);
            inside = 0;
            edge = 0;
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size - 1; y++)
                    inside = Math.Max(inside, Math.Abs(d[y * Size + x] - d[(y + 1) * Size + x]));
                edge = Math.Max(edge, Math.Abs(d[(Size - 1) * Size + x] - d[x]));
            }
            Assert.True(edge <= inside + 1, "vertical edge step " + edge + " vs inside " + inside);
        }

        private static EelooVapourField Filled(double time, int segments = 24, int rows = 6)
        {
            var field = new EelooVapourField(segments, rows);
            field.Fill(0.85, 6.5, 75, 0.9, time, new EelooVec(3, -8, 12));
            return field;
        }

        // The cone closes on itself: where the last segment meets the first the texture must not run
        // backwards across the whole tile.
        public static void VapourCoords_ContinuousAroundTheCone()
        {
            const int segments = 24;
            EelooVapourField field = Filled(1.3, segments);
            int rows = field.U.Length / (EelooShockLook.Layers * segments);
            for (int layer = 0; layer < EelooShockLook.Layers; layer++)
            {
                for (int row = 0; row < rows; row++)
                {
                    int first = (layer * rows + row) * segments;
                    double widest = 0;
                    for (int s = 0; s < segments; s++)
                        widest = Math.Max(widest, Math.Abs(field.U[first + s] - field.U[first + (s + 1) % segments]));
                    Assert.True(widest < EelooVapourField.TilesAround * 0.25, "layer " + layer + " row " + row + " step " + widest);
                }
            }
        }

        public static void VapourCoords_FlowBackAlongTheCone()
        {
            EelooVapourField a = Filled(0), b = Filled(1);
            Assert.True(Math.Abs(a.V[5] - b.V[5]) > 0.05, "moves over time");
            // The texture moves, not the cone: nothing else about the field changes with the coordinates.
            Assert.Equal(a.X[5], b.X[5], 0.5, "shape stays within the rim wobble");
        }

        // Along the cone the texture must run on evenly from each row to the next. A coordinate wrapped back
        // to the start part-way down is interpolated backwards across the whole tile: a smeared band.
        public static void VapourCoords_ContinuousAlongTheCone()
        {
            const int segments = 24, rows = 11;
            double step = EelooVapourField.TilesAlong / (rows - 1);
            for (double time = 0; time < 2; time += 0.13)
            {
                EelooVapourField field = Filled(time, segments, rows);
                for (int layer = 0; layer < EelooShockLook.Layers; layer++)
                {
                    for (int row = 0; row < rows - 1; row++)
                    {
                        int here = (layer * rows + row) * segments;
                        Assert.Equal(step, field.V[here + segments] - field.V[here], 1e-4,
                            "layer " + layer + " row " + row + " at " + time + " s");
                    }
                }
            }
        }

        public static void VapourCoords_LayersDoNotLineUp()
        {
            EelooVapourField field = Filled(0.5);
            int perLayer = field.U.Length / EelooShockLook.Layers;
            Assert.True(Math.Abs(field.U[3] - field.U[perLayer + 3]) > 0.01
                || Math.Abs(field.V[3] - field.V[perLayer + 3]) > 0.01, "layers show different patches");
        }

        // The cloud is a few metres wide: from further than this it cannot be seen, and is not drawn.
        public static void Shock_VapourNotDrawnFromFarAway()
        {
            Assert.True(EelooShockLook.VapourVisibleFrom(500), "close");
            Assert.True(!EelooShockLook.VapourVisibleFrom(EelooShockLook.VapourSeenToM + 1), "far");
            Assert.True(!EelooShockLook.VapourVisibleFrom(double.NaN), "bad distance");
        }
    }
}
