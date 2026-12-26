using System;

namespace OutwardLootManager.Reduction
{
    public sealed class DropReductionPolicy
    {
        public float Percent { get; set; } = 0f;
        public int? RandomSeed { get; set; } = null;
        public bool ReduceRollCount { get; set; } = true;
        public bool ReduceItemCounts { get; set; } = true;
        public bool ReduceWeights { get; set; } = true;

        public bool IsEnabled => Percent > 0f;
        public float ClampedPercent => Math.Max(0f, Math.Min(100f, Percent));
    }
}
