using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DigiFlowErp.Core;
using DigiFlowErp.Excel;

namespace DigiFlowErp.Modules.Copi06
{
    public class Copi06AutomationRunner
    {
        private readonly ICopi06UiAdapter _ui;
        private readonly string _auditLogDir;

        public Copi06AutomationRunner(ICopi06UiAdapter uiAdapter, string auditLogDir)
        {
            if (uiAdapter == null) throw new ArgumentNullException("uiAdapter");
            _ui = uiAdapter;
            _auditLogDir = auditLogDir;
        }

        public List<Copi06BatchResult> RunBatches(
            IList<Copi06OrderBatch> batches,
            AppConfig config,
            string sourceFilePath,
            Action<string> logCallback,
            Action<int, int> progressCallback = null,
            string targetSheetName = null,
            IList<Copi06OrderLine> allSheetLines = null)
        {
            if (config == null) config = new AppConfig();
            var results = new List<Copi06BatchResult>();
            if (batches == null || batches.Count == 0) return results;

            string targetUnit = string.IsNullOrEmpty(config.TargetUnit) ? "PCS" : config.TargetUnit.Trim();
            string targetPricingUnit = string.IsNullOrEmpty(config.TargetPricingUnit) ? "KG" : config.TargetPricingUnit.Trim();
            int totalLinesAll = 0;
            foreach (Copi06OrderBatch b in batches) totalLinesAll += b.Lines.Count;
            int completedLines = 0;
            string currentBannerCustomer = null;

            for (int bIdx = 0; bIdx < batches.Count; bIdx++)
            {
                Copi06OrderBatch batch = batches[bIdx];
                var res = new Copi06BatchResult { Batch = batch };
                results.Add(res);

                string custDisplay = string.IsNullOrEmpty(batch.CustomerName) ? "(Khách hàng)" : batch.CustomerName;
                if (!string.Equals(currentBannerCustomer, custDisplay, StringComparison.OrdinalIgnoreCase))
                {
                    currentBannerCustomer = custDisplay;
                    if (batch.TotalCustomerTurns > 1)
                    {
                        Log(logCallback, string.Format("========== [LƯỢT KHÁCH HÀNG {0}/{1}: {2}] ==========",
                            batch.CustomerTurnIndex, batch.TotalCustomerTurns, custDisplay));
                    }
                }

                try
                {
                    _ui.CheckCancelOrThrow();
                    string winTitle = _ui.EnsureConnectedAndReadyForInsert();
                    Log(logCallback, string.Format("[Đơn {0}/{1} — KH: {2}] Đã kết nối {3} | PO [{4}] ({5} dòng, Tổng SL: {6:N0} {7})...",
                        bIdx + 1, batches.Count, custDisplay, winTitle, batch.CustomerPo, batch.Lines.Count, batch.TotalQuantityPcs, targetUnit));

                    _ui.ClickAddNewOrder();
                    _ui.CheckCancelOrThrow();

                    string draftNo = _ui.FillHeaderAndReadGeneratedOrderNo(
                        batch.OrderType,
                        batch.OrderDateErp,
                        batch.CustomerCode,
                        batch.CustomerPo);
                    Log(logCallback, string.Format("  -> Đã điền Đầu đơn (Loại={0}, Ngày={1}, Mã KH={2}, PO={3}) | Mã ĐĐH tạm: {4}",
                        batch.OrderType, batch.OrderDateErp, batch.CustomerCode, batch.CustomerPo, draftNo));

                    bool dismissedDupPo = _ui.ActivateFirstGridRowAndDismissDuplicatePoWarning();
                    if (dismissedDupPo)
                    {
                        Log(logCallback, "  -> Đã xử lý hộp thoại cảnh báo trùng PO (W-100069 -> OK).");
                    }

                    decimal cumulativeQty = 0m;
                    for (int i = 0; i < batch.Lines.Count; i++)
                    {
                        _ui.CheckCancelOrThrow();
                        Copi06OrderLine line = batch.Lines[i];
                        line.RunStatus = "Đang nhập lên ERP...";
                        cumulativeQty += line.QuantityPcs;

                        _ui.EnterGridLine(i, line, targetUnit, targetPricingUnit, cumulativeQty);
                        completedLines++;
                        if (progressCallback != null) progressCallback(completedLines, totalLinesAll);

                        Log(logCallback, string.Format("  -> Dòng {0}/{1} (Excel #{2}): Mã SP={3}, SL={4:N0} {5} (ĐV giá={6}), Ngày giao={7}",
                            i + 1, batch.Lines.Count, line.ExcelRow, line.ErpItemCode, line.QuantityPcs, targetUnit, targetPricingUnit, line.DeliveryDateErp));
                    }

                    _ui.CheckCancelOrThrow();
                    Copi06FooterTotals totals = _ui.ReadFooterTotals();
                    res.ErpTotalQty = totals.TotalQuantity;
                    res.ErpTotalWeightKg = totals.TotalPackageWeightKg;
                    res.ErpTotalAmount = totals.TotalAmount;

                    decimal expectedQty = batch.TotalQuantityPcs;
                    if (Math.Abs(totals.TotalQuantity - expectedQty) > 0.001m)
                    {
                        string mismatchMsg = string.Format(
                            "DỪNG AN TOÀN TRƯỚC KHI LƯU: Tổng SL trên ERP ({0:N0}) KHÔNG KHỚP Tổng SL Excel ({1:N0}) cho KH [{2}] PO [{3}]. Vui lòng kiểm tra trực tiếp trên cửa sổ COPI06!",
                            totals.TotalQuantity, expectedQty, custDisplay, batch.CustomerPo);
                        foreach (Copi06OrderLine l in batch.Lines) l.RunStatus = "Dừng: Lệch Tổng SL!";
                        res.Success = false;
                        res.ErrorMessage = mismatchMsg;
                        Log(logCallback, "  [LỖI ĐỐI CHIẾU] " + mismatchMsg);
                        break;
                    }

                    Log(logCallback, string.Format("  -> Đối chiếu Tổng SL khớp 100% ({0:N0} {1} | TL đóng gói ERP: {2:N1} KG | Thành tiền: {3:N2}). Đang bấm Vị trí lưu...",
                        totals.TotalQuantity, targetUnit, totals.TotalPackageWeightKg, totals.TotalAmount));

                    if (batch.OrderType == "2201" && totals.TotalAmount <= 0m)
                    {
                        Log(logCallback, "  [CẢNH BÁO ĐƠN GIÁ] Đơn thương mại 2201 nhưng Thành tiền trên ERP đang bằng 0 — vui lòng kiểm tra lại Đơn giá khách hàng của mã hàng sau khi lưu!");
                    }
                    if (batch.TotalExpectedWeightKg > 10m && totals.TotalPackageWeightKg > 0m)
                    {
                        decimal weightDiffRatio = Math.Abs(totals.TotalPackageWeightKg - batch.TotalExpectedWeightKg) / batch.TotalExpectedWeightKg;
                        if (weightDiffRatio > 0.08m)
                        {
                            Log(logCallback, string.Format("  [LƯU Ý TRỌNG LƯỢNG] TL đóng gói trên ERP ({0:N1} KG) chênh lệch với TL Excel ({1:N1} KG) — bạn có thể kiểm tra lại đơn trọng quy đổi.",
                                totals.TotalPackageWeightKg, batch.TotalExpectedWeightKg));
                        }
                    }

                    string savedOrderNo = _ui.ClickSaveOrder();
                    if (string.IsNullOrEmpty(savedOrderNo)) savedOrderNo = draftNo;
                    res.GeneratedErpOrderNo = savedOrderNo;

                    if (config.AutoConfirmAfterSave)
                    {
                        _ui.CheckCancelOrThrow();
                        Log(logCallback, "  -> Đang tự động bấm Xác nhận đơn hàng " + savedOrderNo + "...");
                        _ui.ClickConfirmOrder();
                        res.Confirmed = true;
                    }

                    string statusDone = res.Confirmed
                        ? ("Đã Lưu & Xác nhận: " + savedOrderNo)
                        : ("Đã Lưu ERP: " + savedOrderNo);

                    foreach (Copi06OrderLine l in batch.Lines)
                    {
                        l.AssignedOrderType = batch.OrderType;
                        l.AssignedErpOrderNo = savedOrderNo;
                        l.Selected = false;
                        l.RunStatus = statusDone;
                    }

                    res.Success = true;

                    // Immediately auto-write Loại ĐĐH + Mã ĐĐH back into the Excel file before moving to the next customer/batch!
                    if (config.AutoWriteBackExcel && !string.IsNullOrEmpty(sourceFilePath) && File.Exists(sourceFilePath))
                    {
                        AutoPersistBatchOrderNoToExcel(batch, savedOrderNo, sourceFilePath, targetSheetName, allSheetLines, config, res, logCallback);
                    }

                    try
                    {
                        AuditHistoryLogger.Append(_auditLogDir, new AuditHistoryEntry
                        {
                            Timestamp = DateTime.Now,
                            ModuleCode = "COPI06",
                            SourceFile = Path.GetFileName(sourceFilePath ?? ""),
                            CustomerPo = batch.CustomerPo,
                            OrderType = batch.OrderType,
                            ErpOrderNo = savedOrderNo,
                            LineCount = batch.Lines.Count,
                            TotalQuantity = batch.TotalQuantityPcs,
                            Confirmed = res.Confirmed,
                            Note = string.Format("Customer={0}; WeightKG={1:F1}; Amount={2:F2}; ExcelSaved={3}",
                                custDisplay, res.ErpTotalWeightKg, res.ErpTotalAmount, res.WrittenToExcel ? "YES" : "PENDING")
                        });
                    }
                    catch (Exception logEx)
                    {
                        Log(logCallback, "  [Lưu ý] Không ghi được file CSV lịch sử: " + logEx.Message);
                    }

                    Log(logCallback, string.Format("[XONG ĐƠN {0}/{1} — KH: {2}] PO [{3}] -> Mã ĐĐH ERP: {4} ({5})",
                        bIdx + 1, batches.Count, custDisplay, batch.CustomerPo, savedOrderNo,
                        res.WrittenToExcel ? "Đã ghi Mã ĐĐH vào file Excel" : "Đã lưu bản sao & Clipboard"));
                }
                catch (OperationCanceledException oce)
                {
                    res.Success = false;
                    res.Cancelled = true;
                    res.ErrorMessage = oce.Message;
                    foreach (Copi06OrderLine l in batch.Lines)
                    {
                        if (string.IsNullOrEmpty(l.AssignedErpOrderNo))
                            l.RunStatus = "Đã dừng theo yêu cầu người dùng";
                    }
                    Log(logCallback, "[ĐÃ DỪNG] " + oce.Message);
                    break;
                }
                catch (Exception ex)
                {
                    res.Success = false;
                    res.ErrorMessage = ex.Message;
                    foreach (Copi06OrderLine l in batch.Lines)
                    {
                        if (string.IsNullOrEmpty(l.AssignedErpOrderNo))
                            l.RunStatus = "Lỗi: " + ex.Message;
                    }
                    Log(logCallback, "[LỖI DỪNG AN TOÀN] " + ex.Message);
                    break;
                }
            }

            return results;
        }

