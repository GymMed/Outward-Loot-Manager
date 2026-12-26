using System;
using System.Collections.Generic;

namespace OutwardLootManager.Reduction
{
    public sealed class DropShapeEntry
    {
        public int ItemId { get; set; }
        public int DropChance { get; set; }
        public int MinCount { get; set; }
        public int MaxCount { get; set; }
    }

    public sealed class DropShape
    {
        public int MinRolls { get; set; }
        public int MaxRolls { get; set; }
        public int EmptyDropChance { get; set; }
        public int MaxDiceValue { get; set; }
        public List<DropShapeEntry> Entries { get; set; } = new List<DropShapeEntry>();

        public DropShape Clone()
        {
            var copy = new DropShape
            {
                MinRolls = MinRolls,
                MaxRolls = MaxRolls,
                EmptyDropChance = EmptyDropChance,
                MaxDiceValue = MaxDiceValue
            };
            foreach (var e in Entries)
            {
                copy.Entries.Add(new DropShapeEntry
                {
                    ItemId = e.ItemId,
                    DropChance = e.DropChance,
                    MinCount = e.MinCount,
                    MaxCount = e.MaxCount
                });
            }
            return copy;
        }
    }
}
