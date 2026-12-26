using System;
using System.Collections.Generic;

namespace OutwardLootManager.Removal
{
    public static class RemovalSelection
    {
        public static IReadOnlyList<T> Select<T>(IReadOnlyList<RemovalCandidate<T>> candidates, RemovalPolicy policy)
        {
            if (candidates == null || candidates.Count == 0 || policy == null || !policy.IsEnabled)
                return Array.Empty<T>();

            IRemovalSelector selector = policy.Mode switch
            {
                RemovalMode.ItemCountPercent => new ItemCountPercentRemovalSelector(),
                RemovalMode.ChanceBudgetPercent => new ChanceBudgetRemovalSelector(),
                RemovalMode.PerItemChance => new PerItemChanceRemovalSelector(),
                _ => null
            };

            return selector == null ? Array.Empty<T>() : selector.Select(candidates, policy);
        }

        internal static Random CreateRandom(RemovalPolicy policy)
        {
            return policy.RandomSeed.HasValue ? new Random(policy.RandomSeed.Value) : new Random();
        }

        internal static List<RemovalCandidate<T>> Shuffled<T>(IReadOnlyList<RemovalCandidate<T>> candidates, Random rng)
        {
            List<RemovalCandidate<T>> list = new List<RemovalCandidate<T>>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != null)
                    list.Add(candidates[i]);
            }

            // Fisher-Yates
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            return list;
        }

        internal static float GetWeight<T>(RemovalCandidate<T> candidate, RemovalPolicy policy)
        {
            if (candidate == null)
                return 0f;

            // Count basis (default): every candidate counts as 1.
            if (policy == null || policy.BudgetBasis == RemovalBudgetBasis.ItemCount)
                return 1f;

            // DropChanceWeight basis: use candidate weight when available.
            if (policy.BudgetBasis == RemovalBudgetBasis.DropChanceWeight)
                return candidate.Weight > 0f ? candidate.Weight : 1f;

            return 1f;
        }
    }
}
