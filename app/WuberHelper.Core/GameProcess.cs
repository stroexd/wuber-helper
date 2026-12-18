using System.Diagnostics;

namespace WuberHelper.Core;

public static class GameProcess
{
    // Exact names only: other programs, such as addon managers, also start with "Wow".
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Wow", "Wow-64", "WowB", "WowT", "WowClassic", "WowClassicB", "WowClassicT"
    };

    // Under Wine the name keeps its ".exe", and a long one comes as the whole Windows path.
    public static bool IsGameName(string processName)
    {
        string name = processName[(processName.LastIndexOfAny(['\\', '/']) + 1)..];
        return Names.Contains(name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name);
    }

    /// <summary>
    /// Each game running under Wine: the Windows path Wine gives it in place of the program name, and the prefix it
    /// runs in (null: the default one). Of any other program only that name is read.
    /// </summary>
    public static List<(string? Prefix, string ExePath)> RunningUnderWine(string proc = "/proc")
    {
        List<(string? Prefix, string ExePath)> games = [];
        if (!Directory.Exists(proc)) return games;
        foreach (string dir in Directory.EnumerateDirectories(proc))
        {
            try
            {
                string exe = File.ReadAllText(Path.Combine(dir, "cmdline")).Split('\0')[0];
                if (!IsGameName(exe)) continue;
                string? prefix = File.ReadAllText(Path.Combine(dir, "environ")).Split('\0')
                    .FirstOrDefault(v => v.StartsWith("WINEPREFIX=", StringComparison.Ordinal))?["WINEPREFIX=".Length..];
                games.Add((string.IsNullOrEmpty(prefix) ? null : prefix, exe));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Not a process, gone already, or another user's.
            }
        }
        return games;
    }

    /// <summary>True when a World of Warcraft process exists. Only process names are looked at.</summary>
    public static bool IsRunning()
    {
        bool found = false;
        foreach (Process p in Process.GetProcesses())
        {
            using (p)
            {
                try { found = found || IsGameName(p.ProcessName); }
                catch (InvalidOperationException) { }
            }
        }
        return found;
    }
}
