using System;
using System.Collections.Generic;
using System.IO;
using DigiFlowErp.Core;
using DigiFlowErp.Excel;
using DigiFlowErp.Modules.Copi06;

namespace DigiFlowErp.Tests
{
    public class ItemCodeRulesTests
    {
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

            // Customer without special truncation rule keeps full alphanumeric code + 4-
            ItemCodeTransformResult r5 = ItemCodeRuleEngine.Transform("10202A0589", "INNOVATIVE", cfg);
            Assert.Equal("4-10202A0589", r5.ErpItemCode, "INNOVATIVE gets 4-10202A0589");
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
            string tempXlsx = Path.Combine(Path.GetTempPath(), "vonmax_tpv_" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                TestFixtures.CreateSample23DecWorkbook(tempXlsx);
                XlsxSheetData sheet = XlsxWorkbook.ReadSheet(tempXlsx, "202507");
                List<Copi06OrderLine> lines = Copi06OrderParser.ParseSheet(sheet, new AppConfig());

                Assert.Equal("4-TYF5047-A", lines[2].ErpItemCode, "Row 7 PIONEER TPV TYF5047-A/VI -> 4-TYF5047-A");
                Assert.Equal("4-769311", lines[3].ErpItemCode, "Row 8 ESTEC EVP C12-769311 -> 4-769311 via built-in ESTEC rule");
                Assert.Equal("4-739793", lines[4].ErpItemCode, "Row 9 ESTEC EVS C02-739793 -> 4-739793 via built-in ESTEC rule");
            }
            finally
            {
                if (File.Exists(tempXlsx)) File.Delete(tempXlsx);
            }
        }

        [Fact]
        public void FlexibleRuleModes_HandleEstecMainNumberAlphanumericSegmentsTrimSubstringAndRegex()
        {
            var cfg = new AppConfig();

            // 1. Built-in ESTEC / EVS / EVP rule: C12-769311 -> 4-769311 (NOT 4-12769311!) and C02-759058-LS -> 4-759058
            Assert.Equal("4-769311", ItemCodeRuleEngine.Transform("C12-769311", "ESTEC EVP", cfg).ErpItemCode, "ESTEC EVP C12-769311 -> 4-769311");
            Assert.Equal("4-759058", ItemCodeRuleEngine.Transform("C02-759058-LS", "ESTEC EVS", cfg).ErpItemCode, "ESTEC EVS C02-759058-LS -> 4-759058");
            Assert.Equal("4-759058", ItemCodeRuleEngine.Transform("C02-759058-LS", "ESTECEVS", cfg).ErpItemCode, "Comma keyword EVS matches ESTECEVS");

            // 2. New CustomerItemRule defaults to KeepOriginal (NOT '/'!)
            var blankRule = new CustomerItemRule { CustomerPattern = "NEW_CUST" };
            Assert.Equal(CustomerRuleModes.KeepOriginal, blankRule.RuleMode, "New rule defaults to KeepOriginal");
            Assert.Equal("", blankRule.CutFromDelimiter, "New rule does NOT pre-fill '/'");

            // 3. AfterDelimiter: PB-R1696B12 -> 4-R1696B12 (alphanumeric part after '-')
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "Elematec",
                RuleMode = CustomerRuleModes.AfterDelimiter,
                Delimiter1 = "-"
            });
            Assert.Equal("4-R1696B12", ItemCodeRuleEngine.Transform("PB-R1696B12", "Elematec(Thailand)", cfg).ErpItemCode, "AfterDelimiter '-'");

            // 4. BetweenDelimiters: PA-R1411L12-V -> 4-R1411L12
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "PASAP",
                RuleMode = CustomerRuleModes.BetweenDelimiters,
                Delimiter1 = "-",
                Delimiter2 = "-"
            });
            Assert.Equal("4-R1411L12", ItemCodeRuleEngine.Transform("PA-R1411L12-V", "PASAP", cfg).ErpItemCode, "BetweenDelimiters '-' and '-'");

            // 5. AllDigits: AB-120-45C -> 4-12045
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "DIGIT_ALL_CUST",
                RuleMode = CustomerRuleModes.AllDigits
            });
            Assert.Equal("4-12045", ItemCodeRuleEngine.Transform("AB-120-45C", "DIGIT_ALL_CUST", cfg).ErpItemCode, "AllDigits");

            // 6. SegmentByDelimiter (1-based index): A-B123-C -> part 2 -> 4-B123
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "SEG_CUST",
                RuleMode = CustomerRuleModes.SegmentByDelimiter,
                Delimiter1 = "-",
                NumberParam1 = 2
            });
            Assert.Equal("4-B123", ItemCodeRuleEngine.Transform("A-B123-C", "SEG_CUST", cfg).ErpItemCode, "Segment 2 by '-'");

            // 7. TrimChars (drop 0 start, 1 end): 1607001201A -> 4-1607001201
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "TRIM_CUST",
                RuleMode = CustomerRuleModes.TrimChars,
                TrimStartCount = 0,
                TrimEndCount = 1
            });
            Assert.Equal("4-1607001201", ItemCodeRuleEngine.Transform("1607001201A", "TRIM_CUST", cfg).ErpItemCode, "Trim 1 trailing char");

            // 8. Substring (1-based start=4, length=8): PA-R1411L12-V -> 4-R1411L12
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "SUB_CUST",
                RuleMode = CustomerRuleModes.Substring,
                NumberParam1 = 4,
                NumberParam2 = 8
            });
            Assert.Equal("4-R1411L12", ItemCodeRuleEngine.Transform("PA-R1411L12-V", "SUB_CUST", cfg).ErpItemCode, "1-based Substring(4, 8)");

            // 9. RegexExtract: extract letter+digits pattern
            cfg.CustomerRules.Add(new CustomerItemRule
            {
                CustomerPattern = "REGEX_CUST",
                RuleMode = CustomerRuleModes.RegexExtract,
                RegexPattern = @"[A-Z]+\d+[A-Z]+\d+"
            });
            Assert.Equal("4-R19373A12", ItemCodeRuleEngine.Transform("XX-R19373A12/VN", "REGEX_CUST", cfg).ErpItemCode, "RegexExtract");

            // 10. Export / Import Rules JSON backup round-trip for sharing across PCs
            ItemCodeRuleEngine.UpsertSpecialItem(cfg, "PIONEER TPV", "SPEC-99/VI", "4-SPEC-99-CUSTOM", "Shared colleague rule");
            string exportedJson = ItemCodeRuleEngine.ExportRulesJson(cfg);
            var targetCfg = new AppConfig();
            targetCfg.CustomerRules.Clear();
            targetCfg.SpecialItems.Clear();
            ItemCodeRuleEngine.ImportRulesJson(targetCfg, exportedJson);
            Assert.Equal("4-SPEC-99-CUSTOM", ItemCodeRuleEngine.Transform("SPEC-99/VI", "PIONEER TPV", targetCfg).ErpItemCode, "Imported special item");
            Assert.Equal("4-R19373A12", ItemCodeRuleEngine.Transform("XX-R19373A12/VN", "REGEX_CUST", targetCfg).ErpItemCode, "Imported custom regex rule");
        }
    }
}
