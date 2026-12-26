using System;
using System.Collections.Generic;

namespace OutwardLootManager.Removal
{
    // Optional general mode: each candidate has an independent percent chance to be removed.
    public sealed class PerItemChanceRemovalSelector : IRemovalSelector
    {
        public IReadOnlyList<T> Select<T>(IReadOnlyList<RemovalCandidate<T>> candidates, RemovalPolicy policy)
        {
            if (candidates == null || candidates.Count == 0 || policy == null)
                return Array.Empty<T>();

            Random rng = RemovalSelection.CreateRandom(policy);
            float threshold = policy.ClampedPercent;
            List<T> result = new List<T>();

            for (int i = 0; i < candidates.Count; i++)
            {
                RemovalCandidate<T> candidate = candidates[i];
                if (candidate == null)
                    continue;

                double roll = rng.NextDouble() * 100.0;
                if (roll < threshold)
                    result.Add(candidate.Value);
            }

            return result;
        }
    }
}
