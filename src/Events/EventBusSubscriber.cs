using OutwardLootManager.Apply;
using OutwardLootManager.Drop;
using OutwardLootManager.Drop.Serialization;
using OutwardLootManager.Managers;
using OutwardLootManager.Reduction;
using OutwardLootManager.Removal;
using OutwardLootManager.Utility.Enums;
using OutwardLootManager.Utility.Helpers.Static;
using OutwardModsCommunicator.EventBus;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardLootManager.Events
{
    public static class EventBusSubscriber
    {
        public const string Event_AddLoot = "AddLoot";
        public const string Event_AddLootByEnemyName = "AddLootByEnemyName";
        public const string Event_AddLootByEnemyId = "AddLootByEnemyId";
        public const string Event_AddLootForUniques = "AddLootForUniques";
        public const string Event_AddLootToContainer = "AddLootToContainer";
        public const string Event_RemoveOriginalLoot = "RemoveOriginalLoot";
        public const string Event_ApplyLootToTargetByUid = "ApplyLootToTargetByUid";
        public const string Event_RemoveLootFromTargetByUid = "RemoveLootFromTargetByUid";
        public const string Event_SetLootReduction = "SetLootReduction";
        public const string Event_SetLootIncrease = "SetLootIncrease";
        public const string Event_IncreaseLootChancesUniform = "IncreaseLootChancesUniform";
        public const string Event_RemoveLootRuleById = "RemoveLootRuleById";
        public const string Event_ClearAppliedLootState = "ClearAppliedLootState";

        public const string Event_StoreLootToXml = "LootRulesSerializer@SaveLootRulesToXml";
        public const string Event_LoadCustomLoots = "LootRulesSerializer@LoadCustomLoots";

        public static string SceneUniquesActionId = UID.Generate();

        public const string Event_FinishedSceneLoopAction = "FinishedSceneLoopAction";

        public static void AddSubscribers()
        {
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_AddLoot, AddLoot);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_AddLootByEnemyName, AddLootByEnemyName);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_AddLootByEnemyId, AddLootByEnemyId);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_AddLootForUniques, AddLootForUniques);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_AddLootToContainer, AddLootToContainer);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_RemoveOriginalLoot, RemoveOriginalLoot);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_ApplyLootToTargetByUid, ApplyLootToTargetByUid);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_RemoveLootFromTargetByUid, RemoveLootFromTargetByUid);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_SetLootReduction, SetLootReduction);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_SetLootIncrease, SetLootIncrease);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_IncreaseLootChancesUniform, IncreaseLootChancesUniform);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_RemoveLootRuleById, RemoveLootRuleById);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_ClearAppliedLootState, ClearAppliedLootState);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_StoreLootToXml, StoreLootsToXml);
            EventBus.Subscribe(OutwardLootManager.EVENT_BUS_ALL_GUID, Event_LoadCustomLoots, LoadLootsXml);
        }

        public static void AddSceneTesterSubscribers()
        {
            EventBus.Subscribe("gymmed.scene_tester", Event_FinishedSceneLoopAction, EventBusSubscriber.FinishedSceneLoopAction);
        }

        public static void AddLoot(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);

            bool hasRetrievedChances = LootRuleHelpers.GetItemDropRateAndFillInRule(lootRule, payload);

            if(!hasRetrievedChances)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLoot didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemId).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemDropChance).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ListOfItemDropChances).key}! Cannot add loot!");
                return;
            }
            bool hasEnvironmentCondition = LootRuleHelpers.FillRuleWithEnvironmentConditions(lootRule, payload);
            bool isSetForUnique = LootRuleHelpers.FillRuleForStrongEnemyTypes(lootRule, payload);
            bool hasEnemyName = LootRuleHelpers.TryToFillRuleWithEnemyName(lootRule, payload);
            bool hasEnemyId = LootRuleHelpers.TryToFillRuleWithEnemyId(lootRule, payload);

            if(!isSetForUnique && !hasEnemyId && !hasEnemyName && !hasEnvironmentCondition)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLoot didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.EnemyName).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.EnemyId).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.Faction).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.AreaFamily).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.AreaEnum).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForBosses).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForBossesPawns).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForStoryBosses).key}" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForUniqueArenaBosses).key}" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForUniqueEnemies).key}" +
                    $". Cannot add loot!");
                return;
            }

            bool hasExceptions = LootRuleHelpers.FillRuleWithExceptions(lootRule, payload);

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void AddLootByEnemyName(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);

            if (!LootRuleHelpers.TryToFillRuleWithEnemyName(lootRule, payload, true))
                return;

            bool hasRetrievedChances = LootRuleHelpers.GetItemDropRateAndFillInRule(lootRule, payload);

            if(!hasRetrievedChances)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLootByEnemyName didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemId).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemDropChance).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ListOfItemDropChances).key}! Cannot add loot!");
                return;
            }
            LootRuleHelpers.FillRuleWithEnvironmentConditions(lootRule, payload);

            bool hasIdExceptions = LootRuleHelpers.FillRuleWithIdExceptions(lootRule, payload);

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void AddLootByEnemyId(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);

            if (!LootRuleHelpers.TryToFillRuleWithEnemyId(lootRule, payload, true))
                return;

            bool hasRetrievedChances = LootRuleHelpers.GetItemDropRateAndFillInRule(lootRule, payload);

            if(!hasRetrievedChances)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLootByEnemyId didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemId).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemDropChance).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ListOfItemDropChances).key}! Cannot add loot!");
                return;
            }
            LootRuleHelpers.FillRuleWithEnvironmentConditions(lootRule, payload);

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void AddLootForUniques(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);

            bool hasRetrievedChances = LootRuleHelpers.GetItemDropRateAndFillInRule(lootRule, payload);

            if(!hasRetrievedChances)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLootForUniques didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemId).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ItemDropChance).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.ListOfItemDropChances).key}! Cannot add loot!");
                return;
            }
            LootRuleHelpers.FillRuleWithEnvironmentConditions(lootRule, payload);
            bool isSetForUnique = LootRuleHelpers.FillRuleForStrongEnemyTypes(lootRule, payload);

            if (!isSetForUnique)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@AddLootForUniques didn't receive " +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForBosses).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForBossesPawns).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForStoryBosses).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForUniqueArenaBosses).key}/" +
                    $"{EventRegistryParamsHelper.Get(EventRegistryParams.IsForUniqueEnemies).key}! Cannot add loot!");
                return;
            }

            bool hasExceptions = LootRuleHelpers.FillRuleWithExceptions(lootRule, payload);

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void LoadLootsXml(EventPayload payload)
        {
            if (payload == null) return;

            (string key, Type type, string description) xmlFilePathParameter = EventRegistryParamsHelper.Get(EventRegistryParams.LoadLootsXmlFilePath);
            string lootsXmlFilePath = payload.Get<string>(xmlFilePathParameter.key, null);

            if(string.IsNullOrEmpty(lootsXmlFilePath))
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@LoadLootsXml didn't receive {xmlFilePathParameter.key} variable! Cannot add custom loots!");
                return;
            }

            LootRulesSerializer.Instance.LoadCustomLoots(lootsXmlFilePath);
        }

        public static void StoreLootsToXml(EventPayload payload)
        {
            if (payload == null) return;

            (string key, Type type, string description) xmlFilePathParameter = EventRegistryParamsHelper.Get(EventRegistryParams.StoreLootsXmlFilePath);
            string lootsXmlFilePath = payload.Get<string>(xmlFilePathParameter.key, null);

            if(string.IsNullOrEmpty(lootsXmlFilePath))
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string xmlFilePath = Path.Combine(LootRulesSerializer.Instance.configPath, "LootRules-" + timestamp + ".xml");
                OutwardLootManager.LogSL($"EventBusSubscriber@StoreLootsToXml didn't receive {xmlFilePathParameter.key} variable! For output path will use: \"{xmlFilePath}\"!");

                LootRulesSerializer.Instance.SaveLootRulesToXml(xmlFilePath, LootRuleRegistryManager.Instance.lootRules);
            }
            else
                LootRulesSerializer.Instance.SaveLootRulesToXml(lootsXmlFilePath, LootRuleRegistryManager.Instance.lootRules);
        }

        public static void AddLootToContainer(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);
            lootRule.TargetKind = Apply.LootTargetKind.ItemContainer;
            lootRule.ContainerUid = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerUid).key, null);
            lootRule.ContainerItemId = payload.Get<int?>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerItemId).key, null);
            lootRule.ContainerNameContains = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerNameContains).key, null);
            lootRule.ContainerSpecialType = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerSpecialType).key, null);

            if (string.IsNullOrEmpty(lootRule.ContainerUid) && !lootRule.ContainerItemId.HasValue && string.IsNullOrEmpty(lootRule.ContainerNameContains) && string.IsNullOrEmpty(lootRule.ContainerSpecialType))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@AddLootToContainer missing container selector (uid/itemId/name/specialType).");
                return;
            }

            bool hasRetrievedChances = LootRuleHelpers.GetItemDropRateAndFillInRule(lootRule, payload);
            if (!hasRetrievedChances)
            {
                OutwardLootManager.LogSL("EventBusSubscriber@AddLootToContainer missing item drop payload.");
                return;
            }

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void RemoveOriginalLoot(EventPayload payload)
        {
            if (payload == null) return;

            LootRule lootRule = new LootRule();
            LootRuleHelpers.TryToFillRuleWithId(lootRule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(lootRule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(lootRule, payload);
            LootRuleHelpers.TryToFillRemovalPolicy(lootRule, payload);

            if (lootRule.RemovalPolicy == null || !lootRule.RemovalPolicy.IsEnabled)
            {
                OutwardLootManager.LogSL("EventBusSubscriber@RemoveOriginalLoot missing removalMode/removalPercent.");
                return;
            }

            string targetType = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.TargetType).key, null);
            if (!string.IsNullOrEmpty(targetType) && Enum.TryParse(targetType, true, out Apply.LootTargetKind kind))
                lootRule.TargetKind = kind;

            lootRule.ContainerUid = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerUid).key, null);
            lootRule.ContainerItemId = payload.Get<int?>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerItemId).key, null);
            lootRule.ContainerNameContains = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerNameContains).key, null);
            lootRule.ContainerSpecialType = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.ContainerSpecialType).key, null);

            LootRuleHelpers.FillRuleWithEnvironmentConditions(lootRule, payload);
            LootRuleHelpers.FillRuleForStrongEnemyTypes(lootRule, payload);
            LootRuleHelpers.TryToFillRuleWithEnemyName(lootRule, payload);
            LootRuleHelpers.TryToFillRuleWithEnemyId(lootRule, payload);
            LootRuleHelpers.FillRuleWithExceptions(lootRule, payload);

            LootRuleRegistryManager.Instance.AppendLootRule(lootRule);
        }

        public static void ApplyLootToTargetByUid(EventPayload payload)
        {
            if (payload == null) return;

            string targetUid = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.TargetUid).key, null);
            string sourceId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.SourceId).key, null);
            string ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootId).key, null);
            string requestId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.RequestId).key, null);
            string targetType = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.TargetType).key, null);

            if (string.IsNullOrEmpty(targetUid))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@ApplyLootToTargetByUid missing targetUid.");
                return;
            }

            LootRule rule = new LootRule(ruleId ?? UID.Generate().Value);
            LootRuleHelpers.TryToFillRemovalPolicy(rule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(rule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(rule, payload);
            bool hasDrops = LootRuleHelpers.GetItemDropRateAndFillInRule(rule, payload);
            if (!hasDrops && (rule.RemovalPolicy == null || !rule.RemovalPolicy.IsEnabled))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@ApplyLootToTargetByUid missing drops/removal payload.");
                return;
            }

            Apply.LootApplyResult result = TargetedLootApplicator.ApplyByUid(targetUid, targetType, rule, sourceId);
            PublishResult(requestId, result);
        }

        public static void RemoveLootFromTargetByUid(EventPayload payload)
        {
            if (payload == null) return;

            string targetUid = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.TargetUid).key, null);
            string sourceId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.SourceId).key, null);
            string ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootId).key, null);
            string requestId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.RequestId).key, null);
            string targetType = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.TargetType).key, null);

            if (string.IsNullOrEmpty(targetUid))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@RemoveLootFromTargetByUid missing targetUid.");
                return;
            }

            LootRule rule = new LootRule(ruleId ?? UID.Generate().Value);
            LootRuleHelpers.TryToFillRemovalPolicy(rule, payload);
            LootRuleHelpers.TryToFillReductionPolicy(rule, payload);
            LootRuleHelpers.TryToFillIncreasePolicy(rule, payload);
            if (rule.RemovalPolicy == null || !rule.RemovalPolicy.IsEnabled)
            {
                OutwardLootManager.LogSL("EventBusSubscriber@RemoveLootFromTargetByUid missing removalMode/removalPercent.");
                return;
            }

            Apply.LootApplyResult result = TargetedLootApplicator.ApplyByUid(targetUid, targetType, rule, sourceId);
            PublishResult(requestId, result);
        }

        public static void SetLootReduction(EventPayload payload)
        {
            if (payload == null) return;
            string ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootId).key, null);
            if (string.IsNullOrEmpty(ruleId))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@SetLootReduction missing lootId.");
                return;
            }

            LootRule rule = LootRuleRegistryManager.Instance.GetRuleById(ruleId);
            if (rule == null)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@SetLootReduction rule '{ruleId}' not found.");
                return;
            }

            if (LootRuleHelpers.TryToFillReductionPolicy(rule, payload))
                OutwardLootManager.LogSL($"SetLootReduction: updated rule {ruleId} reduction={rule.ReductionPolicy.Percent}%.");
            else
                OutwardLootManager.LogSL("EventBusSubscriber@SetLootReduction missing reductionPercent.");
        }

        public static void SetLootIncrease(EventPayload payload)
        {
            if (payload == null) return;
            string ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootId).key, null);
            if (string.IsNullOrEmpty(ruleId))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@SetLootIncrease missing lootId.");
                return;
            }

            LootRule rule = LootRuleRegistryManager.Instance.GetRuleById(ruleId);
            if (rule == null)
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@SetLootIncrease rule '{ruleId}' not found.");
                return;
            }

            if (LootRuleHelpers.TryToFillIncreasePolicy(rule, payload))
                OutwardLootManager.LogSL($"SetLootIncrease: updated rule {ruleId} increase={rule.IncreasePolicy.Percent}% mode={rule.IncreasePolicy.Mode}.");
            else
                OutwardLootManager.LogSL("EventBusSubscriber@SetLootIncrease missing increasePercent.");
        }

        public static void RemoveLootRuleById(EventPayload payload)
        {
            if (payload == null) return;
            string ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootId).key, null);
            if (string.IsNullOrEmpty(ruleId))
                ruleId = payload.Get<string>(EventRegistryParamsHelper.Get(EventRegistryParams.LootRuleId).key, null);
            if (string.IsNullOrEmpty(ruleId))
            {
                OutwardLootManager.LogSL("EventBusSubscriber@RemoveLootRuleById missing lootId/lootRuleId.");
                return;
            }

            LootRule existing = LootRuleRegistryManager.Instance.GetRuleById(ruleId);
            if (existing == null)
            {
                OutwardLootManager.LogSL($"RemoveLootRuleById: rule '{ruleId}' not found (noop).");
                return;
            }

            LootRuleRegistryManager.Instance.RemoveLootRuleById(ruleId);
            OutwardLootManager.LogSL($"RemoveLootRuleById: removed rule '{ruleId}'.");
        }

        public static void ClearAppliedLootState(EventPayload payload)
        {
            // Clears in-memory idempotency state so direct-apply operations can be re-applied.
            // Optional future extension: target/source/rule filtering.
            LootApplyService.Instance.StateStore.Clear();
            OutwardLootManager.LogSL("ClearAppliedLootState: cleared in-memory applied loot state.");
        }

        public static void IncreaseLootChancesUniform(EventPayload payload)
        {
            if (payload == null) return;
            // force uniform mode
            var forced = new EventPayload();
            foreach (var kv in payload) forced[kv.Key] = kv.Value;
            forced[EventRegistryParamsHelper.Get(EventRegistryParams.IncreaseMode).key] = DropIncreaseMode.UniformScale.ToString();
            SetLootIncrease(forced);
        }

        private static void PublishResult(string requestId, Apply.LootApplyResult result)
        {
            if (result == null)
                return;

            OutwardLootManager.LogSL($"LootApplyResult op={result.Operation} ok={result.Success} target={result.TargetUid} kind={result.TargetKind} source={result.SourceId} rule={result.RuleId} added={result.AddedDrops} removed={result.RemovedItems} reason={result.Reason}");
            var p = new EventPayload
            {
                ["requestId"] = requestId,
                ["targetUid"] = result.TargetUid,
                ["targetType"] = result.TargetKind.ToString(),
                ["sourceId"] = result.SourceId,
                ["ruleId"] = result.RuleId,
                ["operation"] = result.Operation,
                ["success"] = result.Success,
                ["addedDrops"] = result.AddedDrops,
                ["removedItems"] = result.RemovedItems,
                ["reason"] = result.Reason
            };
            EventBus.Publish(OutwardLootManager.GUID, "LootManager@ApplyResult", p);
        }

        public static void FinishedSceneLoopAction(EventPayload payload)
        {
            if (payload == null) return;

            string actionId = payload.Get<string>("actionId", null);

            if(string.IsNullOrEmpty(actionId))
            {
                OutwardLootManager.LogSL($"EventBusSubscriber@FinishedSceneLoopAction didn't receive actionId variable!");
                return;
            }

            //not our action! Stop executing!
            if(SceneUniquesActionId != actionId)
                return;

            SceneLoopActionHelpers.FinishedAction();
        }
    }
}
