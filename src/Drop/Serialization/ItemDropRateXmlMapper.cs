using OutwardLootManager.Drop;
using System.Collections.Generic;

namespace OutwardLootManager.Drop.Serialization
{
    /// <summary>
    /// Pure mapping between runtime drop-rate objects and XML DTOs.
    /// Null-safe and symmetric to support drop-less (removal-only) rules.
    /// </summary>
    public static class ItemDropRateXmlMapper
    {
        public static ItemDropRateSerializable ToSerializable(ItemDropRate rate)
        {
            if (rate == null)
                return null;

            ItemDropRateSerializable dto = new ItemDropRateSerializable
            {
                Drops = new List<ItemDropChanceSerializable>(),
                EmptyDropChance = rate.EmptyDropChance,
                MaxDiceValue = rate.MaxDiceValue,
                MinDrops = rate.MinNumberOfDrops,
                MaxDrops = rate.MaxNumberOfDrops,
                CalculateChangeRequired = rate.CalculateChangeRequired
            };

            if (rate.ListItemDropChance == null)
                return dto;

            foreach (ItemDropChance drop in rate.ListItemDropChance)
            {
                if (drop == null)
                    continue;

                dto.Drops.Add(new ItemDropChanceSerializable
                {
                    ItemID = drop.ItemID,
                    DropChance = drop.DropChance,
                    ChanceReduction = drop.ChanceReduction,
                    MinDropCount = drop.MinDropCount,
                    MaxDropCount = drop.MaxDropCount,
                    MinDiceRollValue = drop.MinDiceRollValue,
                    MaxDiceRollValue = drop.MaxDiceRollValue
                });
            }

            return dto;
        }

        public static ItemDropRate FromSerializable(ItemDropRateSerializable dto)
        {
            if (dto == null)
                return null;

            List<ItemDropChance> drops = new List<ItemDropChance>();
            if (dto.Drops != null)
            {
                foreach (ItemDropChanceSerializable d in dto.Drops)
                {
                    if (d == null)
                        continue;

                    drops.Add(new ItemDropChance
                    {
                        ItemID = d.ItemID,
                        DropChance = d.DropChance,
                        ChanceReduction = d.ChanceReduction,
                        MinDropCount = d.MinDropCount,
                        MaxDropCount = d.MaxDropCount,
                        MinDiceRollValue = d.MinDiceRollValue,
                        MaxDiceRollValue = d.MaxDiceRollValue
                    });
                }
            }

            ItemDropRate rate = new ItemDropRate(drops)
            {
                EmptyDropChance = dto.EmptyDropChance,
                MaxDiceValue = dto.MaxDiceValue,
                MinNumberOfDrops = dto.MinDrops,
                MaxNumberOfDrops = dto.MaxDrops,
                CalculateChangeRequired = dto.CalculateChangeRequired
            };

            return rate;
        }
    }
}
