namespace OutwardLootManager.Removal
{
    public interface IRemovalCandidate
    {
        string Id { get; }
        float Weight { get; }
    }

    public sealed class RemovalCandidate<T> : IRemovalCandidate
    {
        public RemovalCandidate(string id, float weight, T value)
        {
            Id = id ?? string.Empty;
            Weight = weight < 0f ? 0f : weight;
            Value = value;
        }

        public string Id { get; }
        public float Weight { get; }
        public T Value { get; }
    }
}
