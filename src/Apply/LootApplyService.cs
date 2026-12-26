using OutwardLootManager.Drop;
using OutwardLootManager.Managers;
using OutwardLootManager.Reduction;
using OutwardLootManager.Removal;
using OutwardLootManager.Tracking;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace OutwardLootManager.Apply
{
    public sealed class LootApplyService
    {
        private static LootApplyService _instance;
        public static LootApplyService Instance => _instance ??= new LootApplyService();

        public IAppliedLootStateStore StateStore { get; } = new InMemoryAppliedLootStateStore();

        private LootApplyService() { }

        public static string BuildApplyKey(string operation, string targetUid, string sourceId, string ruleId)
        {
            return $"{operation}|{targetUid ?? string.Empty}|{sourceId ?? string.Empty}|{ruleId ?? string.Empty}";
        }

        public LootApplyResult ApplyDropsToCharacter(LootableOnDeath lootableOnDeath, ItemDropRate dropRate, string sourceId = "", string ruleId = "", bool allowDuplicate = false, DropReductionPolicy reductionPolicy = null, DropIncreasePolicy increasePolicy = null)
        {
            LootApplyResult result = new LootApplyResult
            {
                Operation = "AddDrops",
                TargetKind = LootTargetKind.EnemyCharacter,
                TargetUid = lootableOnDeath?.Character != null ? lootableOnDeath.Character.UID.Value : string.Empty,
                SourceId = sourceId ?? string.Empty,
                RuleId = ruleId ?? string.Empty
            };

            if (lootableOnDeath == null || dropRate == null)
            {
                result.Reason = "Missing target or dropRate.";
                return result;
            }

            string key = BuildApplyKey(result.Operation, result.TargetUid, result.SourceId, result.RuleId);
            if (!allowDuplicate && !string.IsNullOrEmpty(sourceId) && StateStore.Has(key))
            {
                result.Success = true;
                result.Reason = "Skipped duplicate (idempotent).";
                return result;
            }

            ItemDropRate effectiveRate = ItemDropRateReducer.ApplyClone(dropRate, reductionPolicy, increasePolicy) ?? dropRate;
            LootManager.Instance.AddLootToLootableOnDeath(lootableOnDeath, effectiveRate);
            if (!string.IsNullOrEmpty(sourceId))
                StateStore.Mark(key);

            result.Success = true;
            result.AddedDrops = 1;
            result.Reason = "Applied.";
            return result;
        }

        public LootApplyResult ApplyDropsToContainer(ItemContainer container, ItemDropRate dropRate, string sourceId = "", string ruleId = "", bool allowDuplicate = false, DropReductionPolicy reductionPolicy = null, DropIncreasePolicy increasePolicy = null)
        {
            LootApplyResult result = new LootApplyResult
            {
                Operation = "AddDrops",
                TargetKind = LootTargetKind.ItemContainer,
                TargetUid = container?.UID ?? string.Empty,
                SourceId = sourceId ?? string.Empty,
                RuleId = ruleId ?? string.Empty
            };

            if (container == null || dropRate == null)
            {
                result.Reason = "Missing target or dropRate.";
                return result;
            }

            string key = BuildApplyKey(result.Operation, result.TargetUid, result.SourceId, result.RuleId);
            if (!allowDuplicate && !string.IsNullOrEmpty(sourceId) && StateStore.Has(key))
            {
                result.Success = true;
                result.Reason = "Skipped duplicate (idempotent).";
                return result;
            }

            ItemDropRate effectiveRate = ItemDropRateReducer.ApplyClone(dropRate, reductionPolicy, increasePolicy) ?? dropRate;
            bool added = TryAddDropTableToContainer(container, effectiveRate, sourceId, ruleId);
            if (!added)
            {
                result.Reason = "Failed to attach drop table.";
                return result;
            }

            if (!string.IsNullOrEmpty(sourceId))
                StateStore.Mark(key);

            result.Success = true;
            result.AddedDrops = 1;
            result.Reason = "Applied.";
            return result;
        }

        public LootApplyResult RemoveItemsFromContainer(ItemContainer container, RemovalPolicy policy, string sourceId = "", string ruleId = "")
        {
            LootApplyResult result = new LootApplyResult
            {
                Operation = "RemoveOriginalLoot",
                TargetKind = LootTargetKind.ItemContainer,
                TargetUid = container?.UID ?? string.Empty,
                SourceId = sourceId ?? string.Empty,
                RuleId = ruleId ?? string.Empty
            };

            if (container == null || policy == null || !policy.IsEnabled)
            {
                result.Reason = "Missing target or removal policy.";
                return result;
            }

            string key = BuildApplyKey(result.Operation, result.TargetUid, result.SourceId, result.RuleId);
            if (!string.IsNullOrEmpty(sourceId) && StateStore.Has(key))
            {
                result.Success = true;
                result.Reason = "Skipped duplicate (idempotent).";
                return result;
            }

            List<Item> items = SafeGetContainedItems(container);
            List<RemovalCandidate<Item>> candidates = new List<RemovalCandidate<Item>>(items.Count);
            foreach (Item item in items)
            {
                if (item == null)
                    continue;
                candidates.Add(new RemovalCandidate<Item>(item.UID, 1f, item));
            }

            IReadOnlyList<Item> toRemove = RemovalSelection.Select(candidates, policy);
            int removed = 0;
            foreach (Item item in toRemove)
            {
                if (item == null)
                    continue;
                try
                {
                    if (container.RemoveItem(item))
                    {
                        TryDestroyItem(item);
                        removed++;
                    }
                }
                catch (Exception ex)
                {
                    OutwardLootManager.LogMessage($"LootApplyService@RemoveItemsFromContainer failed for item {item.ItemID}: {ex.Message}");
                }
            }

            if (!string.IsNullOrEmpty(sourceId))
                StateStore.Mark(key);

            result.Success = true;
            result.RemovedItems = removed;
            result.Reason = "Applied.";
            return result;
        }

        public LootApplyResult ApplyRuleToContainer(ItemContainer container, LootRule rule, string sourceId = "", bool useIdempotencyStore = true)
        {
            LootApplyResult aggregate = new LootApplyResult
            {
                Operation = "ApplyRule",
                TargetKind = LootTargetKind.ItemContainer,
                TargetUid = container?.UID ?? string.Empty,
                SourceId = sourceId ?? rule?.id ?? string.Empty,
                RuleId = rule?.id ?? string.Empty
            };

            if (container == null || rule == null)
            {
                aggregate.Reason = "Missing target or rule.";
                return aggregate;
            }

            string effectiveSource = string.IsNullOrEmpty(sourceId) ? rule.id : sourceId;

            if (rule.RemovalPolicy != null && rule.RemovalPolicy.IsEnabled)
            {
                LootApplyResult removeResult = RemoveItemsFromContainer(container, rule.RemovalPolicy, useIdempotencyStore ? effectiveSource : string.Empty, rule.id);
                aggregate.RemovedItems += removeResult.RemovedItems;
                aggregate.Success = aggregate.Success || removeResult.Success;
                aggregate.Reason = removeResult.Reason;
            }

            if (rule.itemDropRate != null && rule.itemDropRate.ListItemDropChance != null && rule.itemDropRate.ListItemDropChance.Count > 0)
            {
                bool allowDuplicate = !useIdempotencyStore;
                if (!useIdempotencyStore && HasInstanceMarker(container, effectiveSource, rule.id))
                {
                    aggregate.Success = true;
                    aggregate.Reason = "Skipped duplicate (instance marker).";
                }
                else
                {
                    LootApplyResult addResult = ApplyDropsToContainer(container, rule.itemDropRate, useIdempotencyStore ? effectiveSource : string.Empty, rule.id, allowDuplicate, rule.ReductionPolicy, rule.IncreasePolicy);
                    aggregate.AddedDrops += addResult.AddedDrops;
                    aggregate.Success = aggregate.Success || addResult.Success;
                    aggregate.Reason = addResult.Reason;

                    if (!useIdempotencyStore && addResult.Success)
                        MarkInstance(container, effectiveSource, rule.id);
                }
            }

            if (!aggregate.Success)
                aggregate.Reason = "No operation performed.";

            return aggregate;
        }

        public LootApplyResult ApplyRuleToCharacter(LootableOnDeath lootableOnDeath, LootRule rule, string sourceId = "")
        {
            LootApplyResult aggregate = new LootApplyResult
            {
                Operation = "ApplyRule",
                TargetKind = LootTargetKind.EnemyCharacter,
                TargetUid = lootableOnDeath?.Character != null ? lootableOnDeath.Character.UID.Value : string.Empty,
                SourceId = sourceId ?? rule?.id ?? string.Empty,
                RuleId = rule?.id ?? string.Empty
            };

            if (lootableOnDeath == null || rule == null)
            {
                aggregate.Reason = "Missing target or rule.";
                return aggregate;
            }

            string effectiveSource = string.IsNullOrEmpty(sourceId) ? rule.id : sourceId;

            if (rule.RemovalPolicy != null && rule.RemovalPolicy.IsEnabled)
            {
                ItemContainer pouch = lootableOnDeath.Character?.Inventory?.Pouch;
                if (pouch != null)
                {
                    LootApplyResult removeResult = RemoveItemsFromContainer(pouch, rule.RemovalPolicy, effectiveSource, rule.id);
                    aggregate.RemovedItems += removeResult.RemovedItems;
                    aggregate.Success = aggregate.Success || removeResult.Success;
                    aggregate.Reason = removeResult.Reason;
                }
            }

            if (rule.itemDropRate != null && rule.itemDropRate.ListItemDropChance != null && rule.itemDropRate.ListItemDropChance.Count > 0)
            {
                LootApplyResult addResult = ApplyDropsToCharacter(lootableOnDeath, rule.itemDropRate, effectiveSource, rule.id, false, rule.ReductionPolicy, rule.IncreasePolicy);
                aggregate.AddedDrops += addResult.AddedDrops;
                aggregate.Success = aggregate.Success || addResult.Success;
                aggregate.Reason = addResult.Reason;
            }

            if (!aggregate.Success)
                aggregate.Reason = "No operation performed.";

            return aggregate;
        }

        private bool TryAddDropTableToContainer(ItemContainer container, ItemDropRate dropRate, string sourceId, string ruleId)
        {
            try
            {
                Transform holder = container.transform.Find("DropTables");
                if (holder == null)
                {
                    GameObject dropTablesObj = new GameObject("DropTables");
                    dropTablesObj.transform.SetParent(container.transform);
                    holder = dropTablesObj.transform;
                }

                string suffix = string.IsNullOrEmpty(ruleId) ? Guid.NewGuid().ToString("N") : ruleId;
                string sourcePart = string.IsNullOrEmpty(sourceId) ? "nosrc" : sourceId;
                string uid = $"{container.UID}_LM_{sourcePart}_{suffix}";

                GameObject dropObj = new GameObject("LootManager_" + uid);
                dropObj.transform.SetParent(holder, false);

                Dropable drop = dropObj.AddComponent<Dropable>();
                drop.m_targetContainer = container;
                drop.m_uid = uid;

                // Register in SelfFilledItemContainer.m_drops when available (protected field).
                TryRegisterDropOnSelfFilledContainer(container, drop);

                DropTable dropTable = dropObj.AddComponent<DropTable>();
                dropTable.UID = uid;
                dropTable.MinNumberOfDrops = dropRate.MinNumberOfDrops;
                dropTable.MaxNumberOfDrops = dropRate.MaxNumberOfDrops;
                dropTable.m_itemDrops = dropRate.ListItemDropChance;
                dropTable.m_emptyDropChance = dropRate.EmptyDropChance;
                dropTable.m_dropAmount = new SimpleRandomChance();
                dropTable.m_calculateChangeRequired = dropRate.CalculateChangeRequired;
                dropTable.m_maxDiceValue = dropRate.MaxDiceValue;

                drop.Start();
                dropTable.Start();

                // Generate immediately so it works for direct-apply and for already-generated containers.
                drop.GenerateContents(container);
                return true;
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogMessage($"LootApplyService@TryAddDropTableToContainer failed: {ex.Message}");
                return false;
            }
        }

        private static void TryRegisterDropOnSelfFilledContainer(ItemContainer container, Dropable drop)
        {
            try
            {
                FieldInfo dropsField = container.GetType().GetField("m_drops", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (dropsField == null)
                    return;

                object value = dropsField.GetValue(container);
                if (value is IList list && !list.Contains(drop))
                    list.Add(drop);
            }
            catch
            {
                // Non-fatal: direct GenerateContents already performed.
            }
        }

        private static List<Item> SafeGetContainedItems(ItemContainer container)
        {
            try
            {
                return container.GetContainedItems()?.Where(i => i != null).ToList() ?? new List<Item>();
            }
            catch
            {
                return new List<Item>();
            }
        }

        private static void TryDestroyItem(Item item)
        {
            try
            {
                if (ItemManager.Instance != null)
                    ItemManager.Instance.DestroyItem(item.UID);
            }
            catch
            {
                // best effort
            }
        }

        private static string InstanceMarkerName(string sourceId, string ruleId) => $"LM_APPLIED_{sourceId}_{ruleId}";

        private static bool HasInstanceMarker(ItemContainer container, string sourceId, string ruleId)
        {
            if (container == null) return false;
            Transform t = container.transform.Find(InstanceMarkerName(sourceId, ruleId));
            return t != null;
        }

        private static void MarkInstance(ItemContainer container, string sourceId, string ruleId)
        {
            if (container == null || HasInstanceMarker(container, sourceId, ruleId)) return;
            GameObject go = new GameObject(InstanceMarkerName(sourceId, ruleId));
            go.transform.SetParent(container.transform, false);
        }
    }
}
