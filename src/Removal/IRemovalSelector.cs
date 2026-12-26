using System.Collections.Generic;

namespace OutwardLootManager.Removal
{
    public interface IRemovalSelector
    {
        IReadOnlyList<T> Select<T>(IReadOnlyList<RemovalCandidate<T>> candidates, RemovalPolicy policy);
    }
}
