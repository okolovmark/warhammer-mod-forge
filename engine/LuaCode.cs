using System.Text;
namespace Forge;

/// <summary>What one Lua file does, read without running it: syntax (strict 5.1, the game's version), global names, method calls.</summary>
public class LuaFacts {
    public record Use(string Name, int Line);
    public List<Use> Errors = new(), GlobalReads = new(), GlobalWrites = new(), Methods = new(), Calls = new(), Strings = new(), DefinedMethods = new(), UnusedLocals = new();
    /// <summary>A method call: receiver is its name when it is one plain name; Open: the last argument may be several values.</summary>
    public record Site(string Receiver, string Method, int Line, int Args, bool Open, string[] Literals);
    public List<Site> Sites = new();
    /// <summary>A call into one of Lua's own libraries, string.find(...): the receiver is the library.</summary>
    public List<Site> Library = new();
    public List<LuaCode.Tok> Toks;
}

/// <summary>A small recursive-descent reader of Lua 5.1. It keeps scopes, so a global read is told from a local one.</summary>
public class LuaCode {
    public enum K { Name, Keyword, Number, String, Op, End }
    public struct Tok { public K Kind; public string S; public int Line, Pos, Len; public override string ToString() => $"{S}@{Line}"; }
    static readonly HashSet<string> Keywords = new("and break do else elseif end false for function if in local nil not or repeat return then true until while".Split(' '));
    readonly string src; readonly List<Tok> toks = new(); int p; readonly LuaFacts f = new();
    class Local { public string Name; public int Line; public bool Used; }
    readonly Stack<List<Local>> scopes = new();
    class Err : Exception { public int Line; public Err(int l, string m) : base(m) => Line = l; }

    LuaCode(string s) => src = s;
    public static LuaFacts Read(string source) {
        var c = new LuaCode(source.StartsWith("\ufeff") ? source[1..] : source);
        try { c.Lex(); c.f.Toks = c.toks; c.Push(); c.Block(); if (c.T.Kind != K.End) throw new Err(c.T.Line, $"'{c.T.S}' where the file should end"); c.Pop(); } catch (Err e) { c.f.Errors.Add(new(e.Message, e.Line)); }
        return c.f; }

    void Lex() {
        int i = 0, line = 1; int n = src.Length;
        void Add(K k, string s, int start) => toks.Add(new Tok { Kind = k, S = s, Line = line, Pos = start, Len = i - start });
        bool Long(out string body) { body = null; int j = i + 1, eq = 0; while (j < n && src[j] == '=') { eq++; j++; } if (j >= n || src[j] != '[') return false; var close = "]" + new string('=', eq) + "]"; int e = src.IndexOf(close, j + 1, StringComparison.Ordinal); if (e < 0) throw new Err(line, "a long bracket is never closed"); body = src[(j + 1)..e]; i = e + close.Length; return true; }
        while (i < n) { char c = src[i]; int st = i;
            if (c == '\n') { line++; i++; } else if (char.IsWhiteSpace(c)) i++;
            else if (c == '-' && i + 1 < n && src[i + 1] == '-') { i += 2; if (i < n && src[i] == '[') { if (Long(out var b)) { line += b.Count(x => x == '\n'); continue; } } while (i < n && src[i] != '\n') i++; }
            else if (char.IsAsciiLetter(c) || c == '_') { while (i < n && (char.IsAsciiLetterOrDigit(src[i]) || src[i] == '_')) i++; var w = src[st..i]; Add(Keywords.Contains(w) ? K.Keyword : K.Name, w, st); }
            else if (char.IsAsciiDigit(c) || c == '.' && i + 1 < n && char.IsAsciiDigit(src[i + 1])) { if (c == '0' && i + 1 < n && src[i + 1] is 'x' or 'X') { i += 2; while (i < n && char.IsAsciiHexDigit(src[i])) i++; } else { while (i < n && (char.IsAsciiDigit(src[i]) || src[i] == '.')) i++; if (i < n && src[i] is 'e' or 'E') { i++; if (i < n && src[i] is '+' or '-') i++; while (i < n && char.IsAsciiDigit(src[i])) i++; } } if (i < n && (char.IsAsciiLetterOrDigit(src[i]) || src[i] == '_')) throw new Err(line, $"malformed number near '{src[st..(i + 1)]}'"); Add(K.Number, src[st..i], st); }
            else if (c is '"' or '\'') { var sb = new StringBuilder(); int l0 = line; i++; while (true) { if (i >= n || src[i] == '\n') throw new Err(l0, "a string is never closed"); if (src[i] == c) { i++; break; } if (src[i] == '\\') { i++; if (i >= n) throw new Err(l0, "a string is never closed"); if (src[i] == '\n') line++; if (src[i] is 'x' or 'z' or 'u') throw new Err(line, $"escape \\{src[i]} is not Lua 5.1"); sb.Append(src[i] switch { 'n' => '\n', 't' => '\t', _ => src[i] }); i++; } else sb.Append(src[i++]); } Add(K.String, sb.ToString(), st); }
            else if (c == '[' && i + 1 < n && src[i + 1] is '[' or '=' && Long(out var body)) { Add(K.String, body, st); line += body.Count(x => x == '\n'); }
            else { string op = src[i..Math.Min(n, i + 3)] == "..." ? "..." : i + 1 < n && src[i..(i + 2)] is "==" or "~=" or "<=" or ">=" or ".." ? src[i..(i + 2)] : c.ToString(); if (op.Length == 1 && !"+-*/%^#<>=(){}[];:,.".Contains(c)) throw new Err(line, $"'{c}' is not Lua 5.1"); if (op == ":" && i + 1 < n && src[i + 1] == ':') throw new Err(line, "labels (::name::) are not Lua 5.1"); i += op.Length; Add(K.Op, op, st); }
        }
        toks.Add(new Tok { Kind = K.End, S = "<end>", Line = line, Pos = n });
    }

