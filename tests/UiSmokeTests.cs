using System;
using System.Collections.Generic;
using System.IO;
using VonmaxErp.Core;
using VonmaxErp.Modules.Copi06;
using VonmaxErp.Modules.Copi08;
using VonmaxErp.UI;

namespace VonmaxErp.Tests
{
    public class UiSmokeTests
    {
        [Fact]
        public void MainForm_RegistersExtensibleModulesAndLoadsRealExcelIntoCopi06View()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_ui_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string sampleXlsx = TestFixtures.CreateSample23DecWorkbook(Path.Combine(tempDir, "Sample23Dec.xlsx"));
                string cfgPath = Path.Combine(tempDir, "config.json");
                File.WriteAllText(cfgPath, "{\"DefaultOrderType\":\"2201\",\"TargetUnit\":\"PCS\",\"RuleSchemaVersion\":2}");
                AppConfig cfg = AppConfig.Load(cfgPath);
                Assert.Equal("PCS", cfg.TargetUnit, "Default Đơn vị is PCS");
                Assert.Equal("KG", cfg.TargetPricingUnit, "Default ĐV tính giá upgraded to KG");
                var copi06 = new Copi06Module(tempDir);
                var copi08 = new Copi08PlaceholderModule();
                var modules = new List<IErpModule> { copi06, copi08 };

                using (var form = new MainForm(cfg, cfgPath, tempDir, modules))
                {
                    IntPtr h = form.Handle;
                    Assert.True(h != IntPtr.Zero, "MainForm handle created");
                    Assert.Equal(2, form.ModuleTabCount, "2 tabs registered (COPI06 + COPI08 expansion slot)");
                    Assert.Equal(2, form.HeaderActionButtonsCount, "Top header keeps only 2 action buttons (Cập nhật bản mới + Lịch sử đơn)");

                    Copi06ModuleView view = copi06.ActiveView;
                    Assert.True(view != null, "Copi06ModuleView instantiated");
                    Assert.Equal(2, view.BottomActionButtonsCount, "Bottom bar keeps only Start + Stop buttons (Excel write-back is 100% automatic)");
                    Assert.True(view.IsConfigToolbarFullyVisible(), "All toolbar controls including ĐV=PCS, ĐV giá=KG and Kiểm tra COPI06 fit without clipping");
                    view.LoadExcelFile(sampleXlsx);
                    Assert.Equal(9, view.LoadedLineCount, "9 lines loaded into DataGridView from sample 23.Dec.xlsx");

                    // Verify ItemRulesDialog live preview & instant grid re-application
                    using (var dlg = new ItemRulesDialog(cfg))
                    {
                        IntPtr dh = dlg.Handle;
                        Assert.True(dh != IntPtr.Zero, "ItemRulesDialog handle created");
                        dlg.SetSandboxInputs("PIONEER TPV", "TYF7482-A/VI");
                        Assert.Equal("4-TYF7482-A", dlg.CurrentSandboxErpCode, "Live sandbox preview transforms Pioneer TPV");
                    }

                    ItemCodeRuleEngine.UpsertSpecialItem(cfg, "FOSTER FSM", "608642", "608642-SPEC", "Test special code");
                    view.ReapplyRulesAndRefreshGrid();
                    Assert.Equal("4-608642-SPEC", view.GetDisplayedErpItemCode(0), "Grid row 0 updated live to 4-608642-SPEC");

                    System.Drawing.Icon customIcon = AppIconHelper.GetAppIcon();
                    Assert.True(customIcon != null && customIcon.Width > 0, "Embedded custom app icon loaded cleanly by GDI+");
                    Assert.True(AppIconHelper.HasCustomIconApplied(form), "MainForm uses custom Vonmax icon");
                }
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
