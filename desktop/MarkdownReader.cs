using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Gdm.Native;

// Build native text runs only. Site-derived content is never XAML or executable markup.
internal sealed class MarkdownReader
{
    public FlowDocument Document { get; } = new() { FontFamily = (FontFamily)Application.Current.FindResource("UiTextFont"), FontSize = 15, LineHeight = 23, PagePadding = new Thickness(32, 12, 32, 44) };
    public List<(string Title, Paragraph Paragraph)> Sections { get; } = new();
    static readonly FontFamily Mono = new("Cascadia Mono, Consolas");
    static readonly Regex Inline = new(@"(`[^`\n]+`|\*\*[^*\n]+\*\*|\[[^\]\n]+\]\([^()\n]+\))");
    static Paragraph Line(string text, int size = 15, bool strong = false)
    {
        var p = new Paragraph { Margin = new Thickness(0, 0, 0, 6), FontSize = size, LineHeight = size * 1.5, FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal };
        foreach (var part in Inline.Split(text))
        {
            if (part.StartsWith('`') && part.EndsWith('`') && part.Length > 1) p.Inlines.Add(new Run(part[1..^1]) { FontFamily = Mono, FontSize = size * .91 });
            else if (part.StartsWith("**") && part.EndsWith("**") && part.Length > 3) p.Inlines.Add(new Bold(new Run(part[2..^2])));
            else if (part.StartsWith('[') && part.IndexOf("](") is int i && i > 0) p.Inlines.Add(new Run(part[1..i]));
            else p.Inlines.Add(new Run(part));
        }
        return p;
    }
    public MarkdownReader(string markdown)
    {
        Document.SetResourceReference(FlowDocument.ForegroundProperty, "Ink");
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        int first = 0;
        if (lines.Length > 1 && lines[0].Trim() == "---") { int end = Array.FindIndex(lines, 1, l => l.Trim() == "---"); if (end > 0) first = end + 1; }
        bool fenced = false;
        for (int i = first; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd();
            if (line.TrimStart().StartsWith("```")) { fenced = !fenced; continue; }
            if (fenced) { Document.Blocks.Add(new Paragraph(new Run(line)) { FontFamily = Mono, FontSize = 13, Margin = new Thickness(12, 0, 0, 0) }); continue; }
            if (string.IsNullOrWhiteSpace(line) || line == "---") continue;
            if (line.StartsWith('|'))
            {
                var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 12), FontSize = 13 };
                var group = new TableRowGroup(); table.RowGroups.Add(group); bool header = true;
                while (i < lines.Length && lines[i].StartsWith('|'))
                {
                    string r = lines[i++].Trim(); if (r.All(c => "|:- \t".Contains(c))) continue;
                    var row = new TableRow(); group.Rows.Add(row);
                    foreach (var cell in r.Trim('|').Split('|'))
                    {
                        var tc = new TableCell(Line(cell.Trim(), 13, header)) { Padding = new Thickness(4, 3, 4, 2), BorderThickness = new Thickness(0, 0, 0, 1) };
                        tc.SetResourceReference(TableCell.BorderBrushProperty, "Line"); row.Cells.Add(tc);
                    }
                    header = false;
                }
                i--; Document.Blocks.Add(table); continue;
            }
            int hashes = line.TakeWhile(c => c == '#').Count();
            if (hashes is > 0 and <= 6 && line.Length > hashes && line[hashes] == ' ')
            {
                string name = line[(hashes + 1)..]; var p = Line(name, hashes == 1 ? 30 : hashes == 2 ? 22 : 17, true);
                p.Margin = new Thickness(0, hashes == 1 ? 0 : 18, 0, 5); Document.Blocks.Add(p); if (hashes <= 2) Sections.Add((name, p)); continue;
            }
            var text = line.TrimStart();
            if (text.StartsWith('>')) { var p = Line(text[1..].TrimStart()); p.Margin = new Thickness(0, 2, 0, 6); p.SetResourceReference(Paragraph.ForegroundProperty, "Sub"); Document.Blocks.Add(p); }
            else Document.Blocks.Add(Line(text.StartsWith("- ") || text.StartsWith("* ") ? "•  " + text[2..] : line));
        }
    }
}
