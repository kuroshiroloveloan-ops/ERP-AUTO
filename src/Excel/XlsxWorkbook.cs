using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace DigiFlowErp.Excel
{
    public class XlsxCellUpdate
    {
        public int Row { get; set; }
        public int Col { get; set; }
        public string Value { get; set; }

        public XlsxCellUpdate() { }

        public XlsxCellUpdate(int row, int col, string value)
        {
            Row = row;
            Col = col;
            Value = value;
        }
    }

    public class XlsxSheetData
    {
        private readonly Dictionary<long, string> _textCells = new Dictionary<long, string>();
        private readonly Dictionary<long, double> _numCells = new Dictionary<long, double>();

        public string Name { get; private set; }
        public int MaxRow { get; private set; }
        public int MaxCol { get; private set; }

        public XlsxSheetData(string name)
        {
            Name = name;
            MaxRow = 0;
            MaxCol = 0;
        }

        public void SetCell(int row, int col, string text, double? numeric)
        {
            if (row <= 0 || col <= 0) return;
            long key = MakeKey(row, col);
            if (text != null) _textCells[key] = text;
            if (numeric.HasValue) _numCells[key] = numeric.Value;
            if (row > MaxRow) MaxRow = row;
            if (col > MaxCol) MaxCol = col;
        }

        public string GetCellText(int row, int col)
        {
            string val;
            return _textCells.TryGetValue(MakeKey(row, col), out val) ? val : "";
        }

        public double? GetCellNumeric(int row, int col)
        {
            double val;
            if (_numCells.TryGetValue(MakeKey(row, col), out val)) return val;
            return null;
        }

        private static long MakeKey(int row, int col)
        {
            return ((long)row << 20) | (uint)col;
        }
    }

    public static class XlsxWorkbook
    {
        private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace RelDocNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
        private static readonly XNamespace XmlNs = XNamespace.Xml;

        private class SheetEntryInfo
        {
            public string Name;
            public string EntryPath;
        }

        public static List<string> GetSheetNames(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                List<SheetEntryInfo> infos = ResolveSheets(zip);
                var names = new List<string>();
                foreach (SheetEntryInfo info in infos) names.Add(info.Name);
                return names;
            }
        }

        public static XlsxSheetData ReadSheet(string path, string sheetName)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                List<SheetEntryInfo> sheets = ResolveSheets(zip);
                if (sheets.Count == 0) throw new InvalidOperationException("File Excel không có sheet nào.");

                SheetEntryInfo target = null;
                if (!string.IsNullOrEmpty(sheetName))
                {
                    target = sheets.FirstOrDefault(s => string.Equals(s.Name, sheetName, StringComparison.OrdinalIgnoreCase));
                }
                if (target == null)
                {
                    if (!string.IsNullOrEmpty(sheetName))
                        throw new InvalidOperationException("Không tìm thấy sheet: " + sheetName);
                    target = sheets[0];
                }

                List<string> sharedStrings = ReadSharedStrings(zip);
                ZipArchiveEntry sheetEntry = FindZipEntry(zip, target.EntryPath);
                if (sheetEntry == null)
                    throw new InvalidOperationException("Không tìm thấy dữ liệu XML của sheet: " + target.EntryPath);

                XDocument doc;
                using (Stream s = sheetEntry.Open())
                {
                    doc = XDocument.Load(s);
                }

                var result = new XlsxSheetData(target.Name);
                XElement sheetDataEl = doc.Root != null ? doc.Root.Element(MainNs + "sheetData") : null;
                if (sheetDataEl == null) return result;

                int currentRow = 0;
                foreach (XElement rowEl in sheetDataEl.Elements(MainNs + "row"))
                {
                    XAttribute rAttr = rowEl.Attribute("r");
                    int parsedRow;
                    if (rAttr != null && int.TryParse(rAttr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedRow))
                        currentRow = parsedRow;
                    else
                        currentRow++;

                    int currentCol = 0;
                    foreach (XElement cEl in rowEl.Elements(MainNs + "c"))
                    {
                        XAttribute cRefAttr = cEl.Attribute("r");
                        int cellRow = currentRow;
                        int cellCol = currentCol + 1;
                        if (cRefAttr != null && !string.IsNullOrEmpty(cRefAttr.Value))
                        {
                            int pr, pc;
                            if (TryParseCellRef(cRefAttr.Value, out pr, out pc))
                            {
                                cellRow = pr;
                                cellCol = pc;
                            }
                        }
                        currentCol = cellCol;

                        XAttribute tAttr = cEl.Attribute("t");
                        string cellType = tAttr != null ? tAttr.Value : "";
                        XElement vEl = cEl.Element(MainNs + "v");
                        string rawVal = vEl != null ? vEl.Value : null;

                        string textVal = null;
                        double? numVal = null;

                        if (cellType == "s")
                        {
                            int ssIdx;
                            if (rawVal != null && int.TryParse(rawVal, NumberStyles.Integer, CultureInfo.InvariantCulture, out ssIdx))
                            {
                                if (ssIdx >= 0 && ssIdx < sharedStrings.Count)
                                    textVal = sharedStrings[ssIdx];
                            }
                            double parsedNum;
                            if (textVal != null && TryParseCleanNumber(textVal, out parsedNum))
                                numVal = parsedNum;
                        }
                        else if (cellType == "inlineStr")
                        {
                            XElement isEl = cEl.Element(MainNs + "is");
                            if (isEl != null)
                            {
                                var sb = new StringBuilder();
                                foreach (XElement tEl in isEl.Descendants(MainNs + "t"))
                                    sb.Append(tEl.Value);
                                textVal = sb.ToString();
                                double parsedNum;
                                if (TryParseCleanNumber(textVal, out parsedNum))
                                    numVal = parsedNum;
                            }
                        }
                        else if (cellType == "b")
                        {
                            textVal = rawVal == "1" ? "TRUE" : "FALSE";
                        }
                        else if (cellType == "str" || cellType == "e")
                        {
                            textVal = rawVal ?? "";
                            double parsedNum;
                            if (TryParseCleanNumber(textVal, out parsedNum))
                                numVal = parsedNum;
                        }
                        else
                        {
                            if (rawVal != null)
                            {
                                textVal = rawVal;
                                double d;
                                if (double.TryParse(rawVal, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                                {
                                    numVal = d;
                                }
                            }
                        }

                        if (textVal != null || numVal.HasValue)
                        {
                            result.SetCell(cellRow, cellCol, textVal ?? "", numVal);
                        }
                    }
                }
                return result;
            }
        }

        public static void WriteCells(string path, string sheetName, IEnumerable<XlsxCellUpdate> updates)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentNullException("path");
            if (updates == null) return;
            List<XlsxCellUpdate> updateList = updates.Where(u => u != null && u.Row > 0 && u.Col > 0).ToList();
            if (updateList.Count == 0) return;

            byte[] originalBytes;
            // Acquire exclusive ReadWrite stream immediately to fail fast if WPS/Excel holds a lock
            using (var targetFs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                originalBytes = new byte[targetFs.Length];
                int offset = 0;
                while (offset < originalBytes.Length)
                {
                    int read = targetFs.Read(originalBytes, offset, originalBytes.Length - offset);
                    if (read <= 0) break;
                    offset += read;
                }

                string targetEntryPath;
                XDocument sheetDoc;
                using (var inMem = new MemoryStream(originalBytes, false))
                using (var inZip = new ZipArchive(inMem, ZipArchiveMode.Read))
                {
                    List<SheetEntryInfo> sheets = ResolveSheets(inZip);
                    SheetEntryInfo target = string.IsNullOrEmpty(sheetName)
                        ? sheets.FirstOrDefault()
                        : sheets.FirstOrDefault(s => string.Equals(s.Name, sheetName, StringComparison.OrdinalIgnoreCase));
                    if (target == null)
                        throw new InvalidOperationException("Không tìm thấy sheet để ghi: " + sheetName);

                    ZipArchiveEntry entry = FindZipEntry(inZip, target.EntryPath);
                    if (entry == null)
                        throw new InvalidOperationException("Không tìm thấy entry XML của sheet: " + target.EntryPath);
                    targetEntryPath = entry.FullName;
                    using (Stream s = entry.Open())
                    {
                        sheetDoc = XDocument.Load(s);
                    }
                }

                ApplyCellUpdatesToWorksheetXml(sheetDoc, updateList);

                using (var outMem = new MemoryStream())
                {
                    using (var inMem = new MemoryStream(originalBytes, false))
                    using (var inZip = new ZipArchive(inMem, ZipArchiveMode.Read))
                    using (var outZip = new ZipArchive(outMem, ZipArchiveMode.Create, true))
                    {
                        foreach (ZipArchiveEntry oldEntry in inZip.Entries)
                        {
                            if (oldEntry.FullName.EndsWith("/") && string.IsNullOrEmpty(oldEntry.Name))
                            {
                                continue;
                            }
                            ZipArchiveEntry newEntry = outZip.CreateEntry(oldEntry.FullName, CompressionLevel.Optimal);
                            newEntry.LastWriteTime = oldEntry.LastWriteTime;
                            using (Stream outEntryStream = newEntry.Open())
                            {
                                if (string.Equals(oldEntry.FullName, targetEntryPath, StringComparison.OrdinalIgnoreCase))
                                {
                                    using (var xw = new StreamWriter(outEntryStream, new UTF8Encoding(false)))
                                    {
                                        sheetDoc.Save(xw, SaveOptions.DisableFormatting);
                                    }
                                }
                                else
                                {
                                    using (Stream inEntryStream = oldEntry.Open())
                                    {
                                        inEntryStream.CopyTo(outEntryStream);
                                    }
                                }
                            }
                        }
                    }

                    targetFs.Position = 0;
                    outMem.Position = 0;
                    outMem.CopyTo(targetFs);
                    targetFs.SetLength(outMem.Length);
                    targetFs.Flush(true);
                }
            }
        }

        private static void ApplyCellUpdatesToWorksheetXml(XDocument sheetDoc, List<XlsxCellUpdate> updates)
        {
            if (sheetDoc.Root == null) throw new InvalidOperationException("Worksheet XML không hợp lệ.");
            XElement sheetData = sheetDoc.Root.Element(MainNs + "sheetData");
            if (sheetData == null)
            {
                sheetData = new XElement(MainNs + "sheetData");
                sheetDoc.Root.Add(sheetData);
            }

            foreach (IGrouping<int, XlsxCellUpdate> rowGroup in updates.GroupBy(u => u.Row).OrderBy(g => g.Key))
            {
                int rowNum = rowGroup.Key;
                XElement rowEl = FindOrInsertRow(sheetData, rowNum);
                foreach (XlsxCellUpdate upd in rowGroup.OrderBy(u => u.Col))
                {
                    XElement cellEl = FindOrInsertCell(rowEl, rowNum, upd.Col);
                    cellEl.Elements(MainNs + "v").Remove();
                    cellEl.Elements(MainNs + "is").Remove();
                    cellEl.Elements(MainNs + "f").Remove();

                    if (string.IsNullOrEmpty(upd.Value))
                    {
                        XAttribute tAttr = cellEl.Attribute("t");
                        if (tAttr != null) tAttr.Remove();
                    }
                    else
                    {
                        cellEl.SetAttributeValue("t", "inlineStr");
                        var tEl = new XElement(MainNs + "t", upd.Value);
                        if (upd.Value.StartsWith(" ") || upd.Value.EndsWith(" "))
                        {
                            tEl.SetAttributeValue(XmlNs + "space", "preserve");
                        }
                        cellEl.Add(new XElement(MainNs + "is", tEl));
                    }
                }
            }
        }

        private static XElement FindOrInsertRow(XElement sheetData, int targetRow)
        {
            XElement insertBefore = null;
            foreach (XElement rEl in sheetData.Elements(MainNs + "row"))
            {
                XAttribute rAttr = rEl.Attribute("r");
                int rNum;
                if (rAttr != null && int.TryParse(rAttr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out rNum))
                {
                    if (rNum == targetRow) return rEl;
                    if (rNum > targetRow)
                    {
                        insertBefore = rEl;
                        break;
                    }
                }
            }
            var newRow = new XElement(MainNs + "row", new XAttribute("r", targetRow.ToString(CultureInfo.InvariantCulture)));
            if (insertBefore != null) insertBefore.AddBeforeSelf(newRow);
            else sheetData.Add(newRow);
            return newRow;
        }

        private static XElement FindOrInsertCell(XElement rowEl, int rowNum, int targetCol)
        {
            string cellRef = ColumnIndexToName(targetCol) + rowNum.ToString(CultureInfo.InvariantCulture);
            XElement insertBefore = null;
            foreach (XElement cEl in rowEl.Elements(MainNs + "c"))
            {
                XAttribute rAttr = cEl.Attribute("r");
                if (rAttr != null)
                {
                    int pr, pc;
                    if (TryParseCellRef(rAttr.Value, out pr, out pc))
                    {
                        if (pc == targetCol) return cEl;
                        if (pc > targetCol)
                        {
                            insertBefore = cEl;
                            break;
                        }
                    }
                }
            }
            var newCell = new XElement(MainNs + "c", new XAttribute("r", cellRef));
            if (insertBefore != null) insertBefore.AddBeforeSelf(newCell);
            else rowEl.Add(newCell);
            return newCell;
        }

        private static List<SheetEntryInfo> ResolveSheets(ZipArchive zip)
        {
            ZipArchiveEntry wbEntry = FindZipEntry(zip, "xl/workbook.xml");
            if (wbEntry == null) throw new InvalidOperationException("Không tìm thấy xl/workbook.xml trong file .xlsx.");

            var relMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ZipArchiveEntry relEntry = FindZipEntry(zip, "xl/_rels/workbook.xml.rels");
            if (relEntry != null)
            {
                using (Stream rs = relEntry.Open())
                {
                    XDocument relDoc = XDocument.Load(rs);
                    if (relDoc.Root != null)
                    {
                        foreach (XElement rel in relDoc.Root.Elements(PkgRelNs + "Relationship"))
                        {
                            XAttribute idA = rel.Attribute("Id");
                            XAttribute targetA = rel.Attribute("Target");
                            if (idA != null && targetA != null)
                            {
                                relMap[idA.Value] = NormalizeZipPath(targetA.Value);
                            }
                        }
                    }
                }
            }

            var list = new List<SheetEntryInfo>();
            using (Stream ws = wbEntry.Open())
            {
                XDocument wbDoc = XDocument.Load(ws);
                if (wbDoc.Root == null) return list;
                XElement sheetsEl = wbDoc.Root.Element(MainNs + "sheets");
                if (sheetsEl == null) return list;

                int idx = 0;
                foreach (XElement sh in sheetsEl.Elements(MainNs + "sheet"))
                {
                    idx++;
                    XAttribute nameA = sh.Attribute("name");
                    XAttribute rIdA = sh.Attribute(RelDocNs + "id");
                    string name = nameA != null ? nameA.Value : ("Sheet" + idx);
                    string entryPath = null;
                    if (rIdA != null && relMap.ContainsKey(rIdA.Value))
                    {
                        entryPath = relMap[rIdA.Value];
                    }
                    else
                    {
                        entryPath = "xl/worksheets/sheet" + idx.ToString(CultureInfo.InvariantCulture) + ".xml";
                    }
                    list.Add(new SheetEntryInfo { Name = name, EntryPath = entryPath });
                }
            }
            return list;
        }

        private static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            ZipArchiveEntry entry = FindZipEntry(zip, "xl/sharedStrings.xml");
            if (entry == null) return list;

            using (Stream s = entry.Open())
            {
                XDocument doc = XDocument.Load(s);
                if (doc.Root == null) return list;
                foreach (XElement si in doc.Root.Elements(MainNs + "si"))
                {
                    var sb = new StringBuilder();
                    foreach (XElement tEl in si.Descendants(MainNs + "t"))
                    {
                        sb.Append(tEl.Value);
                    }
                    list.Add(sb.ToString());
                }
            }
            return list;
        }

        private static ZipArchiveEntry FindZipEntry(ZipArchive zip, string normalizedPath)
        {
            string target = normalizedPath.Replace('\\', '/').TrimStart('/');
            foreach (ZipArchiveEntry e in zip.Entries)
            {
                string full = e.FullName.Replace('\\', '/').TrimStart('/');
                if (string.Equals(full, target, StringComparison.OrdinalIgnoreCase)) return e;
            }
            return null;
        }

        private static string NormalizeZipPath(string relTarget)
        {
            string p = (relTarget ?? "").Replace('\\', '/').Trim();
            while (p.StartsWith("./")) p = p.Substring(2);
            if (p.StartsWith("/")) return p.TrimStart('/');
            if (p.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)) return p;
            return "xl/" + p;
        }

        public static bool TryParseCellRef(string cellRef, out int row, out int col)
        {
            row = 0;
            col = 0;
            if (string.IsNullOrEmpty(cellRef)) return false;
            int i = 0;
            while (i < cellRef.Length && char.IsLetter(cellRef[i]))
            {
                col = col * 26 + (char.ToUpperInvariant(cellRef[i]) - 'A' + 1);
                i++;
            }
            if (col <= 0 || i >= cellRef.Length) return false;
            return int.TryParse(cellRef.Substring(i), NumberStyles.Integer, CultureInfo.InvariantCulture, out row) && row > 0;
        }

        public static string ColumnIndexToName(int col)
        {
            var sb = new StringBuilder();
            int c = col;
            while (c > 0)
            {
                int rem = (c - 1) % 26;
                sb.Insert(0, (char)('A' + rem));
                c = (c - 1) / 26;
            }
            return sb.ToString();
        }

        private static bool TryParseCleanNumber(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string cleaned = text.Trim().Replace(",", "");
            return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
