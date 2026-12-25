using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using VonmaxErp.Core;
using VonmaxErp.Win32;

namespace VonmaxErp.Modules.Copi06
{
    public class Copi06FormMap
    {
        public IntPtr FormHwnd { get; set; }
        public IntPtr StatusBar { get; set; }
        public IntPtr RibbonEditGroup { get; set; }
        public IntPtr RibbonSaveGroup { get; set; }
        public IntPtr RibbonVerifyGroup { get; set; }

        public IntPtr HeaderPanel { get; set; }
        public IntPtr LoaiDdhEdit { get; set; }
        public IntPtr MaDdhEdit { get; set; }
        public IntPtr NgayCtEdit { get; set; }
        public IntPtr MaKhEdit { get; set; }

        public IntPtr MiddlePageControl { get; set; }
        public IntPtr DlGd1TabSheet { get; set; }
        public IntPtr MaDdhKhEdit { get; set; }

        public IntPtr DetailGridSite { get; set; }

        public IntPtr FooterPanel { get; set; }
        public IntPtr SoTienDdhEdit { get; set; }
        public IntPtr TongSlEdit { get; set; }
        public IntPtr TongSlDongGoiEdit { get; set; }

        public bool IsComplete()
        {
            return FormHwnd != IntPtr.Zero &&
                   StatusBar != IntPtr.Zero &&
                   RibbonEditGroup != IntPtr.Zero &&
                   RibbonSaveGroup != IntPtr.Zero &&
                   RibbonVerifyGroup != IntPtr.Zero &&
                   LoaiDdhEdit != IntPtr.Zero &&
                   MaDdhEdit != IntPtr.Zero &&
                   NgayCtEdit != IntPtr.Zero &&
                   MaKhEdit != IntPtr.Zero &&
                   MaDdhKhEdit != IntPtr.Zero &&
                   DetailGridSite != IntPtr.Zero &&
                   TongSlEdit != IntPtr.Zero;
        }

        public string DescribeMissingControls()
        {
            var missing = new List<string>();
            if (StatusBar == IntPtr.Zero) missing.Add("TStatusBar");
            if (RibbonEditGroup == IntPtr.Zero) missing.Add("Ribbon[編輯/Thêm]");
            if (RibbonSaveGroup == IntPtr.Zero) missing.Add("Ribbon[儲存/Vị trí lưu]");
            if (RibbonVerifyGroup == IntPtr.Zero) missing.Add("Ribbon[校驗/Xác nhận]");
            if (LoaiDdhEdit == IntPtr.Zero) missing.Add("Loại ĐĐH");
            if (MaDdhEdit == IntPtr.Zero) missing.Add("Mã ĐĐH");
            if (NgayCtEdit == IntPtr.Zero) missing.Add("Ngày CT");
            if (MaKhEdit == IntPtr.Zero) missing.Add("Mã KH");
            if (MaDdhKhEdit == IntPtr.Zero) missing.Add("Mã ĐĐH của KH (Tab DL GD 1)");
            if (DetailGridSite == IntPtr.Zero) missing.Add("Lưới sản phẩm (TcxGridSite)");
            if (TongSlEdit == IntPtr.Zero) missing.Add("Tổng SL");
            return string.Join(", ", missing.ToArray());
        }

