using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using DigiFlowErp.Core;
using DigiFlowErp.Win32;

namespace DigiFlowErp.Modules.Copi06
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
                if (t == "編輯" || t == "编辑" || string.Equals(t, "Chỉnh sửa", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "Edit", StringComparison.OrdinalIgnoreCase))
                    map.RibbonEditGroup = c.Hwnd;
                else if (t == "儲存" || t == "保存" || string.Equals(t, "Lưu", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "Save", StringComparison.OrdinalIgnoreCase))
                    map.RibbonSaveGroup = c.Hwnd;
                else if (t == "校驗" || t == "校验" || string.Equals(t, "Xác nhận", StringComparison.OrdinalIgnoreCase) || string.Equals(t, "Verify", StringComparison.OrdinalIgnoreCase))
                    map.RibbonVerifyGroup = c.Hwnd;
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

            // Middle PageControl & DL GD (1) / 交易資料(一) / 交易资料(一)
            ControlSnapshot dlGd1 = controls.FirstOrDefault(c =>
                c.ClassName == "TcxTabSheet" &&
                c.Text != null &&
                (c.Text.IndexOf("DL GD (1)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 c.Text.IndexOf("交易資料(一)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 c.Text.IndexOf("交易资料(一)", StringComparison.OrdinalIgnoreCase) >= 0));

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

        public static bool IsF2LookupPopupReady(IList<ControlSnapshot> children)
        {
            if (children == null || children.Count == 0) return false;
            bool hasAgreeBtn = children.Any(c => IsAgreeButtonCaption(c.Text));
            bool hasGrid = children.Any(c =>
                c.ClassName == "TcxGridSite" || c.ClassName == "TcxGrid");
            return hasAgreeBtn && hasGrid;
        }

        private static bool IsAgreeButtonCaption(string text)
        {
            string t = (text ?? "").Trim();
            return string.Equals(t, "Đồng ý", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(t, "OK", StringComparison.OrdinalIgnoreCase) ||
                   t == "確定" || t == "确定";
        }

        private static bool IsConfirmButtonCaption(string text)
        {
            string t = (text ?? "").Trim();
            return string.Equals(t, "Xác nhận", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(t, "Đồng ý", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(t, "OK", StringComparison.OrdinalIgnoreCase) ||
                   t == "確定" || t == "确定";
        }

        public static bool IsGeneratedOrderNoUpdated(string currentNo, string prevNo, string prevDate, string targetDate)
        {
            string cur = (currentNo ?? "").Trim();
            if (string.IsNullOrEmpty(cur)) return false;
            string pDate = (prevDate ?? "").Trim();
            string tDate = (targetDate ?? "").Trim();
            if (string.Equals(pDate, tDate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string digits8 = tDate.Replace("/", "").Replace("-", "");
            if (digits8.Length == 8 && cur.StartsWith(digits8, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return !string.Equals(cur, (prevNo ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        // DevExpress VCL (cxControls.cxInvisibleCoordinate) parks an in-place editor at cellLeft - 30000
        // while it is created/focused but not yet positioned on screen (e.g. right after a new grid row is appended).
        private const int DevExpressInvisibleCoordinate = -30000;
        private const int ParkedCoordinateThreshold = -20000;
        private const int ParkedEditorAcceptAfterMs = 700;

        public static bool IsParkedInplaceEditorDx(int rawDx)
        {
            return rawDx <= ParkedCoordinateThreshold;
        }

        public static int NormalizeGridEditorDx(int rawDx)
        {
            return IsParkedInplaceEditorDx(rawDx) ? rawDx - DevExpressInvisibleCoordinate : rawDx;
        }

        public static bool IsEditorDxInColumn(int rawDx, int minDx, int maxDx)
        {
            int dx = NormalizeGridEditorDx(rawDx);
            return dx >= minDx && dx <= maxDx;
        }

        private static NativeWin32.RECT NormalizeEditorScreenRect(NativeWin32.RECT r)
        {
            if (r.Left <= ParkedCoordinateThreshold)
            {
                r.Left -= DevExpressInvisibleCoordinate;
                r.Right -= DevExpressInvisibleCoordinate;
            }
            if (r.Top <= ParkedCoordinateThreshold)
            {
                r.Top -= DevExpressInvisibleCoordinate;
                r.Bottom -= DevExpressInvisibleCoordinate;
            }
            return r;
        }

        public static void SleepWithCancelCheck(int totalMs, Action checkCancel)
        {
            if (checkCancel != null) checkCancel();
            if (totalMs <= 0) return;
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < totalMs)
            {
                int rem = totalMs - (int)sw.ElapsedMilliseconds;
                if (rem <= 0) break;
                Thread.Sleep(Math.Min(25, rem));
                if (checkCancel != null) checkCancel();
            }
        }

        private void SleepCancelable(int ms)
        {
            SleepWithCancelCheck(ms, CheckCancelOrThrow);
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

            SleepCancelable(StepDelayMs);
            RefreshFormMapEnsureDlGd1();
        }

        public string FillHeaderAndReadGeneratedOrderNo(string orderType, string orderDateErp, string customerCode, string customerPo)
        {
            CheckCancelOrThrow();

            // 1. Loại ĐĐH (2201)
            ErpWin32Driver.ClickControlCenter(_map.LoaiDdhEdit);
            SleepCancelable(StepDelayMs / 2);
            ErpWin32Driver.EnterEditTextVerified(_map.LoaiDdhEdit, orderType, false, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Loại ĐĐH " + orderType);

            // Snapshot provisional order number & date before modifying Ngày CT
            string prevDate = ErpWin32Driver.SafeGetText(_map.NgayCtEdit).Trim();
            string prevNo = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();

            // 2. Ngày CT (yyyy/MM/dd via 8 digits)
            CheckCancelOrThrow();
            ErpWin32Driver.ClickControlCenter(_map.NgayCtEdit);
            SleepCancelable(StepDelayMs / 2);
            ErpWin32Driver.EnterMaskedDateVerified(_map.NgayCtEdit, orderDateErp, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Ngày CT " + orderDateErp);

            // Wait for ERP to regenerate Mã ĐĐH matching the updated Ngày CT
            string generatedNo = "";
            WaitUntil(2500, delegate
            {
                CheckCancelOrThrow();
                generatedNo = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();
                return IsGeneratedOrderNoUpdated(generatedNo, prevNo, prevDate, orderDateErp);
            });
            if (string.IsNullOrEmpty(generatedNo))
            {
                generatedNo = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();
            }

            // 3. Mã KH (YW01)
            CheckCancelOrThrow();
            ErpWin32Driver.ClickControlCenter(_map.MaKhEdit);
            SleepCancelable(StepDelayMs / 2);
            ErpWin32Driver.EnterEditTextVerified(_map.MaKhEdit, customerCode, false, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs + 120); // Allow ERP to populate customer defaults (0007, VM, USD, 24500, S01)
            EnsureNoUnexpectedPopup("khi nhập Mã KH " + customerCode);

            // Re-read Mã ĐĐH in case ERP refreshed sequence after customer binding
            string refreshedNo = ErpWin32Driver.SafeGetText(_map.MaDdhEdit).Trim();
            if (!string.IsNullOrEmpty(refreshedNo)) generatedNo = refreshedNo;

            // 4. Mã ĐĐH của KH (on DL GD 1 tab) - skip if PO is blank (e.g. 2202 compensation order)
            CheckCancelOrThrow();
            RefreshFormMapEnsureDlGd1();
            if (!string.IsNullOrEmpty((customerPo ?? "").Trim()))
            {
                ErpWin32Driver.ClickControlCenter(_map.MaDdhKhEdit);
                SleepCancelable(StepDelayMs / 2);
                ErpWin32Driver.EnterEditTextVerified(_map.MaDdhKhEdit, customerPo.Trim(), false, StepDelayMs);
            }

            return generatedNo;
        }

        public bool ActivateFirstGridRowAndDismissDuplicatePoWarning()
        {
            CheckCancelOrThrow();
            // Click Row 1 Mã SP cell inside DetailGridSite (dx=115, dy=28)
            ErpWin32Driver.ClickControlRelative(_map.DetailGridSite, 115, 28);

            // Poll up to 3000ms for either duplicate-PO TMessageForm (W-100069) over LAN DB query OR clean grid focus settle
            bool dismissedWarning = false;
            int cleanGridPolls = 0;
            WaitUntil(3000, delegate
            {
                CheckCancelOrThrow();
                IntPtr msgForm = FindFirstProcessPopup("TMessageForm");
                if (msgForm != IntPtr.Zero)
                {
                    dismissedWarning = HandleDuplicatePoOrThrowUnexpectedPopup();
                    return true;
                }

                IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                string cls = ErpWin32Driver.GetClass(focus);
                if (cls == "TcxCustomInnerTextEdit" || cls == "TcxGridSite")
                {
                    cleanGridPolls++;
                    // Require ~220ms (4 consecutive 55ms polls) free of delayed DB warning popup
                    if (cleanGridPolls >= 4) return true;
                }
                else
                {
                    cleanGridPolls = 0;
                }
                return false;
            });

            if (dismissedWarning)
            {
                SleepCancelable(StepDelayMs);
                IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                string focusCls = ErpWin32Driver.GetClass(focus);
                if (focusCls != "TcxCustomInnerTextEdit" && focusCls != "TcxGridSite")
                {
                    ErpWin32Driver.ClickControlRelative(_map.DetailGridSite, 115, 28);
                    SleepCancelable(StepDelayMs);
                }
            }
            return dismissedWarning;
        }

        public static string EnforceUnitValueWithReadBack(
            string initialValue,
            string expectedUnit,
            string columnLabel,
            string itemCode,
            Func<string> tryDirectEntryAndReadBack,
            Func<int, string> tryF2RowAndReadBack)
        {
            string target = (expectedUnit ?? "").Trim();
            string cur = (initialValue ?? "").Trim();
            if (string.IsNullOrEmpty(target) || string.Equals(cur, target, StringComparison.OrdinalIgnoreCase))
            {
                return cur;
            }

            if (tryDirectEntryAndReadBack != null)
            {
                cur = (tryDirectEntryAndReadBack() ?? "").Trim();
                if (string.Equals(cur, target, StringComparison.OrdinalIgnoreCase))
                {
                    return cur;
                }
            }

            if (tryF2RowAndReadBack != null)
            {
                for (int rowIndex = 0; rowIndex <= 3; rowIndex++)
                {
                    cur = (tryF2RowAndReadBack(rowIndex) ?? "").Trim();
                    if (string.Equals(cur, target, StringComparison.OrdinalIgnoreCase))
                    {
                        return cur;
                    }
                }
            }

            throw new InvalidOperationException(string.Format(
                "Không thể chuyển [{0}] của Mã SP [{1}] sang [{2}] (giá trị đọc lại trên ERP vẫn là [{3}]). Vui lòng kiểm tra thiết lập đơn vị quy đổi của mã sản phẩm này trên ERP — phần mềm đã dừng an toàn trước khi lưu!",
                columnLabel, itemCode, target, cur));
        }

        public void EnterGridLine(int lineIndex, Copi06OrderLine line, string targetUnit, string targetPricingUnit, decimal expectedCumulativeQty)
        {
            CheckCancelOrThrow();
            NativeWin32.RECT gridRect;
            NativeWin32.GetWindowRect(_map.DetailGridSite, out gridRect);

            string desiredUnit = string.IsNullOrEmpty((targetUnit ?? "").Trim()) ? "PCS" : targetUnit.Trim();
            string desiredPricingUnit = string.IsNullOrEmpty((targetPricingUnit ?? "").Trim()) ? "KG" : targetPricingUnit.Trim();

            // Step A: Mã SP (column dx ~ 108, range [60..205])
            IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
            string focusCls = ErpWin32Driver.GetClass(focus);
            if (focusCls == "TcxCustomInnerTextEdit")
            {
                NativeWin32.RECT curEdRect;
                if (NativeWin32.GetWindowRect(focus, out curEdRect))
                {
                    int curDx = curEdRect.Left - gridRect.Left;
                    curEdRect = NormalizeEditorScreenRect(curEdRect);
                    if (!IsEditorDxInColumn(curDx, 60, 205))
                    {
                        int curMidY = curEdRect.Top + (curEdRect.Bottom - curEdRect.Top) / 2;
                        focus = ActivateGridCellEditor(gridRect.Left + 135, curMidY, gridRect.Left, 60, 205, 2000, "Mã SP", false);
                    }
                }
                ErpWin32Driver.EnterEditTextVerified(focus, line.ErpItemCode, false, StepDelayMs);
            }
            else if (focusCls == "TcxGridSite")
            {
                ErpWin32Driver.SendUnicodeString(line.ErpItemCode);
                SleepCancelable(StepDelayMs);
                focus = WaitForGridEditorInColumn(gridRect.Left, 60, 205, 3000, "Mã SP");
                if (!string.Equals(ErpWin32Driver.SafeGetText(focus).Trim(), line.ErpItemCode, StringComparison.OrdinalIgnoreCase))
                {
                    ErpWin32Driver.EnterEditTextVerified(focus, line.ErpItemCode, false, StepDelayMs);
                }
            }
            else
            {
                focus = WaitForGridEditorInColumn(gridRect.Left, 60, 205, 3000, "Mã SP");
                ErpWin32Driver.EnterEditTextVerified(focus, line.ErpItemCode, false, StepDelayMs);
            }

            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs + 80);
            EnsureNoUnexpectedPopup("khi tra cứu Mã SP " + line.ErpItemCode + " (dòng Excel #" + line.ExcelRow + ")");

            // Step B: SL đơn đặt (column dx ~ 248, range [206..345])
            CheckCancelOrThrow();
            IntPtr qtyEditor = WaitForGridEditorInColumn(gridRect.Left, 206, 345, 2500, "SL đơn đặt");
            string qtyStr = FormatCleanQty(line.QuantityPcs);
            ErpWin32Driver.EnterEditTextVerified(qtyEditor, qtyStr, true, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập SL đơn đặt cho Mã SP " + line.ErpItemCode);

            // Step C: Ngày dự định giao hàng (column dx ~ 388, range [346..505])
            CheckCancelOrThrow();
            IntPtr dateEditor = WaitForGridEditorInColumn(gridRect.Left, 346, 505, 2500, "Ngày dự định giao hàng");
            NativeWin32.RECT dateRect;
            NativeWin32.GetWindowRect(dateEditor, out dateRect);
            dateRect = NormalizeEditorScreenRect(dateRect);
            int rowCenterY = dateRect.Top + (dateRect.Bottom - dateRect.Top) / 2;

            ErpWin32Driver.EnterMaskedDateVerified(dateEditor, line.DeliveryDateErp, StepDelayMs);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs);
            EnsureNoUnexpectedPopup("khi nhập Ngày giao " + line.DeliveryDateErp + " cho Mã SP " + line.ErpItemCode);

            // Step D: Đơn vị (column divider dx=543..621, editor Left dx ~ 546, range [506..604], click dx=568) -> Enforce PCS & verify read-back, then Enter to ĐV tính giá
            CheckCancelOrThrow();
            EnsureGridUnitColumnVerified(
                gridRect.Left,
                rowCenterY,
                506,
                604,
                568,
                "Đơn vị",
                desiredUnit,
                line.ErpItemCode,
                true);

            // Step E: ĐV tính giá (column divider dx=621..770, editor Left dx ~ 624, range [605..755], click dx=668) -> Enforce KG & verify read-back
            CheckCancelOrThrow();
            EnsureGridUnitColumnVerified(
                gridRect.Left,
                rowCenterY,
                605,
                755,
                668,
                "ĐV tính giá",
                desiredPricingUnit,
                line.ErpItemCode,
                false);

            // Step F: Post current row & advance to next row uniformly if ERP hasn't auto-posted yet
            bool posted = WaitUntil(350, delegate
            {
                decimal curTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                return Math.Abs(curTotal - expectedCumulativeQty) < 0.001m;
            });

            if (!posted)
            {
                NativeWin32.SetForegroundWindow(_formHwnd);
                SleepCancelable(25);
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_DOWN);
                posted = WaitUntil(2200, delegate
                {
                    CheckCancelOrThrow();
                    EnsureNoUnexpectedPopup("khi chốt dòng Mã SP " + line.ErpItemCode);
                    decimal curTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                    return Math.Abs(curTotal - expectedCumulativeQty) < 0.001m;
                });

                if (!posted)
                {
                    // Retry VK_DOWN once if first keystroke was swallowed during focus return
                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_DOWN);
                    posted = WaitUntil(2000, delegate
                    {
                        CheckCancelOrThrow();
                        EnsureNoUnexpectedPopup("khi chốt lại dòng Mã SP " + line.ErpItemCode);
                        decimal curTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                        return Math.Abs(curTotal - expectedCumulativeQty) < 0.001m;
                    });
                }

                if (!posted)
                {
                    decimal actualTotal = ErpWin32Driver.ParseErpDecimal(ErpWin32Driver.SafeGetText(_map.TongSlEdit));
                    throw new InvalidOperationException(string.Format(
                        "Dòng Mã SP [{0}] chưa được ERP cộng vào Tổng SL (Tổng SL hiện tại: {1:N0}, kỳ vọng sau dòng này: {2:N0}). Đã dừng ngay để tránh nhập đè dòng!",
                        line.ErpItemCode, actualTotal, expectedCumulativeQty));
                }
                SleepCancelable(StepDelayMs / 2 + 30);
            }
        }

        private void EnsureGridUnitColumnVerified(
            int gridLeftScreenX,
            int rowCenterScreenY,
            int minDx,
            int maxDx,
            int fallbackClickDx,
            string columnLabel,
            string expectedUnit,
            string itemCode,
            bool advanceWithEnterWhenDone)
        {
            IntPtr editor = ActivateGridCellEditor(
                gridLeftScreenX + fallbackClickDx,
                rowCenterScreenY,
                gridLeftScreenX,
                minDx,
                maxDx,
                2500,
                columnLabel,
                true);

            NativeWin32.RECT edRect;
            NativeWin32.GetWindowRect(editor, out edRect);
            edRect = NormalizeEditorScreenRect(edRect);
            int exactClickX = edRect.Left + Math.Min(18, Math.Max(6, (edRect.Right - edRect.Left) / 3));
            int exactCenterY = edRect.Top + (edRect.Bottom - edRect.Top) / 2;

            string initialVal = ErpWin32Driver.SafeGetText(editor).Trim();

            EnforceUnitValueWithReadBack(
                initialVal,
                expectedUnit,
                columnLabel,
                itemCode,
                delegate
                {
                    CheckCancelOrThrow();
                    editor = ActivateGridCellEditor(exactClickX, exactCenterY, gridLeftScreenX, minDx, maxDx, 2200, columnLabel, false);
                    bool wroteDirect = false;
                    try
                    {
                        ErpWin32Driver.EnterEditTextVerified(editor, expectedUnit, false, StepDelayMs);
                        wroteDirect = true;
                    }
                    catch (InvalidOperationException)
                    {
                        wroteDirect = false;
                    }

                    if (wroteDirect)
                    {
                        ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
                        SleepCancelable(Math.Max(220, StepDelayMs + 100));

                        if (FindFirstProcessPopup("TfrmF2Window") != IntPtr.Zero)
                        {
                            SelectRowAndConfirmF2Window(0, itemCode, columnLabel);
                        }
                        else if (FindFirstProcessPopup("TMessageForm") != IntPtr.Zero)
                        {
                            if (TryDismissSingleOkPopupOnce())
                            {
                                // Direct typing triggered an OnValidate popup -> uncommitted buffer; force F2 lookup fallback
                                return "";
                            }
                            EnsureNoUnexpectedPopup("khi nhập trực tiếp " + columnLabel + " cho Mã SP " + itemCode);
                        }
                        else if (TryGetFocusedGridEditorInColumn(gridLeftScreenX, minDx, maxDx) != IntPtr.Zero)
                        {
                            // Focus did not advance out of current column on VK_RETURN -> uncommitted buffer; force F2 lookup fallback
                            return "";
                        }
                    }
                    else
                    {
                        return "";
                    }

                    editor = ActivateGridCellEditor(exactClickX, exactCenterY, gridLeftScreenX, minDx, maxDx, 2200, columnLabel, false);
                    return ErpWin32Driver.SafeGetText(editor).Trim();
                },
                delegate(int downSteps)
                {
                    CheckCancelOrThrow();
                    editor = ActivateGridCellEditor(exactClickX, exactCenterY, gridLeftScreenX, minDx, maxDx, 2200, columnLabel, false);
                    ErpWin32Driver.SelectAllEditControl(editor);
                    SleepCancelable(25);
                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_BACK);
                    SleepCancelable(StepDelayMs / 2 + 40);

                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_F2);
                    SelectRowAndConfirmF2Window(downSteps, itemCode, columnLabel);

                    editor = ActivateGridCellEditor(exactClickX, exactCenterY, gridLeftScreenX, minDx, maxDx, 2200, columnLabel, false);
                    return ErpWin32Driver.SafeGetText(editor).Trim();
                });

            if (advanceWithEnterWhenDone)
            {
                editor = ActivateGridCellEditor(exactClickX, exactCenterY, gridLeftScreenX, minDx, maxDx, 2000, columnLabel, false);
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
                SleepCancelable(StepDelayMs);
                EnsureNoUnexpectedPopup("khi xác nhận cột " + columnLabel + " cho Mã SP " + itemCode);
            }
        }

        private void SelectRowAndConfirmF2Window(int downSteps, string itemCode, string columnLabel)
        {
            IntPtr f2Win = WaitForProcessPopup("TfrmF2Window", 4000);
            if (f2Win == IntPtr.Zero)
            {
                throw new InvalidOperationException("Không mở được cửa sổ tra cứu F2 " + columnLabel + " cho Mã SP " + itemCode);
            }

            NativeWin32.RECT prevF2Rect = new NativeWin32.RECT();
            bool hasPrevRect = false;
            IntPtr agreeBtn = IntPtr.Zero;
            IntPtr f2GridSite = IntPtr.Zero;
            bool f2AutoClosed = false;

            bool f2Ready = WaitUntil(3500, delegate
            {
                CheckCancelOrThrow();
                IntPtr curF2 = FindFirstProcessPopup("TfrmF2Window");
                if (curF2 == IntPtr.Zero)
                {
                    f2AutoClosed = true;
                    return true;
                }
                f2Win = curF2;
                List<ControlSnapshot> f2Children = ErpWin32Driver.SnapshotVisibleChildren(f2Win);
                if (!IsF2LookupPopupReady(f2Children))
                {
                    hasPrevRect = false;
                    return false;
                }
                NativeWin32.RECT curRect;
                if (!NativeWin32.GetWindowRect(f2Win, out curRect)) return false;
                if (hasPrevRect && curRect.Left == prevF2Rect.Left && curRect.Top == prevF2Rect.Top)
                {
                    agreeBtn = FindChildButtonByPredicate(f2Win, IsAgreeButtonCaption);
                    ControlSnapshot gs = f2Children.FirstOrDefault(c => c.ClassName == "TcxGridSite");
                    f2GridSite = gs != null ? gs.Hwnd : IntPtr.Zero;
                    return agreeBtn != IntPtr.Zero;
                }
                prevF2Rect = curRect;
                hasPrevRect = true;
                return false;
            });

            if (!f2Ready)
            {
                throw new InvalidOperationException("Cửa sổ tra cứu F2 " + columnLabel + " chưa tải xong danh sách đơn vị cho Mã SP " + itemCode);
            }

            if (!f2AutoClosed)
            {
                NativeWin32.SetForegroundWindow(f2Win);
                SleepCancelable(40);

                if (downSteps > 0)
                {
                    IntPtr f2Focus = ErpWin32Driver.GetFocusedControl(f2Win);
                    if (ErpWin32Driver.GetClass(f2Focus) != "TcxGridSite" && f2GridSite != IntPtr.Zero)
                    {
                        ErpWin32Driver.ClickControlRelative(f2GridSite, 80, 32);
                        SleepCancelable(45);
                    }
                    for (int step = 0; step < downSteps; step++)
                    {
                        ErpWin32Driver.SendVirtualKey(NativeWin32.VK_DOWN);
                        SleepCancelable(50);
                    }
                }

                // Primary confirm: Enter key on focused TcxGridSite (matches recorded clerk workflow)
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
                bool f2Closed = WaitUntil(900, delegate
                {
                    CheckCancelOrThrow();
                    return FindFirstProcessPopup("TfrmF2Window") == IntPtr.Zero;
                });

                if (!f2Closed && agreeBtn != IntPtr.Zero)
                {
                    NativeWin32.SetForegroundWindow(f2Win);
                    SleepCancelable(25);
                    ErpWin32Driver.ClickControlCenter(agreeBtn);
                    f2Closed = WaitUntil(1800, delegate
                    {
                        CheckCancelOrThrow();
                        return FindFirstProcessPopup("TfrmF2Window") == IntPtr.Zero;
                    });
                }

                if (!f2Closed)
                {
                    NativeWin32.SetForegroundWindow(f2Win);
                    SleepCancelable(25);
                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
                    f2Closed = WaitUntil(1500, delegate
                    {
                        CheckCancelOrThrow();
                        return FindFirstProcessPopup("TfrmF2Window") == IntPtr.Zero;
                    });
                    if (!f2Closed)
                    {
                        throw new InvalidOperationException("Không đóng được cửa sổ tra cứu F2 " + columnLabel + " cho Mã SP " + itemCode);
                    }
                }
            }

            // CRITICAL: Press Enter on TfrmCopi06 right after TfrmF2Window closes so Digiwin validates & commits the lookup unit!
            NativeWin32.SetForegroundWindow(_formHwnd);
            SleepCancelable(45);
            ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
            SleepCancelable(StepDelayMs + 80);
            EnsureNoUnexpectedPopup("sau khi chọn " + columnLabel + " cho Mã SP " + itemCode);
        }

        private IntPtr ActivateGridCellEditor(
            int targetClickScreenX,
            int rowCenterScreenY,
            int gridLeftScreenX,
            int minDx,
            int maxDx,
            int timeoutMs,
            string columnLabel,
            bool waitBeforeClicking)
        {
            IntPtr matched = TryGetFocusedGridEditorInColumn(gridLeftScreenX, minDx, maxDx);
            if (matched != IntPtr.Zero) return matched;

            if (waitBeforeClicking)
            {
                bool autoOpened = WaitUntil(380, delegate
                {
                    CheckCancelOrThrow();
                    EnsureNoUnexpectedPopup("khi chờ ô [" + columnLabel + "] trên lưới");
                    matched = TryGetFocusedGridEditorInColumn(gridLeftScreenX, minDx, maxDx);
                    return matched != IntPtr.Zero;
                });
                if (autoOpened && matched != IntPtr.Zero) return matched;
            }

            EnsureNoUnexpectedPopup("trước khi chọn ô [" + columnLabel + "]");
            NativeWin32.SetForegroundWindow(_formHwnd);
            SleepCancelable(25);

            // Click 1: focuses the cell (and immediately opens TcxCustomInnerTextEdit if grid is already in edit mode)
            ErpWin32Driver.ClickScreenPoint(targetClickScreenX, rowCenterScreenY);
            bool openedOnClick1 = WaitUntil(320, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("khi mở ô [" + columnLabel + "]");
                matched = TryGetFocusedGridEditorInColumn(gridLeftScreenX, minDx, maxDx);
                return matched != IntPtr.Zero;
            });
            if (openedOnClick1 && matched != IntPtr.Zero) return matched;

            // Click 2: shifted +8px horizontally (> SM_CXDOUBLECLK so Windows sends single WM_LBUTTONDOWN, never double-click) to invoke TcxGrid ShowEdit()
            SleepCancelable(90);
            ErpWin32Driver.ClickScreenPoint(targetClickScreenX + 8, rowCenterScreenY);
            int remMs = Math.Max(600, timeoutMs - 450);
            bool openedOnClick2 = WaitUntil(remMs, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("khi kích hoạt ô [" + columnLabel + "]");
                matched = TryGetFocusedGridEditorInColumn(gridLeftScreenX, minDx, maxDx);
                return matched != IntPtr.Zero;
            });
            if (openedOnClick2 && matched != IntPtr.Zero) return matched;

            IntPtr actualFocus = ErpWin32Driver.GetFocusedControl(_formHwnd);
            NativeWin32.RECT ar;
            NativeWin32.GetWindowRect(actualFocus, out ar);
            throw new InvalidOperationException(string.Format(
                "Không mở được ô [{0}] trên lưới COPI06 để kiểm tra/nhập đơn vị (focus={1}, dx={2}). Đã dừng an toàn!",
                columnLabel, ErpWin32Driver.GetClass(actualFocus), ar.Left - gridLeftScreenX));
        }

        private IntPtr TryGetFocusedGridEditorInColumn(int gridLeftScreenX, int minDx, int maxDx)
        {
            IntPtr focus = ErpWin32Driver.GetFocusedControl(_formHwnd);
            if (focus == IntPtr.Zero) return IntPtr.Zero;
            if (ErpWin32Driver.GetClass(focus) != "TcxCustomInnerTextEdit") return IntPtr.Zero;
            NativeWin32.RECT r;
            if (!NativeWin32.GetWindowRect(focus, out r)) return IntPtr.Zero;
            return IsEditorDxInColumn(r.Left - gridLeftScreenX, minDx, maxDx) ? focus : IntPtr.Zero;
        }

        private bool TryDismissSingleOkPopupOnce()
        {
            IntPtr msgForm = FindFirstProcessPopup("TMessageForm");
            if (msgForm == IntPtr.Zero) return false;

            List<ControlSnapshot> btns = ErpWin32Driver.SnapshotVisibleChildren(msgForm);
            List<ControlSnapshot> buttonControls = btns
                .Where(b => b.ClassName == "TButton" || b.ClassName == "TBitBtn")
                .ToList();
            ControlSnapshot okBtn = buttonControls.FirstOrDefault(b =>
                string.Equals((b.Text ?? "").Trim(), "OK", StringComparison.OrdinalIgnoreCase) ||
                string.Equals((b.Text ?? "").Trim(), "Đồng ý", StringComparison.OrdinalIgnoreCase));

            if (buttonControls.Count == 1 && okBtn != null)
            {
                NativeWin32.SetForegroundWindow(msgForm);
                SleepCancelable(35);
                ErpWin32Driver.ClickControlCenter(okBtn.Hwnd);
                WaitUntil(1500, delegate
                {
                    CheckCancelOrThrow();
                    return FindFirstProcessPopup("TMessageForm") == IntPtr.Zero;
                });
                SleepCancelable(40);
                return true;
            }
            return false;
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

            SleepCancelable(StepDelayMs);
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

            SleepCancelable(StepDelayMs);
            IntPtr confirmBtn = FindChildButtonByPredicate(confirmDlg, IsConfirmButtonCaption);
            if (confirmBtn != IntPtr.Zero)
                ErpWin32Driver.ClickControlCenter(confirmBtn);
            else
                ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);

            bool dlgClosed = WaitUntil(8000, delegate
            {
                CheckCancelOrThrow();
                EnsureNoUnexpectedPopup("trong quá trình Xác nhận đơn hàng");
                return FindFirstProcessPopup("TDSConfirmDateForm") == IntPtr.Zero;
            });
            if (!dlgClosed)
            {
                throw new InvalidOperationException("Hộp thoại Xác nhận Ngày ĐĐH không tự đóng sau khi bấm Xác nhận.");
            }

            // Wait up to 800ms for TfrmLoadingForm (+170ms in ui_events.jsonl) or an immediate post-confirm popup to appear
            WaitUntil(800, delegate
            {
                CheckCancelOrThrow();
                return FindFirstProcessPopup("TfrmLoadingForm") != IntPtr.Zero ||
                       FindFirstProcessPopup("TMessageForm") != IntPtr.Zero;
            });

            WaitForLoadingFormToClose(15000);
            SleepCancelable(Math.Max(160, StepDelayMs));
            EnsureNoUnexpectedPopup("sau khi Xác nhận đơn hàng");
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
            IntPtr parkedEditor = IntPtr.Zero;
            Stopwatch parkedSince = null;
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
                int rawDx = r.Left - gridLeftScreenX;
                if (!IsEditorDxInColumn(rawDx, minDx, maxDx))
                {
                    parkedEditor = IntPtr.Zero;
                    parkedSince = null;
                    return false;
                }

                if (IsParkedInplaceEditorDx(rawDx))
                {
                    // Correct column, but DevExpress has not positioned it on screen yet: give it a moment, then accept it
                    if (parkedEditor != focus || parkedSince == null)
                    {
                        parkedEditor = focus;
                        parkedSince = Stopwatch.StartNew();
                    }
                    if (parkedSince.ElapsedMilliseconds < ParkedEditorAcceptAfterMs) return false;
                }

                matched = focus;
                return true;
            });

            if (!ok || matched == IntPtr.Zero)
            {
                IntPtr actualFocus = ErpWin32Driver.GetFocusedControl(_formHwnd);
                NativeWin32.RECT ar;
                NativeWin32.GetWindowRect(actualFocus, out ar);
                int rawDx = ar.Left - gridLeftScreenX;
                if (actualFocus != IntPtr.Zero
                    && ErpWin32Driver.GetClass(actualFocus) == "TcxCustomInnerTextEdit"
                    && IsEditorDxInColumn(rawDx, minDx, maxDx))
                {
                    return actualFocus;
                }
                throw new InvalidOperationException(string.Format(
                    "Con trỏ trên lưới COPI06 không nằm đúng cột [{0}] (focus={1}, dx={2}, dx quy đổi={3}). Đã dừng ngay để tránh nhập lệch cột!",
                    columnLabel, ErpWin32Driver.GetClass(actualFocus), rawDx, NormalizeGridEditorDx(rawDx)));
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
                SleepCancelable(40);
                ErpWin32Driver.ClickControlCenter(okBtn.Hwnd);
                bool closed = WaitUntil(2000, delegate
                {
                    CheckCancelOrThrow();
                    return FindFirstProcessPopup("TMessageForm") == IntPtr.Zero;
                });
                if (!closed)
                {
                    NativeWin32.SetForegroundWindow(msgForm);
                    SleepCancelable(25);
                    ErpWin32Driver.SendVirtualKey(NativeWin32.VK_RETURN);
                    closed = WaitUntil(1500, delegate
                    {
                        CheckCancelOrThrow();
                        return FindFirstProcessPopup("TMessageForm") == IntPtr.Zero;
                    });
                    if (!closed)
                    {
                        throw new InvalidOperationException("Không đóng được hộp thoại cảnh báo trùng PO (W-100069).");
                    }
                }
                return true;
            }

            throw new InvalidOperationException("ERP hiện hộp thoại thông báo/lỗi sau khi nhập Mã ĐĐH của KH. Vui lòng kiểm tra thông báo trên màn hình ERP!");
        }

        private void EnsureNoUnexpectedPopup(string contextStep)
        {
            IntPtr msgForm = FindFirstProcessPopup("TMessageForm");
            if (msgForm == IntPtr.Zero)
            {
                msgForm = FindFirstProcessPopup("#32770");
            }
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

        private static IntPtr FindChildButtonByPredicate(IntPtr dlgHwnd, Func<string, bool> matchCaption)
        {
            List<ControlSnapshot> children = ErpWin32Driver.SnapshotVisibleChildren(dlgHwnd);
            foreach (ControlSnapshot c in children)
            {
                if (c.Text != null && matchCaption != null && matchCaption(c.Text))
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
