using System;
using System.Collections.Generic;
using System.IO;
using DigiFlowErp.Core;
using DigiFlowErp.Excel;
using DigiFlowErp.Modules.Copi06;

namespace DigiFlowErp.Tests
{
    public class Copi06OrderParserTests
    {
        [Fact]
        public void ParseSheet_Real23DecFile_ParsesAll9RowsDatesPrefixesAndExistingOrderNo()
        {
            string samplePath = Path.Combine(Path.GetTempPath(), "vonmax_parse_" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                TestFixtures.CreateSample23DecWorkbook(samplePath);
                XlsxSheetData sheet = XlsxWorkbook.ReadSheet(samplePath, "202507");
                var cfg = new AppConfig();
                List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, cfg);

                Assert.Equal(9, lines.Count, "9 order lines in sample 23.Dec.xlsx (footer HSAP-003-06A excluded)");
                Assert.Equal(5, lines[0].ExcelRow, "First data row is row 5");
                Assert.Equal("2026/12/23", lines[0].OrderDateErp, "OrderDate parsed from Excel OADate");
                Assert.Equal("MRP-26-16828", lines[0].CustomerPo, "Customer PO");
                Assert.Equal("4-608642", lines[0].ErpItemCode, "Prefixed ERP item code");
                Assert.Equal(358000m, lines[0].QuantityPcs, "Quantity 358,000");
                Assert.Equal("2027/02/15", lines[0].DeliveryDateErp, "DeliveryDate 2027/02/15");
                Assert.Equal("20261223001", lines[0].ExistingErpOrderNo, "Existing ERP Order No in col M");
                Assert.False(lines[0].Selected, "Auto-unchecked because col M already has ERP Order No");

                // Simulate user checking the first 2 sample items (like the live demo)
                lines[0].Selected = true;
                lines[1].Selected = true;
                List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(lines, cfg);
                Assert.Equal(1, batches.Count, "Grouped into 1 PO batch");
                Assert.Equal("2201", batches[0].OrderType, "Batch OrderType");
                Assert.Equal("YW01", batches[0].CustomerCode, "Batch CustomerCode always YW01");
                Assert.Equal(2, batches[0].Lines.Count, "2 selected lines");
                Assert.Equal(520000m, batches[0].TotalQuantityPcs, "TotalQty = 358000 + 162000 = 520000");
            }
            finally
            {
                if (File.Exists(samplePath)) File.Delete(samplePath);
            }
        }

        [Fact]
        public void ParseSheet_HandlesTextDatesPrePrefixedItemsMultiPoGroupingAndValidationWarnings()
        {
            var sheet = new XlsxSheetData("Test");
            sheet.SetCell(4, 1, "Ngày nhận đơn", null);
            sheet.SetCell(4, 2, "Số đơn hàng của KH", null);
            sheet.SetCell(4, 3, "Mã Liệu", null);
            sheet.SetCell(4, 4, "Khách hàng", null);
            sheet.SetCell(4, 5, "Số lượng đơn hàng", null);
            sheet.SetCell(4, 8, "Ngày khách hàng yêu cầu hoàn thành", null);

            // Row 5: New PO1, text date "23-Dec-26", already has "4-" prefix
            sheet.SetCell(5, 1, "23-Dec-26", null);
            sheet.SetCell(5, 2, "PO-A01", null);
            sheet.SetCell(5, 3, "4-TYF5047-A/VI", null);
            sheet.SetCell(5, 4, "PIONEER TPV", null);
            sheet.SetCell(5, 5, "15,612", 15612);
            sheet.SetCell(5, 8, "15-Jan-27", null);

            // Row 6: New PO2, delivery date BEFORE order date -> warning, still parsed
            sheet.SetCell(6, 1, "2026/12/25", null);
            sheet.SetCell(6, 2, "PO-B02", null);
            sheet.SetCell(6, 3, "C02-720731", null);
            sheet.SetCell(6, 4, "ESTEC EVP", null);
            sheet.SetCell(6, 5, "1000", 1000);
            sheet.SetCell(6, 8, "2026/12/20", null);

            // Row 7: Invalid zero qty -> critical error & auto-unchecked
            sheet.SetCell(7, 1, "2026/12/25", null);
            sheet.SetCell(7, 2, "PO-B02", null);
            sheet.SetCell(7, 3, "C12-769311", null);
            sheet.SetCell(7, 4, "ESTEC EVP", null);
            sheet.SetCell(7, 5, "0", 0);
            sheet.SetCell(7, 8, "2027/01/20", null);

            var cfg = new AppConfig();
            List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, cfg);
            Assert.Equal(3, lines.Count, "3 data rows parsed");
            Assert.Equal("4-TYF5047-A", lines[0].ErpItemCode, "Did not double-prefix 4- and stripped /VI for PIONEER TPV");
            Assert.True(lines[0].Selected, "New valid row auto-selected");

