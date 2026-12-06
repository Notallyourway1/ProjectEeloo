using System;

namespace ProjectEeloo
{
    // The cloud-like detail of the condensation vapour: a square, tileable grey-scale texture of billows
    // and gaps (layered value noise), worked out once and used as the opacity of the vapour shells. The
    // shells themselves are smooth, so without it the cloud looks like flat glass; with it, wisps and
    // thick patches drift back along the cone.
    public static class EelooVapourTexture
    {
        // Lattice cells across the texture, per layer of noise (each finer and fainter than the one before).
        private static readonly int[] Cells = { 3, 6, 12, 24 };
        private static readonly double[] Weights = { 1.0, 0.55, 0.3, 0.16 };

        // How hard the noise is stretched about its middle, and the density it is stretched about: the
        // cloud averages about this thick, with clear gaps and solid billows either side.
        private const double Contrast = 2.3;
        private const double Middle = 0.64;

        // One byte of opacity per pixel, row by row. Size should be a multiple of 24 to tile exactly
        // with the finest layer; any size tiles, the finest layer just repeats unevenly.
        public static byte[] Density(int size, int seed)
        {
            if (size < 1)
                throw new ArgumentOutOfRangeException(nameof(size));

            var result = new byte[size * size];
            double total = 0;
            foreach (double w in Weights)
                total += w;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    double sum = 0;
                    for (int octave = 0; octave < Cells.Length; octave++)
                        sum += Weights[octave] * Noise(x / (double)size, y / (double)size, Cells[octave], seed + 101 * octave);
                    double n = sum / total;
                    double d = Middle + (n - 0.5) * Contrast;
                    result[y * size + x] = (byte)(255 * (d < 0 ? 0 : d > 1 ? 1 : d) + 0.5);
                }
            }
            return result;
        }

        // Smooth noise in 0..1 at (u, v) in 0..1 across a lattice of cells × cells values that wraps round,
        // so the result tiles.
        private static double Noise(double u, double v, int cells, int seed)
        {
            double fx = u * cells, fy = v * cells;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            double tx = Smooth(fx - x0), ty = Smooth(fy - y0);
            int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
            x0 %= cells;
            y0 %= cells;
            double top = Lerp(Lattice(x0, y0, seed), Lattice(x1, y0, seed), tx);
            double bottom = Lerp(Lattice(x0, y1, seed), Lattice(x1, y1, seed), tx);
            return Lerp(top, bottom, ty);
        }

        private static double Smooth(double t) => t * t * (3 - 2 * t);

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        // A repeatable pseudo-random value in 0..1 for a lattice point.
        private static double Lattice(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (double)0x1000000;
            }
        }
    }
}
