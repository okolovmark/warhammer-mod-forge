using System.Text;
namespace Forge;

public class Row {
    public Table T; public object[] V;
    public object this[string f] { get => V[T.Col(f)]; set { int c = T.Col(f); V[c] = Table.Coerce(T.L.F[c], value); } }
    public string S(string f) => V[T.Col(f)]?.ToString() ?? "";
    public int I(string f) => Convert.ToInt32(V[T.Col(f)]); public float N(string f) => Convert.ToSingle(V[T.Col(f)]); public bool B(string f) => (bool)V[T.Col(f)];
    public Row Clone() => new() { T = T, V = (object[])V.Clone() };
    /// <summary>A copy with columns changed: With("key", "x", "damage", 5).</summary>
    public Row With(params object[] kv) { var r = Clone(); for (int i = 0; i + 1 < kv.Length; i += 2) r[(string)kv[i]] = kv[i + 1]; return r; }
    public string Key => string.Join("|", T.L.F.Select((f, i) => (f, i)).Where(x => x.f.Key).Select(x => V[x.i]?.ToString() ?? ""));
    public override string ToString() => string.Join(" ", T.L.F.Select((f, i) => (f.Name, v: V[i])).Where(x => x.v is not null and not false and not "").Select(x => x.Name + "=" + x.v));
}

/// <summary>A db table: typed rows over one schema layout.</summary>
public class Table {
    public string Name; public Layout L; public List<Row> Rows = new(); readonly Dictionary<string, int> col = new();
    public Table(string name, int? ver = null) {
        Name = Schema.Norm(name); int v = ver ?? VanillaVersion(Name); L = Schema.Get(Name, v) ?? throw new ForgeException($"{Name}: no schema layout for version {v}"); for (int i = 0; i < L.F.Count; i++) col[L.F[i].Name] = i; }
    // the tables that take rows of others out or change them are made for mods: the game reads them and has none itself
    static int VanillaVersion(string n) { if (n.StartsWith("twad_key_")) return 0; var b = Vanilla.Get($@"db\{n}_tables\data__") ?? throw new ForgeException($"the game has no table {n}"); return Head(b).ver; }
    public int Col(string f) => col.TryGetValue(f, out int i) ? i : throw new ForgeException($"{Name}: no column '{f}'. It has: {string.Join(" ", L.F.Select(x => x.Name))}");
    public bool HasCol(string f) => col.ContainsKey(f);
    public static object Coerce(Field f, object v) { try { return f.T switch { 's' or 'u' => v?.ToString() ?? "", 'o' => string.IsNullOrEmpty(v?.ToString()) ? null : v.ToString(), 'i' or 'c' or 'h' => Convert.ToInt32(v), 'n' => v == null ? null : Convert.ToInt32(v), 'f' => Convert.ToSingle(v), 'b' => v is string t ? t is "1" or "true" or "True" : Convert.ToBoolean(v), 'l' => Convert.ToInt64(v), 'd' => Convert.ToDouble(v), _ => v }; } catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException) { throw new ForgeException($"column {f.Name}: '{v}' is no {f.T}"); } }
    public Row New(params object[] kv) { var r = new Row { T = this, V = L.F.Select(f => f.T switch { 's' or 'u' => (object)"", 'o' or 'n' => null, 'i' or 'c' or 'h' => 0, 'f' => 0f, 'b' => false, 'l' => 0L, 'd' => 0d, _ => null }).ToArray() }; for (int i = 0; i + 1 < kv.Length; i += 2) r[(string)kv[i]] = kv[i + 1]; return r; }
    public Row Add(params object[] kv) { var r = New(kv); Rows.Add(r); idx = null; return r; }
    public Row Add(Row r) { if (r.T.L != L) throw new ForgeException($"a row of {r.T.Name} v{r.T.L.Ver} cannot go into {Name} v{L.Ver}"); r = new Row { T = this, V = r.V }; Rows.Add(r); idx = null; return r; }
    Dictionary<string, Row> idx; string first; string First => first ??= (L.F.FirstOrDefault(x => x.Key) ?? L.F[0]).Name;
    /// <summary>The row whose first key column has this value, or null.</summary>
    public Row Find(string key) { idx ??= Rows.GroupBy(r => r.S(First)).ToDictionary(g => g.Key, g => g.First()); return idx.GetValueOrDefault(key); }
    public Row Get(string key) => Find(key) ?? throw new ForgeException($"{Name}: no row '{key}'");
    public IEnumerable<Row> Where(string c, string v) { int i = Col(c); return Rows.Where(r => (r.V[i]?.ToString() ?? "") == v); }

    public static (int ver, int count, int pos) Head(byte[] b) {
        int p = 0, v = 0; if (b.Length > 6 && b[0] == 0xfd && b[1] == 0xfe && b[2] == 0xfc && b[3] == 0xff) p = 6 + BitConverter.ToUInt16(b, 4) * 2; if (b.Length > p + 8 && b[p] == 0xfc && b[p + 1] == 0xfd && b[p + 2] == 0xfe && b[p + 3] == 0xff) { v = BitConverter.ToInt32(b, p + 4); p += 8; }
        if (b.Length < p + 5) throw new ForgeException("table header cut short"); return (v, BitConverter.ToInt32(b, p + 1), p + 5); }
    /// <summary>Parses to the last byte, or throws: a layout out of step never ends exactly at the end of the file.</summary>
    public static Table Parse(string name, byte[] b) {
        var (v, n, p) = Head(b); var t = new Table(name, v); var F = t.L.F;
        string Str() { int l = BitConverter.ToUInt16(b, p); p += 2 + l; if (p > b.Length) throw new ForgeException($"{t.Name}: a string runs past the end"); return Encoding.UTF8.GetString(b, p - l, l); }
        try { for (int i = 0; i < n; i++) { var r = new Row { T = t, V = new object[F.Count] };
            for (int c = 0; c < F.Count; c++) switch (F[c].T) {
                case 's': r.V[c] = Str(); break; case 'o': if (b[p] > 1) throw new ForgeException($"{t.Name}: row {i}, {F[c].Name}: flag {b[p]}"); r.V[c] = b[p++] != 0 ? Str() : null; break;
                case 'u': { int l = BitConverter.ToUInt16(b, p) * 2; p += 2 + l; r.V[c] = Encoding.Unicode.GetString(b, p - l, l); break; }
                case 'i': case 'c': r.V[c] = BitConverter.ToInt32(b, p); p += 4; break; case 'n': if (b[p++] != 0) { r.V[c] = BitConverter.ToInt32(b, p); p += 4; } break; case 'h': r.V[c] = (int)BitConverter.ToInt16(b, p); p += 2; break;
                case 'f': r.V[c] = BitConverter.ToSingle(b, p); p += 4; break; case 'b': if (b[p] > 1) throw new ForgeException($"{t.Name}: row {i}, {F[c].Name}: bool {b[p]}"); r.V[c] = b[p++] != 0; break;
                case 'l': r.V[c] = BitConverter.ToInt64(b, p); p += 8; break; case 'd': r.V[c] = BitConverter.ToDouble(b, p); p += 8; break; }
            t.Rows.Add(r); } } catch (Exception e) when (e is ArgumentOutOfRangeException or IndexOutOfRangeException or ArgumentException) { throw new ForgeException($"{t.Name}: rows run past the end of the file"); }
        if (p != b.Length) throw new ForgeException($"{t.Name}: {b.Length - p} bytes left after the last row"); return t;
    }
    public byte[] Bytes() {
        var m = new MemoryStream(); var w = new BinaryWriter(m); var g = new Guid(System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes("forge:" + Name))).ToString();   // stable: a rebuild gives the same bytes
        w.Write(new byte[] { 0xfd, 0xfe, 0xfc, 0xff }); w.Write((ushort)g.Length); w.Write(Encoding.Unicode.GetBytes(g)); if (L.Ver > 0) { w.Write(new byte[] { 0xfc, 0xfd, 0xfe, 0xff }); w.Write(L.Ver); } w.Write((byte)1); w.Write(Rows.Count);
        void Str(string s) { var x = Encoding.UTF8.GetBytes(s); if (x.Length > ushort.MaxValue) throw new ForgeException($"{Name}: a string of {x.Length} bytes"); w.Write((ushort)x.Length); w.Write(x); }
        foreach (var r in Rows) for (int c = 0; c < L.F.Count; c++) switch (L.F[c].T) {
            case 's': Str((string)r.V[c]); break; case 'o': if (r.V[c] is string { Length: > 0 } s) { w.Write((byte)1); Str(s); } else w.Write((byte)0); break; case 'u': w.Write((ushort)((string)r.V[c]).Length); w.Write(Encoding.Unicode.GetBytes((string)r.V[c])); break;
            case 'i': case 'c': w.Write((int)r.V[c]); break; case 'n': if (r.V[c] is int z) { w.Write((byte)1); w.Write(z); } else w.Write((byte)0); break; case 'h': w.Write((short)(int)r.V[c]); break; case 'f': w.Write((float)r.V[c]); break; case 'b': w.Write((bool)r.V[c]); break; case 'l': w.Write((long)r.V[c]); break; case 'd': w.Write((double)r.V[c]); break; }
        return m.ToArray();
    }
    /// <summary>The loc key of a localised column: table_column_key, the key columns in the schema's order.</summary>
    public string LocKey(Row r, string column) => $"{Name}_{column}_{string.Concat((L.LocKey.Count > 0 ? L.LocKey : L.F.Select((f, i) => (f, i)).Where(x => x.f.Key).Select(x => x.i)).Select(i => r.V[i]?.ToString() ?? ""))}";
}

