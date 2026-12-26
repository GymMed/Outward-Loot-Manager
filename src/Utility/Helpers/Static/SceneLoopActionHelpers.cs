using OutwardLootManager.Events;
using OutwardLootManager.Utility.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OutwardLootManager.Utility.Enums;
using EntityFinder.GameData.Enemies;

namespace OutwardLootManager.Utility.Helpers.Static
{
    public static class SceneLoopActionHelpers
    {
        public static List<Character> allScenesCharacters = new List<Character>();

        public static void FinishedAction()
        {
            OutwardLootManager.LogMessage($"Total characters found in scenes: {allScenesCharacters.Count}");

            // Reuse EntityFinder library datasets (single source of truth).
            TryLoggingCharacterForEnum(UniqueEnemyDataset.Instance.Groups.GetFirstNameLocFromGroup(), UniqueEnemyDataset.Instance.Groups.GetFirstWikiLocationsFromGroup(), UniqueEnemyDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            TryLoggingCharacterForEnum(UniqueArenaBossDataset.Instance.Groups.GetFirstNameLocFromGroup(), UniqueArenaBossDataset.Instance.Groups.GetFirstWikiLocationsFromGroup(), UniqueArenaBossDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            TryLoggingCharacterForEnum(StoryBossDataset.Instance.Groups.GetFirstNameLocFromGroup(), StoryBossDataset.Instance.Groups.GetFirstWikiLocationsFromGroup(), StoryBossDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            TryLoggingCharacterForEnum(BossPawnDataset.Instance.Groups.GetFirstNameLocFromGroup(), BossPawnDataset.Instance.Groups.GetFirstWikiLocationsFromGroup(), BossPawnDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
        }

        public static void TryLoggingCharacterForEnum<T>(Dictionary<T, string> names, Dictionary<T, string> wikiLocations, Dictionary<T, string> gameLocations) where T : Enum
        {
            string uniqueStudCaseName = "";
            string uniqueName = "";

            foreach (KeyValuePair<T, string> kvp in names)
            {
                foreach (Character character in allScenesCharacters)
                {
                    uniqueStudCaseName = kvp.Key.ToString().Replace("_", "");
                    uniqueName = kvp.Key.ToString().Replace("_", " ");

                    if (character.m_nameLocKey.Equals(kvp.Value) ||
                        character.Name.Equals(uniqueStudCaseName) ||
                        character.m_name.Equals(uniqueStudCaseName) ||
                        character.Name.Equals(uniqueName) ||
                        character.m_name.Equals(uniqueName))
                    {
                        string wikiLocation = wikiLocations.TryGetValue(kvp.Key, out var wl) ? wl : "N/A";
                        string gameLocation = gameLocations.TryGetValue(kvp.Key, out var gl) ? gl : "N/A";

                        OutwardLootManager.LogMessage($"{{ {typeof(T).Name}.{kvp.Key.ToString()}, new(\"{character.Name}\", \"{character.m_name}\", \"{character.m_nameLocKey}\", \"{character.UID.Value}\", \"{wikiLocation}\", \"{gameLocation}\");");
                        break;
                    }
                }
            }
        }

        public static void StartSceneTesting()
        {
            EventBusSubscriber.AddSceneTesterSubscribers();

            HashSet<AreaManager.AreaEnum> uniqueEnemiesAreas = AreaHelpers.GetUniqueAreasFromEnumDictionary(UniqueEnemyDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            HashSet<AreaManager.AreaEnum> uniqueArenaBossesAreas = AreaHelpers.GetUniqueAreasFromEnumDictionary(UniqueArenaBossDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            HashSet<AreaManager.AreaEnum> storyBossesAreas = AreaHelpers.GetUniqueAreasFromEnumDictionary(StoryBossDataset.Instance.Groups.GetFirstGameLocationsFromGroup());
            HashSet<AreaManager.AreaEnum> bossPawnsAreas = AreaHelpers.GetUniqueAreasFromEnumDictionary(BossPawnDataset.Instance.Groups.GetFirstGameLocationsFromGroup());

            HashSet<AreaManager.AreaEnum> unknownArenas = UnknownArenasHelper.GetAllAreaEnums().ToHashSet();
            HashSet<AreaManager.AreaEnum> allEnemiesLocations = new HashSet<AreaManager.AreaEnum>();

            allEnemiesLocations.UnionWith(uniqueEnemiesAreas);
            allEnemiesLocations.UnionWith(uniqueArenaBossesAreas);
            allEnemiesLocations.UnionWith(storyBossesAreas);
            allEnemiesLocations.UnionWith(bossPawnsAreas);
            allEnemiesLocations.UnionWith(unknownArenas);

            AddEnemyIdentifierLogger(allEnemiesLocations);
        }

        public static void AddEnemyIdentifierLogger(HashSet<AreaManager.AreaEnum> areas)
        {
            allScenesCharacters = new List<Character>();

            Action function = () =>
            {
                string areaName = AreaManager.Instance.CurrentArea.GetName();
                OutwardLootManager.LogMessage($"Current Area GetName:{areaName}");

                Transform AISquadManagerTransfrom = AISquadManager.Instance.transform;
                if (AISquadManagerTransfrom == null)
                    return;

                Character[] allSceneEnemyCharacters = AISquadManagerTransfrom.GetComponentsInChildren<Character>();

                foreach (Character character in allSceneEnemyCharacters)
                {
                    allScenesCharacters.Add(character);
                    OutwardLootManager.LogMessage($"Name: {character.Name} m_name: {character.m_name} m_nameLoc: {character.m_nameLocKey} id: {character.UID.Value}");
                }
                OutwardLootManager.LogMessage($"End of Area:{areaName}");
            };

            EventBusPublisher.SendSceneLoopAction(EventBusSubscriber.SceneUniquesActionId, function, areas);
        }
    }
}
