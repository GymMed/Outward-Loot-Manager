namespace OutwardLootManager.Removal
{
    public enum RemovalMode
    {
        None = 0,
        // Randomly pick items until removed cumulative budget is close to target percent (count-weighted by default).
        ChanceBudgetPercent = 1,
        // Remove an exact rounded percent of candidate item count (random unique picks).
        ItemCountPercent = 2,
        // Independent per-item roll (kept for general use / clarity).
        PerItemChance = 3
    }
}
