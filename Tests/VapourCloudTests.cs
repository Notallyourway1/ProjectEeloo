using System;

namespace ProjectEeloo.Tests
{
    public static class VapourCloudTests
    {
        private const int Segments = 24, Rows = 11;

        private static EelooVapourField Cloud(double halfAngle)
        {
            var field = new EelooVapourField(Segments, Rows);
            field.Fill(1, 6, halfAngle, 0.9, 2, new EelooVec(40, 5, 0));
            return field;
        }

        private static int Index(int layer, int row, int segment) => (layer * Rows + row) * Segments + segment;

        private static double Out(EelooVapourField f, int i) => Math.Sqrt(f.X[i] * f.X[i] + f.Z[i] * f.Z[i]);

        public static void Cloud_FadesOutAtBothEdgesAndStaysItsSize()
        {
            EelooVapourField field = Cloud(70);
            int visible = 0;
            for (int layer = 0; layer < EelooShockLook.Layers; layer++)
                for (int s = 0; s < Segments; s++)
                {
                    Assert.Equal(0, field.Alpha[Index(layer, 0, s)], 0, "clear at the body");
                    Assert.Equal(0, field.Alpha[Index(layer, Rows - 1, s)], 0, "clear at the rim");
                    Assert.Equal(1, Out(field, Index(layer, 0, s)), 1e-4, "starts at the body");
                    Assert.True(Out(field, Index(layer, Rows - 1, s)) < 8, "about the asked size");
                    visible += field.Alpha[Index(layer, 3, s)] > 0 ? 1 : 0;
                }
            Assert.True(visible > EelooShockLook.Layers * Segments / 2, "cloud between the edges");
        }

        public static void Cloud_TrailsBackButTheRingStaysFlat()
        {
            int middle = (EelooShockLook.Layers - 1) / 2;
            EelooVapourField cone = Cloud(70), ring = Cloud(90);
            Assert.True(cone.Y[Index(middle, Rows - 1, 0)] < -4, "rim swept well back");
            Assert.True(Math.Abs(ring.Y[Index(middle, Rows - 1, 0)]) < 0.5, "ring nearly flat");
        }
    }
}
