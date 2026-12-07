using UnityEngine;

namespace ProjectEeloo
{
    // Asks whether the flight camera can see any of a sphere (see EelooViewCull).
    internal static class EelooViewTest
    {
        // Left, right, bottom, top and near. The far plane is left out: KSP draws distant things with it set
        // in ways that would cull a cloud still on screen.
        private const int Planes = 5;

        private static readonly Plane[] frustum = new Plane[6];
        private static readonly double[] distances = new double[6];

        internal static bool Sees(Camera camera, Vector3 centre, float radius)
        {
            if (camera == null)
                return true;
            GeometryUtility.CalculateFrustumPlanes(camera, frustum);
            for (int i = 0; i < Planes; i++)
                distances[i] = frustum[i].GetDistanceToPoint(centre);
            return EelooViewCull.Sees(distances, Planes, radius);
        }
    }
}
