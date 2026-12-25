# Vonmax ERP Automator (COPI06) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a standalone offline Windows `.exe` application (`VonmaxErpAutomator.exe`) that reads VONMAX daily customer order `.xlsx` files, groups and validates orders, automates Digiwin Workflow ERP iGP `COPI06` via Win32 `HWND` controls with live read-back verification, and exports/writes back generated `Mã ĐĐH` codes inside an extensible multi-module architecture ready for `COPI08`.

**Architecture:** Compiled directly with Windows built-in `.NET Framework 4.8` C# 5 compiler (`csc.exe`) with zero external dependencies. Core layers are cleanly separated into: (1) OpenXML `.xlsx` non-locking reader & atomic cell writer (`XlsxWorkbook`), (2) extensible `IErpModule` + persistent config & CSV audit log, (3) `COPI06` parser/validator/grouper and testable `Copi06AutomationRunner` over `ICopi06UiAdapter`, and (4) reusable Digiwin `LeaderWorkCenter` Win32 driver (`ErpWin32Driver` + `Copi06Win32Adapter`) and tabbed WinForms UI (`MainForm`).

**Tech Stack:** C# 5 / `.NET Framework 4.8` (`csc.exe`), WinForms (`System.Windows.Forms`, `System.Drawing`), OpenXML ZIP/XML (`System.IO.Compression`, `System.Xml.Linq`), JSON (`System.Web.Extensions`), Win32 User32 P/Invoke.

**Spec:** `C:\Users\VONMAX-KDPC03\.gemini\antigravity\scratch\VonmaxErpAutomator\docs\specs\2026-12-25-copi06-automator-design.md`

## Global Constraints

