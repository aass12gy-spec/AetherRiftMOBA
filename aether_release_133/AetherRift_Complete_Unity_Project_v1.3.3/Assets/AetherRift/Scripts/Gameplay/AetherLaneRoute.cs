using UnityEngine;

namespace AetherRift
{
    public static class AetherLaneRoute
    {
        private static readonly float[] LaneZ = { -27f, 0f, 27f };
        private static readonly float[] WaypointX = { -46f, -34f, -18f, 0f, 18f, 34f, 46f };

        public static int LaneCount => LaneZ.Length;
        public static Vector3 GetSpawn(AetherTeam team, int lane, int slot = 0)
        {
            float z = LaneZ[Mathf.Clamp(lane, 0, LaneZ.Length - 1)] + (slot - 1) * 1.6f;
            return new Vector3(team == AetherTeam.Azure ? -43f : 43f, 1.3f, z);
        }

        public static Vector3 GetWaypoint(AetherTeam team, int lane, int progressIndex)
        {
            int index = Mathf.Clamp(progressIndex, 0, WaypointX.Length - 1);
            float x = team == AetherTeam.Azure ? WaypointX[index] : -WaypointX[index];
            float laneZ = LaneZ[Mathf.Clamp(lane, 0, LaneZ.Length - 1)];
            float bend = lane == 1 ? 0f : (index < 3 ? 0.7f : -0.7f);
            return new Vector3(x, 1.3f, laneZ + bend);
        }

        public static Vector3 GetCorePosition(AetherTeam team)
        {
            return new Vector3(team == AetherTeam.Azure ? -50f : 50f, 1.8f, 0f);
        }

        public static bool HasReachedEnd(AetherTeam team, Vector3 position)
        {
            return team == AetherTeam.Azure ? position.x >= 44f : position.x <= -44f;
        }
    }
}
