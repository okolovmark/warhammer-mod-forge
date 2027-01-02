using System.Text.Json; using System.Text.RegularExpressions;
namespace Forge;

/// <summary>`forge hook`: Claude Code calls it before and after tool calls (.claude\settings.json). It keeps the gates that must not rest on a model reading its instructions:
/// who may write what, who may see the hidden scenarios, who records a verdict, and what a verdict was about.</summary>
public static class Hook {
    public record Answer(string Decision, string Reason) { public static readonly Answer Pass = new("", ""); }
    static Answer Deny(string why) => new("deny", why);

    public static int Run(string json) {
        JsonElement j; try { j = JsonDocument.Parse(json).RootElement; } catch (JsonException) { return 0; }   // not ours to judge
        var ev = S(j, "hook_event_name"); if (ev == "SessionStart") { Console.WriteLine(Status()); return 0; } var a = Decide(j); if (a.Decision == "") return 0;
        Console.WriteLine(JsonSerializer.Serialize(new { hookSpecificOutput = new { hookEventName = ev, permissionDecision = a.Decision, permissionDecisionReason = a.Reason } }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); return 0; }
    static string S(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) ? v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString() : "";
    static JsonElement In(JsonElement e) => e.TryGetProperty("tool_input", out var v) ? v : default;

    public static Answer Decide(JsonElement j) => S(j, "hook_event_name") switch { "PreToolUse" => Pre(S(j, "agent_type"), S(j, "tool_name"), In(j), S(j, "cwd")), "PostToolUse" => After(j), "SubagentStart" => Started(j), "SubagentStop" => Stopped(S(j, "agent_type"), S(j, "agent_id"), S(j, "last_assistant_message")), _ => Answer.Pass };

    static string Full(string p, string cwd) { try { p = Regex.Replace(p ?? "", @"^/([a-zA-Z])/", "$1:/"); return Path.GetFullPath(p, Directory.Exists(cwd) ? cwd : Paths.Root); } catch { return p ?? ""; } }
    static bool Under(string p, string dir) => p.StartsWith(Path.GetFullPath(dir).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) || p.Equals(Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase);
    // the forge command in a shell line: its verb and what follows
    static IEnumerable<(string verb, string rest)> Forge(string cmd) => Regex.Matches(cmd, @"(?:^|[\s;&|/\\""'])forge(?:\.cmd|\.exe)?[""']?\s+([a-z]+)([^;&|\n]*)").Select(m => (m.Groups[1].Value, m.Groups[2].Value));
    static readonly string[] Dangerous = { @"rm\s+-rf\s+(/|~|\.)(\s|$)", @"git\s+push\s+(-f|--force)(\s|$)", @"git\s+reset\s+--hard", @"git\s+clean\s+-\w*f", @"git\s+checkout\s+--\s+\.(\s|$)", @"Remove-Item[^\n]*-Recurse[^\n]*(steamapps|save_games)" };

    static Answer Pre(string agent, string tool, JsonElement input, string cwd) {
        bool judge = agent == "judge", writer = agent == "scenario-writer"; var path = S(input, "file_path"); if (path == "") path = S(input, "path"); if (path == "") path = S(input, "notebook_path"); var full = path == "" ? "" : Full(path, cwd); var cmd = tool is "Bash" or "PowerShell" ? S(input, "command") : "";
        // the run's state, the hidden scenarios in it included, is the forge's alone
        if (full != "" && Under(full, Paths.State)) return Deny("The .forge folder is the forge's own: gates, results and the hidden scenarios. `forge gate <slug>` and `forge cases <slug>` show what you may see.");
        if (cmd != "" && Regex.IsMatch(cmd, @"\.forge([\\/]|\s|""|'|$)")) return Deny("The .forge folder is the forge's own. Use `forge gate <slug>` and `forge cases <slug>`.");
        if (tool is "Grep" or "Glob" && (S(input, "pattern") + S(input, "glob")).Contains(".forge")) return Deny("The .forge folder is the forge's own.");
        if (cmd != "") {
            foreach (var d in Dangerous) if (Regex.IsMatch(cmd, d)) return Deny($"A dangerous command ({d}). If it is meant, the user runs it.");
            foreach (var (verb, rest) in Forge(cmd)) { var w = Regex.Matches(rest, @"""[^""]*""|\S+").Select(m => m.Value.Trim('"')).ToArray(); string A(int i) => i < w.Length ? w[i] : "";
                if (agent is "review" or "verify" or "judge" or "scenario-writer" && verb is "check" or "test" or "mutate" or "qc" or "run" or "new") return Deny($"`forge {verb}` writes into the gate, and that is not the {agent} agent's to write. Probe with card, diff, rows, text, sim and shot.");
                if (verb == "scenario" && (A(1) is "add" or "drop" && !writer || A(1) is not "add" and not "drop" && !judge && !writer)) return Deny("The holdout scenarios are hidden from the session that develops, on purpose. Only the scenario-writer adds them and only the judge reads them.");
                if (verb == "judge" && !judge) return Deny("Only the judge agent closes an acceptance run: spawn it with its template prompt.");
                if (verb == "case" && !judge && !(agent == "" && IsGame(A(0), A(1)))) return Deny("Only the judge agent records the result of a pack case. This session records a game case, and only with what the user said after playing.");
                if (verb == "case" && judge && IsGame(A(0), A(1))) return Deny("A game case waits for a person to play it.");
                if (verb == "gate" && A(1) == "open") return Deny("Only the user opens a gate by hand, in their own terminal.");
                if (verb is "publish" or "page") return agent != "" ? Deny("An agent does not publish.") : new("ask", $"This changes the public Workshop page of {A(0)}{(verb == "page" ? ": its description, not the mod" : "")}.");
                if (verb is "install" && agent != "") return Deny("An agent does not touch the game's folder."); }
            if (judge && (Regex.IsMatch(cmd, @"(^|[\s;&|])(git|gh)\s") || Regex.IsMatch(cmd, @"mods[\\/][\w-]+[\\/](src|db|files|loc|tests)", RegexOptions.IgnoreCase))) return Deny("The judge sees the built pack, never the sources, the tests or git. Use forge card, rows, text, shot and sim.");
            if (agent is "review" or "verify" or "judge" or "scenario-writer" && Regex.IsMatch(cmd, @"(^|[\s;&|])(sed\s+-i|tee\s|rm\s|mv\s|cp\s|del\s|git\s+(add|commit|push|checkout|stash))")) return Deny($"The {agent} agent changes no file.");
            var target = Regex.Match(cmd, @"mods[\\/]([\w-]+)[\\/](src|db|files|loc)[\\/][^\s""']*", RegexOptions.IgnoreCase); if (target.Success && Regex.IsMatch(cmd, @"(>|sed\s+-i|tee\s|rm\s|mv\s|cp\s|Set-Content|Out-File|New-Item|Remove-Item|Copy-Item|Move-Item)") && Closed(target.Groups[1].Value) is { } why) return Deny(why);
            if (Regex.IsMatch(cmd, @"steamapps[\\/](common|workshop)", RegexOptions.IgnoreCase) && Regex.IsMatch(cmd, @"(>|sed\s+-i|tee\s|rm\s|mv\s|cp\s|Set-Content|Out-File|Remove-Item|Copy-Item|Move-Item)")) return Deny("The game's and the Workshop's folders are read only here. `forge install <slug>` puts a mod into the game.");
        }
        if (judge && full != "" && tool is "Read" or "Grep" or "Glob" && judge && Regex.IsMatch(full, @"\\mods\\[\w-]+\\(src|db|files|loc|tests)(\\|$)", RegexOptions.IgnoreCase)) return Deny("The judge sees the built pack, never the sources or the tests. Use forge card, rows, text, shot and sim.");
        if (tool is "Edit" or "Write" or "MultiEdit" or "NotebookEdit" && full != "") {
            if (agent is "review" or "verify") return Deny($"The {agent} agent changes no file."); if (agent is "judge" or "scenario-writer" && Under(full, Paths.Root)) return Deny($"The {agent} agent changes no file of the project.");
            if (Under(full, Paths.Game) || Under(full, Paths.Workshop)) return Deny("The game's and the Workshop's folders are read only here. `forge install <slug>` puts a mod into the game.");
            var m = Regex.Match(full, @"\\mods\\([\w-]+)\\(src|db|files|loc)\\", RegexOptions.IgnoreCase); if (m.Success && Under(full, Paths.Mods) && Closed(m.Groups[1].Value) is { } why) return Deny(why);
        }
        return Answer.Pass; }
    static bool IsGame(string slug, string id) { try { return Case.Read(ModDir.Find(slug)).Any(c => c.Id == id && c.Kind == "game"); } catch (ForgeException) { return false; } }
    static string Closed(string slug) { var s = RunState.Load(slug); return s.Started == null ? $"No run is open for {slug}. Start one: `forge run {slug} start \"<goal>\"`, then the grill, then the user's yes." : s.Go == "" ? $"The user has not said yes to the plan for {slug} yet. Finish the grill, show the Alignment Summary, then ask with AskUserQuestion: header \"Start\", the question naming {slug}, answers \"Build it\", \"Mechanical\" and \"Not yet\"." : null; }

    /// <summary>What a session is told when it starts or comes back from a compaction: the open runs and where they stand.</summary>
    public static string Status() {
        var o = new System.Text.StringBuilder(); foreach (var slug in Slugs().Order(StringComparer.Ordinal)) { try { var d = ModDir.Find(slug); var s = RunState.Load(slug); if (s.Started == null) continue; var shut = Gate.Rows(d, s).Where(r => !r.Open).Select(r => r.Step).ToList(); o.Append($"- {slug}: {s.Goal} (since {s.Started:yyyy-MM-dd}). {(shut.Count == 0 ? "The gate is open: publishing waits for the user's word." : "Still closed: " + string.Join(", ", shut))}\n"); } catch (ForgeException e) { o.Append($"- {slug}: {e.Message}\n"); } }
        var none = Slugs().Any() ? "No run is open. Mods here: " + string.Join(", ", Slugs().Order(StringComparer.Ordinal)) + "." : "No mods here yet: forge new <slug> <prefix_> \"<title>\"."; return "warhammer-mod-forge. " + (o.Length == 0 ? none : "Open runs:\n" + o + "After a compaction read the pipeline skill and the file of the present phase again."); }

    // ---------------------------------------------------------------- what happened
    static Answer After(JsonElement j) {
        var tool = S(j, "tool_name"); if (tool == "SubagentHandback") return Stopped(S(j, "agent_type"), S(j, "agent_id"), S(In(j), "message"));
        if (tool != "AskUserQuestion") return Answer.Pass;
        JsonElement ans = default; foreach (var from in new[] { j.TryGetProperty("tool_response", out var tr) ? tr : default, In(j) }) if (from.ValueKind == JsonValueKind.Object && from.TryGetProperty("answers", out var x) && x.ValueKind == JsonValueKind.Object) { ans = x; break; } if (ans.ValueKind != JsonValueKind.Object || !In(j).TryGetProperty("questions", out var qs) || qs.ValueKind != JsonValueKind.Array) return Answer.Pass;
        foreach (var q in qs.EnumerateArray()) { if (S(q, "header") != "Start" || !ans.TryGetProperty(S(q, "question"), out var v)) continue; var said = v.ToString(); foreach (var slug in Slugs().Where(s => Regex.IsMatch(S(q, "question"), $@"(?<![\w-]){Regex.Escape(s)}(?![\w-])"))) RunState.Change(slug, s => { if (Regex.IsMatch(said, @"^(Build it|Mechanical)")) { s.Go = $"{(said.StartsWith("Mech") ? "mechanical" : "the plan confirmed")} by the user, {DateTime.Now:yyyy-MM-dd HH:mm}"; s.Note("go: " + said); } else s.Note("not yet: " + said); }); }
        return Answer.Pass; }
    static IEnumerable<string> Slugs() => Directory.Exists(Paths.Mods) ? Directory.GetDirectories(Paths.Mods).Where(d => File.Exists(Path.Combine(d, "mod.json"))).Select(Path.GetFileName) : Enumerable.Empty<string>();
    // a verdict is about the code its agent started on
    static Answer Started(JsonElement j) { if (S(j, "agent_type") is not ("review" or "verify" or "judge")) return Answer.Pass; foreach (var slug in Slugs()) { if (RunState.Load(slug).Started == null) continue; var code = ModDir.Find(slug).CodeHash(); RunState.Change(slug, s => { s.AgentsSaw[S(j, "agent_id")] = code; if (s.AgentsSaw.Count > 60) s.AgentsSaw.Remove(s.AgentsSaw.Keys.First()); }); } return Answer.Pass; }
    public static Answer Stopped(string agent, string id, string text) {
        text ??= ""; if (agent == "review") { var m = Regex.Match(text, @"^\s*\**REVIEW ([\w-]+):", RegexOptions.Multiline); if (!m.Success || !Directory.Exists(Path.Combine(Paths.Mods, m.Groups[1].Value))) return Answer.Pass; var d = ModDir.Find(m.Groups[1].Value); var code = d.CodeHash(); RunState.Change(d.Slug, s => { bool same = !s.AgentsSaw.TryGetValue(id, out var saw) || saw == code;
            s.Findings = Regex.Matches(text, @"^\s*[-*]?\s*(F\d+) \| (CRITICAL|MAJOR|MINOR) \| ([^|]+) \| (.+)$", RegexOptions.Multiline).Select(x => new RunState.Finding { Id = x.Groups[1].Value, Severity = x.Groups[2].Value, Where = x.Groups[3].Value.Trim(), Claim = x.Groups[4].Value.Trim(), Code = code }).ToList();
            s.Steps["review"] = new RunState.Step { Code = same ? code : "", Pass = same, Say = $"{s.Findings.Count(f => f.Severity == "CRITICAL")} critical, {s.Findings.Count(f => f.Severity == "MAJOR")} major, {s.Findings.Count(f => f.Severity == "MINOR")} minor", At = DateTime.Now }; s.Note("review: " + s.Steps["review"].Say + (same ? "" : ", but the code changed while it read")); }); }
        else if (agent == "verify") { foreach (Match m in Regex.Matches(text, @"^\s*\**VERDICT ([\w-]+) (F\d+):\**\s*\**(CONFIRMED|PLAUSIBLE|REFUTED)", RegexOptions.Multiline)) { if (!Directory.Exists(Path.Combine(Paths.Mods, m.Groups[1].Value))) continue; RunState.Change(m.Groups[1].Value, s => { var f = s.Findings.FirstOrDefault(x => x.Id == m.Groups[2].Value); if (f == null) return; f.Verdict = m.Groups[3].Value; f.Evidence = text.Length > 600 ? text[..600] : text; s.Note($"verify {f.Id}: {f.Verdict}"); }); } }
        return Answer.Pass; }
}