- Must compile cleanly with `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (C# 5 language level: no `$""` string interpolation, no `?.` null-conditional operator, no auto-property initializers, no inline `out var`).
- Zero external NuGet packages or third-party runtimes required.
- Must open `.xlsx` files using `FileShare.ReadWrite` so files currently open in WPS Office or Excel can be read without locking errors.
- Default `COPI06` parameters: `Loại ĐĐH = "2201"`, `Mã KH = "YW01"`, `ItemPrefix = "4-"`, `TargetUnit = "PCS"`, `AutoConfirmAfterSave = false`.
- Must never save an order in `COPI06` if ERP `Tổng SL` disagrees with the sum of selected `QuantityPcs` or if an unexpected `TMessageForm` error dialog appears.
- Must support emergency stop via `ESC` or `F12` within `< 100ms`.
- Do not write files automatically to the user's `Desktop`; provide an explicit user-triggered button to create the Desktop shortcut.

## Review Focus

1. **WPS Office file lock during `.xlsx` read and write-back:** Reading must succeed even when WPS holds the file open; write-back when locked must fail gracefully without corrupting the file, keeping generated `Mã ĐĐH` safe in memory, CSV audit history, and Clipboard copy.
2. **Worksheet resolution in `.xlsx` when sheet name/Id != physical `sheet1.xml`:** Must resolve `xl/workbook.xml` `r:id` through `xl/_rels/workbook.xml.rels` rather than hardcoding `xl/worksheets/sheet1.xml`.
3. **Vietnamese IME (`EVKey`) interference & Delphi `YYYY/MM/DD` date edit masks:** Text input must verify `WM_GETTEXT` read-back (falling back to `EM_SETSEL` + `EM_REPLACESEL` immune to Telex hooks), and dates must enter 8 digits `yyyyMMdd` and verify `yyyy/MM/dd`.
4. **Mixed date & number formats in real VONMAX Excel sheets:** Must parse Excel serial OADates (`46379`), formatted text dates (`23-Dec-26`, `2-Feb-27`, `2026/12/23`), formatted quantities (`" 358,000 "`), and pre-prefixed item codes (`4-608642` -> stays `4-608642`, not `4-4-608642`).
5. **Unexpected ERP popups vs expected duplicate PO warning (`W-100069`):** `TMessageForm` with `OK` + `Cancel` immediately after `Mã ĐĐH của KH` clicks `OK`, whereas any error popup (`OK`-only `TMessageForm`) or failure to advance grid focus aborts the run before clicking `Vị trí lưu`.

---

### Task 1: Project Scaffold, Build System, Test Harness, Config & Audit History

**Files:**
- Create: `build.ps1`
- Create: `tests/TestRunner.cs`
- Create: `tests/CoreTests.cs`
- Create: `src/Core/AppConfig.cs`
- Create: `src/Core/AuditHistoryLogger.cs`
- Create: `src/Core/IErpModule.cs`

**Interfaces:**
- Produces:
  - `VonmaxErp.Core.AppConfig` (`DefaultOrderType`, `DefaultCustomerCode`, `ItemPrefix`, `TargetUnit`, `AutoConfirmAfterSave`, `SpeedProfile`, `DefaultOrdersFolder`, `Load(string path)`, `Save(string path)`)
  - `VonmaxErp.Core.AuditHistoryEntry` & `AuditHistoryLogger.Append(string logDir, AuditHistoryEntry entry)`
  - `VonmaxErp.Core.IErpModule` (`string ModuleCode`, `string DisplayName`, `bool IsReady`, `System.Windows.Forms.Control CreateView(AppConfig config, Action<string> log)`)

- [ ] **Step 1: Write `build.ps1`, `tests/TestRunner.cs`, and failing `tests/CoreTests.cs`**
- [ ] **Step 2: Run `build.ps1 -Test` and verify compilation/test fails as expected (RED)**
- [ ] **Step 3: Implement `AppConfig.cs`, `AuditHistoryLogger.cs`, and `IErpModule.cs` (C# 5)**
- [ ] **Step 4: Run `build.ps1 -Test` and verify all Core tests pass (GREEN)**
- [ ] **Step 5: Commit Task 1**

---

### Task 2: Non-Locking OpenXML `.xlsx` Reader & Safe Atomic Cell Writer

**Files:**
- Create: `tests/XlsxWorkbookTests.cs`
- Create: `src/Excel/XlsxWorkbook.cs`

**Interfaces:**
- Produces:
  - `VonmaxErp.Excel.XlsxSheetData` (`string Name`, `int MaxRow`, `string GetCellText(int row, int col)`, `double? GetCellNumeric(int row, int col)`)
  - `VonmaxErp.Excel.XlsxCellUpdate` (`int Row`, `int Col`, `string Value`)
  - `VonmaxErp.Excel.XlsxWorkbook` (`static List<string> GetSheetNames(string path)`, `static XlsxSheetData ReadSheet(string path, string sheetName)`, `static void WriteCells(string path, string sheetName, IEnumerable<XlsxCellUpdate> updates)`)

- [ ] **Step 1: Write failing `tests/XlsxWorkbookTests.cs`** testing: (a) reading while file is locked with `FileShare.Read` / `FileShare.ReadWrite` by another stream, (b) resolving non-default `r:id` worksheet paths and multi-run sharedStrings, (c) reading real `Đơn hàng của khách hàng 23.Dec.xlsx`, and (d) writing `L5`/`M5` back into a copy while preserving existing cells and styles, plus throwing a clear `IOException` when write-locked.
- [ ] **Step 2: Run `build.ps1 -Test` to confirm RED failure**
- [ ] **Step 3: Implement `src/Excel/XlsxWorkbook.cs`**
- [ ] **Step 4: Run `build.ps1 -Test` to confirm GREEN pass**
- [ ] **Step 5: Commit Task 2**

---

### Task 3: `COPI06` Excel Order Parser, Smart Pre-Flight Validator, Grouper & Clipboard Exporter

**Files:**
- Create: `tests/Copi06OrderParserTests.cs`
- Create: `src/Modules/Copi06/Copi06Models.cs`
- Create: `src/Modules/Copi06/Copi06OrderParser.cs`

**Interfaces:**
- Consumes: `VonmaxErp.Excel.XlsxSheetData`, `VonmaxErp.Core.AppConfig`
- Produces:
  - `VonmaxErp.Modules.Copi06.Copi06OrderLine` (`int ExcelRow`, `DateTime OrderDate`, `string OrderDateErp`, `string CustomerPo`, `string RawItemCode`, `string ErpItemCode`, `string CustomerName`, `decimal QuantityPcs`, `decimal? ExpectedWeightKg`, `DateTime DeliveryDate`, `string DeliveryDateErp`, `string ExistingOrderType`, `string ExistingErpOrderNo`, `bool Selected`, `string ValidationWarning`, `string AssignedOrderType`, `string AssignedErpOrderNo`, `string RunStatus`)
  - `VonmaxErp.Modules.Copi06.Copi06OrderBatch` (`string OrderType`, `string CustomerCode`, `string OrderDateErp`, `string CustomerPo`, `List<Copi06OrderLine> Lines`, `decimal TotalQuantityPcs`, `decimal TotalExpectedWeightKg`)
  - `VonmaxErp.Modules.Copi06.Copi06OrderParser` (`ParseSheet(XlsxSheetData sheet, AppConfig config)`, `BuildBatches(IEnumerable<Copi06OrderLine> lines, AppConfig config)`, `BuildColumnsLMClipboardText(IEnumerable<Copi06OrderLine> allLines, string defaultOrderType)`)

- [ ] **Step 1: Write failing `tests/Copi06OrderParserTests.cs`** covering OADates + text dates (`23-Dec-26`, `2-Feb-27`), `4-` prefix deduplication, auto-unchecking rows that already have `ExistingErpOrderNo`, multi-PO grouping on real `19.Dec.xlsx` / `22.Dec.xlsx` structures, validation warnings (`DeliveryDate < OrderDate`, `QuantityPcs <= 0`), and `L..M` tab-separated clipboard output.
- [ ] **Step 2: Run `build.ps1 -Test` to confirm RED failure**
- [ ] **Step 3: Implement `Copi06Models.cs` and `Copi06OrderParser.cs`**
- [ ] **Step 4: Run `build.ps1 -Test` to confirm GREEN pass**
- [ ] **Step 5: Commit Task 3**

---

### Task 4: `COPI06` State-Machine Automation Runner (`ICopi06UiAdapter`)

**Files:**
- Create: `tests/Copi06AutomationRunnerTests.cs`
- Create: `src/Modules/Copi06/ICopi06UiAdapter.cs`
- Create: `src/Modules/Copi06/Copi06AutomationRunner.cs`

**Interfaces:**
- Consumes: `Copi06OrderBatch`, `Copi06OrderLine`, `AppConfig`, `AuditHistoryLogger`
- Produces:
  - `VonmaxErp.Modules.Copi06.ICopi06UiAdapter` (window connection check, status bar read, click Add/Save/Confirm, header field entry + read-back of `Mã ĐĐH`, duplicate PO `W-100069` dialog handling vs unexpected dialog detection, grid row entry with `KG -> PCS` F2 conversion, post row + read ERP `Tổng SL` / `Tổng SL đóng gói` / `Số tiền ĐĐH`, confirm date dialog)
  - `VonmaxErp.Modules.Copi06.Copi06BatchResult` (`bool Success`, `string GeneratedErpOrderNo`, `decimal ErpTotalQty`, `decimal ErpTotalWeightKg`, `decimal ErpTotalAmount`, `string ErrorMessage`)
  - `VonmaxErp.Modules.Copi06.Copi06AutomationRunner` (`RunBatches(...)`)

- [ ] **Step 1: Write failing `tests/Copi06AutomationRunnerTests.cs`** testing: (a) full happy path with 2 lines + duplicate PO `W-100069` auto-OK + `KG -> PCS` + `Tổng SL` match + Save-only vs Save+Confirm, (b) **abort before Save when ERP `Tổng SL` mismatches Excel sum**, (c) **abort immediately on unexpected ERP error popup**, and (d) **immediate stop when cancellation/ESC/F12 triggers mid-row**.
- [ ] **Step 2: Run `build.ps1 -Test` to confirm RED failure**
- [ ] **Step 3: Implement `ICopi06UiAdapter.cs` and `Copi06AutomationRunner.cs`**
- [ ] **Step 4: Run `build.ps1 -Test` to confirm GREEN pass**
- [ ] **Step 5: Commit Task 4**

---

### Task 5: Reusable Digiwin Win32 Driver (`ErpWin32Driver`) & `Copi06Win32Adapter`

**Files:**
- Create: `tests/Win32LayoutTests.cs`
- Create: `src/Win32/NativeWin32.cs`
- Create: `src/Win32/ErpWin32Driver.cs`
- Create: `src/Modules/Copi06/Copi06Win32Adapter.cs`

**Interfaces:**
- Consumes: `ICopi06UiAdapter`, `AppConfig`
- Produces:
  - `VonmaxErp.Win32.ControlSnapshot` & `Copi06FormMap` (pure layout matcher tested directly against the real recorded control snapshots from `forms_dump.jsonl` — both unmaximized `1016x660` and maximized `1374x736`!)
  - `VonmaxErp.Win32.ErpWin32Driver` (reusable across `COPI06`, `COPI08`, etc.: `FindForm`, `EnumControls`, `SafeGetText`, `GetFocusedHwnd`, `ClickRelative`, `SetEditTextVerified` immune to EVKey via `WM_GETTEXT` verification + `EM_REPLACESEL` fallback, `SendMaskedDateDigitsVerified`, `IsEmergencyStopPressed`)
  - `VonmaxErp.Modules.Copi06.Copi06Win32Adapter : ICopi06UiAdapter`

- [ ] **Step 1: Write failing `tests/Win32LayoutTests.cs`** feeding the exact recorded `TfrmCopi06` control coordinates (both `1016x660` and `1374x736` from `forms_dump.jsonl`) into `Copi06FormMap.Resolve(...)` and asserting every single `HWND` (`Loại ĐĐH`, `Mã ĐĐH`, `Ngày CT`, `Mã KH`, `Mã ĐĐH của KH`, `TcxGridSite`, `Tổng SL`, `Tổng SL đóng gói`, `Số tiền ĐĐH`, `TStatusBar`, Ribbon `"編輯"`, `"儲存"`, `"校驗"`) is resolved accurately, plus live WinForms `TextBox` Win32 `SetEditTextVerified` read-back test!
- [ ] **Step 2: Run `build.ps1 -Test` to confirm RED failure**
- [ ] **Step 3: Implement `NativeWin32.cs`, `ErpWin32Driver.cs`, and `Copi06Win32Adapter.cs`**
- [ ] **Step 4: Run `build.ps1 -Test` to confirm GREEN pass**
- [ ] **Step 5: Commit Task 5**

---

### Task 6: Tabbed Extensible WinForms Desktop Application (`VonmaxErpAutomator.exe`) & End-to-End Verification

**Files:**
- Create: `src/Modules/Copi06/Copi06ModuleView.cs`
- Create: `src/Modules/Copi08/Copi08PlaceholderModule.cs`
- Create: `src/UI/DesktopShortcutHelper.cs`
- Create: `src/UI/MainForm.cs`
- Create: `src/Program.cs`
- Modify: `build.ps1` (ensure GUI `.exe` builds cleanly with embedded app manifest / DPI-awareness matching `1366x768` Win32 coordinates!)

**CRITICAL DETAIL IN TASK 6 — DPI AWARENESS:**
- If Windows has 125% scaling or 100% scaling (on this machine `1366x768` is 100%, and calling `SetProcessDPIAware()` at startup ensures `GetWindowRect` / `SendInput` coordinates NEVER suffer DPI virtualization mismatch on any monitor!).
- Include a 1-click `[📂 Mở file đơn mới nhất]` button, `[🔍 Kiểm tra cửa sổ COPI06]` button, `[▶ BẮT ĐẦU NHẬP VÀO COPI06]`, `[■ DỪNG (ESC / F12)]`, `[📋 Copy cột Loại ĐĐH + Mã ĐĐH]`, `[💾 Ghi Mã ĐĐH vào Excel]`, `[📜 Mở lịch sử đã nhập]`, `[🖥 Tạo lối tắt ngoài Desktop]`, and **Tab 2: `Đơn xuất / Bán hàng (COPI08 — Khung mở rộng)`**!

- [ ] **Step 1: Write failing UI smoke test in `tests/UiSmokeTests.cs`** instantiating `MainForm` with `[ Copi06Module, Copi08PlaceholderModule ]`, loading `Đơn hàng của khách hàng 23.Dec.xlsx` into `Copi06ModuleView`, verifying 9 rows / 1 PO group loaded and tabs rendered cleanly without throwing.
- [ ] **Step 2: Run `build.ps1 -Test` to confirm RED failure**
- [ ] **Step 3: Implement `Copi06ModuleView.cs`, `Copi08PlaceholderModule.cs`, `DesktopShortcutHelper.cs`, `MainForm.cs`, and `Program.cs`**
- [ ] **Step 4: Run `build.ps1` (both `-Test` and full `bin\VonmaxErpAutomator.exe` build) and verify exit code 0 + all tests pass (GREEN)**
- [ ] **Step 5: Commit Task 6 and run independent `code-reviewer` subagent review**
