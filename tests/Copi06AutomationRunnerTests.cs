using System;
using System.Collections.Generic;
using System.IO;
using DigiFlowErp.Core;
using DigiFlowErp.Excel;
using DigiFlowErp.Modules.Copi06;

namespace DigiFlowErp.Tests
{
    public class FakeCopi06UiAdapter : ICopi06UiAdapter
    {
        public List<string> Actions = new List<string>();
        public string GeneratedOrderNo = "20261223002";
        public Queue<string> OrderNoQueue = new Queue<string>();
        public decimal? OverrideErpTotalQty = null;
        public string ErrorOnLineItemCode = null;
        public bool CancelOnSecondLine = false;
        private decimal _runningQty = 0m;

        public void CheckCancelOrThrow()
        {
        }

        public string EnsureConnectedAndReadyForInsert()
        {
            Actions.Add("ConnectReady");
            return "Thao tác thiết lập đơn đặt hàng khách hàng(COPI06)[VONMAX]";
        }

        public void ClickAddNewOrder()
        {
            _runningQty = 0m;
            Actions.Add("ClickAdd");
        }

        private string _currentOrderNo = "";

        public string FillHeaderAndReadGeneratedOrderNo(string orderType, string orderDateErp, string customerCode, string customerPo)
        {
            _currentOrderNo = OrderNoQueue.Count > 0 ? OrderNoQueue.Dequeue() : GeneratedOrderNo;
            Actions.Add(string.Format("Header:{0}|{1}|{2}|{3}", orderType, orderDateErp, customerCode, customerPo));
            return _currentOrderNo;
        }

        public bool ActivateFirstGridRowAndDismissDuplicatePoWarning()
        {
            Actions.Add("ActivateGrid+DismissW100069");
            return true;
        }

        public void EnterGridLine(int lineIndex, Copi06OrderLine line, string targetUnit, string targetPricingUnit, decimal expectedCumulativeQty)
        {
            if (CancelOnSecondLine && lineIndex == 1)
            {
                throw new OperationCanceledException("Người dùng đã nhấn phím dừng khẩn cấp (ESC/F12).");
            }
            if (!string.IsNullOrEmpty(ErrorOnLineItemCode) && string.Equals(ErrorOnLineItemCode, line.ErpItemCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("ERP báo lỗi mã sản phẩm chưa thiết lập: " + line.ErpItemCode);
            }
            _runningQty += line.QuantityPcs;
            Actions.Add(string.Format("Line[{0}]:{1}|{2}|{3}|{4}|{5}", lineIndex, line.ErpItemCode, line.QuantityPcs, line.DeliveryDateErp, targetUnit, targetPricingUnit));
        }

        public Copi06FooterTotals ReadFooterTotals()
        {
            return new Copi06FooterTotals
            {
                TotalQuantity = OverrideErpTotalQty.HasValue ? OverrideErpTotalQty.Value : _runningQty,
                TotalPackageWeightKg = 33524m,
                TotalAmount = 230710.2m
            };
        }

        public string ClickSaveOrder()
        {
            Actions.Add("ClickSave");
            return !string.IsNullOrEmpty(_currentOrderNo) ? _currentOrderNo : GeneratedOrderNo;
        }

        public void ClickConfirmOrder()
        {
            Actions.Add("ClickConfirm");
        }
    }

