using HarmonyLib;
using OutwardLootManager.Managers;

namespace OutwardLootManager.Patches
{
    [HarmonyPatch(typeof(ResourcesPrefabManager), nameof(ResourcesPrefabManager.Load))]
    public static class ResourcesPrefabManager_Load_Patch
    {
        static void Postfix(ResourcesPrefabManager __instance)
        {
#if DEBUG
            // provide class and method separated by @ for easier live debugging
            OutwardLootManager.LogSL("ResourcesPrefabManager@Load called!");
#endif
            LootRulesSerializer.Instance.LoadPlayerCustomLoots();
            //EventBusPublisher.SendEnchantmentDescriptions();
            //SceneLoopActionHelpers.StartSceneTesting();
        }
    }
}