        public static Copi06FormMap Resolve(IntPtr formHwnd, IList<ControlSnapshot> controls)
        {
            var map = new Copi06FormMap { FormHwnd = formHwnd };
            if (controls == null || controls.Count == 0) return map;

            ControlSnapshot statusBar = controls.FirstOrDefault(c => c.ClassName == "TStatusBar");
            if (statusBar != null) map.StatusBar = statusBar.Hwnd;

            foreach (ControlSnapshot c in controls.Where(c => c.ClassName == "TdxRibbonGroupBarControl"))
            {
                string t = (c.Text ?? "").Trim();
                if (t == "編輯") map.RibbonEditGroup = c.Hwnd;
                else if (t == "儲存") map.RibbonSaveGroup = c.Hwnd;
                else if (t == "校驗") map.RibbonVerifyGroup = c.Hwnd;
            }

            // Locate TPanels that directly parent TFDBEdits (Header panel at top ~ry=150, Footer panel at bottom ~ry=550-595)
            List<ControlSnapshot> editPanels = controls
                .Where(p => p.ClassName == "TPanel" && p.Width > 500 &&
                            controls.Any(e => e.ParentHwnd == p.Hwnd && e.ClassName == "TFDBEdit"))
                .OrderBy(p => p.RelY)
                .ToList();

            if (editPanels.Count >= 1)
            {
                ControlSnapshot header = editPanels.First();
                map.HeaderPanel = header.Hwnd;
                List<ControlSnapshot> hEdits = controls
                    .Where(e => e.ParentHwnd == header.Hwnd && e.ClassName == "TFDBEdit")
                    .ToList();

                map.LoaiDdhEdit = FindNearestEdit(hEdits, header.RelX + 85, header.RelY + 4, 24);
                map.MaDdhEdit = FindNearestEdit(hEdits, header.RelX + 85, header.RelY + 28, 24);
                map.NgayCtEdit = FindNearestEdit(hEdits, header.RelX + 330, header.RelY + 4, 28);
                map.MaKhEdit = FindNearestEdit(hEdits, header.RelX + 330, header.RelY + 28, 28);
            }

            if (editPanels.Count >= 2)
            {
                ControlSnapshot footer = editPanels.Last();
                map.FooterPanel = footer.Hwnd;
                List<ControlSnapshot> fEdits = controls
                    .Where(e => e.ParentHwnd == footer.Hwnd && e.ClassName == "TFDBEdit")
                    .ToList();

                map.SoTienDdhEdit = FindNearestEdit(fEdits, footer.RelX + 79, footer.RelY + 5, 30);
                map.TongSlEdit = FindNearestEdit(fEdits, footer.RelX + 430, footer.RelY + 5, 30);
                map.TongSlDongGoiEdit = FindNearestEdit(fEdits, footer.RelX + 701, footer.RelY + 5, 35);
            }

            // Middle PageControl & DL GD (1)
            ControlSnapshot dlGd1 = controls.FirstOrDefault(c =>
                c.ClassName == "TcxTabSheet" &&
                c.Text != null &&
                c.Text.IndexOf("DL GD (1)", StringComparison.OrdinalIgnoreCase) >= 0);

            if (dlGd1 != null)
            {
                map.DlGd1TabSheet = dlGd1.Hwnd;
                map.MiddlePageControl = dlGd1.ParentHwnd;
                List<ControlSnapshot> tabEdits = controls
                    .Where(e => e.ParentHwnd == dlGd1.Hwnd && e.ClassName == "TFDBEdit")
                    .ToList();
                map.MaDdhKhEdit = FindNearestEdit(tabEdits, dlGd1.RelX + 118, dlGd1.RelY + 123, 30);
            }
            else
            {
                ControlSnapshot midPage = controls
                    .Where(c => c.ClassName == "TcxPageControl" && c.RelY > 180 && c.RelY < 380)
                    .OrderBy(c => c.RelY)
                    .FirstOrDefault();
                if (midPage != null) map.MiddlePageControl = midPage.Hwnd;
            }

            // Detail TcxGridSite inside TfrmCopi06
            ControlSnapshot gridSite = controls
                .Where(c => c.ClassName == "TcxGridSite" && c.Width > 500)
                .OrderBy(c => c.RelY)
                .FirstOrDefault();
            if (gridSite != null) map.DetailGridSite = gridSite.Hwnd;

            return map;
        }

