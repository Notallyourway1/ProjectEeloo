using System;
using System.Reflection;
using UnityEngine;

namespace ProjectEeloo
{
    // Everything that touches BDArmory, by name and reflection, so Eeloo builds and runs without it.
    internal static class EelooBda
    {
        private const string ManagerName = "MissileFire";
        private static bool? installed;

        internal static bool Installed
        {
            get
            {
                if (installed == null)
                {
                    installed = false;
                    foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
                        if (loaded.name == "BDArmory")
                            installed = true;
                }
                return installed.Value;
            }
        }

        // The craft's weapon manager, on any of its parts, or null.
        internal static PartModule ManagerOn(Vessel vessel)
        {
            if (vessel == null)
                return null;
            foreach (Part p in vessel.parts)
            {
                if (p != null && p.Modules.Contains(ManagerName))
                    return p.Modules[ManagerName];
            }
            return null;
        }

        // Gives the part a weapon manager; null (with the reason logged) if it could not be done. BDArmory
        // finishes setting it up, and activates the part, a frame later.
        internal static PartModule Attach(Part part)
        {
            try
            {
                var node = new ConfigNode("MODULE");
                node.AddValue("name", ManagerName);
                PartModule added = part.AddModule(node, true);
                if (added == null)
                {
                    Debug.Log("[ProjectPluto] BDArmory is installed but its weapon manager could not be added.");
                    return null;
                }
                // Added to a part in flight, it lacks the empty lists Unity gives a module built with the part.
                // BDArmory creates some of its own no other way: without them its point defence threw on
                // every physics step, which also cut off whatever else was due in that step.
                EelooSerializedFields.FillEmpty(added, typeof(PartModule));
                added.OnStart(PartModule.StartState.Flying);
                added.OnStartFinished(PartModule.StartState.Flying);
                GameEvents.onVesselWasModified.Fire(part.vessel);
                Debug.Log("[ProjectPluto] BDArmory weapon manager added to the missile.");
                return added;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ProjectPluto] Could not add BDArmory's weapon manager: " + e.Message);
                return null;
            }
        }

        internal static bool SetTeam(PartModule manager, string name)
        {
            try
            {
                Type type = manager.GetType();
                Type teamType = type.GetProperty("Team")?.PropertyType;
                MethodInfo get = teamType?.GetMethod("Get", BindingFlags.Public | BindingFlags.Static, null,
                    new[] { typeof(string) }, null);
                MethodInfo set = teamType == null ? null : type.GetMethod("SetTeam", new[] { teamType });
                if (get == null || set == null)
                {
                    Debug.LogWarning("[ProjectPluto] This BDArmory version has no team methods the mod knows: set " +
                        "the missile's team with its weapon manager's Team button.");
                    return false;
                }
                set.Invoke(manager, new[] { get.Invoke(null, new object[] { name }) });
                Debug.Log("[ProjectPluto] The missile is on BDArmory team " + name + ".");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ProjectPluto] Could not set the missile's BDArmory team: " + e.Message);
                return false;
            }
        }

        // The team's name, or null if it cannot be read.
        internal static string TeamOf(PartModule manager)
        {
            try
            {
                object team = manager.GetType().GetProperty("Team")?.GetValue(manager, null);
                return team?.GetType().GetField("Name")?.GetValue(team) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
