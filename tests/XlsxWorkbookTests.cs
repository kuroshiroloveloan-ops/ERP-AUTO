using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using VonmaxErp.Excel;

namespace VonmaxErp.Tests
{
    public class XlsxWorkbookTests
    {
        private const string RealSampleXlsx = @"C:\Users\VONMAX-KDPC03\.gemini\antigravity\brain\06503698-c764-4461-accb-ed8412badcf0\.user_uploaded\media_1798165642218_5308642e.xlsx";

        [Fact]
        public void ReadSheet_SucceedsEvenWhileFileIsHeldOpenForWritingByWpsOrExcel()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "vonmax_lock_" + Guid.NewGuid().ToString("N") + ".xlsx");
            File.Copy(RealSampleXlsx, tempFile, true);
            try
            {
                using (var writerLock = new FileStream(tempFile, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    List<string> sheets = XlsxWorkbook.GetSheetNames(tempFile);
                    Assert.Equal(1, sheets.Count, "Sheet count");
                    Assert.Equal("202507", sheets[0], "Sheet name");

                    XlsxSheetData data = XlsxWorkbook.ReadSheet(tempFile, "202507");
                    Assert.Equal("MRP-26-16828", data.GetCellText(5, 2), "Row 5 Col B PO");
                    Assert.Equal("608642", data.GetCellText(5, 3), "Row 5 Col C Item");
                    Assert.Equal("FOSTER FSM", data.GetCellText(5, 4), "Row 5 Col D Customer");
                    Assert.True(data.GetCellNumeric(5, 5).HasValue, "Row 5 Col E numeric qty exists");
                    Assert.Equal(358000.0, data.GetCellNumeric(5, 5).Value, "Row 5 Col E numeric qty");
                }
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void ReadSheet_ResolvesNonDefaultRelIdAndMultiRunSharedStrings()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "vonmax_rel_" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.ReadWrite))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    WriteZipText(zip, "xl/workbook.xml",
                        @"<?xml version=""1.0"" encoding=""UTF-8""?>
<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">
  <sheets><sheet name=""CustomOrderTab"" sheetId=""4"" r:id=""rId7""/></sheets>
</workbook>");
                    WriteZipText(zip, "xl/_rels/workbook.xml.rels",
                        @"<?xml version=""1.0"" encoding=""UTF-8""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId7"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet3.xml""/>
</Relationships>");
                    WriteZipText(zip, "xl/sharedStrings.xml",
                        @"<?xml version=""1.0"" encoding=""UTF-8""?>
<sst xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <si><r><t xml:space=""preserve"">FOSTER </t></r><r><t>FVB</t></r></si>
</sst>");
                    WriteZipText(zip, "xl/worksheets/sheet3.xml",
                        @"<?xml version=""1.0"" encoding=""UTF-8""?>
<worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <sheetData>
    <row r=""5"">
      <c r=""D5"" t=""s""><v>0</v></c>
      <c r=""E5""><v>12500</v></c>
    </row>
  </sheetData>
</worksheet>");
                }

                XlsxSheetData sheet = XlsxWorkbook.ReadSheet(tempFile, "CustomOrderTab");
                Assert.Equal("FOSTER FVB", sheet.GetCellText(5, 4), "Multi-run shared string via rId7->sheet3.xml");
                Assert.Equal(12500.0, sheet.GetCellNumeric(5, 5).Value, "Numeric cell E5");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void WriteCells_UpdatesColumnsLMPreservingOtherCellsAndFailsCleanlyIfWriteLocked()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "vonmax_write_" + Guid.NewGuid().ToString("N") + ".xlsx");
            File.Copy(RealSampleXlsx, tempFile, true);
            try
            {
                var updates = new List<XlsxCellUpdate>
                {
                    new XlsxCellUpdate(5, 12, "2201"),
                    new XlsxCellUpdate(5, 13, "20261225888"),
                    new XlsxCellUpdate(6, 12, "2201"),
                    new XlsxCellUpdate(6, 13, "20261225888")
                };
                XlsxWorkbook.WriteCells(tempFile, "202507", updates);

                XlsxSheetData after = XlsxWorkbook.ReadSheet(tempFile, "202507");
                Assert.Equal("2201", after.GetCellText(5, 12), "Updated L5");
                Assert.Equal("20261225888", after.GetCellText(5, 13), "Updated M5");
                Assert.Equal("20261225888", after.GetCellText(6, 13), "Updated M6");
                Assert.Equal("MRP-26-16828", after.GetCellText(5, 2), "Preserved B5");
                Assert.Equal(358000.0, after.GetCellNumeric(5, 5).Value, "Preserved E5");

                using (var exclusiveReadLock = new FileStream(tempFile, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    Assert.Throws<IOException>(delegate
                    {
                        XlsxWorkbook.WriteCells(tempFile, "202507", new List<XlsxCellUpdate> { new XlsxCellUpdate(5, 13, "999") });
                    }, "Throws IOException when WPS write-locks file");
                }

                XlsxSheetData intact = XlsxWorkbook.ReadSheet(tempFile, "202507");
                Assert.Equal("20261225888", intact.GetCellText(5, 13), "Original file remains intact after locked write attempt");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        private static void WriteZipText(ZipArchive zip, string entryName, string content)
        {
            ZipArchiveEntry e = zip.CreateEntry(entryName);
            using (var sw = new StreamWriter(e.Open(), new UTF8Encoding(false)))
            {
                sw.Write(content);
            }
        }
    }
}
