using EntityFinder.Core.Containers;
using OutwardLootManager.Drop;
using System;

namespace OutwardLootManager.Apply
{
    public static class TargetedLootApplicator
    {
        public static LootApplyResult ApplyByUid(string targetUid, string targetType, LootRule rule, string sourceId)
        {
            LootApplyResult result = new LootApplyResult
            {
                Operation = "ApplyByUid",
                TargetUid = targetUid ?? string.Empty,
                SourceId = sourceId ?? string.Empty,
                RuleId = rule?.id ?? string.Empty
            };

            if (string.IsNullOrEmpty(targetUid) || rule == null)
            {
                result.Reason = "Missing targetUid or rule.";
                return result;
            }

            bool preferContainer = string.Equals(targetType, "ItemContainer", StringComparison.OrdinalIgnoreCase);
            bool preferCharacter = string.Equals(targetType, "EnemyCharacter", StringComparison.OrdinalIgnoreCase) || string.Equals(targetType, "Character", StringComparison.OrdinalIgnoreCase);

            if (!preferContainer)
            {
                Character character = TryGetCharacter(targetUid);
                LootableOnDeath lootable = character != null ? character.GetComponent<LootableOnDeath>() : null;
                if (lootable != null)
                    return LootApplyService.Instance.ApplyRuleToCharacter(lootable, rule, sourceId);
                if (preferCharacter)
                {
                    result.TargetKind = LootTargetKind.EnemyCharacter;
                    result.Reason = "Character/LootableOnDeath not found for UID.";
                    return result;
                }
            }

            ItemContainer container = TryGetItemContainer(targetUid);
            if (container != null)
                return LootApplyService.Instance.ApplyRuleToContainer(container, rule, sourceId);

            result.Reason = "Target UID not found as character or item container.";
            return result;
        }

        private static Character TryGetCharacter(string uid)
        {
            try
            {
                return CharacterManager.Instance != null ? CharacterManager.Instance.GetCharacter(uid) : null;
            }
            catch
            {
                return null;
            }
        }

        private static ItemContainer TryGetItemContainer(string uid)
        {
            if (OutwardContainerResolver.Instance.TryGetContainer(uid, out ItemContainer container))
                return container;
            return null;
        }
    }
}