/// <summary>A .loc text file: utf-16 key and text pairs.</summary>
public static class Loc {
    public static List<KeyValuePair<string, string>> Parse(byte[] b) {
        if (b.Length < 14 || b[0] != 0xff || b[1] != 0xfe || Encoding.ASCII.GetString(b, 2, 3) != "LOC") throw new ForgeException("not a LOC file"); int n = BitConverter.ToInt32(b, 10), p = 14; var d = new List<KeyValuePair<string, string>>(n);
        string U() { int l = BitConverter.ToUInt16(b, p) * 2; p += 2 + l; if (p > b.Length) throw new ForgeException("LOC: a string runs past the end"); return Encoding.Unicode.GetString(b, p - l, l); }
        for (int i = 0; i < n; i++) { var k = U(); var v = U(); p++; d.Add(new(k, v)); } if (p != b.Length) throw new ForgeException($"LOC: {b.Length - p} bytes left"); return d; }
    public static byte[] Bytes(IEnumerable<KeyValuePair<string, string>> d) { var m = new MemoryStream(); var w = new BinaryWriter(m); var l = d.ToList(); w.Write(new byte[] { 0xff, 0xfe }); w.Write(Encoding.ASCII.GetBytes("LOC")); w.Write((byte)0); w.Write(1); w.Write(l.Count); foreach (var (k, v) in l) { w.Write((ushort)k.Length); w.Write(Encoding.Unicode.GetBytes(k)); w.Write((ushort)v.Length); w.Write(Encoding.Unicode.GetBytes(v)); w.Write((byte)0); } return m.ToArray(); }
}
