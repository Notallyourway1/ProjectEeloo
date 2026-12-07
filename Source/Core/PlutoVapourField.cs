using System;

namespace ProjectEeloo
{
    // The whole vapour cloud at one instant: nested see-through shells that are swept back into a bell
    // (a flat ring at 90°), with a ragged, patchy surface, looking thicker where seen edge-on. It is
    // worked out for every point every frame while it shows, so anything shared by a layer, a row or a
    // segment is calculated once.
    public sealed class EelooVapourField
    {
        // How far the rim trails behind, as a share of the radius.
        private const double BellDepth = 0.75;

        private readonly int segments, rows;
        private readonly double[] cos1, sin1, sin2, cos2, sin3, cos3;
        // sin and cos of a × (4, 5 or 6), for the finer patches.
        private readonly double[][] sinFine = new double[3][], cosFine = new double[3][];
        private readonly double[] angles;
        // This layer's rim radius at each segment.
        private readonly double[] rims;

        // How often the cloud texture repeats round the cone and along it, and how fast it drifts back
        // (texture repeats per second).
        public const int TilesAround = 3;
        public const double TilesAlong = 1.5;
        public const double FlowPerSecond = 0.6;

        // Positions (y along the flight path), texture coordinates and opacity, in the order
        // (layer, row, segment).
        public readonly float[] X, Y, Z;
        public readonly float[] U, V;
        public readonly byte[] Alpha;
        // Round the cone the texture runs out to the sides and back again (mirrored), so it meets itself
        // where the last segment joins the first, with no seam.
        private readonly double[] mirror;

        public EelooVapourField(int segments, int rows)
        {
            this.segments = segments;
            this.rows = rows;
            int count = EelooShockLook.Layers * rows * segments;
            X = new float[count];
            Y = new float[count];
            Z = new float[count];
            Alpha = new byte[count];
            U = new float[count];
            V = new float[count];
            mirror = new double[segments];
            for (int s = 0; s < segments; s++)
                mirror[s] = Math.Abs(2.0 * s / segments - 1);
            angles = Table(a => a);
            rims = new double[segments];
            cos1 = Table(Math.Cos);
            sin1 = Table(Math.Sin);
            sin2 = Table(a => Math.Sin(2 * a));
            cos2 = Table(a => Math.Cos(2 * a));
            sin3 = Table(a => Math.Sin(3 * a));
            cos3 = Table(a => Math.Cos(3 * a));
            for (int i = 0; i < 3; i++)
            {
                int times = 4 + i;
                sinFine[i] = Table(a => Math.Sin(times * a));
                cosFine[i] = Table(a => Math.Cos(times * a));
            }
        }

        private double[] Table(Func<double, double> of)
        {
            var table = new double[segments];
            for (int s = 0; s < segments; s++)
                table[s] = of(s * 2 * Math.PI / segments);
            return table;
        }

        // innerRadius is the body, outerRadius the rim, depth the whole cloud's thickness, and viewer is
        // in the cloud's own frame.
        public void Fill(double innerRadius, double outerRadius, double halfAngleDeg, double depth, double time,
            EelooVec viewer)
        {
            for (int layer = 0; layer < EelooShockLook.Layers; layer++)
            {
                // The layers fan out at slightly different sweeps and sizes, so together they fill a volume.
                double offset = layer - (EelooShockLook.Layers - 1) * 0.5;
                double half = (halfAngleDeg - 3.2 * offset) * Math.PI / 180;
                double cot = Math.Cos(half) / Math.Max(Math.Sin(half), 1e-6);
                double bell = halfAngleDeg < 90 ? outerRadius * BellDepth * (1 - 0.06 * offset) : 0;
                double[] sinF = sinFine[layer % 3], cosF = cosFine[layer % 3];
                // How far this layer's texture has drifted, kept below one repeat. Wrapped here, for the whole
                // layer: wrapping row by row ran the texture backwards between two rows.
                double drift = layer * 0.43 - time * FlowPerSecond;
                drift -= Math.Floor(drift);
                // A ragged, slowly shifting rim.
                for (int s = 0; s < segments; s++)
                {
                    double ragged = 1 + 0.05 * Math.Sin(5 * angles[s] + 6 * time + 2.1 * layer)
                        + 0.03 * Math.Sin(11 * angles[s] - 8 * time + 4.3 * layer);
                    rims[s] = outerRadius * (1 - 0.025 * offset) * ragged;
                }
                for (int row = 0; row < rows; row++)
                {
                    double across = (double)row / (rows - 1);
                    double profile = Smooth(across / 0.2) * (1 - Smooth((across - 0.4) / 0.6));
                    double b1 = 13 * across - 7 * time + 1.7 * layer;
                    double b2 = -5 * across + 3 * time + 2.9 * layer;
                    double b3 = 19 * across - 11 * time + layer;
                    double sinB1 = Math.Sin(b1), cosB1 = Math.Cos(b1);
                    double sinB2 = Math.Sin(b2), cosB2 = Math.Cos(b2);
                    double sinB3 = Math.Sin(b3), cosB3 = Math.Cos(b3);
                    int first = (layer * rows + row) * segments;
                    // Each layer looks at a different part of the texture, so the layers do not line up.
                    double u0 = layer * 0.31;
                    double v0 = across * TilesAlong + drift;
                    for (int s = 0; s < segments; s++)
                    {
                        U[first + s] = (float)(mirror[s] * TilesAround + u0);
                        V[first + s] = (float)v0;
                        double rim = rims[s];
                        double radius = innerRadius + (rim - innerRadius) * across;
                        double x = cos1[s] * radius;
                        double y = -(radius - innerRadius) * cot + offset * outerRadius * 0.012 - bell * across * across;
                        double z = sin1[s] * radius;
                        int i = first + s;
                        X[i] = (float)x;
                        Y[i] = (float)y;
                        Z[i] = (float)z;
                        if (profile <= 0)
                        {
                            Alpha[i] = 0;
                            continue;
                        }

                        // sin(a + b) = sin a cos b + cos a sin b
                        double patchy = 0.8
                            + 0.38 * (sin2[s] * cosB1 + cos2[s] * sinB1) * (sin3[s] * cosB2 + cos3[s] * sinB2)
                            + 0.18 * (sinF[s] * cosB3 + cosF[s] * sinB3);
                        double slope = cot + 2 * bell * across / Math.Max(rim - innerRadius, 1e-6);
                        double vx = viewer.X - x, vy = viewer.Y - y, vz = viewer.Z - z;
                        double facing = (cos1[s] * slope * vx + vy + sin1[s] * slope * vz)
                            / (Math.Sqrt(1 + slope * slope) * Math.Max(Math.Sqrt(vx * vx + vy * vy + vz * vz), 1e-6));
                        double alpha = EelooShockLook.ShellAlpha(
                            depth / EelooShockLook.Layers * profile * Math.Max(0, patchy), facing);
                        Alpha[i] = (byte)(255 * alpha + 0.5);
                    }
                }
            }
        }

        private static double Smooth(double x)
        {
            double t = x > 0 ? Math.Min(1, x) : 0;
            return t * t * (3 - 2 * t);
        }
    }
}
