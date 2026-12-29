namespace Forge;

/// <summary>Where the mods installed on this machine touch the same rows or files as this one: the game takes only one of them.</summary>
public static class Conflicts {
    public static List<string> Find(World w, string self) {
        var o = new List<string>(); if (!Directory.Exists(Paths.Workshop)) return o; var files = w.Pack.Entries.Select(e => e.Name).ToHashSet(); var keys = w.Tables.ToDictionary(t => t.Key, t => t.Value.SelectMany(x => x.t.Rows).Select(r => r.Key).ToHashSet(StringComparer.OrdinalIgnoreCase));
        var packs = Directory.GetFiles(Paths.Workshop, "*.pack", SearchOption.AllDirectories).Where(p => !Path.GetFileName(p).Equals(self, StringComparison.OrdinalIgnoreCase)); var res = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(packs, p => { Pack q; try { q = Pack.Open(p); } catch (ForgeException) { return; } var n = Path.GetFileName(p); foreach (var e in q.Entries) { if (files.Contains(e.Name)) res.Add($"{n}: the same file {e.Name}"); else if (e.Name.StartsWith("db\\") && keys.TryGetValue(Schema.Norm(e.Name.Split('\\')[1]), out var k)) { Table t; try { t = Table.Parse(e.Name.Split('\\')[1], e.Read()); } catch (ForgeException) { continue; } if (!t.L.Keys.Any()) continue; var same = t.Rows.Select(r => r.Key).Where(k.Contains).ToList(); if (same.Count > 0) res.Add($"{n}: {same.Count} same rows in {t.Name}, e.g. {same[0]}"); } } });
        return res.Order(StringComparer.Ordinal).ToList(); }
}
