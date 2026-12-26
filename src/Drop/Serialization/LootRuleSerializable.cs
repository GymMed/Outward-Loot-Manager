using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using OutwardLootManager.Drop;

namespace OutwardLootManager.Drop.Serialization
{
    public class LootRuleSerializable
    {
        [XmlElement("ID")]
        [DefaultValue(null)]
        public string Id { get; set; } = null;

        [XmlElement("EnemyID")]
        [DefaultValue(null)]
        public string EnemyID { get; set; } = null;

        [XmlElement("EnemyName")]
        [DefaultValue("")]
        public string EnemyName { get; set; } = "";

        [XmlElement("AreaFamily")]
        [DefaultValue("")]
        public string AreaFamilyName { get; set; } = "";

        [XmlElement("Faction")]
        [DefaultValue("")]
        public string FactionName { get; set; } = "";

        // Helper property to get enum
        [XmlIgnore]
        public Character.Factions? Faction =>
            string.IsNullOrWhiteSpace(FactionName)
                ? (Character.Factions?)null
                : Enum.TryParse<Character.Factions>(FactionName, out var f) ? f : null;

        [XmlElement("Area")]
        [DefaultValue("")]
        public string AreaName { get; set; } = "";

        [XmlElement("ItemDropRate")]
        public ItemDropRateSerializable ItemDropRate { get; set; }

        [XmlArray("ExceptIds")]
        [XmlArrayItem("ExceptId")]
        [DefaultValue(null)]
        public List<string> ExceptIds { get; set; } = null;

        [XmlArray("ExceptNames")]
        [XmlArrayItem("ExceptName")]
        [DefaultValue(null)]
        public List<string> ExceptNames { get; set; } = null;

        [XmlElement("IsForBosses")]
        [DefaultValue(false)]
        public bool IsBoss { get; set; } = false;

        [XmlElement("IsForBossesPawns")]
        [DefaultValue(false)]
        public bool IsBossPawn { get; set; } = false;

        [XmlElement("IsForStoryBosses")]
        [DefaultValue(false)]
        public bool IsStoryBoss { get; set; } = false;

        [XmlElement("IsForUniqueArenaBosses")]
        [DefaultValue(false)]
        public bool IsUniqueArenaBoss { get; set; } = false;

        [XmlElement("IsForUniqueEnemies")]
        [DefaultValue(false)]
        public bool IsUniqueEnemy { get; set; } = false;

        // Removal (req 2/3)
        [XmlElement("RemovalMode")]
        [DefaultValue("")]
        public string RemovalMode { get; set; } = "";

        [XmlElement("RemovalPercent")]
        [DefaultValue(0f)]
        public float RemovalPercent { get; set; } = 0f;

        [XmlElement("RemovalBudgetBasis")]
        [DefaultValue("")]
        public string RemovalBudgetBasis { get; set; } = "";

        // Pre-roll reduction
        [XmlElement("ReductionPercent")]
        [DefaultValue(0f)]
        public float ReductionPercent { get; set; } = 0f;

        [XmlElement("ReductionSeed")]
        [DefaultValue(null)]
        public int? ReductionSeed { get; set; } = null;

        // Pre-roll increase
        [XmlElement("IncreasePercent")]
        [DefaultValue(0f)]
        public float IncreasePercent { get; set; } = 0f;

        [XmlElement("IncreaseMode")]
        [DefaultValue("")]
        public string IncreaseMode { get; set; } = "";

        [XmlElement("IncreaseSeed")]
        [DefaultValue(null)]
        public int? IncreaseSeed { get; set; } = null;

        // Container targeting (req 4)
        [XmlElement("TargetKind")]
        [DefaultValue("")]
        public string TargetKind { get; set; } = "";

        [XmlElement("ContainerUid")]
        [DefaultValue(null)]
        public string ContainerUid { get; set; } = null;

        [XmlElement("ContainerItemId")]
        [DefaultValue(null)]
        public int? ContainerItemId { get; set; } = null;

        [XmlElement("ContainerNameContains")]
        [DefaultValue(null)]
        public string ContainerNameContains { get; set; } = null;

        [XmlElement("ContainerSpecialType")]
        [DefaultValue(null)]
        public string ContainerSpecialType { get; set; } = null;

        // Omit defaults/nulls to keep XML compact (XmlSerializer emits xsi:nil for nullable value types otherwise).
        public bool ShouldSerializeTargetKind() => !LootRuleDefaults.IsDefaultTargetKind(TargetKind);
        public bool ShouldSerializeContainerItemId() => ContainerItemId.HasValue;
        public bool ShouldSerializeReductionSeed() => ReductionSeed.HasValue;
        public bool ShouldSerializeIncreaseSeed() => IncreaseSeed.HasValue;
    }
}