        private static void AutoPersistBatchOrderNoToExcel(
            Copi06OrderBatch batch,
            string savedOrderNo,
            string sourceFilePath,
            string targetSheetName,
            IList<Copi06OrderLine> allSheetLines,
            AppConfig config,
            Copi06BatchResult res,
            Action<string> logCallback)
        {
            List<XlsxCellUpdate> batchUpdates = Copi06OrderParser.BuildExcelWriteUpdates(batch.Lines, batch.OrderType);
            if (batchUpdates.Count == 0) return;

            // Tier 1: Direct OpenXML atomic write to original .xlsx file
            try
            {
                XlsxWorkbook.WriteCells(sourceFilePath, targetSheetName, batchUpdates);
                MarkBatchWrittenToExcel(batch, savedOrderNo);
                res.WrittenToExcel = true;
                UpdateClipboardSafely(allSheetLines ?? batch.Lines, config.DefaultOrderType);
                Log(logCallback, string.Format("  -> Đã tự động ghi Loại [{0}] & Mã ĐĐH [{1}] của khách [{2}] trực tiếp vào file Excel!",
                    batch.OrderType, savedOrderNo, batch.CustomerName));
                return;
            }
            catch (IOException)
            {
                // File is currently open in WPS Office or Excel -> try Tier 2 COM moniker, then Tier 3 non-stopping backup copy
            }
            catch (Exception ex)
            {
                Log(logCallback, "  [Lưu ý ghi Excel] " + ex.Message);
                return;
            }

            // Tier 2: Only if file is ALREADY open & writable inside an active Microsoft Excel instance (never spawns a new process)
            if (TryWriteViaAlreadyOpenExcelApp(sourceFilePath, targetSheetName, batchUpdates))
            {
                MarkBatchWrittenToExcel(batch, savedOrderNo);
                res.WrittenToExcel = true;
                UpdateClipboardSafely(allSheetLines ?? batch.Lines, config.DefaultOrderType);
                Log(logCallback, string.Format("  -> Đã tự động điền trực tiếp Mã ĐĐH [{0}] vào cửa sổ Excel đang mở!", savedOrderNo));
                return;
            }

            // Tier 3: Non-stopping auto-synced sibling copy (<Name>_ĐãNhậpERP.xlsx) + Clipboard update so remaining customers continue uninterrupted!
            UpdateClipboardSafely(allSheetLines ?? batch.Lines, config.DefaultOrderType);
            try
            {
                string dir = Path.GetDirectoryName(sourceFilePath) ?? "";
                string baseName = Path.GetFileNameWithoutExtension(sourceFilePath);
                string ext = Path.GetExtension(sourceFilePath);
                string fallbackPath = Path.Combine(dir, baseName + "_ĐãNhậpERP" + ext);

                if (!File.Exists(fallbackPath))
                {
                    CopyUnlockedBytes(sourceFilePath, fallbackPath);
                }

                List<XlsxCellUpdate> allUpdates = allSheetLines != null
                    ? Copi06OrderParser.BuildExcelWriteUpdates(allSheetLines, config.DefaultOrderType)
                    : batchUpdates;
                XlsxWorkbook.WriteCells(fallbackPath, targetSheetName, allUpdates);
                res.FallbackExcelPath = fallbackPath;
                Log(logCallback, string.Format("  -> File gốc đang mở trên WPS: Đã tự lưu Mã ĐĐH [{0}] vào bản sao [{1}] & cập nhật Clipboard -> Tiếp tục nhập khách hàng kế tiếp!",
                    savedOrderNo, Path.GetFileName(fallbackPath)));
            }
            catch (Exception fbEx)
            {
                Log(logCallback, "  -> File gốc đang mở trên WPS (đã cập nhật Mã ĐĐH vào Clipboard): " + fbEx.Message);
            }
        }

