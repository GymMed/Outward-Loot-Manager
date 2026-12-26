using OutwardLootManager.Drop;
using OutwardLootManager.Events;
using OutwardLootManager.Targeting;
using System.Collections.Generic;
using System.Linq;

namespace OutwardLootManager.Managers
{
    public class LootRuleRegistryManager
    {
        private static LootRuleRegistryManager _instance;
        public static LootRuleRegistryManager Instance => _instance ??= new LootRuleRegistryManager();

        private LootRuleRegistryManager() { }

        public List<LootRule> lootRules = new List<LootRule>();

        public void AppendLootRules(List<LootRule> lootRules)
        {
            foreach (LootRule rule in lootRules)
            {
                AppendLootRule(rule);
            }
        }

        public void AppendLootRule(LootRule rule)
        {
            if (rule == null) return;

            if (!string.IsNullOrEmpty(rule.id))
            {
                int existingIndex = lootRules.FindIndex(r => r != null && r.id == rule.id);
                if (existingIndex >= 0)
                    lootRules[existingIndex] = rule;
                else
                    lootRules.Add(rule);
            }
            else
            {
                lootRules.Add(rule);
            }

            EventBusPublisher.SendAppendLootRule(rule.id);
        }

        public void RemoveLootRuleById(string id)
        {
            var rulesToRemove = lootRules.Where(rule => rule.id == id).ToList();

            foreach (var rule in rulesToRemove)
            {
                RemoveLootRule(rule);
            }
        }

        public void RemoveLootRule(LootRule rule)
        {
            lootRules.Remove(rule);
            EventBusPublisher.SendRemoveLootRule(rule.id);
        }

        public LootRule GetRuleById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return lootRules.FirstOrDefault(r => r != null && r.id == id);
        }

        public List<LootRule> GetMatchingRules(Character character)
        {
            return EnemyTargetingService.Instance.GetMatchingLootRules(character, lootRules).ToList();
        }
    }
}
