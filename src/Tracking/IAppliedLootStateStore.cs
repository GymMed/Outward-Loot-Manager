namespace OutwardLootManager.Tracking
{
    public interface IAppliedLootStateStore
    {
        bool Has(string key);
        void Mark(string key);
        bool Remove(string key);
        void Clear();
    }
}
