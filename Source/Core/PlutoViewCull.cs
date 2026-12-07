namespace ProjectEeloo
{
    // Whether any of a bounding sphere could be on screen.
    public static class EelooViewCull
    {
        // How much bigger than it is a thing is taken to be, so that it is already drawn as the camera
        // swings toward it.
        private const double Margin = 1.2;

        // signedDistances: how far the sphere's centre is inside each plane of the view (negative is
        // outside). Only a sphere wholly outside one of the first `planes` of them cannot be seen. A number
        // that cannot be read (NaN) counts as seen: drawing too much is harmless, a missing cloud is not.
        public static bool Sees(double[] signedDistances, int planes, double radius)
        {
            for (int i = 0; i < planes && i < signedDistances.Length; i++)
            {
                if (signedDistances[i] < -radius * Margin)
                    return false;
            }
            return true;
        }
    }
}
