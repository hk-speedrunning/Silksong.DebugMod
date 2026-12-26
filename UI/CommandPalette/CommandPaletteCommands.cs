using DebugMod.Fights;
using DebugMod.Helpers;
using DebugMod.SaveStates;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DebugMod.UI.CommandPalette;

public static class CommandPaletteCommands
{
    public static void Initialize()
    {
        CommandPaletteRegistry registry = DebugMod.CommandPaletteRegistry;

        foreach (var category in DebugMod.bindActions.Values.GroupBy(action => action.Category))
        {
            registry.RegisterSubmenu(
                () => Localization.Get(category.Key),
                () => category.Where(action => !action.IsHeld)
                    .Select(action => new CommandPaletteItem.ActionItem(action.LocalizeName, action.Invoke))
            );
        }

        registry.RegisterSubmenu(() => Localization.Get("FIGHTS_CHOOSEBOSS"), () => Fights(BossFightList.All));
        registry.RegisterSubmenu(() => Localization.Get("FIGHTS_CHOOSEARENA"), () => Fights(ArenaFightList.All));
        registry.RegisterSubmenu(() => Localization.Get("COMMANDPALETTE_SAVESTATE_FILES"), FileSavestates);
        registry.RegisterSubmenu(() => Localization.Get("COMMANDPALETTE_WARP"), TeleportPoints);
    }

    #region Teleport

    private static readonly Lazy<Dictionary<string, List<string>>> scenesByArea =
        new(() => JsonUtil.Deserialize<Dictionary<string, List<string>>>("DebugMod.Resources.scenes_by_area.jsonc"));

    private static readonly string[] sceneBlacklist = [
        "Bellway_Centipede_additive",
        "Greymoor_08_caravan",
        "Aqueduct_05_caravan"
    ];

    private static IEnumerable<CommandPaletteItem> TeleportPoints()
    {
        Dictionary<string, SceneTeleportMap.SceneInfo> teleportMap = SceneTeleportMap.GetTeleportMap();
        if (teleportMap == null) yield break;

        HashSet<string> uncategorizedScenes = [..teleportMap.Keys];

        foreach ((string area, List<string> scenes) in scenesByArea.Value)
        {
            List<string> toAdd = [.. scenes.Where(teleportMap.ContainsKey)];
            if (toAdd.Count == 0) continue;
            
            foreach (string scene in toAdd)
            {
                if (!uncategorizedScenes.Contains(scene)) { continue; }
                uncategorizedScenes.Remove(scene);
            }
            
            yield return new CommandPaletteItem.SubmenuItem(area, () => scenes.Select(scene =>
                new CommandPaletteItem.SubmenuItem(
                    scene,
                    () => teleportMap[scene].TransitionGates.OrderBy(g => g).Select(gate =>
                        new CommandPaletteItem.ActionItem(gate, () => GameManager.instance.StartCoroutine(Teleport(scene, gate)))),
                    searchChildren: false
                )));
        }
        
        foreach (string scene in sceneBlacklist) uncategorizedScenes.Remove(scene);
        uncategorizedScenes.RemoveWhere(scene => teleportMap[scene].TransitionGates.Count == 0);
        
        // When a DLC releases, accept any scenes we don't yet know about to remain searchable
        if (uncategorizedScenes.Count > 0)
        {
            uncategorizedScenes = [.. uncategorizedScenes.OrderBy(scene => scene)];
            
            DebugMod.LogDebug($"Uncategorized scenes found: [{string.Join(", ", uncategorizedScenes)}]"); 
            
            yield return new CommandPaletteItem.SubmenuItem("Uncategorized", () => uncategorizedScenes.Select(scene =>
                new CommandPaletteItem.SubmenuItem(
                    scene,
                    () => teleportMap[scene].TransitionGates.OrderBy(g => g).Select(gate =>
                        new CommandPaletteItem.ActionItem(gate, () => GameManager.instance.StartCoroutine(Teleport(scene, gate)))),
                    searchChildren: false
            )));
        }
    }

    private static IEnumerator Teleport(string scene, string gate)
    {
        if (UIManager.instance.uiState.ToString() == "PAUSED")
            yield return GameManager.instance.PauseGameToggle(false);

        GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
        {
            SceneName = scene,
            EntryGateName = gate,
        });
    }

    #endregion

    #region Fights

    private static IEnumerable<CommandPaletteItem> Fights(IEnumerable<Fight> fights) =>
        fights.Select(fight => new CommandPaletteItem.ActionItem(fight.Name, () => FightManager.Start(fight)));

    #endregion

    #region Savestates

    private static IEnumerable<CommandPaletteItem> FileSavestates()
    {
        foreach (SaveState state in SaveStateManager.AllSavestates)
        {
            SaveState snapshot = new() { data = state.data.DeepCopy() };
            yield return new CommandPaletteItem.ActionItem(state.ToString(), () =>
            {
                SaveStateManager.SetQuickState(snapshot);
                SaveStateManager.LoadState(SaveStateManager.GetQuickState());
            });
        }
    }

    #endregion
}
