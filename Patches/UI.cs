using DebugMod.Fights;
using DebugMod.Hitbox;
using DebugMod.MonoBehaviours;
using DebugMod.UI.Canvas;
using HarmonyLib;
using InControl;
using System.Linq;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    #region canvas

    [HarmonyPatch(typeof(HollowKnightInputModule), nameof(HollowKnightInputModule.ProcessMove))]
    [HarmonyPrefix]
    private static void Prefix(HollowKnightInputModule __instance, ref bool __state)
    {
        __state = __instance.focusOnMouseHover;
        if (CanvasTextField.AnyFieldFocused) __instance.focusOnMouseHover = false;
    }

    [HarmonyPatch(typeof(HollowKnightInputModule), nameof(HollowKnightInputModule.ProcessMove))]
    [HarmonyPostfix]
    private static void Postfix(HollowKnightInputModule __instance, ref bool __state)
    {
        __instance.focusOnMouseHover = __state;
    }

    [HarmonyPatch(typeof(InputHandler), nameof(InputHandler.SetCursorVisible))]
    [HarmonyPrefix]
    private static void SetCursorVisible(ref bool value)
    {
        if (DebugMod.settings.ShowCursorWhileUnpaused || FightMenu.ShowsCursor)
        {
            UIManager.instance.inputModule.allowMouseInput = true;
            value = true;
        }
    }

    #endregion

    #region hitboxes

    [HarmonyPatch(typeof(PlayMakerUnity2DProxy), nameof(PlayMakerUnity2DProxy.Start))]
    [HarmonyPostfix]
    private static void PlayMakerUnity2DProxy_Start(PlayMakerUnity2DProxy __instance)
    {
        if (HitboxRender.Instance != null)
        {
            HitboxRender.Instance.UpdateHitbox(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(DamageHero), nameof(DamageHero.OnEnable))]
    [HarmonyPrefix]
    private static void DamageHeroEnabled(DamageHero __instance)
    {
        if (!HitboxRender.Instance) return;
        HitboxRender.Instance.UpdateHitbox(__instance.gameObject);
    }

    // tk2d adds colliders at runtime once a sprite frame has collision data

    [HarmonyPatch(typeof(tk2dBaseSprite), nameof(tk2dBaseSprite.UpdateCollider))]
    [HarmonyPatch(typeof(tk2dBaseSprite), nameof(tk2dBaseSprite.CreateCollider))]
    [HarmonyPrefix]
    private static void Tk2DColliderPrefix(tk2dBaseSprite __instance, out int __state)
    {
        __state = Tk2DColliderCount(__instance);
    }

    [HarmonyPatch(typeof(tk2dBaseSprite), nameof(tk2dBaseSprite.UpdateCollider))]
    [HarmonyPatch(typeof(tk2dBaseSprite), nameof(tk2dBaseSprite.CreateCollider))]
    [HarmonyPostfix]
    private static void Tk2DColliderPostfix(tk2dBaseSprite __instance, int __state)
    {
        if (!HitboxRender.Instance || Tk2DColliderCount(__instance) == __state) return;
        HitboxRender.Instance.UpdateHitbox(__instance.gameObject);
    }

    private static int Tk2DColliderCount(tk2dBaseSprite sprite) =>
        (sprite.boxCollider2D ? 1 : 0) + sprite.polygonCollider2D.Count(c => c) + sprite.edgeCollider2D.Count(c => c);

    #endregion

    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.Start))]
    [HarmonyPostfix]
    private static void HealthManager_Start(HealthManager __instance)
    {
        if (!__instance.GetComponent<EnemyHandle>())
        {
            __instance.gameObject.AddComponent<EnemyHandle>();
        }
    }
}