            Assert.Contains("Ngày giao", lines[1].ValidationWarning, "Delivery before order date flagged");
            Assert.False(lines[2].Selected, "Zero quantity row auto-unchecked");
            Assert.Contains("Số lượng", lines[2].ValidationWarning, "Zero quantity warning");

            List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(lines, cfg);
            Assert.Equal(2, batches.Count, "2 distinct PO batches");

            lines[0].AssignedOrderType = "2201";
            lines[0].AssignedErpOrderNo = "20261223009";
            string clip = Copi06OrderParser.BuildColumnsLMClipboardText(lines, "2201");
            Assert.Contains("2201\t20261223009", clip, "Clipboard contains tab-separated Type and OrderNo");
        }

        [Fact]
        public void TryParseExcelDate_VietnameseTwoDigitYearHyphensAndCompactYyyyMmDd_NeverSwapsDayAndMonth()
        {
            DateTime d1;
            Assert.True(Copi06OrderParser.TryParseExcelDate(null, "05/01/26", out d1), "Parses 05/01/26");
            Assert.Equal("2026/01/05", d1.ToString("yyyy/MM/dd"), "05/01/26 must be Jan 5, not May 1");

            DateTime d2;
            Assert.True(Copi06OrderParser.TryParseExcelDate(null, "05-01-2026", out d2), "Parses 05-01-2026");
            Assert.Equal("2026/01/05", d2.ToString("yyyy/MM/dd"), "05-01-2026 must be Jan 5, not May 1");

            DateTime d3;
            Assert.True(Copi06OrderParser.TryParseExcelDate(null, "20261223", out d3), "Parses compact 20261223");
            Assert.Equal("2026/12/23", d3.ToString("yyyy/MM/dd"), "Compact 20261223");
        }

        [Fact]
        public void ParseSheetAndBuildBatches_CompensationFileAutoSuggests2202AndBlankPosDoNotMergeDifferentCustomers()
        {
            var sheet = new XlsxSheetData("202507");
            sheet.SetCell(4, 1, "Ngày nhận đơn", null);
            sheet.SetCell(4, 2, "Số đơn hàng của KH", null);
            sheet.SetCell(4, 3, "Mã Liệu", null);
            sheet.SetCell(4, 4, "Khách hàng", null);
            sheet.SetCell(4, 5, "Số lượng đơn hàng", null);
            sheet.SetCell(4, 8, "Ngày khách hàng yêu cầu hoàn thành", null);

            // Row 5: Blank PO for FOSTER FSM in a "Bù" file
            sheet.SetCell(5, 1, "19-Dec-26", null);
            sheet.SetCell(5, 2, "", null);
            sheet.SetCell(5, 3, "616233", null);
            sheet.SetCell(5, 4, "FOSTER FSM", null);
            sheet.SetCell(5, 5, "1552", 1552);
            sheet.SetCell(5, 8, "21-Dec-26", null);

            // Row 6: Blank PO for ESTEC EVP on the SAME date in the SAME "Bù" file
            sheet.SetCell(6, 1, "19-Dec-26", null);
            sheet.SetCell(6, 2, "", null);
            sheet.SetCell(6, 3, "C12-769311", null);
            sheet.SetCell(6, 4, "ESTEC EVP", null);
            sheet.SetCell(6, 5, "117", 117);
            sheet.SetCell(6, 8, "21-Dec-26", null);

            var cfg = new AppConfig();
            List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, cfg, "Đơn hàng của khách hàng 19.Dec - Bù EVP.xlsx");
            Assert.Equal(2, lines.Count, "2 compensation rows");
            Assert.Equal("2202", lines[0].GetEffectiveOrderType(cfg.DefaultOrderType), "Auto-detected 2202 from 'Bù' filename");
            Assert.Equal("2202", lines[1].GetEffectiveOrderType(cfg.DefaultOrderType), "Auto-detected 2202 on row 2");

            List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(lines, cfg);
            Assert.Equal(2, batches.Count, "Blank-PO rows for different customers MUST NOT merge into 1 batch");
            Assert.Equal("2202", batches[0].OrderType, "Batch 0 uses 2202");
        }

        [Fact]
        public void BuildBatches_MultiCustomerSheet_AlwaysSplitsAndOrdersSequentiallyByCustomer()
        {
            var sheet = new XlsxSheetData("202507");
            sheet.SetCell(4, 1, "Ngày nhận đơn", null);
            sheet.SetCell(4, 2, "Số đơn hàng của KH", null);
            sheet.SetCell(4, 3, "Mã Liệu", null);
            sheet.SetCell(4, 4, "Khách hàng", null);
            sheet.SetCell(4, 5, "Số lượng đơn hàng", null);
            sheet.SetCell(4, 8, "Ngày khách hàng yêu cầu hoàn thành", null);

            // Interleaved customers: TPV (row 5), EVS (row 6), TPV second PO (row 7), EVP (row 8 - even sharing PO text with EVS!)
            sheet.SetCell(5, 1, "23-Dec-26", null); sheet.SetCell(5, 2, "PO-TPV-1", null); sheet.SetCell(5, 3, "TYF5047-A/VI", null); sheet.SetCell(5, 4, "PIONEER TPV", null); sheet.SetCell(5, 5, "1000", 1000); sheet.SetCell(5, 8, "23-Jan-27", null);
            sheet.SetCell(6, 1, "23-Dec-26", null); sheet.SetCell(6, 2, "PO-SHARED", null); sheet.SetCell(6, 3, "C02-739793", null); sheet.SetCell(6, 4, "ESTEC EVS", null); sheet.SetCell(6, 5, "2000", 2000); sheet.SetCell(6, 8, "23-Jan-27", null);
            sheet.SetCell(7, 1, "23-Dec-26", null); sheet.SetCell(7, 2, "PO-TPV-2", null); sheet.SetCell(7, 3, "TYF8099-A/VI", null); sheet.SetCell(7, 4, "PIONEER TPV", null); sheet.SetCell(7, 5, "3000", 3000); sheet.SetCell(7, 8, "23-Jan-27", null);
            sheet.SetCell(8, 1, "23-Dec-26", null); sheet.SetCell(8, 2, "PO-SHARED", null); sheet.SetCell(8, 3, "C12-769311", null); sheet.SetCell(8, 4, "ESTEC EVP", null); sheet.SetCell(8, 5, "4000", 4000); sheet.SetCell(8, 8, "23-Jan-27", null);

            var cfg = new AppConfig();
            List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, cfg);
            List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(lines, cfg);

            Assert.Equal(4, batches.Count, "4 distinct batches (different customers with same PO never merge)");
            // Grouped sequentially by Customer: both PIONEER TPV batches complete first, then ESTEC EVS, then ESTEC EVP!
            Assert.Equal("PIONEER TPV", batches[0].CustomerName, "Turn 1 batch 1 is PIONEER TPV");
            Assert.Equal("PIONEER TPV", batches[1].CustomerName, "Turn 1 batch 2 is PIONEER TPV");
            Assert.Equal("ESTEC EVS", batches[2].CustomerName, "Turn 2 is ESTEC EVS");
            Assert.Equal("ESTEC EVP", batches[3].CustomerName, "Turn 3 is ESTEC EVP");
        }
    }
}