        private static IntPtr FindNearestEdit(IList<ControlSnapshot> candidates, int targetRx, int targetRy, int maxTolerance)
        {
            ControlSnapshot best = null;
            int bestDist = int.MaxValue;
            foreach (ControlSnapshot c in candidates)
            {
                int dist = Math.Abs(c.RelX - targetRx) + Math.Abs(c.RelY - targetRy);
                if (dist <= maxTolerance && dist < bestDist)
                {
                    bestDist = dist;
                    best = c;
                }
            }
            return best != null ? best.Hwnd : IntPtr.Zero;
        }
    }

    public class Copi06Win32Adapter : ICopi06UiAdapter
    {
        private readonly AppConfig _config;
        private readonly Func<bool> _userCancelRequested;
        private IntPtr _formHwnd;
        private uint _erpPid;
        private Copi06FormMap _map;

        public Copi06Win32Adapter(AppConfig config, Func<bool> userCancelRequested)
        {
            _config = config ?? new AppConfig();
            _userCancelRequested = userCancelRequested;
        }

        private int StepDelayMs
        {
            get { return _config.GetStepDelayMs(); }
        }

        public void CheckCancelOrThrow()
        {
            if ((_userCancelRequested != null && _userCancelRequested()) || ErpWin32Driver.IsHardwareEmergencyStopDown())
            {
                throw new OperationCanceledException("Đã dừng khẩn cấp theo yêu cầu (nút Dừng / phím ESC hoặc F12).");
            }
        }

        public static string ProbeConnectionDiagnostic()
        {
            IntPtr hwnd = ErpWin32Driver.FindVisibleTopWindow("TfrmCopi06", null);
            if (hwnd == IntPtr.Zero)
            {
                IntPtr mainHwnd = ErpWin32Driver.FindVisibleTopWindow("DSC_Conductor_MainMenu.UnicodeClass", null);
                if (mainHwnd != IntPtr.Zero)
                {
                    return "Đã thấy Menu chính Workflow ERP iGP, nhưng bạn CHƯA mở màn hình COPI06 (Thao tác thiết lập đơn đặt hàng khách hàng). Hãy mở COPI06 lên trước!";
                }
                return "Chưa thấy cửa sổ Workflow ERP iGP / COPI06. Vui lòng đăng nhập ERP và mở màn hình COPI06 trước.";
            }

            string title = ErpWin32Driver.SafeGetText(hwnd);
            List<ControlSnapshot> children = ErpWin32Driver.SnapshotVisibleChildren(hwnd);
            Copi06FormMap map = Copi06FormMap.Resolve(hwnd, children);
            string mode = map.StatusBar != IntPtr.Zero ? ErpWin32Driver.SafeGetText(map.StatusBar).Trim() : "(không rõ)";

            if (map.IsComplete())
            {
                return string.Format("KẾT NỐI COPI06 THÀNH CÔNG!\r\n- Cửa sổ: {0}\r\n- Trạng thái hiện tại: {1}\r\n- Đã nhận diện đủ 100% các vùng điều khiển (Đầu đơn, Tab DL GD 1, Lưới sản phẩm, Tổng SL, Thanh công cụ Lưu/Xác nhận).",
                    title, mode);
            }

            return string.Format("Đã thấy cửa sổ [{0}] (Trạng thái: {1}), nhưng đang khuất một số ô: {2}. Khi chạy phần mềm sẽ tự động phóng to và chuyển về tab DL GD (1).",
                title, mode, map.DescribeMissingControls());
        }

