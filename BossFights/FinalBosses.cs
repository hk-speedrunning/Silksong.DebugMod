using DebugMod.Helpers;
using UnityEngine;

namespace DebugMod.BossFights;

/// <summary>
/// Undoes what the endings of Grand Mother Silk and Lost Lace do to objects which outlive the arena.
/// The game never cleans this up, since it goes back to the menu afterwards.
/// </summary>
internal static class FinalBosses
{
    /// <summary>Changes nothing if no ending has started</summary>
    public static void CleanUp()
    {
        GameCameras cameras = GameCameras.instance;

        cameras.cameraTarget.SetSuperJump(false, 0f);

        Transform dummy = HeroController.instance.transform.Find("Hornet Dummy");
        if (dummy) Object.Destroy(dummy.gameObject);

        Transform hud = cameras.hudCanvasSlideOut.transform;
        Transform spool = hud.Find("Thread/Spool");
        spool.gameObject.LocateMyFSM("Animate").FsmVariables.FindFsmGameObject("Superjump Halo").Value.SetActive(false);
        cameras.silkSpool.usingSilk.Clear();

        PlayMakerFSM bindOrb = spool.Find("Bind Orb").gameObject.LocateMyFSM("Display");
        bool evolved = bindOrb.FsmVariables.FindFsmGameObject("Evolved").Value.activeSelf;
        if (!evolved && bindOrb.ActiveStateName != "Add Event Registers") return;

        foreach (string name in (string[])["Health", "Extras", "Tool Icons", "Delivery Icon"])
        {
            hud.Find(name).gameObject.SetActive(true);
        }

        Transform thread = spool.Find("Thread Spool/Parent");
        thread.Find("Tool Flea Egg HUD").gameObject.SetActive(true);
        thread.Find("Active/Cap L").GetComponent<tk2dSpriteAnimator>().Play("Cap Idle");
        thread.Find("Active/Cap R").GetComponent<tk2dSpriteAnimator>().Play("Cap Idle");
        bindOrb.SetState("Init");

        PlayMakerFSM extender = thread.Find("Extender Tool").gameObject.LocateMyFSM("Animation");
        extender.FsmVariables.FindFsmBool("Silk Death Active").Value = false;
        extender.enabled = true;
        extender.SetState("Pause");
    }
}