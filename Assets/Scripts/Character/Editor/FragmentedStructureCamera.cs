using ProjectSplit.CameraRig;
using Unity.Cinemachine;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Finds how near the camera can be to the play plane around a structure, from the camera zones of the scene.
    public static class FragmentedStructureCamera
    {
        // The screen shape the pieces must be seen in.
        public const float ReferenceAspect = 16f / 9f;

        private const float DefaultFieldOfView = 40f;

        // The smallest camera distance among the zones that touch the area, and the base distance of the camera when some of the
        // area is outside every zone. The area is in world X/Y. It is infinity when the scene has no camera.
        public static float NearestDistance(Rect area)
        {
            var body = Object.FindAnyObjectByType<SideCameraBody>();
            if (body == null)
            {
                return float.PositiveInfinity;
            }

            float nearest = float.PositiveInfinity;
            bool covered = false;

            foreach (CameraZone zone in body.Zones)
            {
                if (zone == null || !zone.Area.Overlaps(area))
                {
                    continue;
                }

                nearest = Mathf.Min(nearest, zone.Settings.Distance);
                covered |= Contains(zone.Area, area);
            }

            if (!covered && body.Profile != null)
            {
                nearest = Mathf.Min(nearest, body.Profile.baseDistance);
            }

            return nearest;
        }

        // The view of the camera of the zone that holds the point, in 16:9 and with the field of view of the camera of the scene.
        // A point outside every zone is seen with the base distance of the camera. The frame is not valid without a camera.
        public static CameraFrame FindFrame(Vector2 worldCenter, Vector2 localCenter)
        {
            var body = Object.FindAnyObjectByType<SideCameraBody>();
            var virtualCamera = Object.FindAnyObjectByType<CinemachineCamera>();
            if (body == null || body.Profile == null)
            {
                return default;
            }

            CameraZone chosen = null;
            foreach (CameraZone zone in body.Zones)
            {
                if (zone != null && zone.Contains(worldCenter) && (chosen == null || zone.Priority > chosen.Priority))
                {
                    chosen = zone;
                }
            }

            float distance = chosen != null ? chosen.Settings.Distance : body.Profile.baseDistance;
            float fieldOfView = virtualCamera != null ? virtualCamera.Lens.FieldOfView : DefaultFieldOfView;
            return CameraFrame.Create(localCenter, distance, fieldOfView, ReferenceAspect);
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin && inner.xMax <= outer.xMax && inner.yMin >= outer.yMin && inner.yMax <= outer.yMax;
        }
    }
}