    Tok T => toks[p]; bool Is(string s) => T.S == s && T.Kind is K.Op or K.Keyword && T.S == s && T.Kind != K.String;
    bool Take(string s) { if (!Is(s)) return false; p++; return true; }
    void Need(string s, int open = 0) { if (!Take(s)) throw new Err(T.Line, $"'{s}' expected{(open > 0 ? $" (to close line {open})" : "")} near '{T.S}'"); }
    string Name() { if (T.Kind != K.Name) throw new Err(T.Line, $"a name expected near '{T.S}'"); return toks[p++].S; }
    void Push() => scopes.Push(new()); void Pop() { foreach (var l in scopes.Pop()) if (!l.Used && !l.Name.StartsWith("_") && l.Line > 0) f.UnusedLocals.Add(new(l.Name, l.Line)); }
    void Declare(string n, int line, bool quiet = false) => scopes.Peek().Add(new Local { Name = n, Line = quiet ? 0 : line });
    Local Find(string n) { foreach (var s in scopes) for (int i = s.Count - 1; i >= 0; i--) if (s[i].Name == n) return s[i]; return null; }

    void Block() { while (!(T.Kind == K.End || Is("end") || Is("else") || Is("elseif") || Is("until"))) { if (Is("return")) { p++; if (!(T.Kind == K.End || Is("end") || Is("else") || Is("elseif") || Is("until") || Is(";"))) ExpList(); Take(";"); return; } if (Is("break")) { p++; Take(";"); return; } Statement(); Take(";"); } }
    void Scoped() { Push(); Block(); Pop(); }
    void Statement() {
        int line = T.Line;
        if (Take("if")) { Exp(); Need("then"); Scoped(); while (Take("elseif")) { Exp(); Need("then"); Scoped(); } if (Take("else")) Scoped(); Need("end", line); }
        else if (Take("while")) { Exp(); Need("do"); Scoped(); Need("end", line); }
        else if (Take("do")) { Scoped(); Need("end", line); }
        else if (Take("for")) { var names = new List<string> { Name() }; if (Take("=")) { Exp(); Need(","); Exp(); if (Take(",")) Exp(); } else { while (Take(",")) names.Add(Name()); Need("in"); ExpList(); } Need("do"); Push(); foreach (var x in names) Declare(x, line, true); Block(); Pop(); Need("end", line); }
        else if (Take("repeat")) { Push(); Block(); Need("until", line); Exp(); Pop(); }
        else if (Take("function")) { int l = T.Line; var n = Name(); bool field = false, self = false; string last = n; while (Is(".") || Is(":")) { self = Take(":"); if (!self) p++; last = Name(); field = true; if (self) break; } if (field) { Read(n, l); f.DefinedMethods.Add(new(last, l)); } else Write(n, l); Body(self, line); }
        else if (Take("local")) { if (Take("function")) { Declare(Name(), line); Body(false, line); } else { var names = new List<string> { Name() }; while (Take(",")) names.Add(Name()); if (Take("=")) ExpList(); foreach (var x in names) Declare(x, line); } }
        else { var t = T; bool call = Suffixed(out bool plain); if (Is("=") || Is(",")) { var targets = new List<(Tok t, bool plain)> { (t, plain) }; if (call) throw new Err(t.Line, "cannot assign to a call"); while (Take(",")) { var t2 = T; if (Suffixed(out bool pl2)) throw new Err(t2.Line, "cannot assign to a call"); targets.Add((t2, pl2)); } Need("="); ExpList(); foreach (var (x, pl) in targets) if (pl) Write(x.S, x.Line); } else { if (plain) Read(t.S, t.Line); if (!call) throw new Err(t.Line, $"'=' or a call expected near '{T.S}'"); } }
    }
    void Read(string n, int line) { var l = Find(n); if (l != null) l.Used = true; else f.GlobalReads.Add(new(n, line)); }
    void Write(string n, int line) { if (Find(n) == null) f.GlobalWrites.Add(new(n, line)); }
    void Body(bool self, int line) { Need("("); Push(); if (self) Declare("self", line, true); if (!Is(")")) do { if (Take("...")) break; Declare(Name(), line, true); } while (Take(",")); Need(")"); Block(); Pop(); Need("end", line); }
    void ExpList() { do Exp(); while (Take(",")); }
    // open: the last argument is a call or "...", which may give any number of values
    (int n, bool open, string[] literals) ArgList() { var lit = new List<string>(); bool open; do { int a = p; bool paren = Is("("); Exp(); lit.Add(p == a + 1 && toks[a].Kind == K.String ? toks[a].S : null); open = toks[p - 1].S == "..." || toks[p - 1].S == ")" && !(paren && Closes(a)); } while (Take(",")); return (lit.Count, open, lit.ToArray()); }
    bool Closes(int a) { int d = 0; for (int i = a; i < p; i++) { if (toks[i].Kind != K.Op) continue; if (toks[i].S == "(") d++; else if (toks[i].S == ")" && --d == 0) return i == p - 1; } return false; }
    // a primary expression with its suffixes; true when it ends in a call; plain: nothing but one name, not read yet
    bool Suffixed(out bool plain) {
        plain = false; bool call = false; var first = T; int start = p; string field = null;
        if (Take("(")) { Exp(); Need(")"); } else { if (T.Kind != K.Name) throw new Err(T.Line, $"unexpected '{T.S}'"); p++; plain = true; }
        while (true) {
            if (Is(".") || Is("[") || Is(":") || Is("(") || Is("{") || T.Kind == K.String) { if (plain) { Read(first.S, first.Line); plain = false; if (Is("(")) f.Calls.Add(new(first.S, first.Line)); } } else break;
            if (Is(".")) { bool own = p == start + 1; p++; var name = Name(); field = own ? name : null; call = false; } else if (Take("[")) { Exp(); Need("]"); call = false; } else { int l = T.Line; string method = null; bool direct = p == start + 1; if (Take(":")) { l = T.Line; method = Name(); f.Methods.Add(new(method, l)); } var (n, open, lit) = Args(); if (method != null) f.Sites.Add(new(direct ? first.S : null, method, l, n, open, lit)); else if (field != null) f.Library.Add(new(first.S, field, l, n, open, lit)); field = null; call = true; }
        }
        return call; }
    (int n, bool open, string[] literals) Args() { if (T.Kind == K.String) { f.Strings.Add(new(T.S, T.Line)); return (1, false, new[] { toks[p++].S }); } if (Is("{")) { TableCtor(); return (1, false, new string[1]); } int l = T.Line; Need("("); (int, bool, string[]) r = (0, false, Array.Empty<string>()); if (!Is(")")) r = ArgList(); Need(")", l); return r; }
    void TableCtor() { int l = T.Line; Need("{"); while (!Is("}")) { if (Take("[")) { Exp(); Need("]"); Need("="); Exp(); } else if (T.Kind == K.Name && toks[p + 1].S == "=" && toks[p + 1].Kind == K.Op) { p += 2; Exp(); } else Exp(); if (!Take(",") && !Take(";")) break; } Need("}", l); }
    static readonly Dictionary<string, int> Prec = new() { ["or"] = 1, ["and"] = 2, ["<"] = 3, [">"] = 3, ["<="] = 3, [">="] = 3, ["~="] = 3, ["=="] = 3, [".."] = 4, ["+"] = 5, ["-"] = 5, ["*"] = 6, ["/"] = 6, ["%"] = 6, ["^"] = 8 };
    void Exp(int min = 0) {
        if (Is("not") || Is("-") || Is("#")) { p++; Exp(7); }
        else if (T.Kind == K.String) { f.Strings.Add(new(T.S, T.Line)); p++; } else if (T.Kind == K.Number || Is("nil") || Is("true") || Is("false") || Is("...")) p++;
        else if (Is("{")) TableCtor(); else if (Is("function")) { int l = T.Line; p++; Body(false, l); } else { var t = T; Suffixed(out bool plain); if (plain) Read(t.S, t.Line); }
        while (T.Kind is K.Op or K.Keyword && Prec.TryGetValue(T.S, out int pr) && pr > min) { bool right = T.S is ".." or "^"; p++; Exp(right ? pr - 1 : pr); } }
}

