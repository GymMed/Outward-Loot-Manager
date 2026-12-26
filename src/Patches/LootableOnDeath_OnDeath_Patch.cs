using HarmonyLib;
using OutwardLootManager.Apply;
using OutwardLootManager.Drop;
using OutwardLootManager.Managers;
using System;
using System.Collections.Generic;

namespace OutwardLootManager.Patches
{
    [HarmonyPatch(typeof(LootableOnDeath), nameof(LootableOnDeath.OnDeath))]
    public static class LootableOnDeath_OnDeath_Patch
    {
        static void Prefix(LootableOnDeath __instance, bool _loadedDead)
        {
#if DEBUG
            OutwardLootManager.LogMessage($"{__instance.Character.UID.Value} called me on death! {__instance.Character.Name}");
#endif
            OutwardLootManager.AddNewItemDrops(__instance, _loadedDead);
        }

        static void Postfix(LootableOnDeath __instance, bool _loadedDead)
        {
            try
            {
                List<LootRule> lootRules = LootRuleRegistryManager.Instance.GetMatchingRules(__instance.Character);
                foreach (LootRule rule in lootRules)
                {
                    if (rule?.RemovalPolicy != null && rule.RemovalPolicy.IsEnabled)
                    {
                        LootApplyService.Instance.ApplyRuleToCharacter(__instance, new LootRule(rule.id)
                        {
                            RemovalPolicy = rule.RemovalPolicy,
                            // no add payload: avoid double add
                            itemDropRate = null
                        }, rule.id);
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogMessage($"LootableOnDeath@OnDeath.Postfix removal failed: {ex.Message}");
            }
        }
    }
}
