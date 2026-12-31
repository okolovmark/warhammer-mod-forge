using System.Text;
namespace Forge;

/// <summary>Sets of movements as the battle knows them: a key of battle_animations_table, and for every slot (stand, fire, load ...) the .anim, .anm.meta and sound it plays.
/// Vanilla has them as single .bin files too; those of a mod count only inside an .animpack.</summary>
public record Moves(string Key, string Skeleton, List<(int slot, string[] files)> Slots) {
    public const string Folder = @"animations\database\battle\bin\";
    public static Moves Bin(byte[] b) { int p = 0; int Int() { p += 4; return BitConverter.ToInt32(b, p - 4); } string Str() { int l = BitConverter.ToUInt16(b, p); p += 2 + l; return Encoding.UTF8.GetString(b, p - l, l); }
        int version = Int(); if (version != 4) throw new ForgeException($"movements of version {version}, the game has 4"); Int(); var head = Enumerable.Range(0, 6).Select(_ => Str()).ToArray(); var slots = new List<(int, string[])>(); int n = Int(); for (int i = 0; i < n; i++) { int id = Int(); p += 13; int refs = Int(); for (int r = 0; r < refs; r++) slots.Add((id, new[] { Str(), Str(), Str() })); if (refs == 0) slots.Add((id, Array.Empty<string>())); }
        if (p != b.Length) throw new ForgeException($"{b.Length - p} bytes left after the last slot"); return new(head[0], head[3], slots); }
    /// <summary>An .animpack: count, then name, size and bytes of every file.</summary>
    public static List<(string name, byte[] data)> Unpack(byte[] b) { int p = 0; int Int() { p += 4; return BitConverter.ToInt32(b, p - 4); } var o = new List<(string, byte[])>(); int n = Int(); for (int i = 0; i < n; i++) { int l = BitConverter.ToUInt16(b, p); p += 2 + l; var s = Encoding.UTF8.GetString(b, p - l, l); int size = Int(); if (size < 0 || p + size > b.Length) throw new ForgeException($"{s} runs past the end"); o.Add((s, b[p..(p + size)])); p += size; } if (p != b.Length) throw new ForgeException($"{b.Length - p} bytes left after the last file"); return o; }
    public static byte[] Pack(IEnumerable<(string name, byte[] data)> files) { var l = files.ToList(); var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(l.Count); foreach (var (s, d) in l) { var x = Encoding.UTF8.GetBytes(s); w.Write((ushort)x.Length); w.Write(x); w.Write(d.Length); w.Write(d); } return m.ToArray(); }
}
