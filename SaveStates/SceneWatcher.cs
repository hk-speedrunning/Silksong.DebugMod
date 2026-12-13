using HarmonyLib;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using USceneManager = UnityEngine.SceneManagement.SceneManager;

namespace DebugMod.SaveStates;

public static class SceneWatcher
{
    private static List<LoadedSceneInfo> scenes;
    public static ReadOnlyCollection<LoadedSceneInfo> LoadedScenes => scenes.AsReadOnly();

    private static Dictionary<Scene, int> scenesWithManager;

    private static void AddScene(Scene scene, LoadSceneMode mode, bool checkSceneManager = true)
    {
        if (mode == LoadSceneMode.Single)
            scenes.Clear();

        LoadedSceneInfo d = new(scene);
        scenes.Add(d);

        if (checkSceneManager && Object.FindObjectsByType<CustomSceneManager>(FindObjectsSortMode.None)
                .Any(m => m.gameObject.scene == scene))
        {
            scenesWithManager.TryAdd(scene, d.id);
        }
    }

    public static void Init()
    {
        scenesWithManager = new();
        scenes = new();

        for (int i = 0; i < USceneManager.sceneCount; i++)
            AddScene(USceneManager.GetSceneAt(i), LoadSceneMode.Additive, false);

        USceneManager.sceneLoaded += OnSceneLoaded;
        USceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    public static void Unload()
    {
        USceneManager.sceneLoaded -= OnSceneLoaded;
        USceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AddScene(scene, mode);

    private static void OnSceneUnloaded(Scene s)
    {
        var index = scenes.FindIndex(d => d.name == s.name);
        if (index == -1) return;
        scenes.RemoveAt(index);
    }

    internal static void OnSceneStart(Scene scene)
    {
        if (scenesWithManager == null || !scenesWithManager.ContainsKey(scene))
            return;

        int id = scenesWithManager[scene];
        LoadedSceneInfo lsi = scenes.FirstOrDefault(i => i.id == id);
        scenesWithManager.Remove(scene);

        if (lsi != null)
            lsi.activeSceneWhenLoaded = GameManager.instance.sceneName;
    }

    public class LoadedSceneInfo
    {
        private static int counter = 0;
        public static LoadedSceneInfo activeInfo;

        public readonly string name;
        public string activeSceneWhenLoaded { get; internal set; }
        public readonly int id;

        public readonly Scene? sceneObject;

        public LoadedSceneInfo(string name, string activeSceneName)
        {
            this.name = name;
            this.id = counter++;
            this.activeSceneWhenLoaded = activeSceneName;
        }

        public LoadedSceneInfo(Scene scene) : this(scene.name, scene.name)
        {
            this.sceneObject = scene;
        }

        public void LoadHook()
        {
            activeInfo = this;
            GameManager.instance.OnFinishedSceneTransition += FinishedSceneTransitionHook;
        }

        private void FinishedSceneTransitionHook()
        {
            GameManager.instance.OnFinishedSceneTransition -= FinishedSceneTransitionHook;
            activeInfo = null;
        }
    }
}
