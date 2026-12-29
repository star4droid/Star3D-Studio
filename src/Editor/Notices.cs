using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid;
/// The licences of the software inside the app, from THIRD-PARTY-NOTICES.txt (written by tools/notices.py).
public static class Notices {
    public sealed record Part(string Name, string Kind, string[] Pieces);
    static List<Part> all;
    public static List<Part> All { get { if (all != null) return all; using var r = new StreamReader(typeof(Notices).Assembly.GetManifestResourceStream("notices")); return all = Read(r.ReadToEnd()); } }
    /// A part starts at "=== Name | Licence". Its text is cut into paragraphs, so that only those in view are laid out.
    public static List<Part> Read(string text) {
        var o = new List<Part>(); string name = null, kind = null; var pieces = new List<string>(); var b = new StringBuilder(); int n = 0;
        void Cut() { var s = b.ToString().Trim('\n'); if (s.Trim() != "") pieces.Add(s); b.Clear(); n = 0; }
        void End() { Cut(); if (name != null) o.Add(new(name, kind, pieces.ToArray())); pieces.Clear(); }
        foreach (var l in text.Replace("\r", "").Split('\n')) {
            if (l.StartsWith("=== ") && l.IndexOf(" | ") is > 4 and var i) { End(); name = l[4..i]; kind = l[(i + 3)..]; continue; }
            if (l.Trim() == "" || n >= 40) Cut(); if (l.Trim() != "") { b.Append(l.TrimEnd()).Append('\n'); n++; }
        }
        End(); return o;
    }
    public static void Open() {
        var p = new StackPanel { Margin = new(6, 4, 6, 16) };
        foreach (var x in All) {
            var g = new Grid { ColumnDefinitions = new("*,Auto"), MinHeight = S.Hit }; var t = new StackPanel { Margin = new(10, 6), VerticalAlignment = VerticalAlignment.Center };
            foreach (var (s, size, c) in new[] { (x.Name, 14.5, C.Text), (x.Kind, 12.5, C.Dim) }) { var k = Ui.Text(s, size, c); k.TextWrapping = TextWrapping.Wrap; k.FlowDirection = FlowDirection.LeftToRight; k.TextAlignment = L.Rtl ? Avalonia.Media.TextAlignment.Right : Avalonia.Media.TextAlignment.Left; t.Children.Add(k); }
            g.Children.Add(t); var a = new Border { Width = 40, Child = new Icon("chevron-right", 18, C.Dim) }; Grid.SetColumn(a, 1); g.Children.Add(a);
            p.Children.Add(new Btn(null, null, () => Show(x), tip: x.Name) { Child = g, HorizontalAlignment = HorizontalAlignment.Stretch });
        }
        Ui.Sheet(L.T("Licences"), Ui.Scroll(p), tall: true);
    }
    static void Show(Part x) {
        var l = Picker.Virtual<string>(s => { var t = Ui.Text(s, 13); t.TextWrapping = TextWrapping.Wrap; t.FlowDirection = FlowDirection.LeftToRight; t.TextAlignment = Avalonia.Media.TextAlignment.Left; t.Margin = new(16, 5); return t; });
        l.ItemsSource = x.Pieces; Ui.Sheet("\u200e" + x.Name, l, tall: true, width: 640);
    }
}
