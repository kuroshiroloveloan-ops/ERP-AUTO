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
        private const string Real23DecXlsx = @"C:\Users\VONMAX-KDPC03\.gemini\antigravity\brain\06503698-c764-4461-accb-ed8412badcf0\.user_uploaded\media_1798165642218_5308642e.xlsx";

        [Fact]
        public void MainForm_RegistersExtensibleModulesAndLoadsRealExcelIntoCopi06View()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_ui_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string cfgPath = Path.Combine(tempDir, "config.json");
                AppConfig cfg = AppConfig.Load(cfgPath);
                var copi06 = new Copi06Module(tempDir);
                var copi08 = new Copi08PlaceholderModule();
                var modules = new List<IErpModule> { copi06, copi08 };

                using (var form = new MainForm(cfg, cfgPath, tempDir, modules))
                {
                    IntPtr h = form.Handle;
                    Assert.True(h != IntPtr.Zero, "MainForm handle created");
                    Assert.Equal(2, form.ModuleTabCount, "2 tabs registered (COPI06 + COPI08 expansion slot)");

                    Copi06ModuleView view = copi06.ActiveView;
                    Assert.True(view != null, "Copi06ModuleView instantiated");
                    view.LoadExcelFile(Real23DecXlsx);
                    Assert.Equal(9, view.LoadedLineCount, "9 lines loaded into DataGridView from 23.Dec.xlsx");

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
                }
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
