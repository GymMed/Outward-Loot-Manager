namespace OutwardLootManager.Apply
{
    public sealed class LootApplyResult
    {
        public bool Success { get; set; }
        public string Operation { get; set; } = string.Empty;
        public string TargetUid { get; set; } = string.Empty;
        public LootTargetKind TargetKind { get; set; } = LootTargetKind.Unknown;
        public string SourceId { get; set; } = string.Empty;
        public string RuleId { get; set; } = string.Empty;
        public int AddedDrops { get; set; }
        public int RemovedItems { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
