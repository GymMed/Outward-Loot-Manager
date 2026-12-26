using System;
using System.Collections.Generic;

namespace OutwardLootManager.Removal
{
    // Req 2: randomly pick items until the target percent budget/cap is reached or close to it.
    public sealed class ChanceBudgetRemovalSelector : IRemovalSelector
    {
        public IReadOnlyList<T> Select<T>(IReadOnlyList<RemovalCandidate<T>> candidates, RemovalPolicy policy)
        {
            if (candidates == null || candidates.Count == 0 || policy == null)
                return Array.Empty<T>();

            List<RemovalCandidate<T>> shuffled = RemovalSelection.Shuffled(candidates, RemovalSelection.CreateRandom(policy));
            if (shuffled.Count == 0)
                return Array.Empty<T>();

            float total = 0f;
            for (int i = 0; i < shuffled.Count; i++)
                total += RemovalSelection.GetWeight(shuffled[i], policy);

            if (total <= 0f)
                return Array.Empty<T>();

            float target = total * (policy.ClampedPercent / 100f);
            if (target <= 0f)
                return Array.Empty<T>();

            List<RemovalCandidate<T>> selected = new List<RemovalCandidate<T>>();
            float cumulative = 0f;

            for (int i = 0; i < shuffled.Count; i++)
            {
                float next = cumulative + RemovalSelection.GetWeight(shuffled[i], policy);
                float beforeDistance = Math.Abs(target - cumulative);
                float afterDistance = Math.Abs(target - next);

                // Always include at least one item when target > 0.
                // Once we cross/meet target, keep the closer of before/after.
                if (cumulative > 0f && cumulative >= target)
                    break;

                selected.Add(shuffled[i]);
                cumulative = next;

                if (cumulative >= target)
                {
                    // If adding this item overshot and the previous state was closer, roll back last item.
                    if (selected.Count > 1 && beforeDistance < afterDistance)
                    {
                        selected.RemoveAt(selected.Count - 1);
                        cumulative -= RemovalSelection.GetWeight(shuffled[i], policy);
                    }
                    break;
                }
            }

            List<T> result = new List<T>(selected.Count);
            for (int i = 0; i < selected.Count; i++)
                result.Add(selected[i].Value);
            return result;
        }
    }
}
