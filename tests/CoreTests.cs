using System;
using System.IO;
using VonmaxErp.Core;

namespace VonmaxErp.Tests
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
    }
}
