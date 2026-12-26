using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SideLoader;
using OutwardModsCommunicator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.IO;
using OutwardModsCommunicator.EventBus;
using OutwardLootManager.Events;
using OutwardLootManager.Managers;
using OutwardLootManager.Drop;
using OutwardLootManager.Apply;
using OutwardLootManager.Targeting;
using OutwardLootManager.Utility.Helpers.Static;
using OutwardLootManager.Utility.Enums;
using EntityFinder.Core.Containers;
using UnityEngine;

namespace OutwardLootManager
{
    [BepInPlugin(GUID, NAME, VERSION)]
    [BepInDependency(EntityFinder.EntityFinderPlugin.GUID, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(OutwardModsCommunicator.OMC.GUID, BepInDependency.DependencyFlags.SoftDependency)]
    public class OutwardLootManager : BaseUnityPlugin
    {
        // Choose a GUID for your project. Change "myname" and "mymodpack".
        public const string GUID = "gymmed.loot_manager";
        // Choose a NAME for your project, generally the same as your Assembly Name.
        public const string NAME = "Loot Manager";
        // Increment the VERSION when you release a new version of your mod.
        public const string VERSION = "0.1.0";

        public const string EVENT_BUS_ALL_GUID = "gymmed.loot_manager_*";

        // Choose prefix for log messages for quicker search and readablity
        public static string prefix = "[Loot-Manager]";

        internal static ManualLogSource Log;

        // If you need settings, define them like so:
        //public static ConfigEntry<bool> ExampleConfig;

        // Awake is called when your plugin is created. Use this to set up your mod.
        internal void Awake()
        {
            Log = this.Logger;
            LogMessage($"Hello world from {NAME} {VERSION}!");

            // Any config settings you define should be set up like this:
            //ExampleConfig = Config.Bind("ExampleCategory", "ExampleSetting", false, "This is an example setting.");

            // Harmony is for patching methods. If you're not patching anything, you can comment-out or delete this line.
            new Harmony(GUID).PatchAll();

            EventBusRegister.RegisterEvents();
            EventBusSubscriber.AddSubscribers();
        }

        public static void AddNewItemDrops(LootableOnDeath lootableOnDeath, bool _loadedDead)
        {
            try
            {
                List<LootRule> lootRules = LootRuleRegistryManager.Instance.GetMatchingRules(lootableOnDeath.Character);

                if (lootRules.Count < 1)
                    return;

                if(
                    _loadedDead && 
                    lootableOnDeath.m_lootDroppers != null &&
                    EnemyTargetingService.Instance.IsBoss(lootableOnDeath.Character) && 
                    !LootManager.Instance.HasDrops(lootableOnDeath)
                )
                {
                    if (lootableOnDeath.Character?.Inventory?.Pouch == null)
                        return;

                    ItemContainer pouch = lootableOnDeath.Character.Inventory.Pouch;

                    // delete not our included items because some boss just carries epic gear that is later on either way given as a reward
                    if (!pouch.IsEmpty)
                        pouch.ClearPouch();

                    foreach (Dropable drop in lootableOnDeath.m_lootDroppers)
                    {
                        drop.GenerateContents(lootableOnDeath.Character.Inventory.Pouch);
                    }
                }

                foreach (LootRule lootRule in lootRules)
                {
                    // Apply via service so reduction/idempotent behavior is consistent.
                    LootApplyService.Instance.ApplyRuleToCharacter(lootableOnDeath, new LootRule(lootRule.id)
                    {
                        itemDropRate = lootRule.itemDropRate,
                        RemovalPolicy = null, // removal handled in postfix after generation
                        ReductionPolicy = lootRule.ReductionPolicy,
                        IncreasePolicy = lootRule.IncreasePolicy
                    }, lootRule.id);
                }
            }
            catch(Exception ex)
            {
                LogMessage($"LootManager@AddNewItemDrops We encountered a problem: \"{ex.Message}\"!");
            }
        }

        // Update is called once per frame. Use this only if needed.
        // You also have all other MonoBehaviour methods available (OnGUI, etc)
        internal void Update()
        {
        }

        //  Log message with prefix
        public static void LogMessage(string message)
        {
            Log.LogMessage($"{OutwardLootManager.prefix} {message}");
        }

        // Log message through side loader, helps to see it
        // if you are using UnityExplorer and want to see live logs
        public static void LogSL(string message)
        {
            SL.Log($"{OutwardLootManager.prefix} {message}");
        }

        // Gets mod dll location
        public static string GetProjectLocation()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        internal static void ApplyContainerRules(ItemContainer container)
        {
            if (container == null)
                return;

            foreach (LootRule rule in LootRuleRegistryManager.Instance.lootRules.ToList())
            {
                if (rule == null || rule.TargetKind != LootTargetKind.ItemContainer)
                    continue;
                if (!MatchesContainerRule(container, rule))
                    continue;

                LootApplyService.Instance.ApplyRuleToContainer(container, rule, rule.id, useIdempotencyStore: false);
            }
        }

        internal static bool MatchesContainerRule(ItemContainer container, LootRule rule)
        {
            return EnemyTargetingService.Instance.MatchesContainer(container, rule);
        }
    }
}
