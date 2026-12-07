using System;
using UnityEngine;

namespace ProjectEeloo
{
    // What an optional add-on needs to know to draw its own cloud for a blast.
    public sealed class EelooBlastInfo
    {
        public CelestialBody Body;
        public double Latitude;
        public double Longitude;
        public double Altitude;
        // Height of the ground under the burst above sea level.
        public double GroundAltitude;
        // 0 for a burst on the ground, 1 for one well clear of it.
        public float Airburst;
        // How far the built-in mushroom rises, and the radius of its cap when it starts and ends growing.
        public float CloudTop;
        public float CapRadiusStart;
        public float CapRadiusEnd;
        // Height of the built-in cloud above the burst when it starts to grow.
        public float CloudTopStart;
        // Seconds after the burst at which the built-in cloud starts to give way. An add-on that replaces it
        // may set this later.
        public float HandoverAge;

        // Set by an add-on that draws its own mushroom cloud; the built-in one then fades out. The add-on
        // clears it again if it cannot draw its cloud after all.
        public bool MushroomReplaced;
    }

    // Raised once for each burst inside an atmosphere. Nothing in this plugin listens to it.
    public static class EelooBlastEvents
    {
        public static event Action<EelooBlastInfo> Detonated;

        internal static void Raise(EelooBlastInfo blast)
        {
            Action<EelooBlastInfo> handlers = Detonated;
            if (handlers == null)
                return;

            // A broken add-on must not stop the blast, or keep the others from hearing of it.
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<EelooBlastInfo>)handler)(blast);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[ProjectPluto] An add-on failed on detonation: " + exception);
                }
            }
        }
    }
}
