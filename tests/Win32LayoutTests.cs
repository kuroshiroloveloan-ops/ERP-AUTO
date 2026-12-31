using System;
using System.Collections.Generic;
using System.Windows.Forms;
using DigiFlowErp.Modules.Copi06;
using DigiFlowErp.Win32;

namespace DigiFlowErp.Tests
{
    public class Win32LayoutTests
    {
        [Fact]
        public void Copi06FormMap_ResolvesAllControlsInBothUnmaximizedAndMaximizedRecordedSnapshots()
        {
            // Snapshot 1: Maximized TfrmCopi06 (1374x736) from real recorded forms_dump.jsonl line 10
            var maxControls = new List<ControlSnapshot>
            {
                new ControlSnapshot(396822, 331356, "TStatusBar", "Insert", 4, 714, 1366, 18),
                new ControlSnapshot(69324, 69322, "TdxRibbonGroupBarControl", "編輯", 4, 64, 144, 92),
                new ControlSnapshot(69346, 69322, "TdxRibbonGroupBarControl", "儲存", 486, 64, 93, 92),
                new ControlSnapshot(69362, 69322, "TdxRibbonGroupBarControl", "校驗", 579, 64, 158, 92),

                // Top header TPanel
                new ControlSnapshot(69478, 69476, "TPanel", "", 41, 152, 1292, 78),
                new ControlSnapshot(69486, 69478, "TFDBEdit", "2201", 126, 156, 60, 21),
                new ControlSnapshot(69480, 69478, "TFDBEdit", "20261223002", 126, 180, 99, 21),
                new ControlSnapshot(69482, 69478, "TFDBEdit", "2026/12/23", 371, 156, 89, 21),
                new ControlSnapshot(69484, 69478, "TFDBEdit", "YW01", 371, 180, 89, 21),

                // Middle tabs
                new ControlSnapshot(396854, 134868, "TcxPageControl", "", 41, 237, 1292, 175),
                new ControlSnapshot(69436, 396854, "TcxTabSheet", "DL GD (1)", 41, 259, 1292, 153),
                new ControlSnapshot(69438, 69436, "TFDBEdit", "", 159, 262, 100, 21),
                new ControlSnapshot(69444, 69436, "TFDBEdit", "MRP-26-16828", 159, 382, 174, 21),
                new ControlSnapshot(69446, 69436, "TFDBEdit", "", 490, 383, 336, 21),

                // Detail grid
                new ControlSnapshot(69428, 69420, "TcxGridSite", "", 41, 419, 1292, 166),

                // Bottom totals TPanel
                new ControlSnapshot(331344, 331346, "TPanel", "", 41, 592, 1292, 85),
                new ControlSnapshot(134848, 331344, "TFDBEdit", "230,710.2", 120, 597, 180, 21),
                new ControlSnapshot(69406, 331344, "TFDBEdit", "520,000", 471, 597, 115, 21),
                new ControlSnapshot(69412, 331344, "TFDBEdit", "33,524", 742, 597, 82, 21)
            };

            Copi06FormMap mapMax = Copi06FormMap.Resolve(new IntPtr(331356), maxControls);
            Assert.True(mapMax.IsComplete(), "Maximized form map complete");
            Assert.Equal(new IntPtr(69486), mapMax.LoaiDdhEdit, "LoaiDdhEdit");
            Assert.Equal(new IntPtr(69480), mapMax.MaDdhEdit, "MaDdhEdit");
            Assert.Equal(new IntPtr(69482), mapMax.NgayCtEdit, "NgayCtEdit");
            Assert.Equal(new IntPtr(69484), mapMax.MaKhEdit, "MaKhEdit");
            Assert.Equal(new IntPtr(69444), mapMax.MaDdhKhEdit, "MaDdhKhEdit");
            Assert.Equal(new IntPtr(69428), mapMax.DetailGridSite, "DetailGridSite");
            Assert.Equal(new IntPtr(69406), mapMax.TongSlEdit, "TongSlEdit");
            Assert.Equal(new IntPtr(69412), mapMax.TongSlDongGoiEdit, "TongSlDongGoiEdit");
            Assert.Equal(new IntPtr(134848), mapMax.SoTienDdhEdit, "SoTienDdhEdit");

            // Snapshot 2: Unmaximized TfrmCopi06 (1016x660) from forms_dump.jsonl line 5
            var unmaxControls = new List<ControlSnapshot>
            {
                new ControlSnapshot(396822, 331356, "TStatusBar", "Browse", 1, 641, 1014, 18),
                new ControlSnapshot(69324, 69322, "TdxRibbonGroupBarControl", "編輯", 1, 60, 144, 92),
                new ControlSnapshot(69346, 69322, "TdxRibbonGroupBarControl", "儲存", 483, 60, 80, 92),
                new ControlSnapshot(69362, 69322, "TdxRibbonGroupBarControl", "校驗", 563, 60, 126, 92),

                new ControlSnapshot(69478, 69476, "TPanel", "", 38, 148, 969, 78),
                new ControlSnapshot(69486, 69478, "TFDBEdit", "", 123, 152, 60, 21),
                new ControlSnapshot(69480, 69478, "TFDBEdit", "", 123, 176, 99, 21),
                new ControlSnapshot(69482, 69478, "TFDBEdit", "", 368, 152, 89, 21),
                new ControlSnapshot(69484, 69478, "TFDBEdit", "", 368, 176, 89, 21),

                new ControlSnapshot(396854, 134868, "TcxPageControl", "", 38, 233, 969, 175),
                new ControlSnapshot(69436, 396854, "TcxTabSheet", "DL GD (1)", 38, 255, 969, 153),
                new ControlSnapshot(69444, 69436, "TFDBEdit", "", 156, 378, 174, 21),

                new ControlSnapshot(69428, 69420, "TcxGridSite", "", 38, 415, 969, 126),

                new ControlSnapshot(331344, 331346, "TPanel", "", 38, 548, 969, 85),
                new ControlSnapshot(134848, 331344, "TFDBEdit", "0", 117, 553, 180, 21),
                new ControlSnapshot(69406, 331344, "TFDBEdit", "0", 468, 553, 115, 21),
                new ControlSnapshot(69412, 331344, "TFDBEdit", "0", 739, 553, 82, 21)
            };

            Copi06FormMap mapUnmax = Copi06FormMap.Resolve(new IntPtr(331356), unmaxControls);
            Assert.True(mapUnmax.IsComplete(), "Unmaximized form map complete");
            Assert.Equal(new IntPtr(69486), mapUnmax.LoaiDdhEdit, "Unmax LoaiDdhEdit");
            Assert.Equal(new IntPtr(69444), mapUnmax.MaDdhKhEdit, "Unmax MaDdhKhEdit");
            Assert.Equal(new IntPtr(69406), mapUnmax.TongSlEdit, "Unmax TongSlEdit");

            // Snapshot 3: Colleague ERP profile using Simplified Chinese ribbon/tab captions ("编辑", "保存", "校验", "交易资料(一)")
            var simplifiedControls = new List<ControlSnapshot>(unmaxControls);
            simplifiedControls[1] = new ControlSnapshot(69324, 69322, "TdxRibbonGroupBarControl", "编辑", 1, 60, 144, 92);
            simplifiedControls[2] = new ControlSnapshot(69346, 69322, "TdxRibbonGroupBarControl", "保存", 483, 60, 80, 92);
            simplifiedControls[3] = new ControlSnapshot(69362, 69322, "TdxRibbonGroupBarControl", "校验", 563, 60, 126, 92);
            simplifiedControls[10] = new ControlSnapshot(69436, 396854, "TcxTabSheet", "交易资料(一)", 38, 255, 969, 153);
            Copi06FormMap mapSimplified = Copi06FormMap.Resolve(new IntPtr(331356), simplifiedControls);
            Assert.True(mapSimplified.IsComplete(), "Simplified Chinese ERP profile resolves 100% of COPI06 controls");
        }

