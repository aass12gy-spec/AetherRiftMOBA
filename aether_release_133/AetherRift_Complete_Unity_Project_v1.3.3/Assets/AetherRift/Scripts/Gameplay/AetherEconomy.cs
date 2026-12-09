using System;
using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    public enum AetherItemStat { Attack, Health, Resilience, MoveSpeed, Energy, Cooldown }

    [Serializable]
    public sealed class AetherItemDefinition
    {
        public string id;
        public string displayName;
        [Min(0)] public int cost;
        public AetherItemStat stat;
        [Min(0f)] public float bonus;
        [TextArea] public string description;
    }

    /// <summary>Local match wallet and six-slot equipment inventory.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherEconomy : MonoBehaviour
    {
        public const int InventoryCapacity = 6;
        [SerializeField, Min(0)] private int gold = 500;
        private readonly List<AetherItemDefinition> inventory = new List<AetherItemDefinition>();
        public event Action<int> GoldChanged;
        public event Action InventoryChanged;
        public int Gold => gold;
        public IReadOnlyList<AetherItemDefinition> Inventory => inventory;

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            gold = (int)Math.Min(99999L, (long)gold + amount);
            GoldChanged?.Invoke(gold);
        }

        public bool CanPurchase(AetherItemDefinition item)
        {
            return item != null && !string.IsNullOrWhiteSpace(item.id) && item.cost >= 0 &&
                   inventory.Count < InventoryCapacity && gold >= item.cost &&
                   !inventory.Exists(x => x != null && x.id == item.id);
        }

        public bool TryPurchase(AetherItemDefinition item)
        {
            if (!CanPurchase(item)) return false;
            gold -= item.cost;
            inventory.Add(item);
            ApplyItem(item, 1f);
            GoldChanged?.Invoke(gold);
            InventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Sell an owned item and refund 60 percent of its original price.</summary>
        public bool TrySell(string itemId, float refundRatio = 0.6f)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return false;
            int index = inventory.FindIndex(x => x != null && x.id == itemId);
            if (index < 0) return false;

            AetherItemDefinition item = inventory[index];
            inventory.RemoveAt(index);
            ApplyItem(item, -1f);
            int refund = Mathf.Max(0, Mathf.RoundToInt(item.cost * Mathf.Clamp01(refundRatio)));
            AddGold(refund);
            InventoryChanged?.Invoke();
            return true;
        }

        private void ApplyItem(AetherItemDefinition item, float sign)
        {
            AetherUnitVitals vitals = GetComponent<AetherUnitVitals>();
            AetherPlayerController player = GetComponent<AetherPlayerController>();
            if (vitals != null) vitals.ApplyPermanentBonus(item.stat, item.bonus * sign);
            if (player != null && item.stat == AetherItemStat.MoveSpeed) player.AddMoveSpeed(item.bonus * sign);
        }
    }

    /// <summary>Small original item catalog; UI can present these entries in a shop panel.</summary>
    public static class AetherItemCatalog
    {
        private static readonly AetherItemDefinition[] Items =
        {
            new AetherItemDefinition { id="ember_blade", displayName="Ember Blade", cost=900, stat=AetherItemStat.Attack, bonus=35, description="Increases attack power" },
            new AetherItemDefinition { id="titan_mail", displayName="Titan Mail", cost=850, stat=AetherItemStat.Health, bonus=420, description="Increases maximum health" },
            new AetherItemDefinition { id="rune_guard", displayName="Rune Guard", cost=800, stat=AetherItemStat.Resilience, bonus=28, description="Increases resilience" },
            new AetherItemDefinition { id="wind_boots", displayName="Wind Boots", cost=700, stat=AetherItemStat.MoveSpeed, bonus=0.8f, description="Increases movement speed" },
            new AetherItemDefinition { id="aether_orb", displayName="Aether Orb", cost=950, stat=AetherItemStat.Energy, bonus=180, description="Increases maximum energy" },
            new AetherItemDefinition { id="chrono_core", displayName="Chrono Core", cost=1100, stat=AetherItemStat.Cooldown, bonus=8, description="Reduces ability cooldowns" }
        };
        public static IReadOnlyList<AetherItemDefinition> All => Items;
        public static AetherItemDefinition Find(string id) => Array.Find(Items, x => x.id == id);
    }
}
