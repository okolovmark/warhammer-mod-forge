using System.Collections.Concurrent; using System.Security.Cryptography; using System.Text; using System.Text.RegularExpressions;
namespace Forge;

public enum Verdict { Killed, Survived, Stillborn, Equivalent }
public record Mutant(string Id, string File, int Line, string Change, string Code, byte[] Bytes) { public Verdict Verdict; public string By = "", ByFile = ""; }

/// <summary>Do the tests notice when the mod breaks? One small break at a time in the built pack; a mutant every test passes on survives.</summary>
public static class Mutation {
    static readonly Dictionary<string, string[]> Swap = new() { ["=="] = new[] { "~=" }, ["~="] = new[] { "==" }, ["<"] = new[] { "<=" }, ["<="] = new[] { "<" }, [">"] = new[] { ">=" }, [">="] = new[] { ">" }, ["and"] = new[] { "or" }, ["or"] = new[] { "and" }, ["true"] = new[] { "false" }, ["false"] = new[] { "true" }, ["not"] = new[] { "" }, ["+"] = new[] { "-" }, ["-"] = new[] { "+" }, ["*"] = new[] { "/" }, ["/"] = new[] { "*" } };
    static string Id(string file, string line, int col, string op) => "M" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{file}|{line.Trim()}|{col}|{op}")))[..6].ToLowerInvariant();   // stays the same while its line does
    static bool Quiet(string line) => Regex.IsMatch(line, @"^\s*(out|ModLog|print)\b|^\s*--") || line.Contains("out(\"") && line.Trim().StartsWith("out");

