using EntityFinder.Core;
using EntityFinder.Core.Containers;
using OutwardLootManager.Apply;
using OutwardLootManager.Reduction;
using OutwardLootManager.Removal;
using OutwardLootManager.Targeting;
using System;
using System.Collections.Generic;

namespace OutwardLootManager.Drop
{
    /// <summary>
    /// Loot rule = targeting criteria (library EnemyTargetRule) + loot payload (ItemDropRate) + optional removal policy.
    /// </summary>
    public class LootRule
    {
        // Targeting criteria delegated to the reusable library rule.
        public EnemyTargetRule Target { get; set; } = new EnemyTargetRule();

        // Loot payload (OLM-specific).
        public ItemDropRate itemDropRate = null;

        // Optional removal of existing/original container contents (req 2/3).
        public RemovalPolicy RemovalPolicy { get; set; } = null;

        // Optional pre-roll drop-definition reduction (shapes drop table before generation).
        public DropReductionPolicy ReductionPolicy { get; set; } = null;

        // Optional pre-roll drop-definition increase.
        public DropIncreasePolicy IncreasePolicy { get; set; } = null;

        // Container targeting (req 4). When TargetKind is ItemContainer, character matching is ignored.
        public LootTargetKind TargetKind { get; set; } = LootTargetKind.EnemyCharacter;
        public string ContainerUid { get; set; } = null;
        public int? ContainerItemId { get; set; } = null;
        public string ContainerNameContains { get; set; } = null;
        public string ContainerSpecialType { get; set; } = null;

        // Backward-compatible area/family objects (OLM runtime types). Kept in sync with Target.
        private AreaFamily _areaFamily;
        private AreaManager.AreaEnum? _area;
        private Character.Factions? _faction;

        public LootRule(string id = null, string enemyId = null, string enemyName = "",
            AreaFamily areaFamily = null, ItemDropRate itemDropRate = null,
            List<string> exceptNames = null, List<string> exceptIds = null)
        {
            this.id = string.IsNullOrEmpty(id) ? UID.Generate().Value : id;
            this.enemyID = enemyId;
            this.enemyName = enemyName ?? string.Empty;
            this.areaFamily = areaFamily;
            this.itemDropRate = itemDropRate;
            this.exceptNames = exceptNames;
            this.exceptIds = exceptIds;
        }

        public string id
        {
            get => Target.Id;
            set => Target.Id = value;
        }

        // Strongest match: when set, matching is by enemy UID only.
        public string enemyID
        {
            get => Target.EnemyID;
            set => Target.EnemyID = value;
        }

        public string enemyName
        {
            get => Target.EnemyName ?? string.Empty;
            set => Target.EnemyName = value ?? string.Empty;
        }

        public AreaFamily areaFamily
        {
            get => _areaFamily;
            set
            {
                _areaFamily = value;
                Target.AreaFamilyName = value?.FamilyName;
            }
        }

        public Character.Factions? faction
        {
            get => _faction;
            set
            {
                _faction = value;
                Target.FactionIndex = value.HasValue ? (int?)value.Value : null;
                Target.FactionName = value?.ToString();
            }
        }

        public AreaManager.AreaEnum? area
        {
            get => _area;
            set
            {
                _area = value;
                if (value.HasValue)
                {
                    Target.AreaId = (int)value.Value;
                    try
                    {
                        Area areaObj = AreaManager.Instance?.GetArea(value.Value);
                        Target.AreaName = areaObj != null ? areaObj.GetName() : value.Value.ToString();
                    }
                    catch
                    {
                        Target.AreaName = value.Value.ToString();
                    }
                }
                else
                {
                    Target.AreaId = null;
                    Target.AreaName = null;
                }
            }
        }

        public bool isBoss
        {
            get => Target.IsBoss;
            set => Target.IsBoss = value;
        }

        public bool isBossPawn
        {
            get => Target.IsBossPawn;
            set => Target.IsBossPawn = value;
        }

        public bool isStoryBoss
        {
            get => Target.IsStoryBoss;
            set => Target.IsStoryBoss = value;
        }

        public bool isUniqueArenaBoss
        {
            get => Target.IsUniqueArenaBoss;
            set => Target.IsUniqueArenaBoss = value;
        }

        public bool isUniqueEnemy
        {
            get => Target.IsUniqueEnemy;
            set => Target.IsUniqueEnemy = value;
        }

        public List<string> exceptNames
        {
            get => Target.ExceptNames;
            set => Target.ExceptNames = value;
        }

        public List<string> exceptIds
        {
            get => Target.ExceptIds;
            set => Target.ExceptIds = value;
        }

        public ContainerTargetRule ToContainerTargetRule()
        {
            return new ContainerTargetRule
            {
                Id = id,
                ContainerUid = ContainerUid,
                ContainerItemId = ContainerItemId,
                NameContains = ContainerNameContains,
                SpecialTypeName = ContainerSpecialType
            };
        }

        public bool Matches(Character character)
        {
            return EnemyTargetingService.Instance.Matches(character, Target);
        }
    }
}
