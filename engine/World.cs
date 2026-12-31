using System.Collections.Concurrent; using System.Text;
namespace Forge;

/// <summary>The game with one pack on top of it: what every check, card and test asks.</summary>
public class World {
    public Pack Pack; public Dictionary<string, List<(string file, Table t)>> Tables = new(); public Dictionary<string, string> Texts = new(); public List<(string file, string error)> Broken = new();
    public static World Open(string packPath) {
        var w = new World { Pack = Pack.Open(packPath) };
        foreach (var e in w.Pack.Entries) { if (e.Name.StartsWith("db\\") && e.Name.Split('\\').Length == 3) { var n = Schema.Norm(e.Name.Split('\\')[1]); try { var t = Table.Parse(n, e.Read()); if (!w.Tables.TryGetValue(n, out var l)) w.Tables[n] = l = new(); l.Add((e.Name, t)); } catch (ForgeException x) { w.Broken.Add((e.Name, x.Message)); } }
            else if (e.Name.StartsWith("text\\") && e.Name.EndsWith(".loc")) try { foreach (var (k, v) in Loc.Parse(e.Read())) w.Texts[k] = v; } catch (ForgeException x) { w.Broken.Add((e.Name, x.Message)); } }
        return w; }
    /// <summary>The same world with one file of the pack changed: how a mutant is tried without a rebuild.</summary>
    public World With(string name, byte[] bytes) { var p = new Pack { File = Pack.File, Flags = Pack.Flags, Stamp = Pack.Stamp, DataEnd = Pack.DataEnd, Length = Pack.Length, Entries = Pack.Entries.Select(e => e.Name == name ? new Entry { Name = name, Bytes = bytes } : e).ToList() }; var w = new World { Pack = p, Texts = Texts, Tables = new(Tables) }; if (name.StartsWith("db\\")) { var n = Schema.Norm(name.Split('\\')[1]); w.Tables[n] = Tables[n].Select(x => x.file == name ? (name, Table.Parse(n, bytes)) : x).ToList(); }
        // what was looked up in the tables that stay as they are holds there too
        var changed = name.StartsWith("db\\") ? Schema.Norm(name.Split('\\')[1]) : ""; foreach (var (k, v) in mine) if (k != changed) w.mine[k] = v; foreach (var (k, v) in mineBy) if (!k.StartsWith(changed + ".")) w.mineBy[k] = v; foreach (var (k, v) in values) if (!k.StartsWith(changed + ".")) w.values[k] = v; return w; }
    public IEnumerable<Row> Mine(string table) => Tables.TryGetValue(Schema.Norm(table), out var l) ? l.SelectMany(x => x.t.Rows) : Enumerable.Empty<Row>();
    readonly ConcurrentDictionary<string, Dictionary<string, Row>> mine = new();
    /// <summary>The row the game would use: the mod's before the vanilla one.</summary>
    public Row Find(string table, string key) { table = Schema.Norm(table); var d = mine.GetOrAdd(table, t => { var x = new Dictionary<string, Row>(); foreach (var r in Mine(t)) x.TryAdd(r.S((r.T.L.F.FirstOrDefault(f => f.Key) ?? r.T.L.F[0]).Name), r); return x; }); return d.TryGetValue(key, out var m) ? m : Vanilla.TryTable(table)?.Find(key); }
    static readonly ConcurrentDictionary<string, ILookup<string, Row>> vanillaBy = new(); readonly ConcurrentDictionary<string, ILookup<string, Row>> mineBy = new();
    /// <summary>The rows with a value in a column, the mod's before the vanilla ones, each key once. Indexed: a mod may bring tens of thousands of rows.</summary>
    public IEnumerable<Row> All(string table, string column, string value) {
        table = Schema.Norm(table); ILookup<string, Row> By(IEnumerable<Row> rows) => rows.Where(r => r.T.HasCol(column)).ToLookup(r => r.S(column)); var at = table + "." + column;
        var m = mineBy.GetOrAdd(at, _ => By(Mine(table)))[value].ToList(); var v = vanillaBy.GetOrAdd(at, _ => By(Vanilla.TryTable(table)?.Rows ?? new()))[value]; if (m.Count == 0) return v; var keys = m.Select(r => r.Key).ToHashSet(); return m.Concat(v.Where(r => !keys.Contains(r.Key))); }
    static readonly ConcurrentDictionary<string, HashSet<string>> vanillaValues = new(); readonly ConcurrentDictionary<string, HashSet<string>> values = new();
    public static HashSet<string> VanillaValues(string table, string column) => vanillaValues.GetOrAdd(table + "." + column, _ => { var t = Vanilla.TryTable(table); return t == null || !t.HasCol(column) ? null : t.Rows.Select(r => r.S(column)).ToHashSet(StringComparer.OrdinalIgnoreCase); });
    /// <summary>Is this value in a column, in the game or in the mod? null: the table cannot be read, so nobody can tell.</summary>
    public bool? HasValue(string table, string column, string v) { table = Schema.Norm(table); var a = VanillaValues(table, column); var b = values.GetOrAdd(table + "." + column, _ => Mine(table).Where(r => r.T.HasCol(column)).Select(r => r.S(column)).ToHashSet(StringComparer.OrdinalIgnoreCase)); return a == null && b.Count == 0 ? null : a?.Contains(v) == true || b.Contains(v); }
    public bool HasFile(string path) => Pack.Map.ContainsKey(Forge.Pack.Norm(path)) || Vanilla.Has(path);
    public byte[] File(string path) => Pack.Get(path) ?? Vanilla.Get(path);
    public string FileText(string path) => File(path) is { } b ? Encoding.UTF8.GetString(b) : null;
    public string Text(string key, int depth = 0) { var s = Texts.TryGetValue(key, out var t) ? t : Vanilla.Loc.GetValueOrDefault(key); return s == null || depth > 4 || !s.Contains("{{tr:") ? s : System.Text.RegularExpressions.Regex.Replace(s, @"\{\{tr:([^}]+)\}\}", m => Text(m.Groups[1].Value, depth + 1) ?? m.Value); }
}
