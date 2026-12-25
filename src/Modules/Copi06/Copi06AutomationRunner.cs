using System;
using System.Collections.Generic;
using System.IO;
using VonmaxErp.Core;

namespace VonmaxErp.Modules.Copi06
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
            string sourceFileName,
            Action<string> logCallback,
            Action<int, int> progressCallback = null)
        {
            if (config == null) config = new AppConfig();
            var results = new List<Copi06BatchResult>();
            if (batches == null || batches.Count == 0) return results;

            string targetUnit = string.IsNullOrEmpty(config.TargetUnit) ? "PCS" : config.TargetUnit.Trim();
            int totalLinesAll = 0;
            foreach (Copi06OrderBatch b in batches) totalLinesAll += b.Lines.Count;
            int completedLines = 0;

            for (int bIdx = 0; bIdx < batches.Count; bIdx++)
            {
                Copi06OrderBatch batch = batches[bIdx];
                var res = new Copi06BatchResult { Batch = batch };
                results.Add(res);

                try
                {
                    _ui.CheckCancelOrThrow();
                    string winTitle = _ui.EnsureConnectedAndReadyForInsert();
                    Log(logCallback, string.Format("[Đơn {0}/{1}] Đã kết nối {2} — Bắt đầu PO [{3}] ({4} dòng, Tổng SL: {5:N0} {6})...",
                        bIdx + 1, batches.Count, winTitle, batch.CustomerPo, batch.Lines.Count, batch.TotalQuantityPcs, targetUnit));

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

                        _ui.EnterGridLine(i, line, targetUnit, cumulativeQty);
                        completedLines++;
                        if (progressCallback != null) progressCallback(completedLines, totalLinesAll);

                        Log(logCallback, string.Format("  -> Dòng {0}/{1} (Excel #{2}): Mã SP={3}, SL={4:N0} {5}, Ngày giao={6}",
                            i + 1, batch.Lines.Count, line.ExcelRow, line.ErpItemCode, line.QuantityPcs, targetUnit, line.DeliveryDateErp));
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
                            "DỪNG AN TOÀN TRƯỚC KHI LƯU: Tổng SL trên ERP ({0:N0}) KHÔNG KHỚP Tổng SL Excel ({1:N0}) cho PO [{2}]. Vui lòng kiểm tra trực tiếp trên cửa sổ COPI06!",
                            totals.TotalQuantity, expectedQty, batch.CustomerPo);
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
                    try
                    {
                        AuditHistoryLogger.Append(_auditLogDir, new AuditHistoryEntry
                        {
                            Timestamp = DateTime.Now,
                            ModuleCode = "COPI06",
                            SourceFile = Path.GetFileName(sourceFileName ?? ""),
                            CustomerPo = batch.CustomerPo,
                            OrderType = batch.OrderType,
                            ErpOrderNo = savedOrderNo,
                            LineCount = batch.Lines.Count,
                            TotalQuantity = batch.TotalQuantityPcs,
                            Confirmed = res.Confirmed,
                            Note = string.Format("Customers={0}; WeightKG={1:F1}; Amount={2:F2}",
                                batch.CustomerNamesSummary, res.ErpTotalWeightKg, res.ErpTotalAmount)
                        });
                    }
                    catch (Exception logEx)
                    {
                        Log(logCallback, "  [Lưu ý] Không ghi được file CSV lịch sử (có thể đang mở trên WPS): " + logEx.Message);
                    }

                    Log(logCallback, string.Format("[HOÀN TẤT ĐƠN {0}/{1}] PO [{2}] -> Mã ĐĐH ERP: {3} ({4})",
                        bIdx + 1, batches.Count, batch.CustomerPo, savedOrderNo, res.Confirmed ? "Đã Xác nhận" : "Đã Lưu nháp"));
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

        private static void Log(Action<string> cb, string msg)
        {
            if (cb != null) cb(msg);
        }
    }
}
