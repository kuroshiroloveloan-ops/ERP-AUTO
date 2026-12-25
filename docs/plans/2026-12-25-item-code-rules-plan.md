# Item Code Rules & Special Mappings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add configurable Customer Item Code Transformation Rules (pre-seeded with `PIONEER`: strip from `/` onward + `4-` prefix) and 1-to-1 Special Item Mappings with an in-app Rule Manager dialog, live tester, and right-click quick-add on the `COPI06` grid.

**Architecture:** `ItemCodeRuleEngine` in `VonmaxErp.Core` transforms `(rawItemCode, customerName, AppConfig)` so both `COPI06` today and `COPI08` later share the exact same rule engine and persisted `AppConfig` rules. `Copi06OrderParser` delegates all item code resolution and re-evaluation (including post-transform duplicate PO item warnings) to `ItemCodeRuleEngine`.

**Tech Stack:** C# 5 / `.NET Framework 4.8` (`csc.exe`), WinForms, `JavaScriptSerializer` JSON persistence.

**Spec:** `C:\Users\VONMAX-KDPC03\.gemini\antigravity\scratch\VonmaxErpAutomator\docs\specs\2026-12-25-item-code-rules-design.md`

## Global Constraints
- C# 5 compatible (`csc.exe` 4.8.4084.0).
- All customer ERP item codes begin with `4-` (unless global `ItemPrefix` is explicitly cleared).
- Upgrading an existing v1 `config.json` (where `RulesInitialized == false`) must automatically seed the default `PIONEER` rule (`CutFromDelimiter = "/"`).

## Review Focus
1. Upgrading existing `bin\config.json` from v1 without losing user settings while auto-seeding the default `PIONEER` `/` truncation rule.
2. Malformed delimiter edge cases (e.g. raw code starting with `/ABC` must not truncate to empty `4-`; `TrimEndCount` >= code length must not throw `ArgumentOutOfRangeException`).
3. Two raw items in the same PO collapsing to the same `ErpItemCode` after `/` truncation (e.g. `TYF2062-A/VI` and `TYF2062-A/VI-02` on the same delivery date) must trigger a clear non-blocking duplicate warning on the grid.

---

### Task 1: `ItemCodeRuleEngine`, `AppConfig` Upgrade Seeding & `Copi06OrderParser` Integration

**Files:**
- Create: `tests/ItemCodeRulesTests.cs`
- Create: `src/Core/ItemCodeRules.cs`
- Modify: `src/Core/AppConfig.cs`
- Modify: `src/Modules/Copi06/Copi06Models.cs`
- Modify: `src/Modules/Copi06/Copi06OrderParser.cs`

- [ ] **Step 1: Write failing `tests/ItemCodeRulesTests.cs`** covering: default `PIONEER TPV` (`TYF7482-A/VI` -> `4-TYF7482-A`, `TYC1066-A/VI-02` -> `4-TYC1066-A`) and `PIONEER TRD` (`TYF7459-C/VI-QA-K2` -> `4-TYF7459-C`), v1 `config.json` upgrade seeding, Priority 1 `SpecialItemMapping` (customer-specific overriding global, and overriding customer rule), safe clamping on malformed `/ABC` or excessive `TrimEndCount`, and real `22.Dec.xlsx` `PIONEER TPV` parsing.
- [ ] **Step 2: Run `build.ps1 -Test` to verify RED failure**
- [ ] **Step 3: Implement `ItemCodeRules.cs`, update `AppConfig.cs`, `Copi06Models.cs`, and `Copi06OrderParser.cs`**
- [ ] **Step 4: Run `build.ps1 -Test` to verify GREEN pass**
- [ ] **Step 5: Commit Task 1**

---

### Task 2: In-App Rule Manager Dialog (`ItemRulesDialog`), Quick Special Mapping & Live Grid Re-application

**Files:**
- Create: `src/UI/ItemRulesDialog.cs`
- Create: `src/UI/QuickSpecialItemDialog.cs`
- Modify: `src/Modules/Copi06/Copi06ModuleView.cs`
- Modify: `tests/UiSmokeTests.cs`

- [ ] **Step 1: Add failing UI smoke tests in `tests/UiSmokeTests.cs`** testing `ItemRulesDialog` instantiation + live preview tester output (`PIONEER TPV` + `TYF7482-A/VI` -> `4-TYF7482-A`) and live re-application of a newly added `SpecialItemMapping` on loaded `Copi06ModuleView` lines.
- [ ] **Step 2: Run `build.ps1 -Test` to verify RED failure**
- [ ] **Step 3: Implement `ItemRulesDialog.cs`, `QuickSpecialItemDialog.cs`, and wire button + right-click context menu + live refresh in `Copi06ModuleView.cs`**
- [ ] **Step 4: Stop running old `VonmaxErpAutomator.exe` instance, run `build.ps1 -Test` and `build.ps1`, relaunch updated `.exe`, and run final review**
- [ ] **Step 5: Commit Task 2**
