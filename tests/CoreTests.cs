using System;
using System.IO;
using System.IO.Compression;
using DigiFlowErp.Core;

namespace DigiFlowErp.Tests
{
    public class CoreTests
    {
        [Fact]
        public void AppConfig_DefaultValues_MatchCopi06SpecAndRoundTripJson()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string cfgPath = Path.Combine(tempDir, "config.json");
                AppConfig cfg = AppConfig.Load(cfgPath);
                Assert.Equal("2201", cfg.DefaultOrderType, "DefaultOrderType");
                Assert.Equal("YW01", cfg.DefaultCustomerCode, "DefaultCustomerCode");
                Assert.Equal("4-", cfg.ItemPrefix, "ItemPrefix");
                Assert.Equal("PCS", cfg.TargetUnit, "TargetUnit");
                Assert.False(cfg.AutoConfirmAfterSave, "AutoConfirmAfterSave default false");

                cfg.AutoConfirmAfterSave = true;
                cfg.SpeedProfile = "Nhanh";
                cfg.Save(cfgPath);

                AppConfig loaded = AppConfig.Load(cfgPath);
                Assert.True(loaded.AutoConfirmAfterSave, "Persisted AutoConfirmAfterSave");
                Assert.Equal("Nhanh", loaded.SpeedProfile, "Persisted SpeedProfile");
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void AuditHistoryLogger_AppendsUtf8CsvWithHeaderAndEscapesCommas()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "vonmax_hist_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var entry = new AuditHistoryEntry
                {
                    Timestamp = new DateTime(2026, 12, 25, 10, 0, 0),
                    ModuleCode = "COPI06",
                    SourceFile = "Đơn hàng 23.Dec.xlsx",
                    CustomerPo = "MRP-26-16828",
                    OrderType = "2201",
                    ErpOrderNo = "20261223001",
                    LineCount = 2,
                    TotalQuantity = 520000m,
                    Confirmed = false,
                    Note = "FOSTER FSM, 2 lines"
                };

                string csvPath = AuditHistoryLogger.Append(tempDir, entry);
                Assert.True(File.Exists(csvPath), "CSV history file created");
                string text = File.ReadAllText(csvPath, System.Text.Encoding.UTF8);
                Assert.Contains("ErpOrderNo", text, "CSV header");
                Assert.Contains("20261223001", text, "ERP Order No");
                Assert.Contains("\"FOSTER FSM, 2 lines\"", text, "Escaped comma field");

                // Simulate WPS Office locking history_202612.csv with FileShare.Read
                using (var wpsCsvLock = new FileStream(csvPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    entry.ErpOrderNo = "20261223002";
                    string fallbackPath = AuditHistoryLogger.Append(tempDir, entry);
                    Assert.True(File.Exists(fallbackPath), "Fallback CSV written when main CSV is locked by WPS");
                    Assert.Contains("20261223002", File.ReadAllText(fallbackPath, System.Text.Encoding.UTF8), "Fallback CSV has order 20261223002");
                }
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void AppConfig_FirstRunOnAnotherComputer_LoadsSharedDefaultRulesJsonAndCreatesCleanZipPackage()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "vonmax_share_" + Guid.NewGuid().ToString("N"));
            string rulesDir = Path.Combine(tempRoot, "rules");
            string binDir = Path.Combine(tempRoot, "bin");
            Directory.CreateDirectory(rulesDir);
            Directory.CreateDirectory(binDir);
            try
            {
                // Author customizes rules + special code on Machine A and syncs shared default_rules.json
                var authorCfg = new AppConfig();
                authorCfg.LastOpenedExcelPath = @"D:\PrivateFolder\DonHangNoiBo.xlsx";
                ItemCodeRuleEngine.UpsertSpecialItem(authorCfg, "PIONEER TPV", "TYF9999-X/VI", "4-TYF9999-SPECIAL", "Shared team rule");

                string authorCfgPath = Path.Combine(binDir, "config.json");
                authorCfg.Save(authorCfgPath);
                authorCfg.SyncSharedDefaultRulesIfPresent(authorCfgPath);

                string sharedRulesPath = Path.Combine(rulesDir, "default_rules.json");
                Assert.True(File.Exists(sharedRulesPath), "rules/default_rules.json auto-synced for Git");

                // Simulate Colleague Machine B after git clone (no bin/config.json exists yet, only rules/default_rules.json)
                File.Delete(authorCfgPath);
                AppConfig colleagueCfg = AppConfig.Load(authorCfgPath);
                Assert.Equal("", colleagueCfg.LastOpenedExcelPath, "Colleague starts with clean empty LastOpenedExcelPath");
                Assert.Equal("PCS", colleagueCfg.TargetUnit, "Colleague gets PCS default");
                Assert.Equal("KG", colleagueCfg.TargetPricingUnit, "Colleague gets KG pricing unit default");
                Assert.Equal("4-TYF9999-SPECIAL",
                    ItemCodeRuleEngine.Transform("TYF9999-X/VI", "PIONEER TPV", colleagueCfg).ErpItemCode,
                    "Colleague automatically inherits shared special item rules from rules/default_rules.json");

                // Verify PortablePackageBuilder produces self-contained .zip without personal paths or logs
                string fakeExe = Path.Combine(binDir, "DigiFlowErpAutomator.exe");
                File.WriteAllBytes(fakeExe, new byte[] { 0x4D, 0x5A, 0x90, 0x00 });
                string zipPath = Path.Combine(tempRoot, "DigiFlowErpAutomator_Share.zip");
                PortablePackageBuilder.BuildShareableZip(zipPath, fakeExe, authorCfg);

                Assert.True(File.Exists(zipPath), "Shareable .zip package created");
                using (ZipArchive zip = ZipFile.OpenRead(zipPath))
                {
                    Assert.True(zip.GetEntry("DigiFlowErpAutomator/DigiFlowErpAutomator.exe") != null, "Contains .exe");
                    Assert.True(zip.GetEntry("DigiFlowErpAutomator/default_rules.json") != null, "Contains shared default_rules.json");
                    Assert.True(zip.GetEntry("DigiFlowErpAutomator/Chay_DigiFlow_ERP_Automator.bat") != null, "Contains 1-click .bat launcher");
                    Assert.True(zip.GetEntry("DigiFlowErpAutomator/HUONG_DAN_NHANH.txt") != null, "Contains quick guide");
                    Assert.True(zip.GetEntry("DigiFlowErpAutomator/config.json") == null, "Does NOT leak personal config.json");
                }
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }
        }

