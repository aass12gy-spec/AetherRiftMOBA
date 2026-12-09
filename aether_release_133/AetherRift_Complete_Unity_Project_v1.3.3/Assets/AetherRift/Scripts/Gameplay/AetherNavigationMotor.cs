using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Lightweight local steering for mobile matches. It avoids static world obstacles without
    /// requiring the optional AI Navigation package or a baked NavMesh. Put blocking scenery on
    /// the configured obstacle layers; dynamic heroes/minions should not be on those layers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherNavigationMotor : MonoBehaviour
    {
        [SerializeField] private LayerMask obstacleLayers = 1;
        [SerializeField, Min(0.1f)] private float probeDistance = 2.2f;
        [SerializeField, Min(0.05f)] private float probeRadius = 0.42f;
        [SerializeField, Range(15f, 80f)] private float probeAngle = 42f;
        [SerializeField, Min(0.1f)] private float stuckSeconds = 1.1f;
        [SerializeField, Min(0.1f)] private float recoverySeconds = 0.8f;

        private Vector3 lastPosition;
        private float lastProgressTime;
        private float recoveryUntil;
        private int recoverySign = 1;
        private Vector3 lastGoal;

        private void Awake()
        {
            lastPosition = transform.position;
            lastProgressTime = Time.time;
        }

        public Vector3 GetSteeredDirection(Vector3 desiredDirection)
        {
            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < 0.0001f) return Vector3.zero;
            desiredDirection.Normalize();

            if (Vector3.Distance(lastGoal, transform.position + desiredDirection * 3f) > 2f)
            {
                lastGoal = transform.position + desiredDirection * 3f;
                lastProgressTime = Time.time;
                lastPosition = transform.position;
            }

            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f;
            if (moved.sqrMagnitude > 0.04f)
            {
                lastPosition = transform.position;
                lastProgressTime = Time.time;
            }
            else if (Time.time - lastProgressTime > stuckSeconds)
            {
                recoveryUntil = Time.time + recoverySeconds;
                recoverySign *= -1;
                lastProgressTime = Time.time;
            }

            Vector3 origin = transform.position + Vector3.up * 0.85f;
            if (!Blocked(origin, desiredDirection, probeDistance)) return desiredDirection;

            Vector3 best = Vector3.zero;
            float bestScore = float.NegativeInfinity;
            float[] angles = { 25f, -25f, 48f, -48f, 72f, -72f, 105f, -105f, 145f, -145f };
            for (int i = 0; i < angles.Length; i++)
            {
                float angle = angles[i];
                if (Time.time < recoveryUntil) angle *= recoverySign;
                Vector3 candidate = Quaternion.AngleAxis(angle, Vector3.up) * desiredDirection;
                bool blocked = Physics.SphereCast(origin, probeRadius, candidate, out RaycastHit hit,
                    probeDistance, obstacleLayers, QueryTriggerInteraction.Ignore);
                float clearance = blocked ? hit.distance / probeDistance : 1f;
                float alignment = Vector3.Dot(candidate, desiredDirection);
                float score = alignment * 0.72f + clearance * 0.58f;
                if (score > bestScore) { bestScore = score; best = candidate; }
            }
            return best.sqrMagnitude > 0.001f ? best.normalized : desiredDirection;
        }

        private bool Blocked(Vector3 origin, Vector3 direction, float distance)
        {
            return Physics.SphereCast(origin, probeRadius, direction, out _, distance,
                obstacleLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
