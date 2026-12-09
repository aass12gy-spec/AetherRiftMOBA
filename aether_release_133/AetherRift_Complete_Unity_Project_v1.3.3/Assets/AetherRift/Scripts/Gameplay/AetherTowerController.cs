using UnityEngine;

namespace AetherRift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AetherUnitVitals))]
    public sealed class AetherTowerController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float range = 10f;
        [SerializeField, Min(0.1f)] private float shotInterval = 1.25f;
        [SerializeField, Min(0f)] private float shotPower = 125f;
        private AetherUnitVitals self;
        private float nextShotTime;
        private readonly Collider[] targetBuffer = new Collider[48];

        private void Awake() { self = GetComponent<AetherUnitVitals>(); }

        private void Update()
        {
            if (self == null || !self.IsAlive || Time.time < nextShotTime) return;
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, range, targetBuffer, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            AetherUnitVitals target = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                AetherUnitVitals candidate = targetBuffer[i] != null ? targetBuffer[i].GetComponentInParent<AetherUnitVitals>() : null;
                if (candidate == null || !candidate.IsAlive || candidate.Team == self.Team || candidate.Team == AetherTeam.Neutral)
                    continue;
                // Towers prefer lane units, allowing heroes to advance behind their wave.
                float bias = candidate.UnitKind == AetherUnitKind.Minion ? 0f :
                    candidate.UnitKind == AetherUnitKind.Hero ? 1.6f : 4f;
                float score = Vector3.Distance(transform.position, candidate.transform.position) + bias;
                if (score < nearest) { nearest = score; target = candidate; }
            }
            if (target == null) return;
            nextShotTime = Time.time + shotInterval;
            target.TakeDamage(self, shotPower);
        }
    }
}
