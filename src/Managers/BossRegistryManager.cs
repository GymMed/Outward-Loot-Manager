using EntityFinder.Core;
using OutwardLootManager.Targeting;
using OutwardLootManager.Utility.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardLootManager.Managers
{
    /// <summary>
    /// Compatibility facade over the library-backed EnemyTargetingService registry.
    /// New code should prefer EnemyTargetingService.
    /// </summary>
    public class BossRegistryManager
    {
        private static BossRegistryManager _instance;
        public static BossRegistryManager Instance => _instance ??= new BossRegistryManager();

        private BossRegistryManager() { }

        public bool TryGetBoss(string key, out BossID boss)
        {
            if (EnemyTargetingService.Instance.Registry.TryGetEntry(key, out EnemyRegistryEntry entry))
            {
                boss = new BossID(ToBossCategory(entry.Category), entry.Group, null);
                return true;
            }

            boss = default;
            return false;
        }

        public bool IsBoss(Character character) => EnemyTargetingService.Instance.IsBoss(character);

        public bool IsBossOfCategory(string key, BossCategories category)
        {
            string categoryName = ToCategoryName(category);
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(categoryName))
                return false;

            if (EnemyTargetingService.Instance.Registry.TryGetEntry(key, out EnemyRegistryEntry entry))
                return string.Equals(entry.Category, categoryName, StringComparison.Ordinal);

            return false;
        }

        public bool IsBossOfCategory(Character character, BossCategories category)
        {
            EnemyContext context = EnemyTargetingService.Instance.BuildContext(character);
            return EnemyTargetingService.Instance.CategoryResolver.IsInCategory(context, ToCategoryName(category));
        }

        public IEnumerable<BossID> GetBossesOfCategory(BossCategories category)
        {
            string categoryName = ToCategoryName(category);
            return EnemyTargetingService.Instance.Registry.GetEntries(categoryName)
                .Select(e => new BossID(category, e.Group, null));
        }

        public static string GetEnemyBossIdentificator(Character character)
        {
            return EnemyRegistry.BuildKey(EnemyTargetingService.Instance.BuildContext(character));
        }

        public static string GetIdentificatorFromEnemyIdentification(EnemyIdentity enemy)
        {
            return enemy?.GetRegistryKey() ?? string.Empty;
        }

        public static string FixAreaNameForCode(string name)
        {
            return EnemyRegistry.NormalizeLocation(name);
        }

        private static string ToCategoryName(BossCategories category)
        {
            return category switch
            {
                BossCategories.Story => EnemyCategories.StoryBoss,
                BossCategories.Arena => EnemyCategories.UniqueArenaBoss,
                BossCategories.Pawn => EnemyCategories.BossPawn,
                _ => category.ToString()
            };
        }

        private static BossCategories ToBossCategory(string category)
        {
            if (string.Equals(category, EnemyCategories.StoryBoss, StringComparison.Ordinal))
                return BossCategories.Story;
            if (string.Equals(category, EnemyCategories.UniqueArenaBoss, StringComparison.Ordinal))
                return BossCategories.Arena;
            if (string.Equals(category, EnemyCategories.BossPawn, StringComparison.Ordinal))
                return BossCategories.Pawn;
            return BossCategories.Story;
        }
    }
}
