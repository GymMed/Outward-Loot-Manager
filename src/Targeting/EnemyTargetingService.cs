using EntityFinder.Core;
using EntityFinder.Core.Abstractions;
using EntityFinder.Core.Containers;
using EntityFinder.GameData.Enemies;
using OutwardLootManager.Drop;
using System;
using System.Collections.Generic;

namespace OutwardLootManager.Targeting
{
    /// <summary>
    /// OLM composition root for enemy targeting.
    /// Reuses EntityFinder library for matching/registry and its built-in enemy catalog for known boss/pawn/unique data.
    /// </summary>
    public sealed class EnemyTargetingService
    {
        private static EnemyTargetingService _instance;
        public static EnemyTargetingService Instance => _instance ??= new EnemyTargetingService();

        public EnemyRegistry Registry { get; }
        public IEnemyCategoryResolver CategoryResolver { get; }
        public IAreaFamilyResolver AreaFamilyResolver { get; }
        public EnemyMatcher Matcher { get; }
        public ContainerMatcher ContainerMatcher { get; }

        private EnemyTargetingService()
        {
            // Library owns dataset definitions; OLM reuses the catalog (no duplicated dataset in OLM).
            Registry = OutwardEnemyCatalog.CreateRegistry();
            CategoryResolver = new EnemyRegistryCategoryResolver(Registry);
            AreaFamilyResolver = new OutwardAreaFamilyResolver();
            Matcher = new EnemyMatcher(CategoryResolver, AreaFamilyResolver, EnemyMatchOptions.OlmCompatible());
            ContainerMatcher = new ContainerMatcher(ContainerMatchOptions.OlmCompatible());
        }

        public EnemyContext BuildContext(Character character)
        {
            return EnemyContextFactory.FromCharacter(character);
        }

        public bool Matches(Character character, EnemyTargetRule rule)
        {
            EnemyContext context = BuildContext(character);
            return context != null && Matcher.Matches(context, rule);
        }

        public bool Matches(EnemyContext context, EnemyTargetRule rule)
        {
            return Matcher.Matches(context, rule);
        }

        public bool IsBoss(Character character)
        {
            EnemyContext context = BuildContext(character);
            return context != null && CategoryResolver.IsInCategory(context, EnemyCategories.Boss);
        }

        public bool IsBoss(EnemyContext context)
        {
            return CategoryResolver.IsInCategory(context, EnemyCategories.Boss);
        }

        public bool IsInCategory(Character character, string category)
        {
            EnemyContext context = BuildContext(character);
            return context != null && CategoryResolver.IsInCategory(context, category);
        }

        public bool IsKnown(EnemyContext context)
        {
            return CategoryResolver.IsKnown(context);
        }

        public string GetRegistryKey(Character character)
        {
            return EnemyRegistry.BuildKey(BuildContext(character));
        }

        public ContainerContext BuildContainerContext(ItemContainer container)
        {
            return ContainerContextFactory.FromItemContainer(container);
        }

        public bool MatchesContainer(ItemContainer container, LootRule rule)
        {
            if (container == null || rule == null)
                return false;
            return ContainerMatcher.Matches(BuildContainerContext(container), rule.ToContainerTargetRule());
        }

        public IReadOnlyList<LootRule> GetMatchingLootRules(Character character, IEnumerable<LootRule> rules)
        {
            List<LootRule> output = new List<LootRule>();
            if (character == null || rules == null)
                return output;

            EnemyContext context = BuildContext(character);
            if (context == null)
                return output;

            foreach (LootRule rule in rules)
            {
                if (rule?.Target != null && Matcher.Matches(context, rule.Target))
                    output.Add(rule);
            }

            return output;
        }
    }
}
