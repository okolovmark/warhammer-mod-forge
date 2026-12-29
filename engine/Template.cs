using System.Text; using System.Text.RegularExpressions;
namespace Forge;
public static class Template {
    public static int New(string slug, string prefix, string title) {
        var from = Path.Combine(Paths.Root, "template"); var to = Path.Combine(Paths.Mods, slug); if (Directory.Exists(to)) throw new ForgeException($"{to} is there already"); if (!Regex.IsMatch(slug, "^[a-z][a-z0-9-]+$")) throw new ForgeException("the slug is lower case letters, digits and dashes"); if (!Regex.IsMatch(prefix, "^[a-z][a-z0-9]{1,7}_$")) throw new ForgeException("the prefix is 2 to 8 lower case letters or digits and a '_'");
        int taken = World.VanillaValues("main_units", "unit").Count(k => k.StartsWith(prefix)) + LuaApi.Globals.Count(g => g.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)); if (taken > 0) throw new ForgeException($"the game itself uses the prefix {prefix}: take another");
        string Fill(string s) => s.Replace("{{slug}}", slug).Replace("{{file}}", slug.Replace('-', '_')).Replace("{{prefix}}", prefix).Replace("{{PREFIX}}", prefix.TrimEnd('_').ToUpperInvariant()).Replace("{{title}}", title).Replace("{{date}}", DateTime.Now.ToString("yyyy-MM-dd")); foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) { var t = Path.Combine(to, Fill(Path.GetRelativePath(from, f)).Replace("dot.gitignore", ".gitignore")); Directory.CreateDirectory(Path.GetDirectoryName(t)); File.WriteAllText(t, Fill(File.ReadAllText(f)), new UTF8Encoding(false)); }
        if (!Directory.Exists(Path.Combine(to, ".git"))) try { Sh.Run("git", $"init -q -b master \"{to}\""); } catch (System.ComponentModel.Win32Exception) { }   // the review reads a change as a diff
        Console.WriteLine($"{to}\nnext: forge run {slug} start \"<goal>\""); return 0; }
}
