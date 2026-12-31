using System.Diagnostics; using System.Text.Json;
namespace Forge;

/// <summary>
/// Work for a dozen campaigns at once, each hand a process of its own. Threads are no use here: MoonSharp numbers every value it makes from one static counter,
/// and the cores wait for each other's copy of it (twelve threads were as fast as two). A hand gets "crew work folder pack ... k n", does what is k modulo n, and prints it as one line.
/// </summary>
public static class Crew {
    const string Mark = "##crew "; static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    public static int Size => Math.Clamp(Environment.ProcessorCount / 2, 1, 12);
    public record Fate(int At, Verdict Verdict, string By, string ByFile);
    // which test killed a mutant the last time: it is the first to try again. A verdict is never taken from here
    static string Killers(ModDir d) => Path.Combine(d.BuildDir, "killers.tsv");
    static Dictionary<string, (string, string)> Known(ModDir d) => File.Exists(Killers(d)) ? File.ReadAllLines(Killers(d)).Select(l => l.Split('\t')).Where(p => p.Length == 3).DistinctBy(p => p[0]).ToDictionary(p => p[0], p => (p[1], p[2])) : new();

    /// <summary>What all hands found, in no order. A hand that dies without a word is an error, not a pass. They read a copy of the pack: a build beside them would take theirs away.</summary>
    static List<T> Send<T>(string pack, Func<string, string[]> work) { var copy = Path.Combine(Path.GetTempPath(), $"forge-crew-{Environment.ProcessId}.pack"); File.Copy(pack, copy, true); try { return Send<T>(work(copy)); } finally { try { File.Delete(copy); } catch (IOException) { } } }
    static List<T> Send<T>(string[] work) {
        var hands = Enumerable.Range(0, Size).Select(k => {
            var i = new ProcessStartInfo(Environment.ProcessPath) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8 }; i.Environment["DOTNET_gcServer"] = "0";
            foreach (var a in work.Prepend("crew").Append(k.ToString()).Append(Size.ToString()).Append(Environment.ProcessId.ToString())) i.ArgumentList.Add(a); var p = Process.Start(i); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (InvalidOperationException) { } return (p, said: p.StandardOutput.ReadToEndAsync(), wrong: p.StandardError.ReadToEndAsync()); }).ToList();
        var all = new List<T>(); foreach (var (p, said, wrong) in hands) { p.WaitForExit(); var lines = said.Result.Split('\n').Select(l => l.TrimEnd('\r')).ToList(); var found = lines.FirstOrDefault(l => l.StartsWith(Mark)); foreach (var l in lines.Where(l => l != "" && l != found)) Console.WriteLine(l); if (found == null) throw new ForgeException($"a hand of the crew died: {(wrong.Result.Trim() is { Length: > 0 } w ? w : string.Join(" ", lines.TakeLast(3)))}"); all.AddRange(JsonSerializer.Deserialize<List<T>>(found[Mark.Length..], Json)); }
        return all; }

    /// <summary>One hand at work: forge crew test folder pack k n parent, forge crew mutate folder pack max k n parent.</summary>
    public static int Hand(List<string> a) {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false); int k = int.Parse(a[^3]), n = int.Parse(a[^2]); try { var boss = Process.GetProcessById(int.Parse(a[^1])); boss.EnableRaisingEvents = true; boss.Exited += (_, _) => Environment.Exit(1); if (boss.HasExited) return 1; } catch (ArgumentException) { return 1; }
        var d = ModDir.Find(a[2]); var w = World.Open(a[3]); var tests = LuaSim.TestFiles(d); object found = a[1] switch {
            "test" => LuaSim.Run(w, tests, share: i => i % n == k),
            "mutate" => Mutation.Try(w, tests, Mutation.Chosen(w, d, int.Parse(a[4])).Where((_, i) => i % n == k).ToList(), Mutation.Notes(d).equivalent, Known(d)).Select((m, i) => new Fate(k + i * n, m.Verdict, m.By, m.ByFile)).ToList(),
            _ => throw new ForgeException("crew: test or mutate") };
        Console.WriteLine(Mark + JsonSerializer.Serialize(found, Json)); return 0; }

    /// <summary>All tests of a mod against a pack, in the order of the files.</summary>
    public static List<TestResult> Tests(ModDir d, string pack) => Send<TestResult>(pack, p => ["test", d.Dir, p]).DistinctBy(r => (r.File, r.Name)).OrderBy(r => r.File, StringComparer.Ordinal).ThenBy(r => r.At).ToList();
    public static List<Mutant> Mutants(ModDir d, string pack, World w, int max) { var list = Mutation.Chosen(w, d, max); foreach (var f in Send<Fate>(pack, p => ["mutate", d.Dir, p, max.ToString()])) (list[f.At].Verdict, list[f.At].By, list[f.At].ByFile) = (f.Verdict, f.By, f.ByFile);
        var known = Known(d); foreach (var m in list.Where(m => m.Verdict == Verdict.Killed)) known[m.Id] = (m.ByFile, m.By); File.WriteAllLines(Killers(d), known.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => string.Join('\t', x.Key, x.Value.Item1, x.Value.Item2))); return list; }
}
