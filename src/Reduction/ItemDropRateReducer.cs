using OutwardLootManager.Drop;
using System.Collections.Generic;

namespace OutwardLootManager.Reduction
{
    public static class ItemDropRateReducer
    {
        public static ItemDropRate ApplyClone(ItemDropRate baseRate, DropReductionPolicy policy)
        {
            if (baseRate == null) return null;
            if (policy == null || !policy.IsEnabled) return baseRate;

            DropShape shape = ToShape(baseRate);
            DropShape reduced = DropReductionPlanner.ApplyClone(shape, policy);
            return FromShape(reduced, baseRate);
        }

        public static ItemDropRate ApplyClone(ItemDropRate baseRate, DropReductionPolicy reductionPolicy, DropIncreasePolicy increasePolicy)
        {
            if (baseRate == null) return null;
            if ((reductionPolicy == null || !reductionPolicy.IsEnabled) && (increasePolicy == null || !increasePolicy.IsEnabled))
                return baseRate;

            DropShape shape = ToShape(baseRate);
            if (reductionPolicy != null && reductionPolicy.IsEnabled)
                shape = DropReductionPlanner.ApplyClone(shape, reductionPolicy);
            if (increasePolicy != null && increasePolicy.IsEnabled)
                shape = DropIncreasePlanner.ApplyClone(shape, increasePolicy);
            return FromShape(shape, baseRate);
        }

        public static DropShape ToShape(ItemDropRate rate)
        {
            var shape = new DropShape
            {
                MinRolls = rate.MinNumberOfDrops,
                MaxRolls = rate.MaxNumberOfDrops,
                EmptyDropChance = rate.EmptyDropChance,
                MaxDiceValue = rate.MaxDiceValue
            };

            if (rate.ListItemDropChance != null)
            {
                foreach (ItemDropChance c in rate.ListItemDropChance)
                {
                    if (c == null) continue;
                    shape.Entries.Add(new DropShapeEntry
                    {
                        ItemId = c.ItemID,
                        DropChance = c.DropChance,
                        MinCount = c.MinDropCount,
                        MaxCount = c.MaxDropCount
                    });
                }
            }

            return shape;
        }

        public static ItemDropRate FromShape(DropShape shape, ItemDropRate template)
        {
            List<ItemDropChance> list = new List<ItemDropChance>();
            if (shape?.Entries != null)
            {
                foreach (DropShapeEntry e in shape.Entries)
                {
                    list.Add(new ItemDropChance
                    {
                        ItemID = e.ItemId,
                        DropChance = e.DropChance,
                        MinDropCount = e.MinCount,
                        MaxDropCount = e.MaxCount
                    });
                }
            }

            var rate = new ItemDropRate(list);
            rate.MinNumberOfDrops = shape?.MinRolls ?? template.MinNumberOfDrops;
            rate.MaxNumberOfDrops = shape?.MaxRolls ?? template.MaxNumberOfDrops;
            rate.EmptyDropChance = shape?.EmptyDropChance ?? template.EmptyDropChance;
            rate.MaxDiceValue = shape?.MaxDiceValue ?? template.MaxDiceValue;
            // Keep calculate=true so Outward recalcs dice ranges after our weight edits.
            rate.CalculateChangeRequired = true;
            return rate;
        }
    }
}
