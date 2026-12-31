using System.Runtime.InteropServices; using System.Text;
namespace Forge;

public static class Zstd {
    static Zstd() => NativeLibrary.SetDllImportResolver(typeof(Zstd).Assembly, (n, a, p) => n != "libzstd" ? IntPtr.Zero : NativeLibrary.Load(Find()));
    static string Find() => new[] { @"C:\Program Files\Git\mingw64\bin\libzstd.dll", Path.Combine(AppContext.BaseDirectory, "libzstd.dll") }.FirstOrDefault(File.Exists) ?? throw new ForgeException("libzstd.dll not found: it ships with Git for Windows");
    [DllImport("libzstd")] static extern nuint ZSTD_decompress(byte[] dst, nuint cap, byte[] src, nuint n);
    [DllImport("libzstd")] static extern nuint ZSTD_compress(byte[] dst, nuint cap, byte[] src, nuint n, int level);
    [DllImport("libzstd")] static extern nuint ZSTD_compressBound(nuint n);
    [DllImport("libzstd")] static extern uint ZSTD_isError(nuint c);
    /// <summary>A compressed pack entry: u32 unpacked size, then a zstd or an lz4 frame.</summary>
    public static byte[] Unpack(byte[] b) {
        int n = BitConverter.ToInt32(b, 0); uint magic = BitConverter.ToUInt32(b, 4);
        if (magic == 0x184D2204) return Lz4.Unframe(b, 4, n); if (magic != 0xFD2FB528) throw new ForgeException($"unknown compression {magic:x8}");
        var d = new byte[n]; var s = b[4..]; if (ZSTD_isError(ZSTD_decompress(d, (nuint)n, s, (nuint)s.Length)) != 0) throw new ForgeException("zstd: broken frame"); return d; }
    public static byte[] Pack(byte[] b) {
        var t = new byte[(int)ZSTD_compressBound((nuint)b.Length)]; var r = ZSTD_compress(t, (nuint)t.Length, b, (nuint)b.Length, 9); if (ZSTD_isError(r) != 0) throw new ForgeException("zstd");
        var o = new byte[(int)r + 4]; BitConverter.GetBytes(b.Length).CopyTo(o, 0); Array.Copy(t, 0, o, 4, (int)r); return o; }
}

public class Entry { public string Name, Pack; public long Off; public uint Size; public bool Comp; public byte[] Bytes; public byte[] Read() { if (Bytes != null) return Bytes; using var fs = File.OpenRead(Pack); fs.Position = Off; var b = new byte[Size]; fs.ReadExactly(b); return Comp ? Zstd.Unpack(b) : b; } }