    /// <summary>Every break of the mod's scripts, in a fixed random order.</summary>
    public static List<Mutant> OfScripts(World w) {
        var all = new List<Mutant>(); foreach (var e in w.Pack.Entries.Where(e => Regex.IsMatch(e.Name, @"^script\\.*\.lua$"))) {
            var src = Encoding.UTF8.GetString(e.Read()).TrimStart('\ufeff'); var facts = LuaCode.Read(src); if (facts.Errors.Count > 0) continue; var lines = src.Split('\n'); if (Regex.IsMatch(src[..Math.Min(200, src.Length)], "GENERATED", RegexOptions.IgnoreCase)) continue;   // data made by the build: its rules are tested through the scripts that read it
            void Add(int pos, int len, string to, int line, string op, string change) { var l = lines[line - 1]; if (Quiet(l)) return; int col = pos - src.LastIndexOf('\n', Math.Max(0, pos - 1)) - 1; all.Add(new(Id(e.Name, l, col, op), e.Name, line, change, l.Trim(), Encoding.UTF8.GetBytes(src[..pos] + to + src[(pos + len)..]))); }
            var T = facts.Toks; for (int i = 0; i < T.Count; i++) { var t = T[i]; if (t.Kind is LuaCode.K.Op or LuaCode.K.Keyword && Swap.TryGetValue(t.S, out var to)) { if (t.S == "-" && (i == 0 || T[i - 1].Kind is LuaCode.K.Op && T[i - 1].S is not ")" and not "]" and not "}" || T[i - 1].Kind == LuaCode.K.Keyword)) continue; foreach (var x in to) Add(t.Pos, t.Len, x, t.Line, t.S + x, $"{t.S} -> {(x == "" ? "(nothing)" : x)}"); } else if (t.Kind == LuaCode.K.Number && double.TryParse(t.S, out var n)) Add(t.Pos, t.Len, (n + 1).ToString(), t.Line, "n+1", $"{t.S} -> {n + 1}"); }
            int at = 0; for (int i = 0; i < lines.Length; i++) { var l = lines[i].TrimEnd('\r'); if (Regex.IsMatch(l, @"^\s*[A-Za-z_][\w.:]*\(.*\)\s*;?\s*$") && l.Count(c => c == '(') == l.Count(c => c == ')') && !Regex.IsMatch(l, @"\bfunction\b")) Add(at, l.Length, "", i + 1, "drop", "the call is dropped"); at += lines[i].Length + 1; } }
        return all.GroupBy(m => m.Id).Select(g => g.First()).OrderBy(m => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("order" + m.Id)))).ToList(); }

    /// <summary>"row:table:key:column=value": a break of the data, for the numbers a case promises.</summary>
    public static Mutant OfRow(World w, string spec) {
        var m = Regex.Match(spec, @"^row:([^:]+):([^:]+):([^=]+)=(.*)$"); if (!m.Success) throw new ForgeException($"mutant '{spec}': row:table:key:column=value"); var table = Schema.Norm(m.Groups[1].Value); if (!w.Tables.TryGetValue(table, out var parts)) throw new ForgeException($"mutant '{spec}': the mod has no rows in {table}");
        foreach (var (file, t) in parts) { var copy = Table.Parse(table, t.Bytes()); var rows = copy.Rows.Where(r => r.Key == m.Groups[2].Value || r.S(copy.L.F.First(f => f.Key).Name) == m.Groups[2].Value).ToList(); if (rows.Count == 0) continue; var was = rows[0].S(m.Groups[3].Value); foreach (var r in rows) r[m.Groups[3].Value] = m.Groups[4].Value; return new(Id(file, spec, 0, "row"), file, 0, $"{m.Groups[3].Value}: {was} -> {m.Groups[4].Value}", $"{table}: {m.Groups[2].Value}", copy.Bytes()); }
        throw new ForgeException($"mutant '{spec}': no row {m.Groups[2].Value} in {table}"); }

    /// <summary>The breaks of a run: so many of the scripts and all that tests\mutants.txt names. Every hand of the crew makes the same list.</summary>
    public static List<Mutant> Chosen(World w, ModDir d, int max) => OfScripts(w).Take(max).Concat(Notes(d).rows.Select(x => OfRow(w, x))).ToList();
    public static List<Mutant> Try(World w, List<(string, string)> tests, List<Mutant> mutants, Dictionary<string, string> equivalent, Dictionary<string, (string file, string name)> killers = null) {
        // a test that caught one break of a script is likely to catch the next one there: those run first, and all of them only for a mutant these let live. The rows of tables count as one script
        // the tests that play on the screen take the longest and seldom tell anything of a row
        var hunters = new Dictionary<string, Dictionary<(string file, string name), int>>(); var forRows = tests.OrderBy(t => t.Item2.Contains("game.click(") ? 1 : 0).ToList();
        TestResult Hunt(World broken, string file, (string file, string name)? last) {
            var kind = file.EndsWith(".lua") ? file : "rows"; if (!hunters.TryGetValue(kind, out var known)) hunters[kind] = known = new(); var best = known.OrderByDescending(k => k.Value).Take(12).Select(k => k.Key).ToHashSet();
            var bad = last is not { } l ? null : LuaSim.Run(broken, tests.Where(t => t.Item1 == l.file), null, true, new HashSet<(string, string)> { l }).FirstOrDefault(r => !r.Pass);
            if (bad == null && best.Count > 0) bad = LuaSim.Run(broken, tests.Where(t => best.Any(b => b.file == t.Item1)), null, true, best).FirstOrDefault(r => !r.Pass); bad ??= LuaSim.Run(broken, kind == "rows" ? forRows : tests, null, true, except: best).FirstOrDefault(r => !r.Pass);
            if (bad != null) known[(bad.File, bad.Name)] = known.GetValueOrDefault((bad.File, bad.Name)) + 1; return bad; }
        foreach (var m in mutants) {
            if (equivalent.TryGetValue(m.Id, out var why)) { m.Verdict = Verdict.Equivalent; m.By = why; continue; } if (m.File.EndsWith(".lua") && LuaCode.Read(Encoding.UTF8.GetString(m.Bytes)).Errors.Count > 0) { m.Verdict = Verdict.Stillborn; continue; }
            var bad = Hunt(w.With(m.File, m.Bytes), m.File, killers != null && killers.TryGetValue(m.Id, out var by) ? by : null); m.Verdict = bad == null ? Verdict.Survived : Verdict.Killed; m.By = bad?.Name ?? ""; m.ByFile = bad?.File ?? ""; }
        return mutants; }

    /// <summary>tests\mutants.txt: "row:..." lines are extra mutants, "M1a2b3c equivalent: why" lines answer a survivor nobody can kill.</summary>
    public static (List<string> rows, Dictionary<string, string> equivalent) Notes(ModDir d) {
        var f = d.At("tests", "mutants.txt"); var rows = new List<string>(); var eq = new Dictionary<string, string>(); if (File.Exists(f)) foreach (var l in File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l != "" && l[0] != '#')) { if (l.StartsWith("row:")) rows.Add(l); else { var m = Regex.Match(l, @"^(M[0-9a-f]{6}) equivalent: (.{10,})$"); if (!m.Success) throw new ForgeException($"tests\\mutants.txt: '{l}' is neither row:table:key:column=value nor 'M...... equivalent: <why, in words>'"); eq[m.Groups[1].Value] = m.Groups[2].Value; } } return (rows, eq); }
}
