using System.Text; using System.Text.RegularExpressions;
namespace Forge;

/// <summary>One column of a db table. Types: s string, o optional string, i int32, f float, b bool, l int64, d double,
/// h int16, c colour (4 bytes), n optional int32, u utf16 string.</summary>
public class Field {
    public string Name; public char T; public bool Key, NotEmpty; public string RefTable, RefColumn, Path, Note;
    public override string ToString() => $"{Name}:{T}{(Key ? "*" : "")}{(NotEmpty ? "!" : "")}{(RefTable != null ? $">{RefTable}.{RefColumn}" : "")}{(Path != null ? "@" + Path.Replace(' ', '\u00a0') : "")}";
}

/// <summary>The column layout of one version of a table, as RPFM's community schema knows it.</summary>
public class Layout {
    public string Table; public int Ver; public List<Field> F = new(); public List<string> Loc = new(); public List<int> LocKey = new();
    public IEnumerable<Field> Keys => F.Where(x => x.Key);
}

/// <summary>The layouts, compact on disk (engine/schema/schema.txt), made from schema_wh3.ron by `forge schema import`.</summary>
public static class Schema {
        public static string PathOf => System.IO.Path.Combine(AppContext.BaseDirectory, "schema", "schema.txt");
    static readonly Lazy<Dictionary<string, List<Layout>>> all = new(Load); public static Dictionary<string, List<Layout>> All => all.Value;
    static Dictionary<string, List<Layout>> Load() {
        var d = new Dictionary<string, List<Layout>>();
        foreach (var l in File.ReadLines(PathOf)) { if (l.StartsWith("#") || l.Length == 0) continue; var x = ParseLine(l); if (!d.TryGetValue(x.Table, out var v)) d[x.Table] = v = new(); v.Add(x); }
        return d; }
    // one table ends in _tables by its own name (culture_to_battle_animation_tables_tables)
    public static string Norm(string t) => t.EndsWith("_tables") && t != "culture_to_battle_animation_tables" ? t[..^7] : t;
    public static Layout Get(string table, int ver) => All.TryGetValue(Norm(table), out var l) ? l.FirstOrDefault(x => x.Ver == ver) : null;

    static Layout ParseLine(string l) {
        var p = l.Split('\t'); var x = new Layout { Table = p[0], Ver = int.Parse(p[1]) };
        foreach (var c in p[2].Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
            var m = Regex.Match(c, @"^([^:]+):(\w)(\*?)(!?)(?:>([^.@]+)\.([^@]+))?(?:@(.+))?$"); if (!m.Success) throw new ForgeException($"schema.txt: column '{c}' of {p[0]}");
            x.F.Add(new Field { Name = m.Groups[1].Value, T = m.Groups[2].Value[0], Key = m.Groups[3].Length > 0, NotEmpty = m.Groups[4].Length > 0, RefTable = m.Groups[5].Success ? m.Groups[5].Value : null, RefColumn = m.Groups[6].Success ? m.Groups[6].Value : null, Path = m.Groups[7].Success ? m.Groups[7].Value.Replace('\u00a0', ' ') : null });
        }
        if (p.Length > 3 && p[3] != "") x.Loc.AddRange(p[3].Split(' ')); if (p.Length > 4 && p[4] != "") x.LocKey.AddRange(p[4].Split(' ').Select(int.Parse)); return x;
    }

