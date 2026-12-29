using System.Text.Json; using System.Text.Json.Serialization; using System.Text.RegularExpressions;
namespace Forge;

/// <summary>One acceptance case of CASES.md. pack: the judge checks it on the built pack; game: only a person playing can see it.</summary>
public record Case(string Id, string Title, string Kind, string Text) {
    public static List<Case> Read(ModDir d) { var f = d.At("CASES.md"); return File.Exists(f) ? Parse(File.ReadAllText(f)) : new(); }
    public static List<Case> Parse(string md) { var r = new List<Case>(); foreach (Match m in Regex.Matches(md, @"^## (C\d+)[ .:]+(.+?)\r?\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)) { var b = m.Groups[3].Value; var kind = Regex.Match(b, @"^- kind:\s*(\w+)", RegexOptions.Multiline).Groups[1].Value; if (kind is not "pack" and not "game") throw new ForgeException($"CASES.md: {m.Groups[1].Value} needs a line \"- kind: pack\" or \"- kind: game\""); foreach (var need in new[] { "steps", "expect" }) if (!Regex.IsMatch(b, $@"^- {need}:\s*\S", RegexOptions.Multiline)) throw new ForgeException($"CASES.md: {m.Groups[1].Value} has no \"- {need}:\" line"); if (r.Any(x => x.Id == m.Groups[1].Value)) throw new ForgeException($"CASES.md: {m.Groups[1].Value} stands twice"); r.Add(new(m.Groups[1].Value, m.Groups[2].Value.Trim(), kind, b.Trim())); } return r; }
}

/// <summary>What is known about one mod's run: written by the forge and its hooks only, in .forge\slug.json. Every step holds the hash of the code it saw, so a later change of the code voids it.</summary>
public class RunState {
    public record Step { public string Code { get; set; } = ""; public string Tests { get; set; } = ""; public bool Pass { get; set; } public string Say { get; set; } = ""; public DateTime At { get; set; } }
    public class Finding { public string Id { get; set; } = ""; public string Severity { get; set; } = ""; public string Where { get; set; } = ""; public string Claim { get; set; } = ""; public string Verdict { get; set; } = ""; public string Code { get; set; } = ""; public string Evidence { get; set; } = ""; }
    public class Result { public string State { get; set; } = ""; public string Say { get; set; } = ""; public string Code { get; set; } = ""; public string By { get; set; } = ""; }
    public class Scenario { public string Id { get; set; } = ""; public string Title { get; set; } = ""; public string Steps { get; set; } = ""; public string Expect { get; set; } = ""; public string CaseId { get; set; } = ""; }
    public string Goal { get; set; } = ""; public DateTime? Started { get; set; } public string Go { get; set; } = ""; public int FixRounds { get; set; }
    public Dictionary<string, Step> Steps { get; set; } = new(); public List<Finding> Findings { get; set; } = new(); public Dictionary<string, Result> Results { get; set; } = new(); public List<Scenario> Scenarios { get; set; } = new(); public Dictionary<string, string> AgentsSaw { get; set; } = new(); public List<string> Log { get; set; } = new(); public string Installed { get; set; } = "";
    [JsonIgnore] public string Slug;
    static string FileOf(string slug) => Path.Combine(Paths.State, slug + ".json");
    /// <summary>Reads, changes and writes the state in one piece: an agent, the session and a hook may do so at the same time.</summary>
    public static RunState Change(string slug, Action<RunState> how) { using var m = new Mutex(false, "warhammer-mod-forge-" + slug); bool mine = false; try { try { mine = m.WaitOne(TimeSpan.FromSeconds(15)); } catch (AbandonedMutexException) { mine = true; } if (!mine) throw new ForgeException($"the state of {slug} is locked by another forge"); var s = Load(slug); how(s); s.Save(); return s; } finally { if (mine) m.ReleaseMutex(); } }
    public static RunState Load(string slug) { var f = FileOf(slug); var s = File.Exists(f) ? JsonSerializer.Deserialize<RunState>(File.ReadAllText(f)) : new RunState(); s.Slug = slug; return s; }
    public void Save() { Directory.CreateDirectory(Paths.State); var t = FileOf(Slug) + ".tmp"; File.WriteAllText(t, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); File.Move(t, FileOf(Slug), true); }
    public void Note(string s) { Log.Add($"{DateTime.Now:yyyy-MM-dd HH:mm} {s}"); if (Log.Count > 400) Log.RemoveRange(0, Log.Count - 400); }
    public static void Record(ModDir d, string step, bool pass, string say) => Change(d.Slug, s => { s.Steps[step] = new Step { Code = d.CodeHash(), Tests = d.TestHash(), Pass = pass, Say = say, At = DateTime.Now }; s.Note($"{step}: {(pass ? "pass" : "BLOCKED")} {say}"); });
}

