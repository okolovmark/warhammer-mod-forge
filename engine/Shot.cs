using System.Numerics; using System.Xml.Linq;
namespace Forge;

/// <summary>Pictures of models without the game: a unit, or any model files.</summary>
public static class Shot {
    /// <summary>The models of a unit: engine, mount and man. Crew that rides on attachment points is left out, and named.</summary>
    public static (List<string> models, List<string> notes) OfUnit(World w, string unit) {
        var u = w.Find("main_units", unit) ?? throw new ForgeException($"no unit {unit}"); var l = w.Find("land_units", u.S("land_unit")); var m = new List<string>(); var notes = new List<string>();
        void Variant(string v) { if (string.IsNullOrEmpty(v) || v == "dummy_variant") return; var r = w.Find("variants", v); if (r != null) Definition($"variantmeshes/variantmeshdefinitions/{r.S("variant_filename")}.variantmeshdefinition", 0); }
        void Definition(string f, int depth) { var t = w.FileText(f); if (t == null || depth > 5) { notes.Add("no " + f); return; } foreach (var slot in XDocument.Parse(t.TrimStart('\ufeff')).Root.Elements("SLOT")) Slot(slot, depth); }
        void Slot(XElement s, int depth) { if ((string)s.Attribute("name") is { } n && n.StartsWith("stump")) return; if (s.Attribute("attach_point") != null && s.HasElements) { notes.Add($"slot {s.Attribute("name")?.Value} hangs on {s.Attribute("attach_point").Value}: not drawn"); return; } var first = s.Elements().FirstOrDefault(); if (first == null) return; if (first.Name.LocalName == "VARIANT_MESH_REFERENCE") Definition((string)first.Attribute("definition"), depth + 1); else { if ((string)first.Attribute("model") is { Length: > 0 } x) m.Add(x); foreach (var k in first.Elements("SLOT")) Slot(k, depth); } }
        if (l.S("engine") != "" && w.Find("battlefield_engines", l.S("engine")) is { } e) { var lod = w.All("warscape_animated_lod", "animated", e.S("model")).FirstOrDefault(); if (lod != null) m.Add(lod.S("filename")); } if (l.S("mount") != "" && w.Find("mounts", l.S("mount")) is { } mo) Variant(mo.S("variant")); if (m.Count == 0) foreach (var v in w.All("unit_variants", "unit", l.S("key")).Take(1)) Variant(v.S("variant"));
        int crew = w.All("land_units_to_battle_personalities_junctions", "land_unit", l.S("key")).Count(); if (crew > 0) notes.Add($"{crew} riders and guns on attachment points: not drawn, name their models to see them"); return (m.Distinct().ToList(), notes); }
    public static Img Draw(World w, IEnumerable<string> models, int width, int height, float yaw, float pitch, bool plain = false) { Files.World = w; var ps = new List<Part>(); foreach (var f in models) ps.AddRange(Files.Model(f)); if (ps.Count == 0) throw new ForgeException("nothing to draw"); var im = new Img(width, height); if (!plain) for (int i = 0; i < im.D.Length; i += 4) { im.D[i] = 72; im.D[i + 1] = 64; im.D[i + 2] = 60; im.D[i + 3] = 255; } im.Over(Rast.Draw(ps, width - 8, height - 8, yaw, pitch, null, 2, null, 1f), 4, 4); return im; }
    /// <summary>Four sides in one picture.</summary>
    public static Img Sides(World w, IEnumerable<string> models, int cw = 560, int ch = 420) { var l = models.ToList(); var im = new Img(cw * 2, ch * 2); int i = 0; foreach (var (yaw, pitch) in new[] { (35f, 20f), (90f, 5f), (215f, 20f), (0f, 5f) }) { im.Over(Draw(w, l, cw, ch, yaw, pitch), i % 2 * cw, i / 2 * ch); i++; } return im; }
}
