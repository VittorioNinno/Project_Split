using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Picks the zone that applies at a point.
    public static class ZoneSelector
    {
        // Returns the settings of the best zone that contains the point, or the fallback when there is none.
        // The highest priority wins, and with equal priority the smaller zone.
        public static ZoneSettings Select(IReadOnlyList<CameraZone> zones, Vector2 point, ZoneSettings fallback)
        {
            CameraZone best = null;

            for (int i = 0; i < zones.Count; i++)
            {
                CameraZone zone = zones[i];
                if (zone != null && zone.isActiveAndEnabled && zone.Contains(point) && IsBetter(zone, best))
                {
                    best = zone;
                }
            }

            return best != null ? best.Settings : fallback;
        }

        private static bool IsBetter(CameraZone candidate, CameraZone current)
        {
            if (current == null || candidate.Priority != current.Priority)
            {
                return current == null || candidate.Priority > current.Priority;
            }

            return candidate.Area.size.x * candidate.Area.size.y < current.Area.size.x * current.Area.size.y;
        }
    }
}
