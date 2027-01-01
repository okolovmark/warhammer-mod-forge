using System.Security.Cryptography; using System.Text; using System.Text.Json; using System.Text.Json.Serialization;
namespace Forge;

/// <summary>mod.json: what a mod is and what it is allowed to do.</summary>
public class ModConfig {
    [JsonPropertyName("slug")] public string Slug { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("prefix")] public string Prefix { get; set; } = "";       // every new key, file and saved value starts with it
    [JsonPropertyName("pack")] public string Pack { get; set; } = "";
    [JsonPropertyName("workshopId")] public ulong WorkshopId { get; set; }
    [JsonPropertyName("overrides")] public List<Override> Overrides { get; set; } = new();   // vanilla rows and files the mod replaces on purpose
    [JsonPropertyName("accept")] public List<Accept> Accepted { get; set; } = new();         // findings that stay, each with its reason
    [JsonPropertyName("libraries")] public List<string> Libraries { get; set; } = new();    // packs of other mods whose scripts this one calls, e.g. groovy_mct.pack
    [JsonPropertyName("budget")] public Budget Limits { get; set; } = new();
    public class Override { [JsonPropertyName("what")] public string What { get; set; } = ""; [JsonPropertyName("why")] public string Why { get; set; } = ""; }
    public class Accept { [JsonPropertyName("check")] public string Check { get; set; } = ""; [JsonPropertyName("match")] public string Match { get; set; } = ""; [JsonPropertyName("why")] public string Why { get; set; } = ""; }
    public class Budget { [JsonPropertyName("packMB")] public double PackMB { get; set; } = 100; [JsonPropertyName("units")] public int Units { get; set; } = 2000; [JsonPropertyName("rows")] public int Rows { get; set; } = 200000; }

    public static ModConfig Load(string dir) {
        var f = Path.Combine(dir, "mod.json"); if (!File.Exists(f)) throw new ForgeException("no mod.json in " + dir); ModConfig c;
        try { c = JsonSerializer.Deserialize<ModConfig>(File.ReadAllText(f), new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow }); } catch (JsonException e) { throw new ForgeException("mod.json: " + e.Message); }
        if (!System.Text.RegularExpressions.Regex.IsMatch(c.Slug, "^[a-z][a-z0-9-]+$")) throw new ForgeException("mod.json: slug is lower case letters, digits and dashes"); if (!System.Text.RegularExpressions.Regex.IsMatch(c.Prefix, "^[a-z][a-z0-9]{1,7}_$")) throw new ForgeException("mod.json: prefix is 2 to 8 lower case letters or digits and a '_', e.g. \"dwk_\""); if (!c.Pack.EndsWith(".pack")) throw new ForgeException("mod.json: pack ends in .pack");
        foreach (var o in c.Overrides) if (o.Why.Trim() == "") throw new ForgeException($"mod.json: override '{o.What}' has no why"); foreach (var a in c.Accepted) if (a.Why.Trim() == "") throw new ForgeException($"mod.json: accepted '{a.Check} {a.Match}' has no why"); return c; }
}

/// <summary>A mod's folder under mods\.</summary>
public class ModDir {
    public string Dir; public ModConfig Cfg; public string Slug => Cfg.Slug;
    public static ModDir Find(string slug) { var d = Directory.Exists(slug) && File.Exists(Path.Combine(slug, "mod.json")) ? Path.GetFullPath(slug) : Path.Combine(Paths.Mods, slug); if (!Directory.Exists(d)) throw new ForgeException($"no mod '{slug}' in {Paths.Mods}"); return new ModDir { Dir = d, Cfg = ModConfig.Load(d) }; }
    public string At(params string[] p) => Path.Combine(new[] { Dir }.Concat(p).ToArray());
    public string BuildDir => At("build"); public string PackPath => Path.Combine(BuildDir, Cfg.Pack);
    static readonly string[] CodeDirs = { "src", "db", "loc", "files" };
    /// <summary>The files a player gets something from: a change here voids the QC pass. Docs, tests and cases do not count for the pack but for the tests (TestHash).</summary>
    public string CodeHash() => Hash(CodeDirs.SelectMany(d => Directory.Exists(At(d)) ? Directory.GetFiles(At(d), "*", SearchOption.AllDirectories) : Array.Empty<string>()).Append(At("mod.json")));
    public string TestHash() => Hash((Directory.Exists(At("tests")) ? Directory.GetFiles(At("tests"), "*", SearchOption.AllDirectories) : Array.Empty<string>()).Concat(File.Exists(At("CASES.md")) ? new[] { At("CASES.md") } : Array.Empty<string>()));
    string Hash(IEnumerable<string> files) { using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); foreach (var f in files.OrderBy(x => x, StringComparer.Ordinal)) { h.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(Dir, f).Replace('\\', '/') + "\n")); h.AppendData(SHA256.HashData(File.ReadAllBytes(f))); } return Convert.ToHexString(h.GetHashAndReset())[..16].ToLowerInvariant(); }
}

