// For a volumetric cloud seen beside its blast. Reading the code does not show why, so the add-on says in
// the log what it can measure: how far from the blast the painter was aimed, how far from it the paint
// really lies in the cloud mod's map, and how fast the view and the game's own frame are moving.
using System;
using ProjectEeloo;
using UnityEngine;

namespace ProjectEelooClouds
{
    internal static class EelooPlacementCheck
    {
        // Side of the square of the map read back, in map cells (about 460 m each on Kerbin).
        private const int Window = 24;

        internal static string Describe(CloudPainterBridge bridge, object layer, object painter, EelooBlastInfo blast,
            Vector3d aimedAt, float viewSpeed)
        {
            try
            {
                string motion = $"view moving {viewSpeed:0} m/s over the ground, "
                    + $"game frame moving {Krakensbane.GetFrameVelocity().magnitude:0} m/s";
                Matrix4x4 matrix;
                if (!bridge.TryGetMapMatrix(layer, out matrix))
                    return "the cloud mod gives no map matrix; " + motion;

                CelestialBody body = blast.Body;
                // Where the blast is on the map, from its latitude and longitude only, so that nothing the
                // game's moving origin does can shift it.
                Vector3 wanted = matrix.MultiplyVector(
                    (Vector3)body.GetSurfaceNVector(blast.Latitude, blast.Longitude)).normalized;
                // Where the painter was aimed, worked out the way its shader does.
                Vector3 used = matrix.MultiplyPoint((Vector3)aimedAt).normalized;
                double aimM = (used - wanted).magnitude * body.Radius;

                RenderTexture map = bridge.ShownCoverage(painter);
                string painted = map == null ? "the map cannot be read" : Centre(map, wanted, body.Radius);
                return $"aimed {aimM:0} m from the blast; {painted}; {motion}";
            }
            catch (Exception exception)
            {
                return "failed: " + exception.Message;
            }
        }

        // The weighted middle of the paint around the blast, compared with where the blast is. The map's
        // columns run with longitude and its rows from pole to pole, as the cloud mod reads it.
        private static string Centre(RenderTexture map, Vector3 wanted, double radius)
        {
            if (map.width < Window || map.height < Window)
                return "the map is too small to read";
            double u = 0.5 + Math.Atan2(wanted.x, wanted.z) / (2 * Math.PI);
            double v = Math.Acos(Mathf.Clamp(wanted.y, -1f, 1f)) / Math.PI;
            // A map can read back either way up: take the one with paint in it.
            for (int way = 0; way < 2; way++)
            {
                double px = u * map.width;
                double py = (way == 0 ? v : 1 - v) * map.height;
                int left = Mathf.Clamp((int)px - Window / 2, 0, map.width - Window);
                int top = Mathf.Clamp((int)py - Window / 2, 0, map.height - Window);
                Color32[] cells = Read(map, left, top);
                double sum = 0, sumX = 0, sumY = 0;
                for (int y = 0; y < Window; y++)
                {
                    for (int x = 0; x < Window; x++)
                    {
                        double weight = cells[y * Window + x].r;
                        sum += weight;
                        sumX += weight * (left + x + 0.5);
                        sumY += weight * (top + y + 0.5);
                    }
                }
                if (sum <= 0)
                    continue;
                double across = sumX / sum - px, down = sumY / sum - py;
                double acrossM = across * 2 * Math.PI * radius * Math.Sin(v * Math.PI) / map.width;
                double downM = down * Math.PI * radius / map.height;
                return $"paint centred {Math.Sqrt(acrossM * acrossM + downM * downM):0} m from it "
                    + $"({across:0.0}, {down:0.0} cells{(way == 1 ? ", read upside down" : "")}, "
                    + $"map {map.width}x{map.height})";
            }
            return "no paint found around the blast";
        }

        private static Color32[] Read(RenderTexture map, int left, int top)
        {
            RenderTexture previous = RenderTexture.active;
            var copy = new Texture2D(Window, Window, TextureFormat.ARGB32, false);
            try
            {
                RenderTexture.active = map;
                copy.ReadPixels(new Rect(left, top, Window, Window), 0, 0);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(copy);
            }
        }
    }
}
