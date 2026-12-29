using System.Diagnostics; using System.Reflection; using System.Runtime.Loader; using System.Text;
namespace Forge;

/// <summary>mods\slug to build\slug.pack: files\ as they are, db\*.tsv, loc\*.tsv, then the build code of src\.</summary>
public static class Builder {
    public static Mod Make(ModDir d) {
        var m = new Mod { Cfg = d.Cfg, Dir = d.Dir };
        if (Directory.Exists(d.At("files"))) foreach (var f in Directory.GetFiles(d.At("files"), "*", SearchOption.AllDirectories)) m.File(Path.GetRelativePath(d.At("files"), f), File.ReadAllBytes(f));
        if (Directory.Exists(d.At("db"))) foreach (var f in Directory.GetFiles(d.At("db"), "*.tsv").Order(StringComparer.Ordinal)) Tsv(m, f);
        if (Directory.Exists(d.At("loc"))) foreach (var f in Directory.GetFiles(d.At("loc"), "*.tsv").Order(StringComparer.Ordinal)) { int n = 0; foreach (var l in File.ReadLines(f)) { n++; if (l.Length == 0 || l[0] == '#') continue; var p = l.Split('\t'); if (p.Length != 2) throw new ForgeException($"{f}:{n}: key <tab> text"); m.Text(p[0], p[1].Replace("\\n", "\n")); } }
        if (Directory.Exists(d.At("src")) && Directory.GetFiles(d.At("src"), "*.cs", SearchOption.AllDirectories).Length > 0) Run(m, d);
        return m; }
    // db\<table>.tsv: the first line names columns; "@from" clones a vanilla row, "@replace" marks a changed vanilla row
    static void Tsv(Mod m, string file) {
        var table = Path.GetFileNameWithoutExtension(file).Split('.')[0]; var lines = File.ReadAllLines(file).Where(l => l.Length > 0 && l[0] != '#').ToArray(); if (lines.Length == 0) return; var h = lines[0].Split('\t');
        foreach (var l in lines.Skip(1)) { var c = l.Split('\t'); if (c.Length != h.Length) throw new ForgeException($"{file}: {c.Length} cells, {h.Length} columns: {l}"); try {
            var kv = h.Zip(c).Where(x => x.First[0] != '@' && x.Second != "").SelectMany(x => new object[] { x.First, x.Second == "\"\"" ? "" : x.Second }).ToArray(); string Meta(string n) { int i = Array.IndexOf(h, n); return i >= 0 && c[i] != "" ? c[i] : null; }
            if (Meta("@replace") is { } rep) m.Replace(table, rep, kv); else if (Meta("@from") is { } from) { var key = Vanilla.Table(table).L.F.First(f => f.Key).Name; int i = Array.IndexOf(h, key); if (i < 0 || c[i] == "") throw new ForgeException($"a clone needs a new {key}"); m.Clone(table, from, c[i], kv); } else m.Add(table, kv); } catch (ForgeException e) { throw new ForgeException($"{file}: {e.Message}"); } } }
    static void Run(Mod m, ModDir d) {
        var bin = Path.Combine(d.BuildDir, "code"); Directory.CreateDirectory(bin); var proj = Path.Combine(bin, d.Slug + ".csproj"); var stamp = Path.Combine(bin, "stamp.txt"); var dll = Path.Combine(bin, "out", d.Slug + ".dll"); var self = typeof(Builder).Assembly.Location;
        var hash = d.CodeHash() + File.GetLastWriteTimeUtc(self).Ticks;
        if (!File.Exists(dll) || !File.Exists(stamp) || File.ReadAllText(stamp) != hash) {
            File.WriteAllText(proj, $"""
                <Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><UseWPF>true</UseWPF><ImplicitUsings>enable</ImplicitUsings><Nullable>disable</Nullable><EnableDefaultItems>false</EnableDefaultItems><OutputPath>out\</OutputPath><AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath><AssemblyName>{d.Slug}</AssemblyName><NuGetAudit>false</NuGetAudit></PropertyGroup>
                <ItemGroup><Compile Include="{d.At("src")}\**\*.cs" /><Reference Include="forge"><HintPath>{self}</HintPath><Private>false</Private></Reference><Using Include="Forge" /><Using Include="System.IO" /></ItemGroup></Project>
                """);
            var (code, text) = Sh.Run("dotnet", $"build \"{proj}\" -c Release -v q --nologo"); if (code != 0) throw new ForgeException("src does not compile:\n" + string.Join("\n", text.Split('\n').Where(l => l.Contains("error")).Select(l => l.Trim()).Distinct().Take(20))); File.WriteAllText(stamp, hash);
        }
        var ctx = new AssemblyLoadContext(d.Slug, true); ctx.Resolving += (_, n) => AssemblyLoadContext.Default.Assemblies.FirstOrDefault(a => a.GetName().Name == n.Name); using var ms = new MemoryStream(File.ReadAllBytes(dll)); var types = ctx.LoadFromStream(ms).GetTypes().Where(t => typeof(IModBuild).IsAssignableFrom(t) && !t.IsAbstract).ToList();
        if (types.Count != 1) throw new ForgeException($"src must hold one class that implements IModBuild, it holds {types.Count}"); try { ((IModBuild)Activator.CreateInstance(types[0])).Build(m); } catch (Exception e) when (e is not ForgeException) { throw new ForgeException($"build code: {e.GetType().Name}: {e.Message}\n{string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(4))}"); }
    }
    /// <summary>Added rows go to db\table_tables\slug, changed vanilla rows to !!slug, which the game reads first.</summary>
    public static Dictionary<string, byte[]> Assemble(Mod m) {
        var o = new Dictionary<string, byte[]>(m.Files); var name = m.Cfg.Slug.Replace('-', '_');
        foreach (var (n, t) in m.Added) if (t.Rows.Count > 0) o[$@"db\{n}_tables\{name}"] = t.Bytes(); foreach (var (n, t) in m.Replaced) if (t.Rows.Count > 0) o[$@"db\{n}_tables\!!{name}"] = t.Bytes(); if (m.Texts.Count > 0) o[$@"text\db\{name}.loc"] = Loc.Bytes(m.Texts); return o; }
    public static string Pack(ModDir d) { var m = Make(d); var files = Assemble(m); if (files.Count == 0) throw new ForgeException("the mod builds nothing: no files, tables or texts"); Directory.CreateDirectory(d.BuildDir); Forge.Pack.Write(d.PackPath, files); File.WriteAllLines(Path.Combine(d.BuildDir, "origins.tsv"), m.Origins); File.WriteAllText(Path.Combine(d.BuildDir, "built-from.txt"), d.CodeHash()); return d.PackPath; }
    /// <summary>Builds unless the pack is of the present sources.</summary>
    public static string Fresh(ModDir d) { var s = Path.Combine(d.BuildDir, "built-from.txt"); return File.Exists(d.PackPath) && File.Exists(s) && File.ReadAllText(s) == d.CodeHash() && File.GetLastWriteTimeUtc(d.PackPath) > File.GetLastWriteTimeUtc(typeof(Builder).Assembly.Location) ? d.PackPath : Pack(d); }
}
public static class Sh { public static (int code, string text) Run(string exe, string args, string dir = null) { using var p = Process.Start(new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir ?? Environment.CurrentDirectory }); var e = p.StandardError.ReadToEndAsync(); var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return (p.ExitCode, o + e.Result); } }
