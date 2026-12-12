using System.Text.RegularExpressions;

namespace DebugMod.Helpers;

public static class VersionHelper
{
    public static readonly string GameVersion;
    public static readonly int Major;
    public static readonly int Minor;
    public static readonly int Revision;

    static VersionHelper()
    {
        GameVersion = Constants.GetConstantValue<string>("GAME_VERSION");

        Match match = Regex.Match(GameVersion, @"^(\d+)\.(\d+)\.(\d+)");
        Major = int.Parse(match.Groups[1].Value);
        Minor = int.Parse(match.Groups[2].Value);
        Revision = int.Parse(match.Groups[3].Value);
    }

    public static bool SeaOfSorrow => Minor >= 1;
}