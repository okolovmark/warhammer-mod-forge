using System.Text;
namespace Forge;

/// <summary>The head of an .anim file: its skeleton and its bones. A model's tech folder holds one whose extra bones are the attachment points (ap_...).</summary>
public class Anim {
    public int Ver; public string Skeleton; public List<(string name, int parent)> Bones = new();
    public static Anim Head(byte[] b) {
        var a = new Anim { Ver = BitConverter.ToInt32(b, 0) }; if (a.Ver is < 3 or > 8) throw new ForgeException($"animation version {a.Ver}"); int l = BitConverter.ToUInt16(b, 12), p = 14 + l; a.Skeleton = Encoding.ASCII.GetString(b, 14, l);
        int flags = p + 4 <= b.Length ? BitConverter.ToInt32(b, p) : 0; if (flags is > 0 and < 50) { int q = p + 4; bool ok = true; for (int i = 0; i < flags && ok; i++) { int n = q + 2 <= b.Length ? BitConverter.ToUInt16(b, q) : 999; ok = n < 80; q += 2 + n + 4; } if (ok) foreach (var at in new[] { q, q + 4 }) if (at < b.Length && Read(b, at) is { } named) { a.Bones = named; return a; } }   // named flags with a number each come first
        for (int skip = 0; skip <= 16; skip += 4) if (Read(b, p + skip) is { } bones) { a.Bones = bones; return a; } throw new ForgeException("no bone list where one is expected"); }   // versions differ in the few numbers between the name and the list
    static List<(string, int)> Read(byte[] b, int p) {
        if (p + 4 > b.Length) return null; int n = BitConverter.ToInt32(b, p); p += 4; if (n is < 1 or > 1000) return null; var r = new List<(string, int)>();
        for (int i = 0; i < n; i++) { if (p + 2 > b.Length) return null; int l = BitConverter.ToUInt16(b, p); p += 2; if (l is < 1 or > 80 || p + l + 4 > b.Length) return null; for (int k = 0; k < l; k++) if (b[p + k] is < 32 or > 126) return null; var s = Encoding.ASCII.GetString(b, p, l); p += l; int parent = BitConverter.ToInt32(b, p); p += 4; if (parent < -1 || parent >= n) return null; r.Add((s, parent)); } return r; }
}
