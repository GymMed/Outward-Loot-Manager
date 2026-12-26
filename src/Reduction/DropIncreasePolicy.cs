using System;

namespace OutwardLootManager.Reduction
{
    public enum DropIncreaseMode
    {
        RandomBudget = 0,
        UniformScale = 1
    }

    public sealed class DropIncreasePolicy
    {
        public float Percent { get; set; } = 0f;
        public DropIncreaseMode Mode { get; set; } = DropIncreaseMode.RandomBudget;
        public int? RandomSeed { get; set; } = null;
        public bool AffectWeights { get; set; } = true;
        public bool AffectItemCounts { get; set; } = false;
        public bool AffectRollCount { get; set; } = false;

        public bool IsEnabled => Percent > 0f;
        public float ClampedPercent => Math.Max(0f, Percent);
    }
}