    public class Copi06AutomationRunnerTests
    {
        private static Copi06OrderBatch CreateSample2LineBatch()
        {
            var b = new Copi06OrderBatch
            {
                OrderType = "2201",
                CustomerCode = "YW01",
                OrderDateErp = "2026/12/23",
                CustomerPo = "MRP-26-16828"
            };
            b.Lines.Add(new Copi06OrderLine
            {
                ExcelRow = 5,
                OrderDate = new DateTime(2026, 12, 23),
                OrderDateErp = "2026/12/23",
                CustomerPo = "MRP-26-16828",
                RawItemCode = "608642",
                ErpItemCode = "4-608642",
                CustomerName = "FOSTER FSM",
                QuantityPcs = 358000m,
                DeliveryDate = new DateTime(2027, 2, 15),
                DeliveryDateErp = "2027/02/15",
                Selected = true
            });
            b.Lines.Add(new Copi06OrderLine
            {
                ExcelRow = 6,
                OrderDate = new DateTime(2026, 12, 23),
                OrderDateErp = "2026/12/23",
                CustomerPo = "MRP-26-16828",
                RawItemCode = "613022",
                ErpItemCode = "4-613022",
                CustomerName = "FOSTER FSM",
                QuantityPcs = 162000m,
                DeliveryDate = new DateTime(2027, 2, 15),
                DeliveryDateErp = "2027/02/15",
                Selected = true
            });
            return b;
        }

