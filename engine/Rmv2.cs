using System.Numerics; using System.Text;
namespace Forge;
public struct Vtx { public Vector3 P, N, T, B; public Vector2 UV, UV1; public byte B0, B1, B2, B3; public byte W0, W1, W2, W3; public uint Col; }
public class Attach { public string Name; public Matrix4x4 M; public int Bone; public byte[] Raw; }
public class Mesh { public ushort Mat, Flags; public ushort VFmt; public int Stride; public string Name, Dir, Filter; public List<Attach> At = new(); public List<(int type, string path)> Tex = new(); public byte[] Params; public int[] PCount = new int[4];
    public Vector3 Pivot; public byte[] Mats; public int MatIdx, ParentIdx; public byte[] Shader; public Vtx[] V; public ushort[] I; public byte[] MatRaw; public byte Pad0, Pad1; }
public class Rmv2 {
    public int Ver; public string Skel; public List<List<Mesh>> Lods = new(); public List<(float dist, uint level, uint q)> LodInfo = new();
    static string Z(byte[] b, int p, int n) { int e = Array.IndexOf(b, (byte)0, p, n); return Encoding.ASCII.GetString(b, p, (e < 0 ? p + n : e) - p); }
    static float H(byte[] b, int p) => (float)BitConverter.ToHalf(b, p);
    static Vector3 N3(byte[] b, int p) => new((b[p] / 255f) * 2 - 1, (b[p + 1] / 255f) * 2 - 1, (b[p + 2] / 255f) * 2 - 1);
    public static Rmv2 Parse(byte[] b) {
        var m = new Rmv2(); if (Encoding.ASCII.GetString(b, 0, 4) != "RMV2") throw new Exception("not RMV2");
        m.Ver = BitConverter.ToInt32(b, 4); int lods = BitConverter.ToInt32(b, 8); m.Skel = Z(b, 12, 128); int p = 140; int lh = m.Ver >= 7 ? 28 : 20;
        for (int l = 0; l < lods; l++, p += lh) {
            int mc = BitConverter.ToInt32(b, p), start = BitConverter.ToInt32(b, p + 12); m.LodInfo.Add((BitConverter.ToSingle(b, p + 16), lh == 28 ? BitConverter.ToUInt32(b, p + 20) : (uint)l, lh == 28 ? BitConverter.ToUInt32(b, p + 24) : 0));
            var list = new List<Mesh>(); int q = start;
            for (int i = 0; i < mc; i++) {
                var x = new Mesh { Mat = BitConverter.ToUInt16(b, q), Flags = BitConverter.ToUInt16(b, q + 2) }; int size = BitConverter.ToInt32(b, q + 4), vo = BitConverter.ToInt32(b, q + 8), vc = BitConverter.ToInt32(b, q + 12), io = BitConverter.ToInt32(b, q + 16), ic = BitConverter.ToInt32(b, q + 20);
                x.Shader = b[(q + 48)..(q + 80)]; int h = q + 80; x.MatRaw = b[h..(q + vo)];
                if (vo - 80 >= 860) {
                    x.VFmt = BitConverter.ToUInt16(b, h); x.Name = Z(b, h + 2, 32); x.Dir = Z(b, h + 34, 256); x.Filter = Z(b, h + 290, 256); x.Pad0 = b[h + 546]; x.Pad1 = b[h + 547];
                    x.Pivot = new(BitConverter.ToSingle(b, h + 548), BitConverter.ToSingle(b, h + 552), BitConverter.ToSingle(b, h + 556)); x.Mats = b[(h + 560)..(h + 704)]; x.MatIdx = BitConverter.ToInt32(b, h + 704); x.ParentIdx = BitConverter.ToInt32(b, h + 708);
                    int ac = BitConverter.ToInt32(b, h + 712), tc = BitConverter.ToInt32(b, h + 716); for (int k = 0; k < 4; k++) x.PCount[k] = BitConverter.ToInt32(b, h + 720 + k * 4);
                    int r = h + 860;
                    for (int k = 0; k < ac; k++, r += 84) { float F(int z) => BitConverter.ToSingle(b, r + 32 + z * 4); x.At.Add(new Attach { Name = Z(b, r, 32), Bone = BitConverter.ToInt32(b, r + 80), Raw = b[r..(r + 84)], M = new Matrix4x4(F(0), F(4), F(8), 0, F(1), F(5), F(9), 0, F(2), F(6), F(10), 0, F(3), F(7), F(11), 1) }); }
                    for (int k = 0; k < tc; k++, r += 260) x.Tex.Add((BitConverter.ToInt32(b, r), Z(b, r + 4, 256)));
                    x.Params = b[r..(q + vo)];
                } else { x.Name = "mat" + x.Mat; }
                x.Stride = vc == 0 ? 0 : (io - vo) / vc; x.V = new Vtx[vc]; x.I = new ushort[ic];
                for (int k = 0; k < vc; k++) x.V[k] = Read(b, q + vo + k * x.Stride, x.VFmt, x.Stride);
                Buffer.BlockCopy(b, q + io, x.I, 0, ic * 2); list.Add(x); q += size;
            }
            m.Lods.Add(list);
        }
        return m;
    }
    static Vtx Read(byte[] b, int p, int fmt, int st) {
        var v = new Vtx { W0 = 255, Col = 0xffffffff }; float w = H(b, p + 6); if (w == 0 || float.IsNaN(w)) w = 1; if (fmt == 0) w = H(b, p + 6) is 0 ? 1 : H(b, p + 6);
        v.P = new Vector3(H(b, p), H(b, p + 2), H(b, p + 4)) * w;
        if (fmt == 3) { v.B0 = b[p + 8]; v.B1 = b[p + 9]; v.W0 = b[p + 10]; v.W1 = b[p + 11]; v.N = N3(b, p + 12); v.UV = new(H(b, p + 16), H(b, p + 18)); v.T = N3(b, p + 20); v.B = N3(b, p + 24); if (st >= 32) v.Col = BitConverter.ToUInt32(b, p + 28); }
        else if (fmt == 4) { v.B0 = b[p + 8]; v.B1 = b[p + 9]; v.B2 = b[p + 10]; v.B3 = b[p + 11]; v.W0 = b[p + 12]; v.W1 = b[p + 13]; v.W2 = b[p + 14]; v.W3 = b[p + 15]; v.N = N3(b, p + 16); v.UV = new(H(b, p + 20), H(b, p + 22)); v.T = N3(b, p + 24); v.B = N3(b, p + 28); if (st >= 36) v.Col = BitConverter.ToUInt32(b, p + 32); }
        else { v.UV = new(H(b, p + 8), H(b, p + 10)); v.UV1 = new(H(b, p + 12), H(b, p + 14)); v.N = N3(b, p + 16); v.T = N3(b, p + 20); v.B = N3(b, p + 24); }
        return v;
    }
    public string Info(bool at = true) {
        var s = new StringBuilder($"v{Ver} skel={Skel} lods={Lods.Count}\n");
        for (int l = 0; l < Lods.Count; l++) { s.Append($" LOD{l} dist={LodInfo[l].dist} level={LodInfo[l].level} q={LodInfo[l].q:x}\n"); if (l > 0 && Lods.Count > 1) { s.Append("   " + Lods[l].Count + " meshes " + Lods[l].Sum(x => x.V.Length) + "v\n"); continue; }
            foreach (var x in Lods[l]) { var a = x.V.Length > 0 ? x.V.Aggregate((mn: new Vector3(1e9f), mx: new Vector3(-1e9f)), (c, v) => (Vector3.Min(c.mn, v.P), Vector3.Max(c.mx, v.P))) : default; s.Append($"   mat={x.Mat} fl={x.Flags} vf={x.VFmt} st={x.Stride} '{x.Name}' dir='{x.Dir}' v={x.V.Length} i={x.I.Length} mi={x.MatIdx} box={a.mn:F2}..{a.mx:F2} bones=[{string.Join(",", x.V.SelectMany(v => new[] { v.B0, v.W1 > 0 ? v.B1 : v.B0 }).Distinct().OrderBy(z => z).Take(40))}] tex={string.Join(" ", x.Tex.Select(t => t.type + ":" + Path.GetFileName(t.path)))}\n"); if (at) s.Append("      at: " + string.Join(" ", x.At.Select(a => $"{a.Name}#{a.Bone}")) + "\n"); } }
        return s.ToString();
    }
}