        [Fact]
        public void SingleFileExe_EmbedsDefaultRulesResourceAndSetupInstallerExtractsCleanlyPreservingUserConfig()
        {
            string isolatedDir = Path.Combine(Path.GetTempPath(), "vonmax_singleexe_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(isolatedDir);
            try
            {
                // 1. Even in an empty directory with NO config.json and NO external default_rules.json,
                // AppConfig.Load reads embedded DigiFlowErp.default_rules.json directly from inside the .exe!
                string missingCfgPath = Path.Combine(isolatedDir, "sub", "config.json");
                AppConfig cfg = AppConfig.Load(missingCfgPath);
                Assert.True(AppConfig.HasEmbeddedDefaultRulesResource(), "DigiFlowErp.default_rules.json is embedded inside assembly");
                Assert.Equal("4-TYF7482-A", ItemCodeRuleEngine.Transform("TYF7482-A/VI", "PIONEER TPV", cfg).ErpItemCode, "Pioneer rule loaded in single-file mode");
                Assert.Equal("4-769311", ItemCodeRuleEngine.Transform("C12-769311", "ESTEC EVP", cfg).ErpItemCode, "ESTEC rule loaded in single-file mode");

                // 2. SetupInstaller extracts embedded payload to target install folder while preserving existing user config.json
                string installDir = Path.Combine(isolatedDir, "InstalledApp");
                Directory.CreateDirectory(installDir);
                string existingUserCfg = Path.Combine(installDir, "config.json");
                File.WriteAllText(existingUserCfg, "{\"DefaultOrderType\":\"2201\",\"TargetUnit\":\"PCS\",\"TargetPricingUnit\":\"KG\",\"AutoConfirmAfterSave\":true}");

                byte[] dummyExePayload = new byte[] { 0x4D, 0x5A, 0x50, 0x00, 0x03 };
                string installedExe = SetupInstaller.InstallPayloadBytes(installDir, dummyExePayload, null);
                Assert.True(File.Exists(installedExe), "SetupInstaller wrote DigiFlowErpAutomator.exe");
                Assert.Equal(5, new FileInfo(installedExe).Length, "Payload bytes written intact");
                Assert.True(AppConfig.Load(existingUserCfg).AutoConfirmAfterSave, "Upgrade preserved user's existing config.json");
            }
            finally
            {
                if (Directory.Exists(isolatedDir)) Directory.Delete(isolatedDir, true);
            }
        }

        [Fact]
        public void GitHubAutoUpdater_ParsesLatestReleaseComparesVersionsAndValidatesPeBinary()
        {
            string sampleApiJson = @"
            {
              ""tag_name"": ""v1.0.12"",
              ""name"": ""DigiFlow ERP Automator v1.0.12"",
              ""html_url"": ""https://github.com/kuroshiroloveloan-ops/ERP-AUTO/releases/tag/v1.0.12"",
              ""body"": ""Bổ sung quy tắc khách hàng mới"",
              ""assets"": [
                {
                  ""name"": ""DigiFlowErpAutomator-Portable.exe"",
                  ""browser_download_url"": ""https://github.com/kuroshiroloveloan-ops/ERP-AUTO/releases/download/v1.0.12/DigiFlowErpAutomator-Portable.exe""
                },
                {
                  ""name"": ""DigiFlowErpAutomator-Setup.exe"",
                  ""browser_download_url"": ""https://github.com/kuroshiroloveloan-ops/ERP-AUTO/releases/download/v1.0.12/DigiFlowErpAutomator-Setup.exe""
                }
              ]
            }";

            GitHubReleaseInfo info = GitHubAutoUpdater.ParseReleaseJson(sampleApiJson);
            Assert.Equal("v1.0.12", info.TagName, "Parsed tag_name");
            Assert.Contains("DigiFlowErpAutomator-Portable.exe", info.PortableExeUrl, "Parsed Portable URL");
            Assert.Contains("DigiFlowErpAutomator-Setup.exe", info.SetupExeUrl, "Parsed Setup URL");

            Assert.True(GitHubAutoUpdater.IsNewerVersionAvailable(new Version(1, 0, 3, 0), info.TagName), "v1.0.12 is newer than 1.0.3.0");
            Assert.False(GitHubAutoUpdater.IsNewerVersionAvailable(new Version(1, 0, 12, 0), info.TagName), "v1.0.12 is NOT newer than 1.0.12.0");
            Assert.False(GitHubAutoUpdater.IsNewerVersionAvailable(new Version(1, 1, 0, 0), info.TagName), "v1.0.12 is NOT newer than 1.1.0.0");

            Assert.False(GitHubAutoUpdater.IsValidPeHeader(new byte[] { 0x3C, 0x68, 0x74, 0x6D }, 4), "HTML error bytes rejected");
            Assert.False(GitHubAutoUpdater.IsValidPeHeader(new byte[] { 0x4D, 0x5A, 0x90, 0x00 }, 1024), "Truncated tiny file rejected");
            var validPe = new byte[4096];
            validPe[0] = 0x4D;
            validPe[1] = 0x5A;
            Assert.True(GitHubAutoUpdater.IsValidPeHeader(validPe, 2048), "Valid MZ PE binary accepted");
        }

        [Fact]
        public void AppConfig_ExistingColleagueConfig_AutomaticallyMergesNewlyPushedSharedRulesOnUpgrade()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "vonmax_merge_" + Guid.NewGuid().ToString("N"));
            string rulesDir = Path.Combine(tempRoot, "rules");
            string binDir = Path.Combine(tempRoot, "bin");
            Directory.CreateDirectory(rulesDir);
            Directory.CreateDirectory(binDir);
            try
            {
                // 1. Colleague already has an existing config.json saved from an older release
                string colleagueCfgPath = Path.Combine(binDir, "config.json");
                var oldColleagueCfg = new AppConfig
                {
                    AutoConfirmAfterSave = true,
                    LastOpenedExcelPath = @"D:\DonHangDongNghiep\24.Dec.xlsx"
                };
                oldColleagueCfg.Save(colleagueCfgPath);

                // 2. Newer release ships an updated shared default_rules.json with a brand-new customer rule + special item
                var updatedTeamCfg = new AppConfig();
                updatedTeamCfg.CustomerRules.Add(new CustomerItemRule
                {
                    Enabled = true,
                    CustomerPattern = "SONY VN",
                    RuleMode = CustomerRuleModes.AfterDelimiter,
                    Delimiter1 = "-",
                    Note = "Rule mới đẩy lên Git"
                });
                ItemCodeRuleEngine.UpsertSpecialItem(updatedTeamCfg, "SONY VN", "SN-001-SPEC", "4-SONY-001-VIP", "Mã ĐB mới");
                File.WriteAllText(Path.Combine(rulesDir, "default_rules.json"), ItemCodeRuleEngine.ExportRulesJson(updatedTeamCfg));

                // 3. When colleague opens the updated app, their personal settings stay intact AND new team rules are merged automatically!
                AppConfig reloaded = AppConfig.Load(colleagueCfgPath);
                Assert.True(reloaded.AutoConfirmAfterSave, "Preserved colleague's AutoConfirmAfterSave");
                Assert.Equal(@"D:\DonHangDongNghiep\24.Dec.xlsx", reloaded.LastOpenedExcelPath, "Preserved colleague's LastOpenedExcelPath");
                Assert.Equal("4-ABC999", ItemCodeRuleEngine.Transform("SN-ABC999", "SONY VN", reloaded).ErpItemCode, "Merged new SONY VN customer rule");
                Assert.Equal("4-SONY-001-VIP", ItemCodeRuleEngine.Transform("SN-001-SPEC", "SONY VN", reloaded).ErpItemCode, "Merged new SONY VN special item");
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }
        }
    }
}
