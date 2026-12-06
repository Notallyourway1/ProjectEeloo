// What the installed volumetric clouds can do.
//
// The painted cloud push needs a volumetric cloud mod with a cloud painter: V5 or the older
// raymarched kind. The mushroom cloud has one layer config for each, and ModuleManager loads the
// one that matches. Without a painter those parts remove themselves and no mushroom layer is
// loaded. Particle-style clouds are pushed separately (the particle push.cs), which needs no
// painter.
using System.Collections.Generic;
using UnityEngine;

namespace ProjectEelooClouds
{
    public static class EelooTrueVolumetrics
    {
        // The names the two mushroom layer configs ask ModuleManager for.
        private const string Tag = "PlutoTrueVolumetrics";
        private const string OlderTag = "PlutoTrueVolumetricsLegacy";

        private static bool checkedOnce;
        private static bool painter;
        private static bool mushroom;
        private static bool v5;

        internal static bool CanPush
        {
            get
            {
                Check();
                return painter;
            }
        }

        internal static bool CanGrowMushroom
        {
            get
            {
                Check();
                return mushroom;
            }
        }

        private static void Check()
        {
            if (checkedOnce)
                return;

            checkedOnce = true;
            CloudPainterBridge bridge = CloudPainterBridge.Create();
            painter = bridge != null;
            mushroom = painter && bridge.SupportsMushroom;
            v5 = painter && bridge.IsV5;
            Debug.Log("[ProjectPlutoClouds] " + (!painter
                ? "No volumetric clouds with a usable cloud painter found; the volumetric mushroom cloud is disabled."
                : (v5 ? "True Volumetric Clouds V5 found" : "Older volumetric clouds found")
                    + (mushroom ? ": volumetric mushroom cloud enabled." : ": its layers cannot draw the mushroom cloud, so it is disabled.")));
        }

        // ModuleManager calls this by name while loading, so configs can require the tag with NEEDS.
        public static IEnumerable<string> ModuleManagerAddToModList()
        {
            return CanGrowMushroom ? new[] { v5 ? Tag : OlderTag } : new string[0];
        }
    }
}