/// <summary>A .pack archive (PFH5). Names are lower case with back slashes, as the game compares them.</summary>
public class Pack {
    public string File; public uint Flags, Stamp; public List<string> Depends = new(); public List<Entry> Entries = new(); public long DataEnd, Length;
    Dictionary<string, Entry> map; public Dictionary<string, Entry> Map => map ??= Entries.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First());
    public static string Norm(string n) => n.Replace('/', '\\').ToLowerInvariant();
    public byte[] Get(string name) => Map.TryGetValue(Norm(name), out var e) ? e.Read() : null;

    public static Pack Open(string path) {
        using var fs = System.IO.File.OpenRead(path); using var br = new BinaryReader(fs); var p = new Pack { File = path, Length = fs.Length };
        if (fs.Length < 28 || Encoding.ASCII.GetString(br.ReadBytes(4)) != "PFH5") throw new ForgeException("not a PFH5 pack: " + path);
        p.Flags = br.ReadUInt32(); br.ReadUInt32(); uint depSize = br.ReadUInt32(), count = br.ReadUInt32(), idxSize = br.ReadUInt32(); p.Stamp = br.ReadUInt32(); if ((p.Flags & 0x100) != 0) br.ReadBytes(20);
        long off = fs.Position + depSize + idxSize; var dep = br.ReadBytes((int)depSize); var x = br.ReadBytes((int)idxSize); int q = 0; bool stamp = (p.Flags & 0x40) != 0;
        p.Depends = Encoding.UTF8.GetString(dep).Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
        for (uint i = 0; i < count; i++) { var e = new Entry { Pack = path, Size = BitConverter.ToUInt32(x, q) }; q += stamp ? 8 : 4; e.Comp = x[q++] != 0; int z = Array.IndexOf(x, (byte)0, q); e.Name = Norm(Encoding.UTF8.GetString(x, q, z - q)); q = z + 1; e.Off = off; off += e.Size; p.Entries.Add(e); }
        p.DataEnd = off; return p;
    }
    const int StampAt = 24; static uint Seconds(DateTimeOffset? t) => (uint)(t ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
    /// <summary>Gives a pack the present time. The launcher marked a pack without a real time as outdated after a patch, so what goes into the game or to the Workshop carries the time it went there.</summary>
    public static void StampNow(string path) { using var fs = System.IO.File.Open(path, FileMode.Open, FileAccess.Write); fs.Position = StampAt; fs.Write(BitConverter.GetBytes(Seconds(null))); }
    /// <summary>Writes a mod pack: entries sorted by name; tables, texts and scripts plain, everything else over 1 KB compressed.</summary>
    /// <param name="stamp">when it was built; now, when left out</param>
    public static void Write(string path, IDictionary<string, byte[]> files, DateTimeOffset? stamp = null) {
        var idx = new MemoryStream(); var data = new List<byte[]>();
        foreach (var (n0, raw) in files.OrderBy(f => Norm(f.Key), StringComparer.Ordinal)) { var n = Norm(n0); bool plain = raw.Length < 1024 || n.StartsWith("db\\") || n.StartsWith("text\\") || n.EndsWith(".lua"); var b = plain ? raw : Zstd.Pack(raw); idx.Write(BitConverter.GetBytes(b.Length)); idx.WriteByte((byte)(plain ? 0 : 1)); idx.Write(Encoding.UTF8.GetBytes(n)); idx.WriteByte(0); data.Add(b); }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); using var w = new BinaryWriter(System.IO.File.Create(path)); var ix = idx.ToArray();
        w.Write(Encoding.ASCII.GetBytes("PFH5")); w.Write(3u); w.Write(0u); w.Write(0u); w.Write((uint)data.Count); w.Write((uint)ix.Length); w.Write(Seconds(stamp)); w.Write(ix); foreach (var b in data) w.Write(b);
    }
}

/// <summary>The game's own files. Only packs its manifest lists count, so a mod copied into data\ never passes for the game.</summary>
public static class Vanilla {
    static readonly Lazy<Dictionary<string, Entry>> all = new(Index);   // Lazy: the checks run in parallel, nobody may see it half built
    public static Dictionary<string, Entry> All => all.Value;
    static Dictionary<string, Entry> Index() {
        var all = new Dictionary<string, Entry>(StringComparer.Ordinal); var manifest = Path.Combine(Paths.Data, "manifest.txt"); if (!File.Exists(manifest)) throw new ForgeException("the game is not found at " + Paths.Game);
        var packs = File.ReadAllLines(manifest).Select(l => l.Split('\t')[0].Trim()).Where(n => n.EndsWith(".pack") && !n.StartsWith("tile0") && !n.StartsWith("tile1")).Where(n => File.Exists(Path.Combine(Paths.Data, n))).ToList();
        foreach (var l in packs.AsParallel().AsOrdered().Select(n => Pack.Open(Path.Combine(Paths.Data, n)).Entries)) foreach (var e in l) all.TryAdd(e.Name, e); return all; }
    public static byte[] Get(string name) => All.TryGetValue(Pack.Norm(name), out var e) ? e.Read() : null;
    public static bool Has(string name) => All.ContainsKey(Pack.Norm(name));
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Table>> tables = new();   // a lock per table: one global lock made the parallel checks wait in line
    /// <summary>A vanilla table, or null when the game has none of that name or the schema no layout for its version.</summary>
    public static Table TryTable(string name) => tables.GetOrAdd(Schema.Norm(name), n => new(() => { var b = Get($@"db\{n}_tables\data__"); try { return b == null ? null : Forge.Table.Parse(n, b); } catch (ForgeException) { return null; } })).Value;
    public static Table Table(string name) => TryTable(name) ?? throw new ForgeException($"vanilla table {name}: missing, or its version is not in the schema");
    static readonly Lazy<Dictionary<string, string>> loc = new(ReadLoc); public static Dictionary<string, string> Loc => loc.Value;
    static Dictionary<string, string> ReadLoc() { var loc = new Dictionary<string, string>(); foreach (var e in All.Values.Where(e => e.Name.StartsWith(@"text\db\") && e.Name.EndsWith(".loc") && Path.GetFileName(e.Pack) == "local_en.pack")) foreach (var (k, v) in Forge.Loc.Parse(e.Read())) loc[k] = v; return loc; }
}
