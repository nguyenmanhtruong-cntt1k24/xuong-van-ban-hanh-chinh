using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text.Json.Nodes;

namespace VanBan;

public static class WordExport
{
    public static byte[] Make(JsonObject data)
    {
        using var stream = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = doc.AddMainDocumentPart(); var body = new Body(); main.Document = new Document(body);
            var styles = main.AddNewPart<StyleDefinitionsPart>();
            styles.Styles = new Styles(new DocDefaults(new RunPropertiesDefault(new RunPropertiesBaseStyle(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman", EastAsia = "Times New Roman" }, new FontSize { Val = "26" })), new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(new SpacingBetweenLines { After = "120", Line = "276", LineRule = LineSpacingRuleValues.Auto }))));
            if (data["blocks"] is JsonArray blocks && blocks.Count > 0)
            {
                foreach (var node in blocks)
                {
                    J.Require(node is JsonObject, "Khối nội dung không hợp lệ."); var b = (JsonObject)node!; var k = b.String("k", "p");
                    if (k == "head")
                    {
                        var left = new List<string> { b.String("l1"), b.String("l2") }; foreach (var key in new[] { "no", "vv", "mk" }) left.AddRange(Lines(b[key]));
                        var right = b["nq"] is JsonValue nq && nq.TryGetValue<bool>(out var noNation) && noNation ? new List<string>() : new List<string> { b.String("r1", "CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM"), b.String("r2", "Độc lập - Tự do - Hạnh phúc") }; right.Add(b.String("dt"));
                        body.Append(TwoColumns(left.Where(x => x.Length > 0), right.Where(x => x.Length > 0), true));
                    }
                    else if (k == "table")
                    {
                        if (b["rows"] is not JsonArray rows || rows.Count == 0) continue;
                        J.Require(rows.Count <= 10000 && rows.All(r => r is JsonArray a && a.Count <= 100), "Bảng quá lớn hoặc không hợp lệ.");
                        var table = new Table(new TableProperties(new TableBorders(new TopBorder { Val = BorderValues.Single, Size = 4 }, new BottomBorder { Val = BorderValues.Single, Size = 4 }, new LeftBorder { Val = BorderValues.Single, Size = 4 }, new RightBorder { Val = BorderValues.Single, Size = 4 }, new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 }, new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));
                        var columns = rows.Max(r => ((JsonArray)r!).Count);
                        foreach (var row in rows) { var cells = (JsonArray)row!; var tr = new TableRow(); for (int i = 0; i < columns; i++) tr.Append(new TableCell(P(i < cells.Count ? Plain(cells[i]) : ""))); table.Append(tr); } body.Append(table);
                    }
                    else if (k is "sign" or "copy")
                    {
                        var left = k == "sign" ? Lines(b["left"]) : new[] { b.String("org"), b.String("no") }.Concat(Lines(b["nn"]));
                        var right = k == "sign" ? Lines(b["right"]) : new[] { b.String("form"), b.String("dt") }.Concat(Lines(b["sig"]));
                        body.Append(TwoColumns(left.Select(x => x == "__gap__" ? "" : x), right.Select(x => x == "__gap__" ? "" : x), false));
                    }
                    else if (k != "hr") body.Append(P(b.String("t"), k is "title" or "c" or "cb" or "ci" or "h", k is "title" or "cb" or "h" or "hl", k is "ci" or "note"));
                }
            }
            else
            {
                var text = data.String("text").Trim(); J.Require(text.Length > 0, "Chưa có nội dung để xuất Word.");
                foreach (var line in text.Replace("\r\n", "\n").Split('\n')) body.Append(P(line));
            }
            body.Append(new SectionProperties(new PageSize { Width = 11906U, Height = 16838U }, new PageMargin { Top = 1134, Bottom = 1134, Left = 1701U, Right = 850U, Header = 708U, Footer = 708U, Gutter = 0U })); main.Document.Save();
        }
        return stream.ToArray();
    }
    static string Plain(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var s) ? s : node?.ToJsonString() ?? "";
    static IEnumerable<string> Lines(JsonNode? node) => node is JsonArray a ? a.Select(Plain) : node is null ? [] : [Plain(node)];
    static Paragraph P(string text, bool center = false, bool bold = false, bool italic = false)
    {
        var paragraph = new Paragraph(); if (center) paragraph.ParagraphProperties = new ParagraphProperties(new Justification { Val = JustificationValues.Center });
        var properties = new RunProperties(); if (bold) properties.Append(new Bold()); if (italic) properties.Append(new Italic());
        var run = new Run(properties); var lines = text.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++) { if (i > 0) run.Append(new Break()); run.Append(new Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve }); } paragraph.Append(run); return paragraph;
    }
    static Table TwoColumns(IEnumerable<string> left, IEnumerable<string> right, bool center)
    {
        var table = new Table(new TableProperties(new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct })); var row = new TableRow();
        foreach (var lines in new[] { left, right }) { var cell = new TableCell(new TableCellProperties(new TableCellWidth { Width = "2500", Type = TableWidthUnitValues.Pct })); var values = lines.ToList(); foreach (var line in values.Count == 0 ? [""] : values) cell.Append(P(line, center)); row.Append(cell); } table.Append(row); return table;
    }
}
