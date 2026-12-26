using EntityFinder.Core;
using EntityFinder.Core.Abstractions;

namespace OutwardLootManager.Targeting
{
    /// <summary>
    /// Outward-specific area-family resolver adapter. Keeps game API usage at the boundary.
    /// </summary>
    public sealed class OutwardAreaFamilyResolver : IAreaFamilyResolver
    {
        public bool IsCurrentAreaInFamily(EnemyContext context, string areaFamilyName)
        {
            if (context == null || string.IsNullOrEmpty(areaFamilyName))
                return false;

            AreaFamily activeFamily = ResolveActiveFamily(context);
            if (activeFamily == null)
                return false;

            return string.Equals(activeFamily.FamilyName, areaFamilyName, System.StringComparison.OrdinalIgnoreCase);
        }

        public static AreaFamily ResolveActiveFamily(EnemyContext context)
        {
            // Prefer explicit scene name from context; fall back to SceneManagerHelper.
            string sceneName = context != null ? context.SceneName : string.Empty;
            if (string.IsNullOrEmpty(sceneName))
                sceneName = SceneManagerHelper.ActiveSceneName;

            if (!string.IsNullOrEmpty(sceneName))
            {
                foreach (AreaFamily areaFamily in AreaManager.AreaFamilies)
                {
                    if (areaFamily?.FamilyKeywords == null)
                        continue;

                    foreach (string keyword in areaFamily.FamilyKeywords)
                    {
                        if (!string.IsNullOrEmpty(keyword) && sceneName.Contains(keyword))
                            return areaFamily;
                    }
                }
            }

            // Fallback: match current area by name/id against known family keywords.
            foreach (AreaFamily areaFamily in AreaManager.AreaFamilies)
            {
                if (areaFamily?.FamilyKeywords == null)
                    continue;

                foreach (string keyword in areaFamily.FamilyKeywords)
                {
                    if (string.IsNullOrEmpty(keyword))
                        continue;

                    if (!string.IsNullOrEmpty(context?.CurrentAreaName) && context.CurrentAreaName.Contains(keyword))
                        return areaFamily;
                }
            }

            return null;
        }
    }
}
