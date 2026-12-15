using System.IO.Compression;
using System.Security;
using System.Text;

namespace JobMarket.Web.Services
{
    /// <summary>Ghi tệp .xlsx tối thiểu (OpenXML, inline strings) — không cần gói ngoài.</summary>
    public static class XlsxWriter
    {
        public static byte[] Build(string sheetName, IReadOnlyList<string> header, IEnumerable<IReadOnlyList<object?>> rows)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                Add(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
                Add(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                var name = SafeSheetName(sheetName);
                Add(zip, "xl/workbook.xml",
                    $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"{Esc(name)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                Add(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
                // style 0 = mặc định, style 1 = đậm (header)
                Add(zip, "xl/styles.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills><borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs><cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/></cellXfs></styleSheet>");

                var sb = new StringBuilder();
                sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
                int r = 1;
                AppendRow(sb, r++, header.Cast<object?>().ToList(), 1);
                foreach (var row in rows) AppendRow(sb, r++, row, 0);
                sb.Append("</sheetData></worksheet>");
                Add(zip, "xl/worksheets/sheet1.xml", sb.ToString());
            }
            return ms.ToArray();
        }

        private static void AppendRow(StringBuilder sb, int rowNum, IReadOnlyList<object?> cells, int style)
        {
            sb.Append($"<row r=\"{rowNum}\">");
            for (int i = 0; i < cells.Count; i++)
            {
                var refName = ColName(i) + rowNum;
                var v = cells[i];
                if (v is int or long or double or decimal or float)
                    sb.Append($"<c r=\"{refName}\" s=\"{style}\"><v>{Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)}</v></c>");
                else
                    sb.Append($"<c r=\"{refName}\" s=\"{style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Esc(Clean(v?.ToString() ?? ""))}</t></is></c>");
            }
            sb.Append("</row>");
        }

        private static string ColName(int idx)
        {
            var s = "";
            for (idx++; idx > 0; idx = (idx - 1) / 26) s = (char)('A' + (idx - 1) % 26) + s;
            return s;
        }

        // Loại ký tự điều khiển không hợp lệ trong XML 1.0
        private static string Clean(string s) =>
            new string(s.Where(c => c == '\t' || c == '\n' || c == '\r' || (c >= 0x20 && c != '\uFFFE' && c != '\uFFFF')).ToArray());

        private static string Esc(string s) => SecurityElement.Escape(s) ?? "";

        private static string SafeSheetName(string n)
        {
            var bad = new[] { '\\', '/', '?', '*', '[', ']', ':' };
            var s = new string((n ?? "Sheet1").Where(c => !bad.Contains(c)).ToArray());
            if (s.Length == 0) s = "Sheet1";
            return s.Length > 31 ? s[..31] : s;
        }

        private static void Add(ZipArchive zip, string path, string content)
        {
            var e = zip.CreateEntry(path);
            using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
            w.Write(content);
        }
    }
}
