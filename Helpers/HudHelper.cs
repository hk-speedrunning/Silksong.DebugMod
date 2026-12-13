using UnityEngine;

namespace DebugMod.Helpers;

public static class HudHelper
{
    public static void RefreshMasks()
    {
        Transform hudCanvas = GameCameras.instance.hudCanvasSlideOut.transform;

        // The health object might be inactive if we are loading from a save state
        GameObject health = null;
        for (int i = 0; i < hudCanvas.childCount; i++)
        {
            GameObject child = hudCanvas.GetChild(i).gameObject;
            if (child.name == "Health")
            {
                health = child;
                break;
            }
        }

        health.LocateMyFSM("Low Health FX").FsmVariables.FindFsmGameObject("Health 1").Value.transform.localPosition =
            health.LocateMyFSM("Low Health FX").FsmVariables.FindFsmVector3("H1 Initial Pos").Value;
        health.LocateMyFSM("Low Health FX").SetState("Check Health");

        foreach (PlayMakerFSM fsm in health.GetComponentsInChildren<PlayMakerFSM>())
        {
            if (fsm.FsmName == "health_display")
            {
                // Fixes issues on Sea of Sorrow
                fsm.enabled = true;

                if (fsm.gameObject.activeSelf)
                {
                    fsm.fsm.OnEnable();
                }
                else
                {
                    fsm.gameObject.SetActive(true);
                }

                fsm.FsmVariables.FindFsmBool("Initialised").Value = true;
                fsm.FsmVariables.FindFsmBool("Skip HUD Frame Wait").Value = true;
                fsm.SetState("Check Max HP");
            }
        }
    }

    public static void RefreshSpool()
    {
        SilkSpool spool = GameCameras.instance.silkSpool;
        spool.usingSilk.RemoveAll(x => x != SilkSpool.SilkUsingFlags.Normal);
        spool.DrawSpool();

        Transform parent = spool.activeParent.transform.parent;
        GameObject fleaEgg = null;
        for (int i = 0; i < parent.childCount; i++)
        {
            GameObject child = parent.GetChild(i).gameObject;
            if (child.name == "Tool Flea Egg HUD")
            {
                fleaEgg = child;
                break;
            }
        }

        // Loading save states breaks this FSM for some reason
        fleaEgg.GetComponent<SpriteRenderer>().enabled = ToolItemManager.GetToolByName("Flea Charm").IsEquippedHud;

        HeroController.instance.hasSilkSpoolAppeared = true;
    }
}