using System;
using UnityEngine;

namespace AetherRift
{
    public sealed class AetherMatchManager : MonoBehaviour
    {
        public static AetherMatchManager Instance { get; private set; }
        public event Action<AetherTeam> MatchEnded;
        public event Action<AetherTeam, int> ScoreChanged;
        public AetherDifficulty Difficulty { get; private set; } = AetherDifficulty.Normal;
        public bool IsMatchOver { get; private set; }
        public bool IsPaused { get; private set; }
        public AetherTeam WinningTeam { get; private set; } = AetherTeam.Neutral;
        private int azureKills;
        private int crimsonKills;
        private float matchStartedAt;
        private float pauseStartedAt;
        private float endedAt;
        private float accumulatedPause;

        public int AzureKills => azureKills;
        public int CrimsonKills => crimsonKills;
        public float ElapsedSeconds
        {
            get
            {
                float end = IsMatchOver ? endedAt : IsPaused ? pauseStartedAt : Time.unscaledTime;
                return Mathf.Max(0f, end - matchStartedAt - accumulatedPause);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            matchStartedAt = Time.unscaledTime;
            Time.timeScale = 1f;
        }

        public void SetDifficulty(AetherDifficulty difficulty) { Difficulty = difficulty; }

        public void RecordHeroElimination(AetherTeam scoringTeam)
        {
            if (IsMatchOver || scoringTeam == AetherTeam.Neutral) return;
            if (scoringTeam == AetherTeam.Azure) azureKills++;
            else if (scoringTeam == AetherTeam.Crimson) crimsonKills++;
            ScoreChanged?.Invoke(scoringTeam, scoringTeam == AetherTeam.Azure ? azureKills : crimsonKills);
        }

        public void SetPaused(bool paused)
        {
            if (IsMatchOver || IsPaused == paused) return;
            if (paused)
            {
                IsPaused = true;
                pauseStartedAt = Time.unscaledTime;
                Time.timeScale = 0f;
            }
            else
            {
                accumulatedPause += Mathf.Max(0f, Time.unscaledTime - pauseStartedAt);
                IsPaused = false;
                Time.timeScale = 1f;
            }
        }

        public void DeclareWinner(AetherTeam team)
        {
            if (IsMatchOver || team == AetherTeam.Neutral) return;
            IsMatchOver = true;
            WinningTeam = team;
            endedAt = Time.unscaledTime;
            if (IsPaused) accumulatedPause += Mathf.Max(0f, endedAt - pauseStartedAt);
            IsPaused = false;
            MatchEnded?.Invoke(team);
            Debug.Log("Aether Rift match ended. Winner: " + team);
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }
    }
}
