using System;
using System.Collections.Generic;
using System.IO;
using VonmaxErp.Core;
using VonmaxErp.Excel;
using VonmaxErp.Modules.Copi06;

namespace VonmaxErp.Tests
{
    public class ItemCodeRulesTests
    {
        private const string Real22DecXlsx = @"\\VONMAX-TERMINALB\業務部(Kinh doanh)\ĐƠN KHÁCH HÀNG\2026\12.2026\Đơn hàng của khách hàng 22.Dec.xlsx";

        [Fact]
        public void DefaultPioneerRule_TruncatesEverythingFromSlashOnwardAndPrepends4Dash()
        {
            var cfg = new AppConfig();
            ItemCodeTransformResult r1 = ItemCodeRuleEngine.Transform("TYF7482-A/VI", "PIONEER TPV", cfg);
            Assert.Equal("4-TYF7482-A", r1.ErpItemCode, "TYF7482-A/VI -> 4-TYF7482-A");

            ItemCodeTransformResult r2 = ItemCodeRuleEngine.Transform("TYC1066-A/VI-02", "PIONEER TPV", cfg);
            Assert.Equal("4-TYC1066-A", r2.ErpItemCode, "TYC1066-A/VI-02 -> 4-TYC1066-A");

            ItemCodeTransformResult r3 = ItemCodeRuleEngine.Transform("TYF7459-C/VI-QA-K2", "PIONEER TRD", cfg);
            Assert.Equal("4-TYF7459-C", r3.ErpItemCode, "TYF7459-C/VI-QA-K2 -> 4-TYF7459-C");

            ItemCodeTransformResult r4 = ItemCodeRuleEngine.Transform("4-JKYL7004-A/VI", "PIONEER TPV", cfg);
            Assert.Equal("4-JKYL7004-A", r4.ErpItemCode, "Already prefixed 4-JKYL7004-A/VI -> 4-JKYL7004-A without double 4-");

            // Non-Pioneer customer keeps slashes if any, still gets 4-
            ItemCodeTransformResult r5 = ItemCodeRuleEngine.Transform("C02-720731", "ESTEC EVP", cfg);
            Assert.Equal("4-C02-720731", r5.ErpItemCode, "ESTEC EVP gets 4-C02-720731");
        }

        [Fact]
        public void SpecialItemMappings_OverrideCustomerRulesAndPreferCustomerSpecificOverGlobal()
        {
            var cfg = new AppConfig();
            cfg.SpecialItems.Add(new SpecialItemMapping
            {
                Enabled = true,
                CustomerPattern = "",
                RawItemCode = "TYF7482-A/VI",
                TargetErpCode = "TYF7482-GLOBAL"
            });
            cfg.SpecialItems.Add(new SpecialItemMapping
            {
                Enabled = true,
                CustomerPattern = "PIONEER TPV",
                RawItemCode = "TYF7482-A/VI",
                TargetErpCode = "4-TYF7482-TPV-SPEC"
            });

            ItemCodeTransformResult tpvRes = ItemCodeRuleEngine.Transform("TYF7482-A/VI", "PIONEER TPV", cfg);
            Assert.Equal("4-TYF7482-TPV-SPEC", tpvRes.ErpItemCode, "Customer-specific special mapping wins");

            ItemCodeTransformResult otherRes = ItemCodeRuleEngine.Transform("TYF7482-A/VI", "FOSTER FSM", cfg);
            Assert.Equal("4-TYF7482-GLOBAL", otherRes.ErpItemCode, "Global special mapping wins and auto-ensures 4- prefix");
        }

        [Fact]
        public void UpgradeFromV1ConfigJson_AutomaticallySeedsDefaultPioneerRuleAndHandlesMalformedInputsSafely()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_v1cfg_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string cfgPath = Path.Combine(tempDir, "config.json");
                // Simulate a v1 config.json saved before rules existed
                File.WriteAllText(cfgPath, "{\"DefaultOrderType\":\"2201\",\"DefaultCustomerCode\":\"YW01\",\"ItemPrefix\":\"4-\",\"TargetUnit\":\"PCS\",\"AutoConfirmAfterSave\":true}");

                AppConfig upgraded = AppConfig.Load(cfgPath);
                Assert.True(upgraded.AutoConfirmAfterSave, "Preserved v1 AutoConfirmAfterSave");
                Assert.True(upgraded.CustomerRules != null && upgraded.CustomerRules.Count >= 1, "Auto-seeded default PIONEER rule on upgrade");
                Assert.Equal("4-TYF5047-A", ItemCodeRuleEngine.Transform("TYF5047-A/VI", "PIONEER TPV", upgraded).ErpItemCode, "Upgraded config applies PIONEER rule");

                // Edge cases: leading delimiter "/ABC" or excessive TrimEndCount
                upgraded.CustomerRules.Add(new CustomerItemRule
                {
                    Enabled = true,
                    CustomerPattern = "TEST_CUST",
                    CutFromDelimiter = "/",
                    TrimEndCount = 99
                });
                ItemCodeTransformResult safeRes = ItemCodeRuleEngine.Transform("/ABC", "TEST_CUST", upgraded);
                Assert.Equal("4-/ABC", safeRes.ErpItemCode, "Never truncates to empty code on malformed inputs");
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void Real22DecFile_PioneerTpvRows_AllTransformToClean4DashWithoutSlashVi()
        {
            if (!File.Exists(Real22DecXlsx)) return;
            XlsxSheetData sheet = XlsxWorkbook.ReadSheet(Real22DecXlsx, "202507");
            List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, new AppConfig());

            Assert.Equal("4-TYF5047-A", lines[0].ErpItemCode, "Row 5 TYF5047-A/VI -> 4-TYF5047-A");
            Assert.Equal("4-TYF5060-A", lines[6].ErpItemCode, "Row 11 TYF5060-A/VI-02 -> 4-TYF5060-A");
            Assert.Equal("4-C02-720731", lines[27].ErpItemCode, "Row 32 ESTEC EVP C02-720731 -> 4-C02-720731");
        }
    }
}
