using EntityFinder.Core;
using System;

namespace OutwardLootManager.Utility.Enums
{
    public enum BossCategories
    {
        Story,
        Arena,
        Pawn
    }

    public struct BossID
    {
        public BossCategories Category;
        public EnemyIdentityGroup EnemyData;
        public Enum EnumValue;

        public BossID(BossCategories category, EnemyIdentityGroup data, Enum enumValue = null)
        {
            Category = category;
            EnemyData = data;
            EnumValue = enumValue;
        }

        public override string ToString()
        {
            string enemiesData = "";

            if (EnemyData?.Identities != null)
            {
                foreach (EnemyIdentity enemy in EnemyData.Identities)
                {
                    enemiesData += $"Name {enemy.DisplayName} Id {enemy.Id} enum {EnumValue}";
                }
            }

            return $"{Category}:{enemiesData}";
        }
    }
}
