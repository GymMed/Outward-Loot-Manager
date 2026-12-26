using OutwardLootManager.Apply;

namespace OutwardLootManager.Drop
{
    public static class LootRuleDefaults
    {
        public const string TargetKindEnemyCharacter = "EnemyCharacter";

        public static bool IsDefaultTargetKind(string targetKind)
        {
            return string.IsNullOrWhiteSpace(targetKind)
                || string.Equals(targetKind, TargetKindEnemyCharacter, System.StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsDefaultTargetKind(LootTargetKind targetKind)
        {
            return targetKind == LootTargetKind.EnemyCharacter;
        }
    }
}