        [Fact]
        public void ErpWin32Driver_ReplaceEditTextAndReadBack_WorksOnLiveWin32EditHandle()
        {
            using (var form = new Form())
            using (var tb = new TextBox())
            {
                tb.Text = "OLD_VALUE";
                form.Controls.Add(tb);
                IntPtr formHandle = form.Handle;
                IntPtr tbHandle = tb.Handle;
                Assert.True(formHandle != IntPtr.Zero && tbHandle != IntPtr.Zero, "Handles created");

                ErpWin32Driver.ReplaceEditControlTextDirect(tbHandle, "4-TYF5047-A/VI");
                string readBack = ErpWin32Driver.SafeGetText(tbHandle);
                Assert.Equal("4-TYF5047-A/VI", readBack, "Win32 EM_REPLACESEL + WM_GETTEXT exact match");
            }

            int expectedInputSize = IntPtr.Size == 8 ? 40 : 28;
            int actualInputSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeWin32.INPUT));
            Assert.Equal(expectedInputSize, actualInputSize, "Win32 INPUT struct size matches OS architecture (40 bytes on x64)");
        }

        [Fact]
        public void Copi06Win32Helpers_F2PopupReadinessOrderNoRegenerationAndCancelableSleep_WorkDeterministically()
        {
            // 1. F2 popup readiness: empty initial shell (forms_dump.jsonl line 7) must NOT be ready; populated shell (line 8) MUST be ready
            var emptyF2Children = new List<ControlSnapshot>();
            Assert.False(Copi06Win32Adapter.IsF2LookupPopupReady(emptyF2Children), "Empty TfrmF2Window at t=143.37 is NOT ready yet");

            var populatedF2Children = new List<ControlSnapshot>
            {
                new ControlSnapshot(69750, 69748, "TBitBtn", "Đồng ý", 214, 416, 75, 28),
                new ControlSnapshot(69720, 69712, "TcxGridSite", "", 2, 61, 614, 323)
            };
            Assert.True(Copi06Win32Adapter.IsF2LookupPopupReady(populatedF2Children), "Populated TfrmF2Window at t=143.56 IS ready");

            // 2. Stale Mã ĐĐH detection when Ngày CT changes from 2026/12/25 -> 2026/12/23
            Assert.False(
                Copi06Win32Adapter.IsGeneratedOrderNoUpdated("20261225001", "20261225001", "2026/12/25", "2026/12/23"),
                "Stale 20261225001 before Ngày CT sequence update must NOT be accepted immediately");
            Assert.True(
                Copi06Win32Adapter.IsGeneratedOrderNoUpdated("20261223002", "20261225001", "2026/12/25", "2026/12/23"),
                "Updated 20261223002 matching 2026/12/23 IS accepted");

            // 3. Cancelable sleep aborts within < 90ms even when requested sleep is 500ms
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Assert.Throws<OperationCanceledException>(delegate
            {
                Copi06Win32Adapter.SleepWithCancelCheck(500, delegate
                {
                    if (sw.ElapsedMilliseconds >= 20)
                        throw new OperationCanceledException("Stop");
                });
            }, "SleepWithCancelCheck aborts mid-sleep");
            Assert.True(sw.ElapsedMilliseconds < 120, "Aborted within < 120ms instead of waiting 500ms");
        }

        [Fact]
        public void Copi06UnitEnforcement_HandlesDirectEntryF2RowFallbackPricingUnitCorrectionAndHardReadBackStop()
        {
            // Scenario A: Already matches expected unit ("KG" on ĐV tính giá) -> 0 direct writes, 0 F2 lookups
            int directCalls = 0;
            int f2Calls = 0;
            string resA = Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                "KG", "KG", "ĐV tính giá", "4-769311",
                delegate { directCalls++; return "KG"; },
                delegate(int rowIdx) { f2Calls++; return "KG"; });
            Assert.Equal("KG", resA, "Already matching unit returns immediately");
            Assert.Equal(0, directCalls, "Zero direct writes when unit already matches");
            Assert.Equal(0, f2Calls, "Zero F2 lookups when unit already matches");

            // Scenario B: Starts as "KG", direct typing "PCS" + Enter commits and reads back "PCS"
            directCalls = 0;
            f2Calls = 0;
            string resB = Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                "KG", "PCS", "Đơn vị", "4-769311",
                delegate { directCalls++; return "PCS"; },
                delegate(int rowIdx) { f2Calls++; return "PCS"; });
            Assert.Equal("PCS", resB, "Direct entry verified PCS");
            Assert.Equal(1, directCalls, "1 direct write");
            Assert.Equal(0, f2Calls, "No F2 popup needed when direct entry verified");

            // Scenario C: Direct typing stays "KG", F2 Row 0 is ALSO "KG", F2 Row 1 (VK_DOWN -> PCS) commits and reads back "PCS"
            var triedRows = new List<int>();
            string resC = Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                "KG", "PCS", "Đơn vị", "4-769311",
                delegate { return "KG"; },
                delegate(int rowIdx)
                {
                    triedRows.Add(rowIdx);
                    return rowIdx == 0 ? "KG" : "PCS";
                });
            Assert.Equal("PCS", resC, "Fell back to F2 Row 1 when Row 0 was KG");
            Assert.Equal(2, triedRows.Count, "Tried F2 Row 0 then Row 1");
            Assert.Equal(0, triedRows[0], "First F2 attempt was Row 0");
            Assert.Equal(1, triedRows[1], "Second F2 attempt stepped down to Row 1");

            // Scenario D: ĐV tính giá deviated to "PCS" -> corrected back to "KG"
            string resD = Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                "PCS", "KG", "ĐV tính giá", "4-721527",
                delegate { return "PCS"; },
                delegate(int rowIdx) { return rowIdx == 0 ? "KG" : "PCS"; });
            Assert.Equal("KG", resD, "Deviated ĐV tính giá corrected back to KG");

            // Scenario E: Direct typing rejected with uncommitted "" -> falls back to F2 Row 2 (3rd unit in list)
            string resE = Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                "KG", "PCS", "Đơn vị", "4-769311",
                delegate { return ""; },
                delegate(int rowIdx) { return rowIdx == 2 ? "PCS" : "KG"; });
            Assert.Equal("PCS", resE, "Uncommitted direct buffer falls back through F2 rows up to Row 2/3");

            // Scenario F: Item lacks PCS conversion in ERP (all attempts still read back "KG") -> MUST throw safety stop!
            Assert.Throws<InvalidOperationException>(delegate
            {
                Copi06Win32Adapter.EnforceUnitValueWithReadBack(
                    "KG", "PCS", "Đơn vị", "4-999999",
                    delegate { return "KG"; },
                    delegate(int rowIdx) { return "KG"; });
            }, "Must stop safely before saving if unit read-back still mismatches");
        }

        [Fact]
        public void Copi06GridEditorColumnMatch_AcceptsDevExpressParkedEditorOffsetByInvisibleCoordinate()
        {
            // Real failure 29.Dec (row 5, PIONEER TPV): Mã SP in-place editor was parked by DevExpress at
            // cellLeft + cxInvisibleCoordinate (-30000) -> raw dx = 108 - 30000 = -29892, while it already held "4-TYC6035-A".
            Assert.True(Copi06Win32Adapter.IsParkedInplaceEditorDx(-29892), "dx=-29892 is a DevExpress parked (not yet positioned) editor");
            Assert.False(Copi06Win32Adapter.IsParkedInplaceEditorDx(108), "dx=108 is a normal visible editor");
            Assert.False(Copi06Win32Adapter.IsParkedInplaceEditorDx(-40), "Small negative dx (horizontally scrolled) is NOT parked");

            Assert.Equal(108, Copi06Win32Adapter.NormalizeGridEditorDx(-29892), "Parked dx normalizes back to real column offset 108");
            Assert.Equal(248, Copi06Win32Adapter.NormalizeGridEditorDx(248), "Visible dx stays unchanged");

            Assert.True(Copi06Win32Adapter.IsEditorDxInColumn(-29892, 60, 205), "Parked Mã SP editor is recognised as column [Mã SP]");
            Assert.True(Copi06Win32Adapter.IsEditorDxInColumn(108, 60, 205), "Visible Mã SP editor is column [Mã SP]");
            Assert.False(Copi06Win32Adapter.IsEditorDxInColumn(-29752, 60, 205), "Parked SL đơn đặt editor (248-30000) must NOT match [Mã SP]");
            Assert.False(Copi06Win32Adapter.IsEditorDxInColumn(248, 60, 205), "Visible SL đơn đặt editor must NOT match [Mã SP]");
            Assert.True(Copi06Win32Adapter.IsEditorDxInColumn(-29752, 206, 345), "Parked SL đơn đặt editor matches [SL đơn đặt]");
        }

        [Fact]
        public void Copi06GridEditorResolution_RecoversUnfocusedVisibleEditorAndTracksScrolledRowY()
        {
            // Real failure 31.Dec (Row 12/12 of ESTEC EVS PO 30009-88 at Speed=Nhanh):
            // Grid rect = (37, 415, 1329, 581). VK_DOWN scrolled grid and appended Row 0012 at y=538..553.
            // Starter char '4' opened TcxCustomInnerTextEdit (hwnd=1446474) at screen x=145 (RelX=dx=108 relative to DetailGridSite, column Mã SP),
            // while Win32 GetGUIThreadInfo.hwndFocus bounced back to TcxGridSite (hwnd=69982, dx=0).
            var gridSiteChildren = new List<ControlSnapshot>
            {
                new ControlSnapshot(1380936, 69982, "TcxButtonEdit", "", 107, 122, 137, 17),
                new ControlSnapshot(1446474, 1380936, "TcxCustomInnerTextEdit", "4", 108, 123, 119, 15)
            };

            bool needsFocusClick;
            IntPtr resolved = Copi06Win32Adapter.ResolveGridEditorCandidate(
                new IntPtr(69982), "TcxGridSite", 0,
                gridSiteChildren, 60, 205,
                out needsFocusClick);
            Assert.Equal(new IntPtr(1446474), resolved, "Finds visible TcxCustomInnerTextEdit inside [Mã SP] even when hwndFocus is TcxGridSite");
            Assert.True(needsFocusClick, "Flags unfocused visible TcxCustomInnerTextEdit for focus click before typing/Enter");

            // Must NOT match when looking for [SL đơn đặt] (206..345) while visible editor is still in [Mã SP] (dx=108)
            bool needsFocusWrongCol;
            IntPtr wrongCol = Copi06Win32Adapter.ResolveGridEditorCandidate(
                new IntPtr(69982), "TcxGridSite", 0,
                gridSiteChildren, 206, 345,
                out needsFocusWrongCol);
            Assert.Equal(IntPtr.Zero, wrongCol, "Never mistakes Mã SP editor (dx=108) for SL đơn đặt [206..345]");

            // Already focused & on-screen in target column -> zero extra click needed
            bool needsFocusAlreadyFocused;
            IntPtr direct = Copi06Win32Adapter.ResolveGridEditorCandidate(
                new IntPtr(1446474), "TcxCustomInnerTextEdit", 108,
                gridSiteChildren, 60, 205,
                out needsFocusAlreadyFocused);
            Assert.Equal(new IntPtr(1446474), direct, "Returns focused on-screen editor directly");
            Assert.False(needsFocusAlreadyFocused, "No focus click needed when editor already has focus on screen");

            // Starter character helper only sends 1 char so TcxGridSite never swallows suffix "-797270"
            Assert.Equal("4", Copi06Win32Adapter.BuildStarterCharForGridCell("4-797270"), "Single starter character extracted");

            // Scrolled row Y tracking across 118-line Foster FVB order on grid rect Top=415, Bottom=581:
            int y0 = Copi06Win32Adapter.ComputeTargetRowCenterScreenY(0, 0, 415, 581);
            Assert.Equal(445, y0, "Row 1 center Y = 445");
            int y4 = Copi06Win32Adapter.ComputeTargetRowCenterScreenY(4, 505, 415, 581);
            Assert.Equal(525, y4, "Row 5 center Y = 525 (matches Dec 29 518..533)");
            int y5 = Copi06Win32Adapter.ComputeTargetRowCenterScreenY(5, 525, 415, 581);
            Assert.Equal(545, y5, "Row 6 center Y = 545 (matches Dec 31 bottom visible row 538..553)");
            int y11 = Copi06Win32Adapter.ComputeTargetRowCenterScreenY(11, 545, 415, 581);
            Assert.Equal(545, y11, "Row 12..118 stays clamped at bottom visible row 545 after vertical scroll");
        }

        [Fact]
        public void Copi06FooterTotalsReader_RetriesTransientEmptyOrZeroCrossProcessReadUnderHeavyGdiLoad()
        {
            // Real failure 31.Dec 14:30:12 during 30fps ffmpeg gdigrab screen recording:
            // Line 12/12 posted Tổng SL = 38,380, then 1 tick later SendMessageTimeout(80ms) timed out while ERP
            // repainted row 0013 and cross-process GetWindowText returned "" -> parsed as 0!
            int attempts = 0;
            Copi06FooterTotals totals = Copi06Win32Adapter.ReadSettledFooterTotals(
                delegate
                {
                    attempts++;
                    return attempts < 3 ? "" : "38,380";
                },
                delegate { return "3,601.705"; },
                delegate { return "13,234.2526"; },
                1500);

            Assert.Equal(38380m, totals.TotalQuantity, "Recovered real Tổng SL 38,380 after transient empty WM_GETTEXT ticks");
            Assert.Equal(3601.705m, totals.TotalPackageWeightKg, "Parsed Tổng SL đóng gói");
            Assert.Equal(13234.2526m, totals.TotalAmount, "Parsed Số tiền ĐĐH");
            Assert.True(attempts >= 3, "Polled until non-empty positive total returned");
        }
    }
}
