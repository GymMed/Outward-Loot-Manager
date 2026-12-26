using System.Collections.Generic;

namespace OutwardLootManager.Tracking
{
    public sealed class InMemoryAppliedLootStateStore : IAppliedLootStateStore
    {
        private readonly HashSet<string> _keys = new HashSet<string>();

        public bool Has(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            lock (_keys)
                return _keys.Contains(key);
        }

        public void Mark(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;
            lock (_keys)
                _keys.Add(key);
        }

        public bool Remove(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            lock (_keys)
                return _keys.Remove(key);
        }

        public void Clear()
        {
            lock (_keys)
                _keys.Clear();
        }
    }
}
