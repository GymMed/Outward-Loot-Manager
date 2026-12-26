using EntityFinder.Core;
using OutwardLootManager.Targeting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardLootManager.Utility.Extensions
{
    public static class EnemyHelperExtensions
    {
        public static Dictionary<TEnum, TResult> ToDictionaryBySelector<TEnum, TResult>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict,
            Func<EnemyIdentityGroup, TResult> selector)
            where TEnum : Enum
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => selector(kvp.Value));
        }

        public static List<TResult> GetAll<TResult, TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict,
            Func<EnemyIdentity, TResult> selector)
            where TEnum : Enum
        {
            return dict
                .SelectMany(kvp => kvp.Value?.Identities ?? Enumerable.Empty<EnemyIdentity>())
                .Where(i => i != null)
                .Select(selector)
                .Distinct()
                .ToList();
        }

        public static List<string> GetAll<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.GetAll(e => e.Id);
        }

        public static bool TryGetEnum<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict,
            Character character,
            out TEnum boss)
            where TEnum : Enum
        {
            EnemyContext context = EnemyTargetingService.Instance.BuildContext(character);
            string key = EnemyRegistry.BuildKey(context);

            foreach (var kvp in dict)
            {
                if (kvp.Value?.Identities == null)
                    continue;

                foreach (EnemyIdentity identity in kvp.Value.Identities)
                {
                    if (identity != null && string.Equals(identity.GetRegistryKey(), key, StringComparison.Ordinal))
                    {
                        boss = kvp.Key;
                        return true;
                    }
                }
            }

            boss = default;
            return false;
        }

        public static Dictionary<TEnum, string> GetFirstDisplayNameFromGroup<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Identities.First().DisplayName);
        }

        public static Dictionary<TEnum, string> GetFirstNameLocFromGroup<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Identities.First().LocKey);
        }

        public static Dictionary<TEnum, string> GetFirstWikiLocationsFromGroup<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Identities.First().WikiLocation);
        }

        public static Dictionary<TEnum, string> GetFirstGameLocationsFromGroup<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Identities.First().GameLocation);
        }

        public static List<string> GetAllDisplayNames<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.GetAll(e => e.DisplayName);
        }

        public static List<string> GetAllIds<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.GetAll(e => e.Id);
        }

        public static List<string> GetAllGameLocations<TEnum>(
            this IReadOnlyDictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.GetAll(e => e.GameLocation);
        }

        public static List<string> GetAllWikiLocations<TEnum>(
            this Dictionary<TEnum, EnemyIdentityGroup> dict)
            where TEnum : Enum
        {
            return dict.GetAll(e => e.WikiLocation);
        }
    }
}
