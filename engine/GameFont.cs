using System.Collections.Concurrent; using System.Text.RegularExpressions; using System.Xml.Linq;
namespace Forge;

/// <summary>A bitmap font of the game (font\*.cuf): how wide a text is and how high its lines are, as the game lays it out.
/// After "CUF0" and 14 numbers (the third is the height of a line, the twelfth the count of glyphs) comes a glyph number for each of 65,536 characters, then five
/// bytes a glyph: down, right, width, height, and how far the next one starts. Measured against vanilla layouts whose boxes were cut to their text.</summary>
public class GameFont {
    readonly byte[] b; readonly int leading; const int Map = 32, Glyphs = Map + 65536 * 2;
    public int Line => BitConverter.ToUInt16(b, 8); public int Count => BitConverter.ToUInt16(b, 26);
    GameFont(byte[] b, int leading) { this.b = b; this.leading = leading; if (b.Length < Glyphs || b[0] != 'C' || b[1] != 'U' || b[2] != 'F' || b[3] != '0') throw new ForgeException("no CUF0 font"); }
    static readonly ConcurrentDictionary<string, GameFont> all = new(); static readonly Lazy<Dictionary<string, XElement>> categories = new(() => XDocument.Parse(System.Text.Encoding.UTF8.GetString(Vanilla.Get(@"ui\fontcategories.xml")).TrimStart('\ufeff')).Root.Elements("font").ToDictionary(e => (string)e.Attribute("name")));
    /// <summary>The font of a fontcat_name in a layout, null when the game has none.</summary>
    public static GameFont Of(string category) => all.GetOrAdd(category, c => categories.Value.TryGetValue(c, out var e) && Vanilla.Get($@"font\{((string)e.Attribute("font_name")).ToLowerInvariant()}_{e.Attribute("size").Value}.cuf") is { } f ? new(f, (int)e.Attribute("leading")) : null);
    public (int down, int right, int w, int h, int next) Glyph(char c) { int n = BitConverter.ToUInt16(b, Map + c * 2), at = Glyphs + (n < Count ? n : 0) * 5; return (b[at], (sbyte)b[at + 1], b[at + 2], b[at + 3], (sbyte)b[at + 4]); }

    const char Picture = '\ue000'; const int PictureWidth = 26;   // an [[img:...]] in a text; the small icons are 26 wide
    static string Plain(string text) => Regex.Replace(Regex.Replace(text, @"\[\[img:[^\]]*\]\]", Picture.ToString()), @"\[\[[^\]]*\]\]", "");
    int Wide(string s) => s.Sum(c => c == Picture ? PictureWidth : Glyph(c).next);
    /// <summary>The size of a text, its tags left out. With a width it is broken between words, as in a box of that width.</summary>
    public (int w, int h, int lines) Measure(string text, int width = 0) {
        var lines = new List<string>(); foreach (var part in Plain(text).Replace("\r", "").Split('\n')) { string line = null; foreach (var word in part.Split(' ')) { var longer = line == null ? word : line + " " + word; if (width > 0 && line != null && Wide(longer) > width) { lines.Add(line); line = word; } else line = longer; } lines.Add(line); }
        return (lines.Max(Wide), lines.Count * Line + (lines.Count - 1) * leading, lines.Count); }
}
