using System.Numerics; using System.Collections.Concurrent; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Text.RegularExpressions;
namespace Forge;
public class Img { public int W, H; public byte[] D;   // BGRA, straight alpha
    public Img(int w, int h) { W = w; H = h; D = new byte[w * h * 4]; }
    public void Png(string f) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(f))); File.WriteAllBytes(f, PngBytes()); }
    public byte[] PngBytes() { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, D, W * 4))); var m = new MemoryStream(); e.Save(m); return m.ToArray(); }
    public static Img Load(byte[] b) { var d = BitmapDecoder.Create(new MemoryStream(b), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]; var c = new FormatConvertedBitmap(d, PixelFormats.Bgra32, null, 0); var i = new Img(c.PixelWidth, c.PixelHeight); c.CopyPixels(i.D, i.W * 4, 0); return i; }
    public void Over(Img s, int x0, int y0, float op = 1) { for (int y = 0; y < s.H; y++) { int Y = y + y0; if (Y < 0 || Y >= H) continue; for (int x = 0; x < s.W; x++) { int X = x + x0; if (X < 0 || X >= W) continue; int a = (y * s.W + x) * 4, b = (Y * W + X) * 4; float sa = s.D[a + 3] / 255f * op; if (sa <= 0) continue; float da = D[b + 3] / 255f, oa = sa + da * (1 - sa); for (int k = 0; k < 3; k++) D[b + k] = (byte)Math.Clamp((s.D[a + k] * sa + D[b + k] * da * (1 - sa)) / oa, 0, 255); D[b + 3] = (byte)(oa * 255); } } }
    public Img Scale(int w, int h) { var o = new Img(w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float x0 = x * (float)W / w, x1 = (x + 1) * (float)W / w, y0 = y * (float)H / h, y1 = (y + 1) * (float)H / h; float r = 0, g = 0, b = 0, a = 0, n = 0; for (int j = (int)y0; j < Math.Max((int)y0 + 1, (int)Math.Ceiling(y1)) && j < H; j++) for (int i = (int)x0; i < Math.Max((int)x0 + 1, (int)Math.Ceiling(x1)) && i < W; i++) { float wt = Math.Max(0.001f, Math.Min(i + 1, x1) - Math.Max(i, x0)) * Math.Max(0.001f, Math.Min(j + 1, y1) - Math.Max(j, y0)); int q = (j * W + i) * 4; float A = D[q + 3] * wt; b += D[q] * A; g += D[q + 1] * A; r += D[q + 2] * A; a += A; n += wt; } int p = (y * w + x) * 4; if (a > 0) { o.D[p] = (byte)Math.Min(255, b / a); o.D[p + 1] = (byte)Math.Min(255, g / a); o.D[p + 2] = (byte)Math.Min(255, r / a); o.D[p + 3] = (byte)Math.Min(255, a / n); } } return o; }
    public Img Crop(int x, int y, int w, int h) { var o = new Img(w, h); for (int j = 0; j < h; j++) if (y + j >= 0 && y + j < H) for (int i = 0; i < w; i++) if (x + i >= 0 && x + i < W) Buffer.BlockCopy(D, ((y + j) * W + x + i) * 4, o.D, (j * w + i) * 4, 4); return o; }
    public Img Clone() { var o = new Img(W, H); D.CopyTo(o.D, 0); return o; }
}
public static class Dds {
    public static Img Decode(byte[] b, int want = 1024) {   // the mip closest to `want`, no smaller
        int h = BitConverter.ToInt32(b, 12), w = BitConverter.ToInt32(b, 16), mips = Math.Max(1, BitConverter.ToInt32(b, 28)); string cc = System.Text.Encoding.ASCII.GetString(b, 84, 4); int p = 128, fmt;
        if (cc == "DX10") { int d = BitConverter.ToInt32(b, 128); p = 148; fmt = d is 71 or 72 ? 1 : d is 77 or 78 ? 3 : d is 74 or 75 ? 2 : d is 83 ? 5 : d is 80 ? 4 : throw new Exception("dxgi " + d); }
        else fmt = cc switch { "DXT1" => 1, "DXT3" => 2, "DXT5" => 3, _ => throw new Exception("dds " + cc) };
        int bs = fmt is 1 or 4 ? 8 : 16; for (int m = 1; m < mips && Math.Max(w, h) / 2 >= want; m++) { p += Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * bs; w = Math.Max(1, w / 2); h = Math.Max(1, h / 2); }
        var o = new Img(w, h); int bw = Math.Max(1, (w + 3) / 4), bh = Math.Max(1, (h + 3) / 4); int p0 = p;
        Parallel.For(0, bh, by => { var col = new byte[16]; var al = new byte[8]; for (int bx = 0; bx < bw; bx++) { int q = p0 + (by * bw + bx) * bs; int cq = fmt is 1 ? q : q + 8; ushort c0 = BitConverter.ToUInt16(b, cq), c1 = BitConverter.ToUInt16(b, cq + 2); void C(int k, int c) { int r = c >> 11, g = c >> 5 & 63, bb = c & 31; col[k] = (byte)(bb * 255 / 31); col[k + 1] = (byte)(g * 255 / 63); col[k + 2] = (byte)(r * 255 / 31); col[k + 3] = 255; } C(0, c0); C(4, c1);
            for (int k = 0; k < 3; k++) if (fmt != 1 || c0 > c1) { col[8 + k] = (byte)((2 * col[k] + col[4 + k]) / 3); col[12 + k] = (byte)((col[k] + 2 * col[4 + k]) / 3); } else { col[8 + k] = (byte)((col[k] + col[4 + k]) / 2); col[12 + k] = 0; } col[11] = 255; col[15] = (byte)(fmt != 1 || c0 > c1 ? 255 : 0);
            uint ix = BitConverter.ToUInt32(b, cq + 4); ulong ai = 0; if (fmt == 3) { al[0] = b[q]; al[1] = b[q + 1]; for (int k = 0; k < 6; k++) al[2 + k] = al[0] > al[1] ? (byte)(((6 - k) * al[0] + (k + 1) * al[1]) / 7) : k < 4 ? (byte)(((4 - k) * al[0] + (k + 1) * al[1]) / 5) : (byte)(k == 4 ? 0 : 255); for (int k = 0; k < 6; k++) ai |= (ulong)b[q + 2 + k] << (8 * k); }
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) { int i = y * 4 + x, X = bx * 4 + x, Y = by * 4 + y; if (X >= w || Y >= h) continue; int c = (int)(ix >> (2 * i) & 3) * 4, d = (Y * w + X) * 4; o.D[d] = col[c]; o.D[d + 1] = col[c + 1]; o.D[d + 2] = col[c + 2]; o.D[d + 3] = fmt == 3 ? al[(int)(ai >> (3 * i) & 7)] : fmt == 2 ? (byte)((b[q + i / 2] >> (i % 2 * 4) & 15) * 17) : col[c + 3]; } } });
        return o;
    }
    static ushort P565(float r, float g, float b) => (ushort)((int)Math.Clamp(r * 31 / 255 + .5f, 0, 31) << 11 | (int)Math.Clamp(g * 63 / 255 + .5f, 0, 63) << 5 | (int)Math.Clamp(b * 31 / 255 + .5f, 0, 31));
    // BC1 (dxgi 72, sRGB) with a full mip chain, the format the game uses for base colour and material maps
    public static byte[] Bc1(Img src, int dxgi = 72) {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms); int mips = 1 + (int)Math.Log2(Math.Max(src.W, src.H));
        w.Write(0x20534444); w.Write(124); w.Write(0x000A1007); w.Write(src.H); w.Write(src.W); w.Write(src.W * src.H / 2); w.Write(1); w.Write(mips); for (int i = 0; i < 11; i++) w.Write(0);
        w.Write(32); w.Write(4); w.Write(0x30315844); for (int i = 0; i < 5; i++) w.Write(0); w.Write(0x401008); for (int i = 0; i < 4; i++) w.Write(0); w.Write(dxgi); w.Write(3); w.Write(0); w.Write(1); w.Write(0);
        var im = src; for (int m = 0; m < mips; m++) { w.Write(Blocks(im)); if (m < mips - 1) im = im.Scale(Math.Max(1, im.W / 2), Math.Max(1, im.H / 2)); } return ms.ToArray();
    }
    static byte[] Blocks(Img s) {
        int bw = (s.W + 3) / 4, bh = (s.H + 3) / 4; var o = new byte[bw * bh * 8];
        Parallel.For(0, bh, by => { var px = new Vector3[16]; for (int bx = 0; bx < bw; bx++) {
            Vector3 mean = default, mn = new(255), mx = new(0); for (int i = 0; i < 16; i++) { int x = Math.Min(s.W - 1, bx * 4 + i % 4), y = Math.Min(s.H - 1, by * 4 + i / 4), q = (y * s.W + x) * 4; px[i] = new(s.D[q + 2], s.D[q + 1], s.D[q]); mean += px[i] / 16; mn = Vector3.Min(mn, px[i]); mx = Vector3.Max(mx, px[i]); }
            var ax = mx - mn; for (int it = 0; it < 4; it++) { Vector3 n = default; foreach (var v in px) { var d = v - mean; n += d * Vector3.Dot(d, ax); } if (n.LengthSquared() < 1e-6f) break; ax = Vector3.Normalize(n); }
            if (ax.LengthSquared() < 1e-6f) ax = new(1, 0, 0); ax = Vector3.Normalize(ax); float lo = 1e9f, hi = -1e9f; foreach (var v in px) { float t = Vector3.Dot(v - mean, ax); lo = Math.Min(lo, t); hi = Math.Max(hi, t); }
            float ins = (hi - lo) / 32; var A = mean + ax * (hi - ins); var B = mean + ax * (lo + ins); ushort c0 = P565(A.X, A.Y, A.Z), c1 = P565(B.X, B.Y, B.Z); if (c0 < c1) (c0, c1) = (c1, c0); uint ix = 0;
            if (c0 != c1) { Vector3 U(ushort c) => new((c >> 11) * 255f / 31, (c >> 5 & 63) * 255f / 63, (c & 31) * 255f / 31); var p0 = U(c0); var p1 = U(c1); var pal = new[] { p0, p1, (2 * p0 + p1) / 3, (p0 + 2 * p1) / 3 }; for (int i = 0; i < 16; i++) { int best = 0; float bd = 1e9f; for (int k = 0; k < 4; k++) { float d = (px[i] - pal[k]).LengthSquared(); if (d < bd) { bd = d; best = k; } } ix |= (uint)best << (2 * i); } }
            int z = (by * bw + bx) * 8; BitConverter.TryWriteBytes(o.AsSpan(z), c0); BitConverter.TryWriteBytes(o.AsSpan(z + 2), c1); BitConverter.TryWriteBytes(o.AsSpan(z + 4), ix); } }); return o;
    }
}
public class Part { public Mesh M; public Matrix4x4 X = Matrix4x4.Identity; public Img Tex, Mat; public bool Cut; }
public static class Files {   // the mod's own files shadow the game's
    public static World World;
    public static string Norm(string n) => n.Replace('/', '\\').ToLowerInvariant();
    public static byte[] Get(string n) => World?.Pack.Get(n) ?? (Path.IsPathRooted(n) && File.Exists(n) ? File.ReadAllBytes(n) : Vanilla.Get(n));
    static ConcurrentDictionary<string, Img> tex = new();
    public static Img Tex(string n) => tex.GetOrAdd(Norm(n), k => { try { var b = Get(k); return b == null ? null : Dds.Decode(b); } catch { return null; } });
    public static string Base(string material, string slot = "base_colour") { var b = Get(material); if (b == null) return null; var m = Regex.Match(System.Text.Encoding.UTF8.GetString(b), @"t_xml_" + slot + @"</slot>\s*<source>([^<]+)<"); return m.Success ? m.Groups[1].Value : null; }
    // a model without a wsmodel names its textures itself; the older ones (buildings, siege machines, campaign ships) still say _diffuse, which the game ships as _base_colour and _material_map
    public static string Old(Mesh m, string slot) { if (slot == "base_colour" && m.Tex.FirstOrDefault(z => z.type == 27).path is { Length: > 0 } b) return b; var d = m.Tex.FirstOrDefault(z => z.type == 0).path; if (string.IsNullOrEmpty(d)) return null; var n = Regex.Replace(d, @"_diffuse(?=\.dds$)", "_" + slot, RegexOptions.IgnoreCase); return n != d && Get(n) != null ? n : slot == "base_colour" ? d : null; }
    public static List<Part> Model(string path, Matrix4x4? x = null, int lod = 0) {
        var X = x ?? Matrix4x4.Identity; var r = new List<Part>(); string geo = path; Dictionary<(int, int), string> mats = new();
        if (path.EndsWith(".wsmodel")) { var s = System.Text.Encoding.UTF8.GetString(Get(path) ?? throw new Exception("no " + path)); geo = Regex.Match(s, "<geometry>([^<]+)<").Groups[1].Value; foreach (Match m in Regex.Matches(s, "part_index=\"(\\d+)\" lod_index=\"(\\d+)\">([^<]+)<")) mats[(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value))] = m.Groups[3].Value; }
        var rm = Rmv2.Parse(Get(geo) ?? throw new Exception("no " + geo)); int i = 0; foreach (var me in rm.Lods[lod]) { string t = mats.TryGetValue((i, lod), out var mt) ? Base(mt) : Old(me, "base_colour"); string mm = mt != null ? Base(mt, "material_map") : Old(me, "material_map"); r.Add(new Part { M = me, X = Matrix4x4.CreateTranslation(me.Pivot) * X, Tex = t == null ? null : Tex(t), Mat = mm == null ? null : Tex(mm), Cut = (mt ?? "").Contains("alpha_on") }); i++; }
        return r;
    }
}
public static class Rast {
    public static bool FlipU = false;
    // orthographic view: yaw around Y, pitch down; fit = world box to frame (null: fit to the parts)
    public static Img Draw(List<Part> parts, int W, int H, float yaw, float pitch, (Vector3 c, float half)? view = null, int ss = 3, Vector3? light = null, float gain = 1.25f, bool white = false) {
        int w = W * ss, h = H * ss; var rot = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateRotationX(pitch * MathF.PI / 180); Vector3 mn = new(1e9f), mx = new(-1e9f);
        foreach (var p in parts) foreach (var v in p.M.V) { var q = Vector3.Transform(Vector3.Transform(v.P, p.X), rot); mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
        var c = (mn + mx) / 2; float sc = Math.Min(w / (mx.X - mn.X), h / (mx.Y - mn.Y)) * 0.96f; if (view is { } vw) { c = Vector3.Transform(vw.c, rot); sc = Math.Min(w, h) / 2f / vw.half; }
        var o = new Img(w, h); var zb = new float[w * h]; Array.Fill(zb, -1e9f); var L = Vector3.Normalize(light ?? new Vector3(-0.45f, 0.75f, 0.65f)); var L2 = Vector3.Normalize(new Vector3(0.8f, 0.1f, 0.3f)); var Hv = Vector3.Normalize(L + Vector3.UnitZ);
        foreach (var p in parts) {
            var nx = p.X * rot; int n = p.M.V.Length; var P = new Vector3[n]; var N = new Vector3[n]; for (int i = 0; i < n; i++) { var q = Vector3.Transform(p.M.V[i].P, nx) - c; P[i] = new(w / 2f + q.X * sc, h / 2f - q.Y * sc, q.Z); N[i] = Vector3.TransformNormal(p.M.V[i].N, nx); }
            for (int t = 0; t + 2 < p.M.I.Length; t += 3) { int a = p.M.I[t], b = p.M.I[t + 1], d = p.M.I[t + 2]; var A = P[a]; var B = P[b]; var C = P[d]; float ar = (B.X - A.X) * (C.Y - A.Y) - (C.X - A.X) * (B.Y - A.Y); if (Math.Abs(ar) < 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Min(A.X, Math.Min(B.X, C.X))), x1 = Math.Min(w - 1, (int)Math.Max(A.X, Math.Max(B.X, C.X)) + 1), y0 = Math.Max(0, (int)Math.Min(A.Y, Math.Min(B.Y, C.Y))), y1 = Math.Min(h - 1, (int)Math.Max(A.Y, Math.Max(B.Y, C.Y)) + 1);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float fx = x + .5f, fy = y + .5f, u = ((B.X - fx) * (C.Y - fy) - (C.X - fx) * (B.Y - fy)) / ar, v = ((C.X - fx) * (A.Y - fy) - (A.X - fx) * (C.Y - fy)) / ar, q = 1 - u - v; if (u < -1e-5f || v < -1e-5f || q < -1e-5f) continue; float z = u * A.Z + v * B.Z + q * C.Z; int k = y * w + x; if (z <= zb[k]) continue;
                    Vector3 col = new(150, 150, 155); float met = 0, al = 255; if (p.Tex != null && !white) { var uv = p.M.V[a].UV * u + p.M.V[b].UV * v + p.M.V[d].UV * q; float U = uv.X - MathF.Floor(uv.X), V_ = uv.Y - MathF.Floor(uv.Y); int tx = Math.Min(p.Tex.W - 1, (int)(U * p.Tex.W)), ty = Math.Min(p.Tex.H - 1, (int)(V_ * p.Tex.H)), tq = (ty * p.Tex.W + tx) * 4; al = p.Tex.D[tq + 3]; if (p.Cut && al < 100) continue; col = new(p.Tex.D[tq + 2], p.Tex.D[tq + 1], p.Tex.D[tq]); if (p.Mat != null) { int mxx = Math.Min(p.Mat.W - 1, (int)(U * p.Mat.W)), my = Math.Min(p.Mat.H - 1, (int)(V_ * p.Mat.H)); met = p.Mat.D[(my * p.Mat.W + mxx) * 4 + 2] / 255f; } }
                    var nn = Vector3.Normalize(N[a] * u + N[b] * v + N[d] * q); if (nn.Z < 0) nn = nn with { Z = -nn.Z * 0.3f }; float df = Math.Max(0, Vector3.Dot(nn, L)), rim = Math.Max(0, Vector3.Dot(nn, L2)) * 0.25f, sp = MathF.Pow(Math.Max(0, Vector3.Dot(nn, Hv)), 24) * (0.15f + 0.75f * met); col *= 1 - 0.45f * met; var lit = col * (0.42f + 0.85f * df + rim) * gain + (Vector3.Lerp(new Vector3(255), col, 0.4f)) * sp;
                    zb[k] = z; int o4 = k * 4; o.D[o4] = (byte)Math.Clamp(lit.Z, 0, 255); o.D[o4 + 1] = (byte)Math.Clamp(lit.Y, 0, 255); o.D[o4 + 2] = (byte)Math.Clamp(lit.X, 0, 255); o.D[o4 + 3] = 255; } } }
        return ss == 1 ? o : o.Scale(W, H);
    }
}
public static class Sheet {
    // contact sheet: each cell = one or more models joined with '+'
    public static void Make(string file, int cols, int cw, int ch, float yaw, float pitch, IEnumerable<string> items) {
        var L = items.ToList(); int rows = (L.Count + cols - 1) / cols; var im = new Img(cols * cw, rows * ch); for (int i = 0; i < im.D.Length; i += 4) { im.D[i] = 72; im.D[i + 1] = 64; im.D[i + 2] = 60; im.D[i + 3] = 255; }
        for (int i = 0; i < L.Count; i++) try { var ps = new List<Part>(); foreach (var f in L[i].Split('+')) ps.AddRange(Files.Model(f)); im.Over(Rast.Draw(ps, cw - 8, ch - 8, yaw, pitch, null, 2, null, 1f), i % cols * cw + 4, i / cols * ch + 4); } catch (Exception e) { Console.WriteLine(L[i] + ": " + e.Message); }
        im.Png(file);
    }
}
