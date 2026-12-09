using System;
using UnityEngine;

namespace AetherRift
{
    public enum AetherTalentPath { Vanguard, Arcanist, Warden }

    [Serializable]
    public sealed class AetherTalentChoice
    {
        public string id;
        public string title;
        public AetherTalentPath path;
        public AetherItemStat bonusStat;
        public float bonus;
        [TextArea] public string description;
    }

    /// <summary>One permanent talent choice per match; designed for a later selection UI.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherTalentSystem : MonoBehaviour
    {
        private AetherTalentChoice selected;
        public AetherTalentChoice Selected => selected;
        public event Action<AetherTalentChoice> TalentSelected;

        public bool TrySelect(AetherTalentChoice choice)
        {
            if (choice == null || selected != null) return false;
            selected = choice;
            AetherUnitVitals vitals = GetComponent<AetherUnitVitals>();
            AetherPlayerController player = GetComponent<AetherPlayerController>();
            if (vitals != null) vitals.ApplyPermanentBonus(choice.bonusStat, choice.bonus);
            if (player != null && choice.bonusStat == AetherItemStat.MoveSpeed) player.AddMoveSpeed(choice.bonus);
            TalentSelected?.Invoke(selected);
            return true;
        }

        public static AetherTalentChoice[] GetChoices()
        {
            return new[]
            {
                new AetherTalentChoice { id="vanguard", title="Vanguard Oath", path=AetherTalentPath.Vanguard, bonusStat=AetherItemStat.Health, bonus=260, description="Increase maximum health" },
                new AetherTalentChoice { id="arcanist", title="Arcane Focus", path=AetherTalentPath.Arcanist, bonusStat=AetherItemStat.Attack, bonus=22, description="Increase attack power" },
                new AetherTalentChoice { id="warden", title="Warden Step", path=AetherTalentPath.Warden, bonusStat=AetherItemStat.MoveSpeed, bonus=0.55f, description="Increase movement speed" }
            };
        }
    }
}