        public string EnsureConnectedAndReadyForInsert()
        {
            _formHwnd = ErpWin32Driver.FindVisibleTopWindow("TfrmCopi06", null);
            if (_formHwnd == IntPtr.Zero)
            {
                throw new InvalidOperationException("Không tìm thấy cửa sổ COPI06! Vui lòng mở màn hình 'Thao tác thiết lập đơn đặt hàng khách hàng (COPI06)' trên ERP trước.");
            }

            NativeWin32.GetWindowThreadProcessId(_formHwnd, out _erpPid);
            ErpWin32Driver.BringToFrontAndMaximize(_formHwnd);
            CheckCancelOrThrow();

            WaitForLoadingFormToClose(5000);
            EnsureNoUnexpectedPopup("trước khi bắt đầu đơn mới");

            RefreshFormMapEnsureDlGd1();

            string status = ErpWin32Driver.SafeGetText(_map.StatusBar).Trim();
            if (status.IndexOf("Insert", StringComparison.OrdinalIgnoreCase) >= 0 ||
                status.IndexOf("Edit", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                throw new InvalidOperationException(string.Format(
                    "Cửa sổ COPI06 đang ở chế độ đang sửa/nhập dở ({0}). Vui lòng bấm Lưu hoặc Hủy bỏ trên ERP để về trạng thái Browse trước khi chạy tự động!",
                    status));
            }

            return ErpWin32Driver.SafeGetText(_formHwnd);
        }

        public void ClickAddNewOrder()
        {
            ErpWin32Driver.BringToFrontAndMaximize(_formHwnd);
            CheckCancelOrThrow();

            // Click 'Thêm' button inside RibbonEditGroup ("編輯", dx=+22, dy=+36)
            ErpWin32Driver.ClickControlRelative(_map.RibbonEditGroup, 22, 36);

            bool enteredInsert = WaitUntil(3500, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("khi bấm nút Thêm");
                string st = ErpWin32Driver.SafeGetText(_map.StatusBar).Trim();
                return st.IndexOf("Insert", StringComparison.OrdinalIgnoreCase) >= 0;
            });

            if (!enteredInsert)
            {
                throw new InvalidOperationException("Đã bấm nút Thêm nhưng COPI06 chưa chuyển sang chế độ Insert. Vui lòng kiểm tra cửa sổ ERP.");
            }

            Thread.Sleep(StepDelayMs);
            RefreshFormMapEnsureDlGd1();
        }

