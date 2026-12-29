namespace Forge;
public static class Lz4 {   // LZ4 frame format, decode only
    public static byte[] Unframe(byte[] b, int p, int outSize) {
        var d = new byte[outSize]; int o = 0; p += 4; byte flg = b[p]; p += 2; if ((flg & 8) != 0) p += 8; if ((flg & 1) != 0) p += 4; p++;
        while (true) {
            uint sz = BitConverter.ToUInt32(b, p); p += 4; if (sz == 0) break; bool raw = (sz & 0x80000000) != 0; int n = (int)(sz & 0x7fffffff);
            if (raw) { Array.Copy(b, p, d, o, n); o += n; } else o = Block(b, p, n, d, o);
            p += n; if ((flg & 16) != 0) p += 4;
        }
        if (o != outSize) throw new Exception($"lz4: {o} of {outSize}"); return d;
    }
    static int Block(byte[] s, int p, int n, byte[] d, int o) {
        int end = p + n;
        while (p < end) {
            int t = s[p++], lit = t >> 4; if (lit == 15) { int x; do { x = s[p++]; lit += x; } while (x == 255); }
            Array.Copy(s, p, d, o, lit); p += lit; o += lit; if (p >= end) break;
            int off = s[p] | s[p + 1] << 8; p += 2; int len = (t & 15) + 4; if ((t & 15) == 15) { int x; do { x = s[p++]; len += x; } while (x == 255); }
            for (int i = 0; i < len; i++, o++) d[o] = d[o - off];
        }
        return o;
    }
}
