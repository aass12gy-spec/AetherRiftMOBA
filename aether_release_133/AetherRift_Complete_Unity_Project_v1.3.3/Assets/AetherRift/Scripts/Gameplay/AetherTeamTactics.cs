using UnityEngine;

namespace AetherRift
{
    public enum AetherBotDirective
    {
        LaneAdvance,
        ContestNeutralBoss,
        DefendTower,
        ReinforceTeamFight
    }

    /// <summary>
    /// Lightweight offline team coordinator. It refreshes a shared world snapshot at a low rate
    /// and gives at most one bot per team each temporary objective, avoiding ten independent scans.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherTeamTactics : MonoBehaviour
    {
        public static AetherTeamTactics Instance { get; private set; }

        [SerializeField, Min(0.2f)] private float refreshInterval = 0.8f;
        [SerializeField, Min(4f)] private float bossAwarenessRadius = 14f;
        [SerializeField, Min(4f)] private float towerThreatRadius = 13f;
        [SerializeField, Min(4f)] private float teamFightRadius = 15f;

        private AetherUnitVitals[] units = new AetherUnitVitals[0];
        private AetherBotBrain[] bots = new AetherBotBrain[0];
        private float nextRefreshTime;
        private AetherUnitVitals neutralBoss;
        private AetherUnitVitals azurePlayer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            RefreshSnapshot();
        }

        private void Update()
        {
            if (Time.time >= nextRefreshTime) RefreshSnapshot();
        }

        public void RefreshNow()
        {
            RefreshSnapshot();
        }

        private void RefreshSnapshot()
        {
            units = FindObjectsByType<AetherUnitVitals>();
            bots = FindObjectsByType<AetherBotBrain>();
            neutralBoss = null;
            azurePlayer = null;

            for (int i = 0; i < units.Length; i++)
            {
                AetherUnitVitals unit = units[i];
                if (unit == null || !unit.IsAlive) continue;
                if (unit.UnitKind == AetherUnitKind.Neutral) neutralBoss = unit;
                if (unit.Team == AetherTeam.Azure && unit.UnitKind == AetherUnitKind.Hero &&
                    unit.GetComponent<AetherPlayerController>() != null)
                    azurePlayer = unit;
            }
            nextRefreshTime = Time.time + refreshInterval;
        }

        public bool TryGetDirective(AetherBotBrain bot, out Vector3 destination, out AetherBotDirective directive)
        {
            destination = Vector3.zero;
            directive = AetherBotDirective.LaneAdvance;
            if (bot == null) return false;
            if (Time.time >= nextRefreshTime) RefreshSnapshot();

            AetherUnitVitals self = bot.GetComponent<AetherUnitVitals>();
            if (self == null || !self.IsAlive || self.UnitKind != AetherUnitKind.Hero) return false;

            if (ShouldContestBoss() && IsNearestBotForTeam(bot, neutralBoss.transform.position))
            {
                destination = neutralBoss.transform.position;
                directive = AetherBotDirective.ContestNeutralBoss;
                return true;
            }

            AetherUnitVitals threatenedTower = FindThreatenedTower(self.Team);
            if (threatenedTower != null && IsNearestBotForTeam(bot, threatenedTower.transform.position))
            {
                destination = threatenedTower.transform.position + DirectionTowardTeamBase(self.Team) * 4f;
                directive = AetherBotDirective.DefendTower;
                return true;
            }

            if (self.Team == AetherTeam.Azure && ShouldReinforcePlayerFight() &&
                IsNearestBotForTeam(bot, azurePlayer.transform.position))
            {
                destination = azurePlayer.transform.position;
                directive = AetherBotDirective.ReinforceTeamFight;
                return true;
            }

            return false;
        }

        private bool ShouldContestBoss()
        {
            if (neutralBoss == null || !neutralBoss.IsAlive) return false;
            if (neutralBoss.Health01 < 0.995f) return true;

            Vector3 bossPosition = neutralBoss.transform.position;
            float radiusSqr = bossAwarenessRadius * bossAwarenessRadius;
            for (int i = 0; i < units.Length; i++)
            {
                AetherUnitVitals unit = units[i];
                if (unit == null || !unit.IsAlive || unit.UnitKind != AetherUnitKind.Hero) continue;
                if ((unit.transform.position - bossPosition).sqrMagnitude <= radiusSqr) return true;
            }
            return false;
        }

        private AetherUnitVitals FindThreatenedTower(AetherTeam team)
        {
            AetherUnitVitals bestTower = null;
            float bestThreat = 0f;
            float radiusSqr = towerThreatRadius * towerThreatRadius;

            for (int i = 0; i < units.Length; i++)
            {
                AetherUnitVitals tower = units[i];
                if (tower == null || !tower.IsAlive || tower.Team != team || tower.UnitKind != AetherUnitKind.Tower)
                    continue;

                int enemyHeroes = 0;
                for (int j = 0; j < units.Length; j++)
                {
                    AetherUnitVitals enemy = units[j];
                    if (enemy == null || !enemy.IsAlive || enemy.Team == team || enemy.Team == AetherTeam.Neutral ||
                        enemy.UnitKind != AetherUnitKind.Hero) continue;
                    if ((enemy.transform.position - tower.transform.position).sqrMagnitude <= radiusSqr)
                        enemyHeroes++;
                }

                if (enemyHeroes == 0) continue;
                float threat = enemyHeroes * 2f + (1f - tower.Health01);
                if (threat > bestThreat)
                {
                    bestThreat = threat;
                    bestTower = tower;
                }
            }
            return bestTower;
        }

        private bool ShouldReinforcePlayerFight()
        {
            if (azurePlayer == null || !azurePlayer.IsAlive) return false;
            int nearbyEnemies = 0;
            float radiusSqr = teamFightRadius * teamFightRadius;
            for (int i = 0; i < units.Length; i++)
            {
                AetherUnitVitals unit = units[i];
                if (unit == null || !unit.IsAlive || unit.Team == AetherTeam.Azure ||
                    unit.Team == AetherTeam.Neutral || unit.UnitKind != AetherUnitKind.Hero) continue;
                if ((unit.transform.position - azurePlayer.transform.position).sqrMagnitude <= radiusSqr)
                    nearbyEnemies++;
            }
            return nearbyEnemies >= 2 || (nearbyEnemies >= 1 && azurePlayer.Health01 < 0.68f);
        }

        private bool IsNearestBotForTeam(AetherBotBrain candidate, Vector3 point)
        {
            AetherUnitVitals candidateVitals = candidate.GetComponent<AetherUnitVitals>();
            if (candidateVitals == null) return false;
            float candidateDistance = FlatDistance(candidate.transform.position, point);

            for (int i = 0; i < bots.Length; i++)
            {
                AetherBotBrain other = bots[i];
                if (other == null || other == candidate) continue;
                AetherUnitVitals otherVitals = other.GetComponent<AetherUnitVitals>();
                if (otherVitals == null || !otherVitals.IsAlive || otherVitals.Team != candidateVitals.Team ||
                    otherVitals.UnitKind != AetherUnitKind.Hero) continue;
                float otherDistance = FlatDistance(other.transform.position, point);
                if (otherDistance + 0.15f < candidateDistance) return false;
            }
            return true;
        }

        private static Vector3 DirectionTowardTeamBase(AetherTeam team)
        {
            return team == AetherTeam.Azure ? Vector3.left : Vector3.right;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
