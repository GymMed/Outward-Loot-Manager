using System;
using System.Collections.Generic;

namespace OutwardLootManager.Reduction
{
    public static class DropReductionPlanner
    {
        private enum Knob { RollMin, RollMax, EntryMin, EntryMax, Weight }

        private struct Slot
        {
            public Knob Knob;
            public int EntryIndex;
        }

        public static DropShape ApplyClone(DropShape baseShape, DropReductionPolicy policy)
        {
            if (baseShape == null) return null;
            DropShape shape = baseShape.Clone();
            if (policy == null || !policy.IsEnabled) return shape;

            Random rng = policy.RandomSeed.HasValue ? new Random(policy.RandomSeed.Value) : new Random();
            List<Slot> slots = BuildSlots(shape, policy);
            if (slots.Count == 0) return shape;

            int totalUnits = 0;
            for (int i = 0; i < slots.Count; i++) totalUnits += GetUnits(shape, slots[i]);
            int target = (int)Math.Round(totalUnits * (policy.ClampedPercent / 100f), MidpointRounding.AwayFromZero);
            if (target <= 0) return shape;

            // shuffle slots for random combination
            for (int i = slots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            int remaining = target;
            // multiple passes so we can consume more than 1 from a slot when needed
            int guard = 0;
            while (remaining > 0 && guard++ < 10000)
            {
                bool progressed = false;
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    Slot s = slots[i];
                    if (GetUnits(shape, s) <= 0) continue;
                    if (rng.NextDouble() > 0.5) continue; // randomness in distribution
                    if (ApplyOne(shape, s))
                    {
                        remaining--;
                        progressed = true;
                    }
                }
                if (!progressed)
                {
                    // deterministic fallback pass
                    for (int i = 0; i < slots.Count && remaining > 0; i++)
                    {
                        if (ApplyOne(shape, slots[i]))
                        {
                            remaining--;
                            progressed = true;
                        }
                    }
                    if (!progressed) break;
                }
            }

            Normalize(shape);
            return shape;
        }

        private static List<Slot> BuildSlots(DropShape shape, DropReductionPolicy policy)
        {
            var slots = new List<Slot>();
            if (policy.ReduceRollCount)
            {
                slots.Add(new Slot { Knob = Knob.RollMin, EntryIndex = -1 });
                slots.Add(new Slot { Knob = Knob.RollMax, EntryIndex = -1 });
            }
            for (int i = 0; i < shape.Entries.Count; i++)
            {
                if (policy.ReduceItemCounts)
                {
                    slots.Add(new Slot { Knob = Knob.EntryMin, EntryIndex = i });
                    slots.Add(new Slot { Knob = Knob.EntryMax, EntryIndex = i });
                }
                if (policy.ReduceWeights)
                    slots.Add(new Slot { Knob = Knob.Weight, EntryIndex = i });
            }
            return slots;
        }

        private static int GetUnits(DropShape shape, Slot s)
        {
            switch (s.Knob)
            {
                case Knob.RollMin: return Math.Max(0, shape.MinRolls);
                case Knob.RollMax: return Math.Max(0, shape.MaxRolls);
                case Knob.EntryMin: return s.EntryIndex >= 0 ? Math.Max(0, shape.Entries[s.EntryIndex].MinCount) : 0;
                case Knob.EntryMax: return s.EntryIndex >= 0 ? Math.Max(0, shape.Entries[s.EntryIndex].MaxCount) : 0;
                case Knob.Weight: return s.EntryIndex >= 0 ? Math.Max(0, shape.Entries[s.EntryIndex].DropChance) : 0;
                default: return 0;
            }
        }

        private static bool ApplyOne(DropShape shape, Slot s)
        {
            switch (s.Knob)
            {
                case Knob.RollMin:
                    if (shape.MinRolls > 0) { shape.MinRolls--; return true; }
                    return false;
                case Knob.RollMax:
                    if (shape.MaxRolls > 0 && shape.MaxRolls > shape.MinRolls) { shape.MaxRolls--; return true; }
                    if (shape.MaxRolls > 0 && shape.MinRolls == 0) { shape.MaxRolls--; return true; }
                    return false;
                case Knob.EntryMin:
                    var emin = shape.Entries[s.EntryIndex];
                    if (emin.MinCount > 0) { emin.MinCount--; return true; }
                    return false;
                case Knob.EntryMax:
                    var emax = shape.Entries[s.EntryIndex];
                    if (emax.MaxCount > 0 && emax.MaxCount > emax.MinCount) { emax.MaxCount--; return true; }
                    if (emax.MaxCount > 0 && emax.MinCount == 0) { emax.MaxCount--; return true; }
                    return false;
                case Knob.Weight:
                    var ew = shape.Entries[s.EntryIndex];
                    if (ew.DropChance > 0) { ew.DropChance--; return true; }
                    return false;
                default: return false;
            }
        }

        private static void Normalize(DropShape shape)
        {
            if (shape.MinRolls < 0) shape.MinRolls = 0;
            if (shape.MaxRolls < shape.MinRolls) shape.MaxRolls = shape.MinRolls;
            foreach (var e in shape.Entries)
            {
                if (e.MinCount < 0) e.MinCount = 0;
                if (e.MaxCount < e.MinCount) e.MaxCount = e.MinCount;
                if (e.DropChance < 0) e.DropChance = 0;
            }
        }
    }
}
