using System;

namespace OutwardLootManager.Removal
{
    public enum RemovalBudgetBasis
    {
        ItemCount = 0,
        DropChanceWeight = 1
    }

    public sealed class RemovalPolicy
    {
        public RemovalMode Mode { get; set; } = RemovalMode.None;
        // 0-100. Meaning depends on Mode.
        public float Percent { get; set; } = 0f;
        // Optional deterministic seed for tests/debug. Null => runtime randomness.
        public int? RandomSeed { get; set; } = null;
        // Budget basis for ChanceBudgetPercent. Default preserves previous behavior (count-based).
        public RemovalBudgetBasis BudgetBasis { get; set; } = RemovalBudgetBasis.ItemCount;
        // Backward-compat shim.
        public bool UseChanceWeightWhenAvailable
        {
            get => BudgetBasis == RemovalBudgetBasis.DropChanceWeight;
            set => BudgetBasis = value ? RemovalBudgetBasis.DropChanceWeight : RemovalBudgetBasis.ItemCount;
        }

        public bool IsEnabled => Mode != RemovalMode.None && Percent > 0f;

        public float ClampedPercent => Math.Max(0f, Math.Min(100f, Percent));
    }
}
