using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace DigiFlowErp.Tests
{
    public static class TestFixtures
    {
        public static string CreateSample23DecWorkbook(string targetPath)
        {
            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            // OADate for 2026-12-23 and 2027-02-15
            string oaOrderDate = new DateTime(2026, 12, 23).ToOADate().ToString(CultureInfo.InvariantCulture);
            string oaDelivDate = new DateTime(2027, 2, 15).ToOADate().ToString(CultureInfo.InvariantCulture);

            string[] sharedStrings = new string[]
            {
                "BẢNG SẮP XẾP ĐƠN HÀNG KINH DOANH", // 0
                "Ngày nhận đơn",                    // 1
                "Số đơn hàng của KH",               // 2
                "Mã Liệu",                          // 3
                "Khách hàng",                       // 4
                "Số lượng đơn hàng",                // 5
                "Ngày KH yêu cầu hoàn thành",       // 6
                "Loại ĐĐH",                         // 7
                "Mã ĐĐH",                           // 8
                "MRP-26-16828",                     // 9
                "608642",                           // 10
                "FOSTER FSM",                       // 11
                "2201",                             // 12
                "20261223001",                      // 13
                "613022",                           // 14
                "MRP-26-16829",                     // 15
                "TYF5047-A/VI",                     // 16
                "PIONEER TPV",                      // 17
                "C12-769311",                       // 18
                "ESTEC EVP",                        // 19
                "C02-739793",                       // 20
                "ESTEC EVS",                        // 21
                "615001",                           // 22
                "615002",                           // 23
                "615003",                           // 24
                "615004",                           // 25
                "HSAP-003-06A"                      // 26 (form footer code -> must be ignored by parser)
            };

            var sst = new StringBuilder();
            sst.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>");
            sst.Append(@"<sst xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" count=""27"" uniqueCount=""27"">");
            for (int i = 0; i < sharedStrings.Length; i++)
            {
                sst.Append("<si><t>").Append(EscapeXml(sharedStrings[i])).Append("</t></si>");
            }
            sst.Append("</sst>");

            var sheet = new StringBuilder();
            sheet.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>");
            sheet.Append(@"<worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main""><sheetData>");
            sheet.Append(@"<row r=""1""><c r=""A1"" t=""s""><v>0</v></c></row>");
            sheet.Append(@"<row r=""4"">");
            sheet.Append(@"<c r=""A4"" t=""s""><v>1</v></c>");
            sheet.Append(@"<c r=""B4"" t=""s""><v>2</v></c>");
            sheet.Append(@"<c r=""C4"" t=""s""><v>3</v></c>");
            sheet.Append(@"<c r=""D4"" t=""s""><v>4</v></c>");
            sheet.Append(@"<c r=""E4"" t=""s""><v>5</v></c>");
            sheet.Append(@"<c r=""H4"" t=""s""><v>6</v></c>");
            sheet.Append(@"<c r=""L4"" t=""s""><v>7</v></c>");
            sheet.Append(@"<c r=""M4"" t=""s""><v>8</v></c>");
            sheet.Append(@"</row>");

            // 9 realistic order rows (rows 5..13, all carrying existing order numbers like 23.Dec.xlsx) + 1 form footer row (row 15)
            AppendOrderRow(sheet, 5, oaOrderDate, 9,  10, 11, 358000, 13711.4, oaDelivDate, 12, 13); // FOSTER FSM 608642
            AppendOrderRow(sheet, 6, oaOrderDate, 9,  14, 11, 162000, 19812.6, oaDelivDate, 12, 13); // FOSTER FSM 613022
            AppendOrderRow(sheet, 7, oaOrderDate, 15, 16, 17, 40000,  1520.0,  oaDelivDate, 12, 13); // PIONEER TPV TYF5047-A/VI
            AppendOrderRow(sheet, 8, oaOrderDate, 15, 18, 19, 53857,  4453.9,  oaDelivDate, 12, 13); // ESTEC EVP C12-769311
            AppendOrderRow(sheet, 9, oaOrderDate, 15, 20, 21, 12000,  980.5,   oaDelivDate, 12, 13); // ESTEC EVS C02-739793
            AppendOrderRow(sheet, 10, oaOrderDate, 15, 22, 11, 10000, 410.0,   oaDelivDate, 12, 13);
            AppendOrderRow(sheet, 11, oaOrderDate, 15, 23, 11, 15000, 615.0,   oaDelivDate, 12, 13);
            AppendOrderRow(sheet, 12, oaOrderDate, 15, 24, 11, 20000, 820.0,   oaDelivDate, 12, 13);
            AppendOrderRow(sheet, 13, oaOrderDate, 15, 25, 11, 25000, 1025.0,  oaDelivDate, 12, 13);

            // Row 15: ISO form footer that must be ignored
            sheet.Append(@"<row r=""15""><c r=""A15"" t=""s""><v>26</v></c></row>");
            sheet.Append(@"</sheetData></worksheet>");

            using (var fs = new FileStream(targetPath, FileMode.Create, FileAccess.ReadWrite))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "[Content_Types].xml",
                    @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
  <Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
  <Default Extension=""xml"" ContentType=""application/xml""/>
  <Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>
  <Override PartName=""/xl/worksheets/sheet1.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
  <Override PartName=""/xl/sharedStrings.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml""/>
</Types>");
                WriteEntry(zip, "_rels/.rels",
                    @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>
</Relationships>");
                WriteEntry(zip, "xl/workbook.xml",
                    @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">
  <sheets><sheet name=""202507"" sheetId=""1"" r:id=""rId1""/></sheets>
</workbook>");
                WriteEntry(zip, "xl/_rels/workbook.xml.rels",
                    @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet1.xml""/>
  <Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings"" Target=""sharedStrings.xml""/>
</Relationships>");
                WriteEntry(zip, "xl/sharedStrings.xml", sst.ToString());
                WriteEntry(zip, "xl/worksheets/sheet1.xml", sheet.ToString());
            }

            return targetPath;
        }

        private static void AppendOrderRow(
            StringBuilder sb,
            int r,
            string oaOrderDate,
            int poSst,
            int itemSst,
            int custSst,
            int qty,
            double weightKg,
            string oaDelivDate,
            int typeSst,
            int orderNoSst)
        {
            sb.Append(@"<row r=""").Append(r).Append(@""">");
            sb.Append(@"<c r=""A").Append(r).Append(@"""><v>").Append(oaOrderDate).Append(@"</v></c>");
            sb.Append(@"<c r=""B").Append(r).Append(@""" t=""s""><v>").Append(poSst).Append(@"</v></c>");
            sb.Append(@"<c r=""C").Append(r).Append(@""" t=""s""><v>").Append(itemSst).Append(@"</v></c>");
            sb.Append(@"<c r=""D").Append(r).Append(@""" t=""s""><v>").Append(custSst).Append(@"</v></c>");
            sb.Append(@"<c r=""E").Append(r).Append(@"""><v>").Append(qty.ToString(CultureInfo.InvariantCulture)).Append(@"</v></c>");
            sb.Append(@"<c r=""G").Append(r).Append(@"""><v>").Append(weightKg.ToString(CultureInfo.InvariantCulture)).Append(@"</v></c>");
            sb.Append(@"<c r=""H").Append(r).Append(@"""><v>").Append(oaDelivDate).Append(@"</v></c>");
            if (typeSst >= 0)
            {
                sb.Append(@"<c r=""L").Append(r).Append(@""" t=""s""><v>").Append(typeSst).Append(@"</v></c>");
            }
            if (orderNoSst >= 0)
            {
                sb.Append(@"<c r=""M").Append(r).Append(@""" t=""s""><v>").Append(orderNoSst).Append(@"</v></c>");
            }
            sb.Append(@"</row>");
        }

        private static void WriteEntry(ZipArchive zip, string path, string xml)
        {
            ZipArchiveEntry e = zip.CreateEntry(path);
            using (var sw = new StreamWriter(e.Open(), new UTF8Encoding(false)))
            {
                sw.Write(xml);
            }
        }

        private static string EscapeXml(string s)
        {
            return (s ?? "")
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }
    }
}
