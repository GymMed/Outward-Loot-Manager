using HarmonyLib;
using System;

namespace OutwardLootManager.Patches
{
    [HarmonyPatch(typeof(SelfFilledItemContainer), nameof(SelfFilledItemContainer.GenerateContents))]
    public static class SelfFilledItemContainer_GenerateContents_Patch
    {
        static void Postfix(SelfFilledItemContainer __instance)
        {
            try
            {
                OutwardLootManager.ApplyContainerRules(__instance);
            }
            catch (Exception ex)
            {
                OutwardLootManager.LogMessage($"SelfFilledItemContainer@GenerateContents.Postfix failed: {ex.Message}");
            }
        }
    }
}
