using System;
using System.Collections.Generic;

namespace OutwardLootManager.Reduction
{
    public static class DropIncreasePlanner
    {
        private enum Knob { RollMin, RollMax, EntryMin, EntryMax, Weight }
        private struct Slot { public Knob Knob; public int EntryIndex; }

        public static DropShape ApplyClone(DropShape baseShape, DropIncreasePolicy policy)
        {
            if (baseShape == null) return null;
            DropShape shape = baseShape.Clone();
            if (policy == null || !policy.IsEnabled) return shape;

            if (policy.Mode == DropIncreaseMode.UniformScale)
            {
                ApplyUniformScale(shape, policy);
                Normalize(shape);
                return shape;
            }

            ApplyRandomBudget(shape, policy);
            Normalize(shape);
            return shape;
        }

        private static void ApplyUniformScale(DropShape shape, DropIncreasePolicy policy)
        {
            float factor = 1f + (policy.ClampedPercent / 100f);
            if (policy.AffectRollCount)
            {
                shape.MinRolls = Scale(shape.MinRolls, factor);
                shape.MaxRolls = Scale(shape.MaxRolls, factor);
            }

            for (int i = 0; i < shape.Entries.Count; i++)
            {
                var e = shape.Entries[i];
                if (policy.AffectWeights)
                    e.DropChance = Scale(e.DropChance, factor);
                if (policy.AffectItemCounts)
                {
                    e.MinCount = Scale(e.MinCount, factor);
                    e.MaxCount = Scale(e.MaxCount, factor);
                }
            }
        }

        private static int Scale(int value, float factor)
        {
            if (value <= 0) return value;
            int scaled = (int)Math.Round(value * factor, MidpointRounding.AwayFromZero);
            if (scaled < value) scaled = value; // ensure increase when percent > 0
            return scaled;
        }

        private static void ApplyRandomBudget(DropShape shape, DropIncreasePolicy policy)
        {
            Random rng = policy.RandomSeed.HasValue ? new Random(policy.RandomSeed.Value) : new Random();
            List<Slot> slots = BuildSlots(shape, policy);
            if (slots.Count == 0) return;

            int totalUnits = 0;
            for (int i = 0; i < slots.Count; i++) totalUnits += Math.Max(1, GetUnits(shape, slots[i])); // at least 1 so we can add
            int target = (int)Math.Round(totalUnits * (policy.ClampedPercent / 100f), MidpointRounding.AwayFromZero);
            if (target <= 0) return;

            for (int i = slots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (slots[i], slots[j]) = (slots[j], slots[i]); }

            int remaining = target;
            int guard = 0;
            while (remaining > 0 && guard++ < 100000)
            {
                bool progressed = false;
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    if (rng.NextDouble() > 0.5) continue;
                    AddOne(shape, slots[i]);
                    remaining--;
                    progressed = true;
                }
                if (!progressed)
                {
                    for (int i = 0; i < slots.Count && remaining > 0; i++)
                    {
                        AddOne(shape, slots[i]);
                        remaining--;
                        progressed = true;
                    }
                    if (!progressed) break;
                }
            }
        }

        private static List<Slot> BuildSlots(DropShape shape, DropIncreasePolicy policy)
        {
            var slots = new List<Slot>();
            if (policy.AffectRollCount)
            {
                slots.Add(new Slot { Knob = Knob.RollMin, EntryIndex = -1 });
                slots.Add(new Slot { Knob = Knob.RollMax, EntryIndex = -1 });
            }
            for (int i = 0; i < shape.Entries.Count; i++)
            {
                if (policy.AffectItemCounts)
                {
                    slots.Add(new Slot { Knob = Knob.EntryMin, EntryIndex = i });
                    slots.Add(new Slot { Knob = Knob.EntryMax, EntryIndex = i });
                }
                if (policy.AffectWeights)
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

        private static void AddOne(DropShape shape, Slot s)
        {
            switch (s.Knob)
            {
                case Knob.RollMin: shape.MinRolls++; break;
                case Knob.RollMax: shape.MaxRolls++; break;
                case Knob.EntryMin: shape.Entries[s.EntryIndex].MinCount++; break;
                case Knob.EntryMax: shape.Entries[s.EntryIndex].MaxCount++; break;
                case Knob.Weight: shape.Entries[s.EntryIndex].DropChance++; break;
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
