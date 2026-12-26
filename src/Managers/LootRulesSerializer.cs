using OutwardLootManager.Apply;
using OutwardLootManager.Drop;
using OutwardLootManager.Drop.Serialization;
using OutwardLootManager.Reduction;
using OutwardLootManager.Removal;
using OutwardLootManager.Utility.Helpers.Static;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace OutwardLootManager.Managers
{
    public class LootRulesSerializer
    {
        private static LootRulesSerializer _instance;

        private LootRulesSerializer()
        {
            this.configPath = Path.Combine(OutwardModsCommunicator.Managers.PathsManager.ConfigPath, "Loot_Manager");
            this.xmlFilePath = Path.Combine(this.configPath, "PlayerCustomLoots.xml");
        }

        public static LootRulesSerializer Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new LootRulesSerializer();

                return _instance;
            }
        }

        public string configPath = "";
        public string xmlFilePath = "";

        public LootRulesFile Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    OutwardLootManager.LogSL($"LootRules file not found at: {path}");
                    return null;
                }

                XmlSerializer serializer = new(typeof(LootRulesFile));

                using FileStream fs = new(path, FileMode.Open, FileAccess.Read);
                return serializer.Deserialize(fs) as LootRulesFile;
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogSL($"Failed to load LootRules file at '{path}': {ex}");
                return null;
            }
        }

        public void LoadPlayerCustomLoots()
        {
            if (!File.Exists(xmlFilePath))
                return;

            LoadCustomLoots(xmlFilePath);
        }

        public void LoadCustomLoots(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    OutwardLootManager.LogSL("LootRulesSerializer@LoadCustomLoots path is null/empty.");
                    return;
                }

                if (!File.Exists(path))
                {
                    OutwardLootManager.LogSL($"LootRulesSerializer@LoadCustomLoots file not found at: {path}");
                    return;
                }

                LootRulesFile loot = this.Load(path);

                if (loot == null)
                    return;

                List<LootRule> lootRules = GetLootRules(loot);
                LootRuleRegistryManager.Instance.AppendLootRules(lootRules);
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogSL($"LootRulesSerializer@LoadCustomLoots failed loading '{path}': {ex}");
            }
        }

        public void SaveLootRulesToXml(string filePath, List<LootRule> lootRules)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath))
                {
                    OutwardLootManager.LogSL("LootRulesSerializer@SaveLootRulesToXml filePath is null/empty.");
                    return;
                }

                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var file = BuildLootRulesFile(lootRules ?? new List<LootRule>());

                var serializer = new XmlSerializer(typeof(LootRulesFile));

                var xmlWriterSettings = new XmlWriterSettings
                {
                    Indent = true,
                    NewLineOnAttributes = false
                };

                using (var writer = XmlWriter.Create(filePath, xmlWriterSettings))
                {
                    serializer.Serialize(writer, file);
                }
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogSL($"LootRulesSerializer@SaveLootRulesToXml failed saving '{filePath}': {ex}");
            }
        }

        public List<LootRule> GetLootRules(LootRulesFile file)
        {
            List<LootRule> lootRules = new List<LootRule>();
            if (file?.Rules == null)
                return lootRules;

            foreach (LootRuleSerializable loot in file.Rules)
            {
                if (loot == null)
                    continue;

                try
                {
                    ItemDropRate itemDropRate = ItemDropRateXmlMapper.FromSerializable(loot.ItemDropRate);

                    LootRule lootRule = new LootRule(loot.Id, loot.EnemyID, loot.EnemyName, AreaFamiliesHelpers.GetAreaFamilyByName(loot.AreaFamilyName), itemDropRate);

                    lootRule.area = AreaHelpers.GetAreaEnumFromAreaName(loot.AreaName);
                    lootRule.faction = loot.Faction;

                    lootRule.exceptIds = loot.ExceptIds;
                    lootRule.exceptNames = loot.ExceptNames;

                    lootRule.isBoss = loot.IsBoss;
                    lootRule.isBossPawn = loot.IsBossPawn;
                    lootRule.isStoryBoss = loot.IsStoryBoss;
                    lootRule.isUniqueArenaBoss = loot.IsUniqueArenaBoss;
                    lootRule.isUniqueEnemy = loot.IsUniqueEnemy;

                    if (!string.IsNullOrWhiteSpace(loot.RemovalMode) && loot.RemovalPercent > 0f)
                    {
                        if (Enum.TryParse(loot.RemovalMode, true, out RemovalMode removalMode))
                        {
                            RemovalBudgetBasis basis = RemovalBudgetBasis.ItemCount;
                            if (!string.IsNullOrWhiteSpace(loot.RemovalBudgetBasis))
                                Enum.TryParse(loot.RemovalBudgetBasis, true, out basis);
                            lootRule.RemovalPolicy = new RemovalPolicy
                            {
                                Mode = removalMode,
                                Percent = loot.RemovalPercent,
                                BudgetBasis = basis
                            };
                        }
                    }

                    if (loot.ReductionPercent > 0f)
                    {
                        lootRule.ReductionPolicy = new DropReductionPolicy
                        {
                            Percent = loot.ReductionPercent,
                            RandomSeed = loot.ReductionSeed
                        };
                    }

                    if (loot.IncreasePercent > 0f)
                    {
                        lootRule.IncreasePolicy = new DropIncreasePolicy
                        {
                            Percent = loot.IncreasePercent,
                            Mode = Enum.TryParse(loot.IncreaseMode, true, out DropIncreaseMode incMode) ? incMode : DropIncreaseMode.RandomBudget,
                            RandomSeed = loot.IncreaseSeed
                        };
                    }

                    if (!string.IsNullOrWhiteSpace(loot.TargetKind) && Enum.TryParse(loot.TargetKind, true, out LootTargetKind targetKind))
                        lootRule.TargetKind = targetKind;
                    lootRule.ContainerUid = loot.ContainerUid;
                    lootRule.ContainerItemId = loot.ContainerItemId;
                    lootRule.ContainerNameContains = loot.ContainerNameContains;
                    lootRule.ContainerSpecialType = loot.ContainerSpecialType;

                    lootRules.Add(lootRule);
                }
                catch (Exception ex)
                {
                    OutwardLootManager.LogSL($"LootRulesSerializer@GetLootRules skipped rule '{loot?.Id}': {ex.Message}");
                }
            }

            return lootRules;
        }

        public LootRulesFile BuildLootRulesFile(List<LootRule> lootRules)
        {
            var file = new LootRulesFile
            {
                Rules = new List<LootRuleSerializable>()
            };

            if (lootRules == null)
                return file;

            foreach (LootRule lootRule in lootRules)
            {
                if (lootRule == null)
                    continue;

                try
                {
                    // Convert LootRule -> LootRuleSerializable
                    var lootSerializable = new LootRuleSerializable
                    {
                        Id = lootRule.id ?? null,
                        EnemyID = lootRule.enemyID ?? null,
                        EnemyName = lootRule.enemyName ?? "",
                        AreaFamilyName = lootRule.areaFamily?.FamilyName ?? "",
                        FactionName = lootRule.faction?.ToString() ?? "",
                        AreaName = lootRule.area?.ToString() ?? "",
                        ItemDropRate = ItemDropRateXmlMapper.ToSerializable(lootRule.itemDropRate),

                        ExceptIds = lootRule.exceptIds ?? null,
                        ExceptNames = lootRule.exceptNames ?? null,

                        IsBoss = lootRule.isBoss,
                        IsBossPawn = lootRule.isBossPawn,
                        IsStoryBoss = lootRule.isStoryBoss,
                        IsUniqueArenaBoss = lootRule.isUniqueArenaBoss,
                        IsUniqueEnemy = lootRule.isUniqueEnemy,

                        RemovalMode = lootRule.RemovalPolicy?.IsEnabled == true ? lootRule.RemovalPolicy.Mode.ToString() : "",
                        RemovalPercent = lootRule.RemovalPolicy?.IsEnabled == true ? lootRule.RemovalPolicy.Percent : 0f,
                        RemovalBudgetBasis = lootRule.RemovalPolicy?.IsEnabled == true ? lootRule.RemovalPolicy.BudgetBasis.ToString() : "",

                        ReductionPercent = lootRule.ReductionPolicy?.IsEnabled == true ? lootRule.ReductionPolicy.Percent : 0f,
                        ReductionSeed = lootRule.ReductionPolicy?.IsEnabled == true ? lootRule.ReductionPolicy.RandomSeed : null,

                        IncreasePercent = lootRule.IncreasePolicy?.IsEnabled == true ? lootRule.IncreasePolicy.Percent : 0f,
                        IncreaseMode = lootRule.IncreasePolicy?.IsEnabled == true ? lootRule.IncreasePolicy.Mode.ToString() : "",
                        IncreaseSeed = lootRule.IncreasePolicy?.IsEnabled == true ? lootRule.IncreasePolicy.RandomSeed : null,

                        TargetKind = LootRuleDefaults.IsDefaultTargetKind(lootRule.TargetKind) ? null : lootRule.TargetKind.ToString(),
                        ContainerUid = lootRule.ContainerUid,
                        ContainerItemId = lootRule.ContainerItemId,
                        ContainerNameContains = lootRule.ContainerNameContains,
                        ContainerSpecialType = lootRule.ContainerSpecialType
                    };

                    file.Rules.Add(lootSerializable);
                }
                catch (Exception ex)
                {
                    OutwardLootManager.LogSL($"LootRulesSerializer@BuildLootRulesFile skipped rule '{lootRule?.id}': {ex.Message}");
                }
            }

            return file;
        }
    }
}
