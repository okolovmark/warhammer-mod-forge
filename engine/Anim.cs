using System.Numerics;
using System.Text;
namespace Forge;

/// <summary>The head of an .anim file: its skeleton and its bones. A model's tech folder holds one whose extra bones are the attachment points (ap_...).</summary>
public class Anim {
    public int Ver; public string Skeleton; public List<(string name, int parent)> Bones = new();
    public static Anim Head(byte[] b) {
        var a = new Anim { Ver = BitConverter.ToInt32(b, 0) }; if (a.Ver is < 3 or > 8) throw new ForgeException($"animation version {a.Ver}"); int l = BitConverter.ToUInt16(b, 12), p = 14 + l; a.Skeleton = Encoding.ASCII.GetString(b, 14, l);
        int flags = p + 4 <= b.Length ? BitConverter.ToInt32(b, p) : 0; if (flags is > 0 and < 50) { int q = p + 4; bool ok = true; for (int i = 0; i < flags && ok; i++) { int n = q + 2 <= b.Length ? BitConverter.ToUInt16(b, q) : 999; ok = n < 80; q += 2 + n + 4; } if (ok) foreach (var at in new[] { q, q + 4 }) if (at < b.Length && Read(b, at) is { } named) { a.Bones = named; return a; } }   // named flags with a number each come first
        for (int skip = 0; skip <= 16; skip += 4) if (Read(b, p + skip) is { } bones) { a.Bones = bones; return a; }
        if (a.Ver == 8 && p + 12 <= b.Length && flags == 0 && BitConverter.ToInt32(b, p + 8) == 0) return a;   // a still without bones: the end of a wreck
        throw new ForgeException("no bone list where one is expected"); }   // versions differ in the few numbers between the name and the list
    /// <summary>Pieces and frames of a version 8 animation. A piece holds 64 frames: vanilla cuts whatever is longer, and the battle dies on a piece that is not. (0, 0) where the head is of another kind.</summary>
    public static (int pieces, int frames) Length(byte[] b) { if (BitConverter.ToInt32(b, 0) != 8) return (0, 0); int p = 14 + BitConverter.ToUInt16(b, 12); if (BitConverter.ToInt32(b, p) != 0) return (0, 0); float time = BitConverter.ToSingle(b, p + 4); int n = BitConverter.ToInt32(b, p + 8); p += 12; if (n is < 1 or > 1000) return (0, 0); for (int i = 0; i < n; i++) { if (p + 2 > b.Length) return (0, 0); p += 6 + BitConverter.ToUInt16(b, p); } return p + 8 > b.Length ? (0, 0) : (BitConverter.ToInt32(b, p + 4), (int)MathF.Round(time * BitConverter.ToSingle(b, 8)) + 1); }
    /// <summary>Where a movement of version 8 has every bone in every frame, beside its parent. Each bone says for its place and its turn how many bytes a frame has of it: more than 0 in every frame, less than 0 once
    /// for all, 0 none: it stays as the skeleton has it. 12 and 8 bytes are plain floats and shorts; 3 and 4 are signed bytes, each a part of the bone's range. (every movement of the Dwarfs comes out whole)</summary>
    /// <param name="rest">what the skeleton has, null: read from the game</param>
    public static (Vector3 at, Quaternion turn)[][] Frames(byte[] b, (Vector3 at, Quaternion turn)[] rest = null) {
        if (BitConverter.ToInt32(b, 0) != 8) throw new ForgeException("a movement of version 8 is expected"); int p = 14 + BitConverter.ToUInt16(b, 12) + 8; (Vector3 at, Quaternion turn)[] Rest() => rest ??= Rested(Head(b).Skeleton); int Int() { p += 4; return BitConverter.ToInt32(b, p - 4); } float F() { p += 4; return BitConverter.ToSingle(b, p - 4); }
        int n = Int(); for (int i = 0; i < n; i++) p += 6 + BitConverter.ToUInt16(b, p); Int(); int pieces = Int(); var all = new List<(Vector3, Quaternion)[]>();
        while (pieces-- > 0) {
            sbyte[] Rates() { p += n; return Enumerable.Range(p - n, n).Select(i => (sbyte)b[i]).ToArray(); } var place = Rates(); var turn = Rates(); int places = Int(), turns = Int(); if (places != 0 && places != n || turns != 0 && turns != n) throw new ForgeException($"ranges of {places} and {turns} bones where {n} are expected");
            float[][] Range(int many, int k) => Enumerable.Range(0, many).Select(_ => Enumerable.Range(0, k).Select(_ => F()).ToArray()).ToArray(); var pr = Range(places, 6); var tr = Range(turns, 8);
            float Part(float[] r, int k, int c) => r[k + c] + (sbyte)b[p++] / 127f * r[c]; float Short() { p += 2; return BitConverter.ToInt16(b, p - 2) / 32767f; }
            Vector3 Place(int i, int rate) => rate switch { 0 => Rest()[i].at, 3 => new(Part(pr[i], 3, 0), Part(pr[i], 3, 1), Part(pr[i], 3, 2)), 12 => new(F(), F(), F()), _ => throw new ForgeException($"a place in {rate} bytes") };
            Quaternion Turn(int i, int rate) => Quaternion.Normalize(rate switch { 0 => Rest()[i].turn, 4 => new(Part(tr[i], 4, 0), Part(tr[i], 4, 1), Part(tr[i], 4, 2), Part(tr[i], 4, 3)), 8 => new(Short(), Short(), Short(), Short()), 16 => new(F(), F(), F(), F()), _ => throw new ForgeException($"a turn in {rate} bytes") });
            var still = new (Vector3 at, Quaternion turn)[n]; Int(); Int(); for (int i = 0; i < n; i++) if (place[i] <= 0) still[i].at = Place(i, -place[i]); for (int i = 0; i < n; i++) if (turn[i] <= 0) still[i].turn = Turn(i, -turn[i]);
            Int(); Int(); int frames = Int(); for (int f = 0; f < frames; f++) { var one = ((Vector3 at, Quaternion turn)[])still.Clone(); for (int i = 0; i < n; i++) if (place[i] > 0) one[i].at = Place(i, place[i]); for (int i = 0; i < n; i++) if (turn[i] > 0) one[i].turn = Turn(i, turn[i]); all.Add(one); } }
        if (p != b.Length) throw new ForgeException($"the movement ends at {p}, the file at {b.Length}"); return all.ToArray(); }
    /// <summary>The pose a skeleton is made in.</summary>
    public static (Vector3 at, Quaternion turn)[] Rested(string skeleton) => Frames(Vanilla.Get($@"animations\skeletons\{skeleton}.anim") ?? throw new ForgeException("no skeleton " + skeleton))[0];
    /// <summary>The same as places in the space of the model: a bone after its parents.</summary>
    public Matrix4x4[] World((Vector3 at, Quaternion turn)[] frame) { var w = new Matrix4x4[frame.Length]; for (int i = 0; i < w.Length; i++) { w[i] = Matrix4x4.CreateFromQuaternion(frame[i].turn) * Matrix4x4.CreateTranslation(frame[i].at); if (Bones[i].parent >= 0) w[i] *= w[Bones[i].parent]; } return w; }
    static List<(string, int)> Read(byte[] b, int p) {
        if (p + 4 > b.Length) return null; int n = BitConverter.ToInt32(b, p); p += 4; if (n is < 1 or > 1000) return null; var r = new List<(string, int)>();
        for (int i = 0; i < n; i++) { if (p + 2 > b.Length) return null; int l = BitConverter.ToUInt16(b, p); p += 2; if (l is < 1 or > 80 || p + l + 4 > b.Length) return null; for (int k = 0; k < l; k++) if (b[p + k] is < 32 or > 126) return null; var s = Encoding.ASCII.GetString(b, p, l); p += l; int parent = BitConverter.ToInt32(b, p); p += 4; if (parent < -1 || parent >= n) return null; r.Add((s, parent)); } return r; }
}