        [Fact]
        public void RunBatches_HappyPathSaveOnlyAndSavePlusConfirm_AssignsErpOrderNoAndWritesAuditLog()
        {
            string tempLogDir = Path.Combine(Path.GetTempPath(), "vonmax_run_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempLogDir);
            try
            {
                var fake = new FakeCopi06UiAdapter();
                var cfg = new AppConfig { AutoConfirmAfterSave = false };
                var batch = CreateSample2LineBatch();
                var logs = new List<string>();

                var runner = new Copi06AutomationRunner(fake, tempLogDir);
                List<Copi06BatchResult> res = runner.RunBatches(new List<Copi06OrderBatch> { batch }, cfg, "23.Dec.xlsx", logs.Add);

                Assert.Equal(1, res.Count, "1 batch result");
                Assert.True(res[0].Success, "Batch succeeded");
                Assert.Equal("20261223002", res[0].GeneratedErpOrderNo, "Generated ERP order no");
                Assert.Equal("20261223002", batch.Lines[0].AssignedErpOrderNo, "Line 0 assigned ERP order no");
                Assert.Equal("20261223002", batch.Lines[1].AssignedErpOrderNo, "Line 1 assigned ERP order no");
                Assert.True(fake.Actions.Contains("ClickSave"), "Clicked Save");
                Assert.False(fake.Actions.Contains("ClickConfirm"), "Did NOT click Confirm when AutoConfirmAfterSave=false");

                // Now test with AutoConfirmAfterSave = true
                var fake2 = new FakeCopi06UiAdapter { GeneratedOrderNo = "20261223003" };
                cfg.AutoConfirmAfterSave = true;
                var runner2 = new Copi06AutomationRunner(fake2, tempLogDir);
                List<Copi06BatchResult> res2 = runner2.RunBatches(new List<Copi06OrderBatch> { CreateSample2LineBatch() }, cfg, "23.Dec.xlsx", logs.Add);
                Assert.True(res2[0].Success, "Batch with confirm succeeded");
                Assert.True(fake2.Actions.Contains("ClickConfirm"), "Clicked Confirm when AutoConfirmAfterSave=true");
                Assert.True(fake2.Actions.Contains("Line[0]:4-608642|358000|2027/02/15|PCS|KG"), "Enforced both Đơn vị=PCS and ĐV tính giá=KG on line 0");
                Assert.True(fake2.Actions.Contains("Line[1]:4-613022|162000|2027/02/15|PCS|KG"), "Enforced both Đơn vị=PCS and ĐV tính giá=KG on line 1");
            }
            finally
            {
                if (Directory.Exists(tempLogDir)) Directory.Delete(tempLogDir, true);
            }
        }

        [Fact]
        public void RunBatches_TotalQuantityMismatch_AbortsBeforeClickingSave()
        {
            string tempLogDir = Path.Combine(Path.GetTempPath(), "vonmax_mismatch_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempLogDir);
            try
            {
                var fake = new FakeCopi06UiAdapter { OverrideErpTotalQty = 358000m }; // Missing 162,000!
                var cfg = new AppConfig();
                var batch = CreateSample2LineBatch();
                var runner = new Copi06AutomationRunner(fake, tempLogDir);

                List<Copi06BatchResult> res = runner.RunBatches(new List<Copi06OrderBatch> { batch }, cfg, "23.Dec.xlsx", null);
                Assert.False(res[0].Success, "Must fail on total qty mismatch");
                Assert.Contains("Tổng SL", res[0].ErrorMessage, "Error explains Tổng SL mismatch");
                Assert.False(fake.Actions.Contains("ClickSave"), "CRITICAL: Must NEVER click Save when Tổng SL mismatches");
                Assert.Equal("", batch.Lines[0].AssignedErpOrderNo, "Lines not marked saved");
            }
            finally
            {
                if (Directory.Exists(tempLogDir)) Directory.Delete(tempLogDir, true);
            }
        }

        [Fact]
        public void RunBatches_PopupErrorOrEmergencyStop_AbortsImmediatelyWithoutSaving()
        {
            string tempLogDir = Path.Combine(Path.GetTempPath(), "vonmax_abort_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempLogDir);
            try
            {
                var fakeErr = new FakeCopi06UiAdapter { ErrorOnLineItemCode = "4-613022" };
                var runnerErr = new Copi06AutomationRunner(fakeErr, tempLogDir);
                List<Copi06BatchResult> r1 = runnerErr.RunBatches(new List<Copi06OrderBatch> { CreateSample2LineBatch() }, new AppConfig(), "23.Dec.xlsx", null);
                Assert.False(r1[0].Success, "Fails on ERP error popup");
                Assert.False(fakeErr.Actions.Contains("ClickSave"), "Never saves on error popup");

                var fakeCancel = new FakeCopi06UiAdapter { CancelOnSecondLine = true };
                var runnerCancel = new Copi06AutomationRunner(fakeCancel, tempLogDir);
                List<Copi06BatchResult> r2 = runnerCancel.RunBatches(new List<Copi06OrderBatch> { CreateSample2LineBatch() }, new AppConfig(), "23.Dec.xlsx", null);
                Assert.False(r2[0].Success, "Stops on ESC/F12 cancel");
                Assert.True(r2[0].Cancelled, "Marked Cancelled");
                Assert.False(fakeCancel.Actions.Contains("ClickSave"), "Never saves when cancelled");
            }
            finally
            {
                if (Directory.Exists(tempLogDir)) Directory.Delete(tempLogDir, true);
            }
        }

        [Fact]
        public void RunBatches_MultiCustomerAutoWriteBack_WritesEachCustomerOrderNoToExcelImmediatelyAndContinuesIfLocked()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_multicust_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string workXlsx = Path.Combine(tempDir, "DonHang_MultiCust.xlsx");
                TestFixtures.CreateSample23DecWorkbook(workXlsx);

                // Prepare 3 customers (TPV row 5, EVS row 6, EVP row 7) with empty Col L & Col M and already-entered rows 8..13
                XlsxWorkbook.WriteCells(workXlsx, "202507", new List<XlsxCellUpdate>
                {
                    new XlsxCellUpdate(5, 2, "TPV-PO1"), new XlsxCellUpdate(5, 3, "TYF7482-A/VI"), new XlsxCellUpdate(5, 4, "PIONEER TPV"), new XlsxCellUpdate(5, 12, ""), new XlsxCellUpdate(5, 13, ""),
                    new XlsxCellUpdate(6, 2, "EVS-PO1"), new XlsxCellUpdate(6, 3, "C02-739793"),   new XlsxCellUpdate(6, 4, "ESTEC EVS"),   new XlsxCellUpdate(6, 12, ""), new XlsxCellUpdate(6, 13, ""),
                    new XlsxCellUpdate(7, 2, "EVP-PO1"), new XlsxCellUpdate(7, 3, "C12-769311"),   new XlsxCellUpdate(7, 4, "ESTEC EVP"),   new XlsxCellUpdate(7, 12, ""), new XlsxCellUpdate(7, 13, ""),
                    new XlsxCellUpdate(8, 13, "20261223999"),
                    new XlsxCellUpdate(9, 13, "20261223999"),
                    new XlsxCellUpdate(10, 13, "20261223999"),
                    new XlsxCellUpdate(11, 13, "20261223999"),
                    new XlsxCellUpdate(12, 13, "20261223999"),
                    new XlsxCellUpdate(13, 13, "20261223999")
                });

                var cfg = new AppConfig();
                XlsxSheetData sheet = XlsxWorkbook.ReadSheet(workXlsx, "202507");
                List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, cfg, workXlsx);
                List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(lines, cfg);
                Assert.Equal(3, batches.Count, "3 customer batches (TPV, EVS, EVP)");

                // Case A: Mid-file error on 3rd customer EVP -> TPV and EVS MUST ALREADY BE WRITTEN IN workXlsx!
                var fakePartial = new FakeCopi06UiAdapter { ErrorOnLineItemCode = "4-769311" };
                fakePartial.OrderNoQueue.Enqueue("20261225101"); // TPV
                fakePartial.OrderNoQueue.Enqueue("20261225102"); // EVS
                fakePartial.OrderNoQueue.Enqueue("20261225103"); // EVP (will fail before save)

                var runner1 = new Copi06AutomationRunner(fakePartial, tempDir);
                List<Copi06BatchResult> partialRes = runner1.RunBatches(batches, cfg, workXlsx, null, null, "202507");
                Assert.True(partialRes[0].Success && partialRes[0].WrittenToExcel, "TPV succeeded and auto-wrote to Excel");
                Assert.True(partialRes[1].Success && partialRes[1].WrittenToExcel, "EVS succeeded and auto-wrote to Excel");
                Assert.False(partialRes[2].Success, "EVP stopped on simulated error");

                XlsxSheetData afterPartial = XlsxWorkbook.ReadSheet(workXlsx, "202507");
                Assert.Equal("20261225101", afterPartial.GetCellText(5, 13), "TPV Mã ĐĐH persisted to Excel immediately after TPV finished");
                Assert.Equal("20261225102", afterPartial.GetCellText(6, 13), "EVS Mã ĐĐH persisted to Excel immediately after EVS finished");
                Assert.Equal("", afterPartial.GetCellText(7, 13), "Failed EVP row was NOT written to Excel");

                // Case B: When WPS locks workXlsx, remaining customer EVP STILL finishes ERP entry AND writes fallback _ĐãNhậpERP.xlsx without aborting!
                List<Copi06OrderLine> reloadLines = Copi06OrderParser.ParseSheet(afterPartial, cfg, workXlsx);
                List<Copi06OrderBatch> remainingBatches = Copi06OrderParser.BuildBatches(reloadLines, cfg);
                Assert.Equal(1, remainingBatches.Count, "Only EVP remains un-entered because TPV & EVS already have Mã ĐĐH in Excel!");

                using (var wpsLock = new FileStream(workXlsx, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    var fakeLocked = new FakeCopi06UiAdapter { GeneratedOrderNo = "20261225103" };
                    var runner2 = new Copi06AutomationRunner(fakeLocked, tempDir);
                    List<Copi06BatchResult> lockedRes = runner2.RunBatches(remainingBatches, cfg, workXlsx, null, null, "202507", reloadLines);
                    Assert.True(lockedRes[0].Success, "EVP succeeded in ERP even while WPS locked Excel");
                    Assert.False(lockedRes[0].WrittenToExcel, "Flagged WrittenToExcel=false due to WPS lock");
                    Assert.True(File.Exists(lockedRes[0].FallbackExcelPath), "Saved auto-synced _ĐãNhậpERP.xlsx copy while locked");
                }
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