        private static void MarkBatchWrittenToExcel(Copi06OrderBatch batch, string savedOrderNo)
        {
            foreach (Copi06OrderLine l in batch.Lines)
            {
                l.ExistingOrderType = batch.OrderType;
                l.ExistingErpOrderNo = savedOrderNo;
                l.RunStatus = l.RunStatus + " (Đã ghi Excel)";
            }
        }

        private static void CopyUnlockedBytes(string sourcePath, string destPath)
        {
            using (var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var dst = new FileStream(destPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                src.CopyTo(dst);
            }
        }

        private static void UpdateClipboardSafely(IList<Copi06OrderLine> lines, string defaultOrderType)
        {
            try
            {
                string clip = Copi06OrderParser.BuildColumnsLMClipboardText(lines, defaultOrderType);
                if (!string.IsNullOrEmpty(clip))
                {
                    Clipboard.SetText(clip);
                }
            }
            catch { }
        }

        private static bool TryWriteViaAlreadyOpenExcelApp(string filePath, string sheetName, List<XlsxCellUpdate> updates)
        {
            object excelApp = null;
            try
            {
                // GetActiveObject NEVER launches a new process; fails fast if Excel is not open
                excelApp = Marshal.GetActiveObject("Excel.Application");
                if (excelApp == null) return false;

                object workbooks = excelApp.GetType().InvokeMember("Workbooks", BindingFlags.GetProperty, null, excelApp, null);
                int count = Convert.ToInt32(workbooks.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, workbooks, null));

                string fullTarget = Path.GetFullPath(filePath);
                for (int i = 1; i <= count; i++)
                {
                    object wb = workbooks.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, workbooks, new object[] { i });
                    string wbFullName = Convert.ToString(wb.GetType().InvokeMember("FullName", BindingFlags.GetProperty, null, wb, null) ?? "");
                    bool isReadOnly = Convert.ToBoolean(wb.GetType().InvokeMember("ReadOnly", BindingFlags.GetProperty, null, wb, null));

                    if (!isReadOnly && string.Equals(wbFullName, fullTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        object sheets = wb.GetType().InvokeMember("Worksheets", BindingFlags.GetProperty, null, wb, null);
                        object targetSheet = string.IsNullOrEmpty(sheetName)
                            ? sheets.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, sheets, new object[] { 1 })
                            : sheets.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, sheets, new object[] { sheetName });

                        if (targetSheet == null) return false;
                        object cells = targetSheet.GetType().InvokeMember("Cells", BindingFlags.GetProperty, null, targetSheet, null);
                        foreach (XlsxCellUpdate u in updates)
                        {
                            object cell = cells.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, cells, new object[] { u.Row, u.Col });
                            cell.GetType().InvokeMember("Value2", BindingFlags.SetProperty, null, cell, new object[] { "'" + (u.Value ?? "") });
                        }
                        wb.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, wb, null);
                        return true;
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (excelApp != null && Marshal.IsComObject(excelApp))
                {
                    try { Marshal.ReleaseComObject(excelApp); } catch { }
                }
            }
        }

        private static void Log(Action<string> cb, string msg)
        {
            if (cb != null) cb(msg);
        }
    }
}
