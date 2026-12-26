using OutwardLootManager.Utility.Extensions;
using System;
using System.Collections.Generic;
using EntityFinder.GameData.Enemies;

namespace OutwardLootManager.Utility.Helpers.Static
{
    // Made just for testing
    // Tries to transform wiki locations of enum enemies to game locations
    public static class LocalizationHelpers
    {
        public static void LogConstructedAreasForEnum<T>(Dictionary<T, string> locations) where T : Enum
        {
            string areaName = "";
            bool found = false;

            foreach (KeyValuePair<T, string> kvp in locations)
            {
                foreach (Area area in AreaManager.Instance.Areas)
                {
                    areaName = area.GetName();

                    if (kvp.Value.Equals(areaName, StringComparison.OrdinalIgnoreCase))
                    {
                        OutwardLootManager.LogMessage($"{{ {typeof(T).Name}.{kvp.Key.ToString()}, \"{areaName}\" }},");
                        found = true;
                        break;
                    }
                }

                if (found)
                    found = false;
                else
                    OutwardLootManager.LogMessage($"{{ {typeof(T).Name}.{kvp.Key.ToString()}, \"---{locations[kvp.Key]}---\" }},");
            }
        }

        public static string GetAllLocalizationsForEnum<T>(Dictionary<T, string> names) where T : Enum
        {
            string output = "";

            foreach (KeyValuePair<string, string> kvp in LocalizationManager.Instance.m_generalLocalization)
            {
                string enumName = GetUniqueEnumNameInLocalization<T>(kvp.Value, names);

                if (string.IsNullOrEmpty(enumName))
                    continue;

                output += $"{{ {typeof(T).Name}.{enumName}, \"{kvp.Key}\" }},\n";
            }

            return output;
        }

        public static string GetAllLocalizationsForUniques()
        {
            string output = "";

            // Reuse EntityFinder library datasets (single source of truth).
            output += GetSeparationForTypeAndLocalization(UniqueEnemyDataset.Instance.Groups, "UniqueEnemy");
            output += GetSeparationForTypeAndLocalization(UniqueArenaBossDataset.Instance.Groups, "UniqueArenaBoss");
            output += GetSeparationForTypeAndLocalization(BossPawnDataset.Instance.Groups, "BossPawn");
            output += GetSeparationForTypeAndLocalization(StoryBossDataset.Instance.Groups, "StoryBoss");

            return output;
        }

        public static string GetSeparationForTypeAndLocalization<T>(IReadOnlyDictionary<T, EntityFinder.Core.EnemyIdentityGroup> groups, string label = null) where T : Enum
        {
            string typeName = label ?? typeof(T).Name;
            string output = "";
            output += $"{typeName} Start \n";
            output += GetAllLocalizationsForEnum(groups.GetFirstDisplayNameFromGroup());
            output += $"{typeName} End \n";
            return output;
        }

        public static string GetUniqueEnumNameInLocalization<T>(string localizedName, Dictionary<T, string> names) where T : Enum
        {
            foreach (T enemy in Enum.GetValues(typeof(T)))
            {
                if (names.TryGetValue(enemy, out string enName))
                {
                    if (string.Equals(enName, localizedName, StringComparison.OrdinalIgnoreCase))
                    {
                        return enemy.ToString();
                    }
                }
            }

            return null;
        }
    }
}
