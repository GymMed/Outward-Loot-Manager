using System;
using System.Collections.Generic;

namespace OutwardLootManager.Removal
{
    // Req 3: remove X% of possible loot items (count), randomly picked.
    public sealed class ItemCountPercentRemovalSelector : IRemovalSelector
    {
        public IReadOnlyList<T> Select<T>(IReadOnlyList<RemovalCandidate<T>> candidates, RemovalPolicy policy)
        {
            if (candidates == null || candidates.Count == 0 || policy == null)
                return Array.Empty<T>();

            List<RemovalCandidate<T>> shuffled = RemovalSelection.Shuffled(candidates, RemovalSelection.CreateRandom(policy));
            if (shuffled.Count == 0)
                return Array.Empty<T>();

            int removeCount = (int)Math.Round(shuffled.Count * (policy.ClampedPercent / 100f), MidpointRounding.AwayFromZero);
            if (removeCount < 0) removeCount = 0;
            if (removeCount > shuffled.Count) removeCount = shuffled.Count;

            List<T> result = new List<T>(removeCount);
            for (int i = 0; i < removeCount; i++)
                result.Add(shuffled[i].Value);
            return result;
        }
    }
}