/// <summary>A mod's own build code: src\*.cs holds one class that implements it.</summary>
public interface IModBuild { void Build(Mod m); }

/// <summary>What build code works with: tables to add rows to, clones of vanilla rows, texts, files.</summary>
public class Mod {
    public ModConfig Cfg; public string Dir; public string Prefix => Cfg.Prefix;
    public readonly Dictionary<string, Table> Added = new(), Replaced = new(); public readonly Dictionary<string, byte[]> Files = new(); public readonly SortedDictionary<string, string> Texts = new(StringComparer.Ordinal); public readonly List<string> Origins = new();
    static Table Of(Dictionary<string, Table> d, string n) { n = Schema.Norm(n); if (!d.TryGetValue(n, out var t)) d[n] = t = new Table(n); return t; }
    /// <summary>The mod's rows of a table; empty at first.</summary>
    public Table Table(string name) => Of(Added, name);
    public Row Vanilla(string table, string key) => Forge.Vanilla.Table(table).Get(key);
    public Row Add(string table, params object[] kv) => Table(table).Add(kv);
    /// <summary>A copy of a vanilla row under a new key, with columns changed. Clone, do not write rows from nothing: the columns you do not know keep values the game accepts.</summary>
    public Row Clone(string table, string from, string key, params object[] kv) { var v = Forge.Vanilla.Table(table); var r = Table(table).Add(v.Get(from).With(kv)); r[v.L.F.First(f => f.Key).Name] = key; Origins.Add($"{v.Name}\t{key}\t{from}"); return r; }
    /// <summary>Copies the rows of a junction table that name one key, for another key: the sets, permissions and abilities of a cloned unit. A numeric id gets a free number.</summary>
    public int CloneLinks(string table, string column, string from, string to, Func<Row, bool> keep = null) { int n = 0; var v = Forge.Vanilla.Table(table); var ids = v.L.F.Where(f => f.Key && (f.T == 'i' || f.T == 'l') && f.RefTable == null && v.Rows.Select(r => r[f.Name]).Distinct().Count() == v.Rows.Count).Select(f => f.Name).ToList(); foreach (var r in v.Where(column, from).Where(r => keep == null || keep(r)).ToList()) { var c = r.With(column, to); foreach (var id in ids) c[id] = Id(table, id, $"{to}:{r[id]}"); Table(table).Add(c); n++; } return n; }
    /// <summary>The tables that say what a unit is, beside its own two rows: a clone needs them all to be what its base is. Recruitment, garrisons, custom battle and story armies are not among them.</summary>
    public static readonly (string table, string column, bool land)[] UnitLinks = { ("units_to_groupings_military_permissions", "unit", false), ("units_to_exclusive_faction_permissions", "key", false), ("unit_set_to_unit_junctions", "unit_record", false), ("unit_to_unit_list_junctions", "unit", false), ("ui_unit_bullet_point_unit_overrides", "unit_key", false), ("campaign_map_attrition_unit_immunities", "unit", false), ("unit_banner_unit_height_offsets", "unit_record", false), ("unit_missile_weapon_junctions", "unit", false), ("land_units_to_unit_abilites_junctions", "land_unit", true), ("land_units_to_battle_personalities_junctions", "land_unit", true), ("land_units_to_extra_engines", "land_unit", true) };
    /// <summary>Whether a copy gets a link its base has. Lists of units count for caps, and some say what an army is made of that the game puts on the map from nothing (an ally of the last battles, a ritual): into such a one a copy does not go, or the game would field it by itself.</summary>
    public static bool Inherited(string table, Row link) => table != "unit_to_unit_list_junctions" || !(armies ??= ArmyLists()).Contains(link.S("unit_list"));
    static HashSet<string> armies;
    static HashSet<string> ArmyLists() { IEnumerable<string> Of(string table, string column) => Forge.Vanilla.TryTable(table)?.Rows.Select(r => r.S(column)).Where(l => l != "") ?? [];
        return Of("spawnable_forces", "permitted_units").Concat(Of("spawnable_force_unit_list_junctions", "unit_list")).Except(new[] { "unit_allowances", "effect_bonus_value_unit_list_junctions", "ritual_payload_change_unit_allowance_capacities" }.SelectMany(t => Of(t, "unit_list"))).ToHashSet(); }
    /// <summary>A whole unit from a vanilla one: both rows, texts, variant, and every table of UnitLinks but those in skip. The DLC its base belongs to does not come with it: the game closes on a mod that says who owns what, so the script has to ask for the DLC.</summary>
    public (Row main, Row land) CloneUnit(string from, string key, string name, string description, object[] main = null, object[] land = null, params string[] skip) {
        var body = Forge.Vanilla.Table("main_units").Get(from).S("land_unit"); var l = Clone("land_units", body, key, (land ?? Array.Empty<object>()).Concat(new object[] { "short_description_text", key }).ToArray()); var u = Clone("main_units", from, key, (main ?? Array.Empty<object>()).Concat(new object[] { "land_unit", key }).ToArray());
        Add("unit_description_short_texts", "key", key); Text("unit_description_short_texts_text_" + key, description); Text(l, "onscreen_name", name); Text(l, "concealed_name", name); foreach (var r in Forge.Vanilla.Table("unit_variants").Where("unit", body)) Table("unit_variants").Add(r.With("unit", key, "name", key));
        foreach (var (t, c, isLand) in UnitLinks) if (!skip.Contains(t) && Forge.Vanilla.TryTable(t) != null) CloneLinks(t, c, isLand ? body : from, key, r => Inherited(t, r)); return (u, l); }
    /// <summary>Takes a vanilla row out of the game, with the game's own table for that. It must stand in mod.json under overrides ("db:table:key") with its why. Only for rows nobody points to: a junction, not a unit.</summary>
    public void Delete(string table, string key) { var r = Forge.Vanilla.Table(table).Rows.FirstOrDefault(x => x.Key == key) ?? throw new ForgeException($"{table}: no row '{key}' to take out"); Table("twad_key_deletes").Add("table_name", Schema.Norm(table), "key", Joined(r)); }
    /// <summary>What the game calls a row: the values of its key columns, one behind the other.</summary>
    public static string Joined(Row r) => string.Concat(r.T.L.F.Where(f => f.Key).Select(f => r.S(f.Name)));
    /// <summary>Changes a vanilla row. It must stand in mod.json under overrides ("db:table:key") with its why.</summary>
    public Row Replace(string table, string key, params object[] kv) { var r = Forge.Vanilla.Table(table).Get(key).With(kv); Of(Replaced, table).Add(r); return Replaced[Schema.Norm(table)].Rows[^1]; }
    public void Text(string key, string text) => Texts[key] = text;
    public void Text(Row r, string column, string text) { if (!r.T.L.Loc.Contains(column)) throw new ForgeException($"{r.T.Name} has no text '{column}'. It has: {string.Join(" ", r.T.L.Loc)}"); Texts[r.T.LocKey(r, column)] = text; }
    public void File(string path, byte[] bytes) => Files[Pack.Norm(path)] = bytes; public void File(string path, string text) => File(path, new UTF8Encoding(false).GetBytes(text));
    /// <summary>A number for an id column, the same at every build, that no vanilla row of the table has.</summary>
    public int Id(string table, string column, string salt) { var used = Forge.Vanilla.Table(table).Rows.Select(r => Convert.ToInt64(r[column])).ToHashSet(); foreach (var r in Table(table).Rows) used.Add(Convert.ToInt64(r[column])); for (int i = 0; ; i++) { int n = (int)(BitConverter.ToUInt32(MD5.HashData(Encoding.UTF8.GetBytes($"{Cfg.Slug}:{salt}:{i}"))) % 1_900_000_000) + 100_000_000; if (!used.Contains(n)) return n; } }
}
