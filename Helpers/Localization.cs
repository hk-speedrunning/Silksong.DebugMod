using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace DebugMod.Helpers;

internal static class Localization
{
    private static readonly List<string> sheets = [$"Mods.{DebugMod.Id}"];
    private static Dictionary<string, string> fallbackSheet;

    internal static Dictionary<string, string> FallbackSheet
    {
        get
        {
            if (fallbackSheet == null)
            {
                LoadFallbackSheet();
            }

            return fallbackSheet ?? [];
        }
    }

    private static void LoadFallbackSheet()
    {
        // Assemblies hot reloaded by the Modding API have no location
        string location = typeof(DebugMod).Assembly.Location;
        if (string.IsNullOrEmpty(location))
        {
            return;
        }

        try
        {
            string path = Path.Combine(Path.GetDirectoryName(location), "languages", "en.json");
            Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(File.ReadAllText(path));

            fallbackSheet = [];
            foreach (KeyValuePair<string, object> pair in dictionary)
            {
                fallbackSheet.Add(pair.Key, (string)pair.Value);
            }
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Could not load fallback sheet: {e}");
            fallbackSheet = [];
        }
    }

    internal static string Get(string key)
    {
        // TODO(port): backport I18N for HK, until then only the english fallback sheet is used

        if (FallbackSheet.TryGetValue(key, out string value))
        {
            return value;
        }

        DebugMod.LogError($"'{key}' is not a valid key in the language sheet.");
        return key;
    }

    internal static void AddSheet(string sheet)
    {
        sheets.Add(sheet);
    }
}