        public string FillHeaderAndReadGeneratedOrderNo(string orderType, string orderDateErp, string customerCode, string customerPo)
        {
            CheckCancelOrThrow();

            // 1. Loại ĐĐH (2201)
            ErpWin32Driver.ClickControlCenter(_map.LoaiDdhEdit);
            Thread.Sleep(StepDelayMs / 2);
            ErpWin32Driver.EnterEditTextVerified(_map.LoaiDdhEdit, orderType, false, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Loại ĐĐH " + orderType);

            // 2. Ngày CT (yyyy/MM/dd via 8 digits)
            CheckCancelOrThrow();
            ErpWin32Driver.ClickControlCenter(_map.NgayCtEdit);
            Thread.Sleep(StepDelayMs / 2);
            ErpWin32Driver.EnterMaskedDateVerified(_map.NgayCtEdit, orderDateErp, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Ngày CT " + orderDateErp);

            // Wait briefly for ERP to auto-generate Mã ĐĐH
            string generatedNo = "";
            WaitUntil(2000, delegate
            {
                generatedNo = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();
                return !string.IsNullOrEmpty(generatedNo);
            });

            // 3. Mã KH (YW01)
            CheckCancelOrThrow();
            ErpWin32Driver.ClickControlCenter(_map.MaKhEdit);
            Thread.Sleep(StepDelayMs / 2);
            ErpWin32Driver.EnterEditTextVerified(_map.MaKhEdit, customerCode, false, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs + 120); // Allow ERP to populate customer defaults (0007, VM, USD, 24500, S01)
            EnsureNoUnexpectedPopup("khi nhập Mã KH " + customerCode);

            // 4. Mã ĐĐH của KH (on DL GD 1 tab)
            CheckCancelOrThrow();
            RefreshFormMapEnsureDlGd1();
            ErpWin32Driver.ClickControlCenter(_map.MaDdhKhEdit);
            Thread.Sleep(StepDelayMs / 2);
            ErpWin32Driver.EnterEditTextVerified(_map.MaDdhKhEdit, customerPo, false, StepDelayMs);

            return generatedNo;
        }

        public bool ActivateFirstGridRowAndDismissDuplicatePoWarning()
        {
            CheckCancelOrThrow();
            // Click Row 1 Mã SP cell inside DetailGridSite (dx=115, dy=28)
            ErpWin32Driver.ClickControlRelative(_map.DetailGridSite, 115, 28);
            Thread.Sleep(StepDelayMs + 100);

            bool dismissedWarning = HandleDuplicatePoOrThrowUnexpectedPopup();
            if (dismissedWarning)
            {
                Thread.Sleep(StepDelayMs);
                // Re-ensure focus is on DetailGridSite Row 1 Mã SP cell
                IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                string focusCls = ErpWin32Driver.GetClass(focus);
                if (focusCls != "TcxCustomInnerTextEdit" && focusCls != "TcxGridSite")
                {
                    ErpWin32Driver.ClickControlRelative(_map.DetailGridSite, 115, 28);
                    Thread.Sleep(StepDelayMs);
                }
            }
            return dismissedWarning;
        }

        public void EnterGridLine(int lineIndex, Copi06OrderLine line, string targetUnit, decimal expectedCumulativeQty)
        {
            CheckCancelOrThrow();
            NativeWin32.RECT gridRect;
            NativeWin32.GetWindowRect(_map.DetailGridSite, out gridRect);

            // Step A: Mã SP (column dx ~ 108, range [60..205])
            IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
            string focusCls = ErpWin32Driver.GetClass(focus);
            if (focusCls == "TcxGridSite")
            {
                // Grid stands on Mã SP cell in navigation mode (e.g. Row 2+); typing opens TcxCustomInnerTextEdit
                ErpWin32Driver.SendUnicodeString(line.ErpItemCode);
                Thread.Sleep(StepDelayMs);
                focus = WaitForGridEditorInColumn(gridRect.Left, 60, 205, 1200, "Mã SP");
                if (!string.Equals(ErpWin32Driver.SafeGetText(focus).Trim(), line.ErpItemCode, StringComparison.OrdinalIgnoreCase))
                {
                    ErpWin32Driver.EnterEditTextVerified(focus, line.ErpItemCode, false, StepDelayMs);
                }
            }
            else
            {
                focus = WaitForGridEditorInColumn(gridRect.Left, 60, 205, 1200, "Mã SP");
                ErpWin32Driver.EnterEditTextVerified(focus, line.ErpItemCode, false, StepDelayMs);
            }

            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs + 80);
            EnsureNoUnexpectedPopup("khi tra cứu Mã SP " + line.ErpItemCode + " (dòng Excel #" + line.ExcelRow + ")");

            // Step B: SL đơn đặt (column dx ~ 248, range [206..345])
            CheckCancelOrThrow();
            IntPtr qtyEditor = WaitForGridEditorInColumn(gridRect.Left, 206, 345, 2000, "SL đơn đặt");
            string qtyStr = FormatCleanQty(line.QuantityPcs);
            ErpWin32Driver.EnterEditTextVerified(qtyEditor, qtyStr, true, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập SL đơn đặt cho Mã SP " + line.ErpItemCode);

            // Step C: Ngày dự định giao hàng (column dx ~ 388, range [346..505])
            CheckCancelOrThrow();
            IntPtr dateEditor = WaitForGridEditorInColumn(gridRect.Left, 346, 505, 2000, "Ngày dự định giao hàng");
            ErpWin32Driver.EnterMaskedDateVerified(dateEditor, line.DeliveryDateErp, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            Thread.Sleep(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Ngày giao " + line.DeliveryDateErp + " cho Mã SP " + line.ErpItemCode);

            // Step D: Đơn vị (column dx ~ 546, range [506..635]) -> KG to PCS via F2
            CheckCancelOrThrow();
            IntPtr unitEditor = WaitForGridEditorInColumn(gridRect.Left, 506, 635, 2000, "Đơn vị");
            string curUnit = ErpWin32Driver.SafeGetText(unitEditor).Trim();
            if (!string.Equals(curUnit, targetUnit, StringComparison.OrdinalIgnoreCase))
            {
                ErpWin32Driver.SelectAllEditControl(unitEditor);
                Thread.Sleep(25);
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_BACK);
                Thread.Sleep(StepDelayMs / 2 + 40);

                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_F2);
                IntPtr f2Win = WaitForProcessPopup("TfrmF2Window", 4000);
                if (f2Win == IntPtr.Zero)
                {
                    throw new InvalidOperationException("Không mở được cửa sổ tra cứu F2 Đơn vị cho Mã SP " + line.ErpItemCode);
                }
                Thread.Sleep(StepDelayMs / 2 + 40);

                // Click 'Đồng ý' TBitBtn if present, else press Enter
                IntPtr agreeBtn = FindChildButtonByText(f2Win, "Đồng ý");
                if (agreeBtn != IntPtr.Zero)
                    ErpWin32Driver.ClickControlCenter(agreeBtn);
                else
                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);

                WaitUntil(2500, delegate
                {
                    return FindFirstProcessPopup("TfrmF2Window") == IntPtr.Zero;
                });
                Thread.Sleep(StepDelayMs);
                EnsureNoUnexpectedPopup("sau khi chọn Đơn vị " + targetUnit + " cho Mã SP " + line.ErpItemCode);
            }
            else
            {
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_DOWN);
                Thread.Sleep(StepDelayMs);
            }

            // Step E: Post current row & advance to next row if ERP hasn't auto-posted yet
            bool postedAlready = WaitUntil(300, delegate
            {
                decimal curTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                return Math.Abs(curTotal - expectedCumulativeQty) < 0.001m;
            });

            if (!postedAlready)
            {
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_DOWN);
                WaitUntil(1800, delegate
                {
                    EnsureNoUnexpectedPopup("khi chốt dòng Mã SP " + line.ErpItemCode);
                    decimal curTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                    return Math.Abs(curTotal - expectedCumulativeQty) < 0.001m;
                });
                Thread.Sleep(StepDelayMs / 2 + 30);
            }
        }