/// <summary>The quality gate: what stands between a change and the Workshop.</summary>
public static class Gate {
    public record Row(string Step, bool Open, string Say);
    public static bool HoldoutBlocks => File.Exists(Path.Combine(Paths.Root, "forge.json")) && JsonDocument.Parse(File.ReadAllText(Path.Combine(Paths.Root, "forge.json"))).RootElement.TryGetProperty("holdoutBlocks", out var v) && v.GetBoolean();
    /// <summary>Every step of the gate for the code as it is now, in the order the pipeline takes them.</summary>
    public static List<Row> Rows(ModDir d, RunState s) {
        var code = d.CodeHash(); var tests = d.TestHash(); var r = new List<Row>(); var cases = Case.Read(d);
        r.Add(s.Go != "" ? new("go", true, s.Go) : new("go", false, "the user has not said yes to the plan yet: ask with AskUserQuestion, header \"Start\", the question naming " + d.Slug));
        void Step(string n, bool withTests, string how) { if (!s.Steps.TryGetValue(n, out var x)) r.Add(new(n, false, "not run: " + how)); else if (x.Code != code) r.Add(new(n, false, "the code changed since: " + how)); else if (withTests && x.Tests != tests) r.Add(new(n, false, "the tests changed since: " + how)); else r.Add(new(n, x.Pass, x.Say)); }
        Step("check", false, $"forge check {d.Slug}"); Step("test", true, $"forge test {d.Slug}"); Step("mutate", true, $"forge mutate {d.Slug}"); Step("review", false, "spawn the review agent"); if (r[^1].Open) { var open = Open(s); if (open.Count > 0) r[^1] = new("review", false, "open: " + string.Join(", ", open.Select(f => $"{f.Id} {f.Severity}{(f.Verdict == "" ? " (not verified)" : " " + f.Verdict)}"))); }
        var (line, blocking) = Judge(d, s, cases); r.Add(cases.Count == 0 ? new("judge", false, "CASES.md has no cases") : s.Steps.TryGetValue("judge", out var j) && j.Code == code ? new("judge", blocking.Count == 0, line) : new("judge", false, j == null ? "not run: spawn the judge agent last" : "the code changed since: spawn a fresh judge"));
        var play = cases.Where(c => c.Kind == "game").ToList(); if (play.Count > 0) { var left = play.Where(c => !(s.Results.TryGetValue(c.Id, out var x) && x.State == "passed" && x.Code == code)).ToList(); r.Add(new("playtest", left.Count == 0, left.Count == 0 ? $"{play.Count} played" : "waiting for a person: " + string.Join(", ", left.Select(c => c.Id)))); }
        return r; }
    /// <summary>Findings that block: a critical one unless refuted, a major one unless refuted or only plausible.</summary>
    public static List<RunState.Finding> Open(RunState s) => s.Findings.Where(f => f.Severity == "CRITICAL" && f.Verdict != "REFUTED" || f.Severity == "MAJOR" && (f.Verdict == "" || f.Verdict == "CONFIRMED")).ToList();
    /// <summary>The judge's closing line, counted from the results it recorded, never from what it says.</summary>
    public static (string line, List<string> blocking) Judge(ModDir d, RunState s, List<Case> cases) {
        var code = d.CodeHash(); string State(string id) => s.Results.TryGetValue(id, out var x) && x.Code == code ? x.State : "not-run"; var pack = cases.Where(c => c.Kind == "pack").Select(c => (c.Id, st: State(c.Id))).ToList(); var hidden = s.Scenarios.Select(c => (c.Id, st: State(c.Id))).ToList(); var block = pack.Where(c => c.st is "failed" or "not-run").Select(c => c.st == "not-run" ? "not run " + c.Id : c.Id).ToList(); if (HoldoutBlocks) block.AddRange(hidden.Where(c => c.st is "failed" or "not-run").Select(c => c.Id));
        int N(string st) => pack.Count(c => c.st == st); return ($"JUDGE {d.Slug}: {N("passed")} passed · {N("failed")} failed · {N("not-run")} not run · {cases.Count(c => c.Kind == "game")} waiting for play · {N("disputed")} disputed · from holdout {hidden.Count(c => c.st == "failed")} · blocking: {(block.Count == 0 ? "none" : string.Join(", ", block))}", block); }
    public static bool QcPass(ModDir d, RunState s) => Rows(d, s).Where(r => r.Step != "playtest").All(r => r.Open);
}
