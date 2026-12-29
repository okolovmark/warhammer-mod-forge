using Microsoft.Win32; using System.Text.Json;
namespace Forge;

/// <summary>Where things are on this machine. forge.local.json (ignored by git) overrides what is found by itself.</summary>
public static class Paths {
    static string root; static Dictionary<string, string> local;
    public static string Root { get {
        if (root != null) return root;
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
            for (var d = new DirectoryInfo(start); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "forge.cmd"))) return root = d.FullName;
        throw new ForgeException("no forge.cmd above " + AppContext.BaseDirectory); } }
    static string Local(string key) {
        if (local == null) { var f = Path.Combine(Root, "forge.local.json"); local = File.Exists(f) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f)) : new(); }
        return local.TryGetValue(key, out var v) && v != "" ? v : null; }
    static string steam;
    static string Library { get {   // the Steam library that holds the game
        if (steam != null) return steam;
        var s = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string ?? @"C:\Program Files (x86)\Steam";
        var libs = new List<string> { s }; var vdf = Path.Combine(s, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf)) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        return steam = libs.FirstOrDefault(l => Directory.Exists(Path.Combine(l, "steamapps", "common", GameName))) ?? s; } }
    const string GameName = "Total War WARHAMMER III"; public const uint AppId = 1142710;
    public static string Game => Local("game") ?? Path.Combine(Library, "steamapps", "common", GameName);
    public static string Data => Path.Combine(Game, "data");
    public static string Workshop => Local("workshop") ?? Path.Combine(Library, "steamapps", "workshop", "content", AppId.ToString());
    public static string User => Local("user") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "The Creative Assembly", "Warhammer3");
    /// <summary>Set by the self test only: its mods and gates live in a folder of their own.</summary>
    public static string TestRoot;
    public static string Mods => Path.Combine(TestRoot ?? Root, "mods");
    public static string State => Path.Combine(TestRoot ?? Root, ".forge");
    public static string Cache => Path.Combine(Root, ".cache");
}
