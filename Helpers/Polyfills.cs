using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DebugMod.Helpers;

#nullable enable

internal static class Polyfills
{
    // This method doesn't exist on earlier patches, so we need to indirect calls to only when this exists.
    private static void SafeAutoEquip(ToolCrest crest, bool markTemp, bool removeTools)
        => ToolItemManager.AutoEquip(crest, markTemp, removeTools);

    // Rewritten ToolItemManager.AutoEquip() for game versions where it doesn't exist
    internal static void AutoEquipCrest(ToolCrest crest, bool removeTools)
    {
        if (VersionHelper.SeaOfSorrow) // Shortcut for post-SoS, where we always have a TC impl
        {
            SafeAutoEquip(crest, false, removeTools);
            return;
        }
        if (!crest) crest = ToolItemManager.GetCrestByName(PlayerData.instance.PreviousCrestID);
        if (!crest) crest = ToolItemManager.GetAllCrests().FirstOrDefault(c => c.IsVisible);
        if (!crest) return;

        if (crest.name != PlayerData.instance.CurrentCrestID)
        {
            PlayerData.instance.PreviousCrestID = PlayerData.instance.CurrentCrestID;
        }

        ToolItemManager.SetEquippedCrest(crest.name);
        PlayerData.instance.IsCurrentCrestTemp = false;

        if (removeTools)
        {
            List<string> equips = [];
            for (int i = 0; i < crest.Slots.Length; i++)
            {
                equips.Add("");
            }

            ToolItemManager.SetEquippedTools(crest.name, equips);
        }

        ToolItemManager.SendEquippedChangedEvent();
    }

    private static readonly MethodInfo hcDieMethod = typeof(HeroController).GetMethod(nameof(HeroController.Die), BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly bool hcDieTakesBool = hcDieMethod.GetParameters()[1].ParameterType == typeof(bool);
    /// <summary>
    /// 1.0 -> 1.1: Die now takes enum DeathTypes as second parameter, not bool.
    /// </summary>
    internal static void HeroController_Die()
    {
        IEnumerator coro = (IEnumerator)hcDieMethod.Invoke(HeroController.instance, [false, hcDieTakesBool ? false : 0]);
        HeroController.instance.StartCoroutine(coro);
    }

    private static readonly MethodInfo exitedWaterMethod = typeof(HeroWaterController).GetMethod(nameof(HeroWaterController.ExitedWater), BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly bool exitedWaterHasExtraArg = exitedWaterMethod.GetParameters().Length > 1;
    /// <summary>
    /// 1.0 -> 1.1: ExitedWater now takes additional arg toIdle.
    /// </summary>
    internal static void HeroWaterController_ExitedWater(HeroWaterController instance)
    {
        exitedWaterMethod.Invoke(instance, exitedWaterHasExtraArg ? [true, false] : [true]);
    }

    private static readonly FieldInfo? heroWcInsideRegionField = typeof(HeroWaterController)
        .GetField(nameof(HeroWaterController.insideRegion), BindingFlags.NonPublic | BindingFlags.Instance);
    extension(HeroWaterController instance)
    {
        /// <summary>
        /// 1.0 -> 1.1: Field renamed
        /// </summary>
        public SurfaceWaterRegion? SafeInsideRegion => heroWcInsideRegionField?.GetValue(instance) as SurfaceWaterRegion;
    }

    private static readonly FieldInfo mapCacheSceneNameField = typeof(GameMap.ZoneInfo.MapCache).GetField("sceneName") ??
                                                               typeof(GameMap.ZoneInfo.MapCache).GetField("SceneName");
    extension(GameMap.ZoneInfo.MapCache mapCache)
    {
        /// <summary>
        /// 1.0 -> 1.1: Field renamed
        /// </summary>
        public string SafeSceneName => (string)mapCacheSceneNameField.GetValue(mapCache);
    }

    private static readonly FieldInfo pauseCapturedHeroBodyField = typeof(GameManager).GetField(nameof(GameManager.pauseCapturedHeroBody), BindingFlags.NonPublic | BindingFlags.Instance);
    extension(GameManager gm)
    {
        /// <summary>
        /// Controls unpausing restoring a stored position & velocity on 1.1+.
        /// </summary>
        public bool SafePauseCapturedHero
        {
            get => (bool)pauseCapturedHeroBodyField.GetValue(gm);
            set => pauseCapturedHeroBodyField.SetValue(gm, false);
        }
    }
}