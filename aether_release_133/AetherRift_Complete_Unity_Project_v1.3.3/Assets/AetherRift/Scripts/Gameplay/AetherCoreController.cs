using UnityEngine;

namespace AetherRift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AetherUnitVitals))]
    public sealed class AetherCoreController : MonoBehaviour
    {
        private AetherUnitVitals vitals;
        private void Awake()
        {
            vitals = GetComponent<AetherUnitVitals>();
            vitals.Died += HandleDestroyed;
        }
        private void HandleDestroyed(AetherUnitVitals core, AetherUnitVitals source)
        {
            if (AetherMatchManager.Instance == null) return;
            AetherTeam winner = core.Team == AetherTeam.Azure ? AetherTeam.Crimson : AetherTeam.Azure;
            AetherMatchManager.Instance.DeclareWinner(winner);
        }
        private void OnDestroy()
        {
            if (vitals != null) vitals.Died -= HandleDestroyed;
        }
    }
}