    /// <summary>schema_wh3.ron (RPFM) to schema.txt. Line based: the file is machine-written with a fixed indentation.</summary>
    public static string Import(string ron) {
        var type = new Dictionary<string, char> { ["StringU8"] = 's', ["OptionalStringU8"] = 'o', ["Boolean"] = 'b', ["I32"] = 'i', ["F32"] = 'f', ["I64"] = 'l', ["F64"] = 'd', ["I16"] = 'h', ["ColourRGB"] = 'c', ["OptionalI32"] = 'n', ["StringU16"] = 'u' };
        var outp = new List<Layout>(); Layout cur = null; Field f = null; string table = null, pt = null, pf = null; bool loc = false, order = false, patch = false; var patches = new List<(string t, string f, string k, string v)>();
        foreach (var ln in File.ReadLines(ron)) {
            if (ln.StartsWith("    patches: {")) { patch = true; continue; }
            Match m;
            if (patch) {
                if ((m = Regex.Match(ln, "^        \"([^\"]+)\": \\{")).Success) pt = Norm(m.Groups[1].Value);
                else if ((m = Regex.Match(ln, "^            \"([^\"]+)\": \\{")).Success) pf = m.Groups[1].Value;
                else if ((m = Regex.Match(ln, "^                \"([^\"]+)\": \"(.*)\",")).Success) patches.Add((pt, pf, m.Groups[1].Value, m.Groups[2].Value));
                continue;
            }
            if ((m = Regex.Match(ln, "^        \"([^\"]+)\": \\[")).Success) { table = Norm(m.Groups[1].Value); continue; }
            if ((m = Regex.Match(ln, "^                version: (-?\\d+),")).Success) { cur = new Layout { Table = table, Ver = int.Parse(m.Groups[1].Value) }; outp.Add(cur); loc = order = false; continue; }
            if (ln.StartsWith("                localised_fields: [")) { loc = true; continue; }
            if (ln.StartsWith("                localised_key_order: [")) { loc = false; order = !ln.Contains("[]"); foreach (Match n in Regex.Matches(ln, "\\d+")) cur.LocKey.Add(int.Parse(n.Value)); continue; }
            if (order) { if ((m = Regex.Match(ln, "^\\s+(\\d+),")).Success) cur.LocKey.Add(int.Parse(m.Groups[1].Value)); else order = false; continue; }
            if ((m = Regex.Match(ln, "^                        name: \"([^\"]*)\"")).Success) { if (loc) cur.Loc.Add(m.Groups[1].Value); else cur.F.Add(f = new Field { Name = m.Groups[1].Value.Replace(' ', '_') }); continue; }
            if (loc || f == null) continue;
            if ((m = Regex.Match(ln, "^                        field_type: (\\w+)")).Success) f.T = type.TryGetValue(m.Groups[1].Value, out var c) ? c : throw new ForgeException("schema: type " + m.Groups[1].Value);
            else if (ln.StartsWith("                        is_key: true")) f.Key = true;
            else if ((m = Regex.Match(ln, "^                        is_reference: Some\\(\\(\"([^\"]+)\", \"([^\"]+)\"\\)\\)")).Success) { f.RefTable = Norm(m.Groups[1].Value); f.RefColumn = m.Groups[2].Value; }
            else if (ln.StartsWith("                        is_filename: true")) f.Path ??= "";
            else if ((m = Regex.Match(ln, "^                        filename_relative_path: Some\\(\"([^\"]*)\"\\)")).Success) f.Path = m.Groups[1].Value;
        }
        foreach (var (t, fn, k, v) in patches) foreach (var x in outp.Where(x => x.Table == t).SelectMany(x => x.F).Where(x => x.Name == fn)) { if (k == "not_empty") x.NotEmpty = v == "true"; else if (k == "is_filename" && v == "true") x.Path ??= ""; else if (k == "is_filename") x.Path = null; else if (k == "filename_relative_path") x.Path = v; else if (k == "unused" && v == "true") { x.RefTable = null; x.Path = null; } }
        foreach (var x in outp.SelectMany(x => x.F)) if (x.Path != null) x.Path = x.Path == "" ? "%" : x.Path.Trim(';');
        var sb = new StringBuilder("# table <tab> version <tab> columns <tab> localised fields <tab> loc key order. Made by `forge schema import` from RPFM's schema_wh3.ron (MIT, github.com/Frodo45127/rpfm-schemas). Do not edit.\n");
        foreach (var x in outp.Where(x => x.F.Count > 0).OrderBy(x => x.Table, StringComparer.Ordinal).ThenByDescending(x => x.Ver)) sb.Append($"{x.Table}\t{x.Ver}\t{string.Join(" ", x.F)}\t{string.Join(" ", x.Loc)}\t{string.Join(" ", x.LocKey)}\n");
        return sb.ToString();
    }
}
public class ForgeException : Exception { public ForgeException(string m) : base(m) { } }
