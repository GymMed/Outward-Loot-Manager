using OutwardLootManager.Reduction;
using OutwardLootManager.Removal;
using System;
using System.Collections.Generic;

namespace OutwardLootManager.Tests
{
    internal static class Program
    {
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (!cond)
            {
                Console.WriteLine("FAIL: " + name);
                _failed++;
                return;
            }
            Console.WriteLine("PASS: " + name);
        }

        static int Main()
        {
            var candidates = new List<RemovalCandidate<string>>();
            for (int i = 0; i < 10; i++) candidates.Add(new RemovalCandidate<string>("i" + i, 1f, "i" + i));

            var p3 = new RemovalPolicy { Mode = RemovalMode.ItemCountPercent, Percent = 50f, RandomSeed = 1 };
            var r3 = RemovalSelection.Select(candidates, p3);
            Assert(r3.Count == 5, "count percent 50% of 10 = 5");

            var p2 = new RemovalPolicy { Mode = RemovalMode.ChanceBudgetPercent, Percent = 50f, RandomSeed = 2 };
            var r2 = RemovalSelection.Select(candidates, p2);
            Assert(r2.Count >= 4 && r2.Count <= 6, "chance budget ~50%");

            var p0 = new RemovalPolicy { Mode = RemovalMode.ItemCountPercent, Percent = 0f, RandomSeed = 1 };
            Assert(RemovalSelection.Select(candidates, p0).Count == 0, "0% removes none");

            var p100 = new RemovalPolicy { Mode = RemovalMode.ItemCountPercent, Percent = 100f, RandomSeed = 1 };
            Assert(RemovalSelection.Select(candidates, p100).Count == 10, "100% removes all");

            var ppi = new RemovalPolicy { Mode = RemovalMode.PerItemChance, Percent = 100f, RandomSeed = 1 };
            Assert(RemovalSelection.Select(candidates, ppi).Count == 10, "per-item 100% removes all");

            // Reduction: 2-4 (sum 6) @50% => sum 3 => 1-2
            var shape = new DropShape { MinRolls = 1, MaxRolls = 1 };
            shape.Entries.Add(new DropShapeEntry { ItemId = 1, DropChance = 100, MinCount = 2, MaxCount = 4 });
            var reduced = DropReductionPlanner.ApplyClone(shape, new DropReductionPolicy { Percent = 50f, RandomSeed = 1, ReduceRollCount = false, ReduceWeights = false, ReduceItemCounts = true });
            Assert(reduced.Entries[0].MinCount + reduced.Entries[0].MaxCount == 3, "2-4 @50% count sum becomes 3");
            Assert(reduced.Entries[0].MinCount == 1 && reduced.Entries[0].MaxCount == 2, "2-4 @50% becomes 1-2");
            Assert(shape.Entries[0].MinCount == 2 && shape.Entries[0].MaxCount == 4, "base shape unchanged");

            // Increase uniform scale: 10 -> 15 at 50%
            var upShape = new DropShape { MinRolls = 1, MaxRolls = 1 };
            upShape.Entries.Add(new DropShapeEntry { ItemId = 1, DropChance = 10, MinCount = 1, MaxCount = 1 });
            upShape.Entries.Add(new DropShapeEntry { ItemId = 2, DropChance = 20, MinCount = 1, MaxCount = 1 });
            var up = DropIncreasePlanner.ApplyClone(upShape, new DropIncreasePolicy { Percent = 50f, Mode = DropIncreaseMode.UniformScale });
            Assert(up.Entries[0].DropChance == 15 && up.Entries[1].DropChance == 30, "uniform scale +50% keeps proportions");
            Assert(upShape.Entries[0].DropChance == 10, "uniform scale base unchanged");

            // Increase random budget: total weight increases by ~50%
            var rbShape = new DropShape { MinRolls = 1, MaxRolls = 1 };
            rbShape.Entries.Add(new DropShapeEntry { ItemId = 1, DropChance = 10, MinCount = 1, MaxCount = 1 });
            rbShape.Entries.Add(new DropShapeEntry { ItemId = 2, DropChance = 10, MinCount = 1, MaxCount = 1 });
            var rb = DropIncreasePlanner.ApplyClone(rbShape, new DropIncreasePolicy { Percent = 50f, Mode = DropIncreaseMode.RandomBudget, RandomSeed = 2 });
            int baseTotal = rbShape.Entries[0].DropChance + rbShape.Entries[1].DropChance;
            int newTotal = rb.Entries[0].DropChance + rb.Entries[1].DropChance;
            Assert(newTotal == baseTotal + 10, "random budget +50% adds expected total units");

            Console.WriteLine(_failed == 0 ? "ALL TESTS PASSED" : ("FAILED: " + _failed));
            return _failed == 0 ? 0 : 1;
        }
    }
}