        public Copi06FooterTotals ReadFooterTotals()
        {
            return new Copi06FooterTotals
            {
                TotalQuantity = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit)),
                TotalPackageWeightKg = _map.TongSlDongGoiEdit != IntPtr.Zero
                    ? ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlDongGoiEdit))
                    : 0m,
                TotalAmount = _map.SoTienDdhEdit != IntPtr.Zero
                    ? ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.SoTienDdhEdit))
                    : 0m
            };
        }

        public string ClickSaveOrder()
        {
            CheckCancelOrThrow();
            string orderNoBeforeSave = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();

            // Click 'Vị trí lưu' inside RibbonSaveGroup ("儲存", dx=+22, dy=+38)
            ErpWin32Driver.ClickControlRelative(_map.RibbonSaveGroup, 22, 38);

            bool savedToBrowse = WaitUntil(8000, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("khi bấm Vị trí lưu");
                string st = ErpWin32Driver.SafeGetText(_map.StatusBar).Trim();
                return st.IndexOf("Browse", StringComparison.OrdinalIgnoreCase) >= 0;
            });

            if (!savedToBrowse)
            {
                throw new InvalidOperationException("Đã bấm Vị trí lưu nhưng COPI06 chưa chuyển về trạng thái Browse. Vui lòng kiểm tra màn hình ERP!");
            }

            Thread.Sleep(StepDelayMs);
            string orderNoAfterSave = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();
            return !string.IsNullOrEmpty(orderNoAfterSave) ? orderNoAfterSave : orderNoBeforeSave;
        }

        public void ClickConfirmOrder()
        {
            CheckCancelOrThrow();
            // Click 'Xác nhận' inside RibbonVerifyGroup ("校驗", dx=+34, dy=+35)
            ErpWin32Driver.ClickControlRelative(_map.RibbonVerifyGroup, 34, 35);

            IntPtr confirmDlg = WaitForProcessPopup("TDSConfirmDateForm", 4500);
            if (confirmDlg == IntPtr.Zero)
            {
                EnsureNoUnexpectedPopup("khi bấm nút Xác nhận đơn hàng");
                throw new InvalidOperationException("Không thấy hộp thoại Xác nhận Ngày ĐĐH xuất hiện.");
            }

            Thread.Sleep(StepDelayMs);
            IntPtr confirmBtn = FindChildButtonByText(confirmDlg, "Xác nhận");
            if (confirmBtn != IntPtr.Zero)
                ErpWin32Driver.ClickControlCenter(confirmBtn);
            else
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);

            WaitUntil(8000, delegate
            {
                EnsureNoUnexpectedPopup("trong quá trình Xác nhận đơn hàng");
                return FindFirstProcessPopup("TDSConfirmDateForm") == IntPtr.Zero;
            });

            WaitForLoadingFormToClose(12000);
            EnsureNoUnexpectedPopup("sau khi Xác nhận đơn hàng");
            Thread.Sleep(StepDelayMs);
        }

        private void RefreshFormMapEnsureDlGd1()
        {
            List<ControlSnapshot> children = ErpWin32Driver.SnapshotVisibleChildren(_formHwnd);
            _map = Copi06FormMap.Resolve(_formHwnd, children);

            if (_map.MaDdhKhEdit == IntPtr.Zero && _map.MiddlePageControl != IntPtr.Zero)
            {
                // Click leftmost tab header "DL GD (1)" on TcxPageControl
                ErpWin32Driver.ClickControlRelative(_map.MiddlePageControl, 38, 11);
                Thread.Sleep(StepDelayMs);
                children = ErpWin32Driver.SnapshotVisibleChildren(_formHwnd);
                _map = Copi06FormMap.Resolve(_formHwnd, children);
            }

            if (!_map.IsComplete())
            {
                throw new InvalidOperationException("Không nhận diện đủ các ô trên COPI06 (thiếu: " + _map.DescribeMissingControls() + "). Hãy đảm bảo không thu gọn các khung thông tin trên COPI06.");
            }
        }

        private IntPtr WaitForGridEditorInColumn(int gridLeftScreenX, int minDx, int maxDx, int timeoutMs, string columnLabel)
        {
            IntPtr matched = IntPtr.Zero;
            bool ok = WaitUntil(timeoutMs, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("khi chờ ô [" + columnLabel + "] trên lưới");
                IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                if (focus == IntPtr.Zero) return false;
                string cls = ErpWin32Driver.GetClass(focus);
                if (cls != "TcxCustomInnerTextEdit") return false;
                NativeWin32.RECT r;
                if (!NativeWin32.GetWindowRect(focus, out r)) return false;
                int dx = r.Left - gridLeftScreenX;
                if (dx >= minDx && dx <= maxDx)
                {
                    matched = focus;
                    return true;
                }
                return false;
            });

            if (!ok || matched == IntPtr.Zero)
            {
                IntPtr actualFocus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                NativeWin32.RECT ar;
                NativeWin32.GetWindowRect(actualFocus, out ar);
                throw new InvalidOperationException(string.Format(
                    "Con trỏ trên lưới COPI06 không nằm đúng cột [{0}] (focus={1}, dx={2}). Đã dừng ngay để tránh nhập lệch cột!",
                    columnLabel, ErpWin32Driver.GetClass(actualFocus), ar.Left - gridLeftScreenX));
            }
            return matched;
        }

        private bool HandleDuplicatePoOrThrowUnexpectedPopup()
        {
            IntPtr msgForm = FindFirstProcessPopup("TMessageForm");
            if (msgForm == IntPtr.Zero) return false;

            List<ControlSnapshot> btns = ErpWin32Driver.SnapshotVisibleChildren(msgForm);
            ControlSnapshot okBtn = btns.FirstOrDefault(b => string.Equals(b.Text.Trim(), "OK", StringComparison.OrdinalIgnoreCase) || string.Equals(b.Text.Trim(), "Đồng ý", StringComparison.OrdinalIgnoreCase));
            ControlSnapshot cancelBtn = btns.FirstOrDefault(b => string.Equals(b.Text.Trim(), "Cancel", StringComparison.OrdinalIgnoreCase) || string.Equals(b.Text.Trim(), "Hủy bỏ", StringComparison.OrdinalIgnoreCase));

            if (okBtn != null && cancelBtn != null)
            {
                // Expected W-100069 duplicate customer PO confirmation dialog (OK + Cancel)
                NativeWin32.SetForegroundWindow(msgForm);
                Thread.Sleep(40);
                ErpWin32Driver.ClickControlCenter(okBtn.Hwnd);
                WaitUntil(2000, delegate { return FindFirstProcessPopup("TMessageForm") == IntPtr.Zero; });
                return true;
            }

            throw new InvalidOperationException("ERP hiện hộp thoại thông báo/lỗi sau khi nhập Mã ĐĐH của KH. Vui lòng kiểm tra thông báo trên màn hình ERP!");
        }

        private void EnsureNoUnexpectedPopup(string contextStep)
        {
            IntPtr msgForm = FindFirstProcessPopup("TMessageForm");
            if (msgForm != IntPtr.Zero)
            {
                string title = ErpWin32Driver.SafeGetText(msgForm);
                throw new InvalidOperationException(string.Format(
                    "ERP bật hộp thoại cảnh báo/lỗi [{0}] ({1}). Phần mềm đã dừng an toàn để bạn kiểm tra!",
                    title, contextStep));
            }
        }

        private IntPtr FindFirstProcessPopup(string className)
        {
            List<IntPtr> list = ErpWin32Driver.FindProcessVisibleTopWindows(_erpPid, className);
            return list.Count > 0 ? list[0] : IntPtr.Zero;
        }

        private IntPtr WaitForProcessPopup(string className, int timeoutMs)
        {
            IntPtr found = IntPtr.Zero;
            WaitUntil(timeoutMs, delegate
            {
                CheckCancelOrThrow();
                found = FindFirstProcessPopup(className);
                return found != IntPtr.Zero;
            });
            return found;
        }

        private void WaitForLoadingFormToClose(int timeoutMs)
        {
            WaitUntil(timeoutMs, delegate
            {
                CheckCancelOrThrow();
                return FindFirstProcessPopup("TfrmLoadingForm") == IntPtr.Zero;
            });
        }

        private static IntPtr FindChildButtonByText(IntPtr dlgHwnd, string buttonText)
        {
            List<ControlSnapshot> children = ErpWin32Driver.SnapshotVisibleChildren(dlgHwnd);
            foreach (ControlSnapshot c in children)
            {
                if (c.Text != null && string.Equals(c.Text.Trim(), buttonText, StringComparison.OrdinalIgnoreCase))
                {
                    return c.Hwnd;
                }
            }
            return IntPtr.Zero;
        }

        private static string FormatCleanQty(decimal qty)
        {
            if (qty == Math.Truncate(qty))
            {
                return ((long)Math.Truncate(qty)).ToString(CultureInfo.InvariantCulture);
            }
            return qty.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static bool WaitUntil(int timeoutMs, Func<bool> condition)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (condition()) return true;
                Thread.Sleep(55);
            }
            return condition();
        }
    }
}
