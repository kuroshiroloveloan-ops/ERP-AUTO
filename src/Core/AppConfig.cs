using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace VonmaxErp.Core
{
    public class AppConfig
    {
        public string DefaultOrderType { get; set; }
        public string DefaultCustomerCode { get; set; }
        public string ItemPrefix { get; set; }
        public string TargetUnit { get; set; }
        public bool AutoConfirmAfterSave { get; set; }
        public string SpeedProfile { get; set; }
        public string DefaultOrdersFolder { get; set; }
        public string LastOpenedExcelPath { get; set; }
        public bool RulesInitialized { get; set; }
        public List<CustomerItemRule> CustomerRules { get; set; }
        public List<SpecialItemMapping> SpecialItems { get; set; }
        public Dictionary<string, string> ModuleSettings { get; set; }

        public AppConfig()
        {
            DefaultOrderType = "2201";
            DefaultCustomerCode = "YW01";
            ItemPrefix = "4-";
            TargetUnit = "PCS";
            AutoConfirmAfterSave = false;
            SpeedProfile = "Chuẩn";
            DefaultOrdersFolder = @"\\VONMAX-TERMINALB\業務部(Kinh doanh)\ĐƠN KHÁCH HÀNG\2026";
            LastOpenedExcelPath = "";
            RulesInitialized = true;
            CustomerRules = ItemCodeRuleEngine.CreateDefaultCustomerRules();
            SpecialItems = new List<SpecialItemMapping>();
            ModuleSettings = new Dictionary<string, string>();
        }

        public int GetStepDelayMs()
        {
            if (string.Equals(SpeedProfile, "Nhanh", StringComparison.OrdinalIgnoreCase)) return 75;
            if (string.Equals(SpeedProfile, "Chậm", StringComparison.OrdinalIgnoreCase)) return 260;
            return 140;
        }

        public static AppConfig Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return new AppConfig();
            }
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                AppConfig cfg = ser.Deserialize<AppConfig>(json);
                if (cfg == null) return new AppConfig();
                if (string.IsNullOrEmpty(cfg.DefaultOrderType)) cfg.DefaultOrderType = "2201";
                if (string.IsNullOrEmpty(cfg.DefaultCustomerCode)) cfg.DefaultCustomerCode = "YW01";
                if (cfg.ItemPrefix == null) cfg.ItemPrefix = "4-";
                if (string.IsNullOrEmpty(cfg.TargetUnit)) cfg.TargetUnit = "PCS";
                if (string.IsNullOrEmpty(cfg.SpeedProfile)) cfg.SpeedProfile = "Chuẩn";
                if (cfg.CustomerRules == null) cfg.CustomerRules = ItemCodeRuleEngine.CreateDefaultCustomerRules();
                if (cfg.SpecialItems == null) cfg.SpecialItems = new List<SpecialItemMapping>();
                cfg.RulesInitialized = true;
                if (cfg.ModuleSettings == null) cfg.ModuleSettings = new Dictionary<string, string>();
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                var ser = new JavaScriptSerializer();
                string json = ser.Serialize(this);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch
            {
                // Ignore config write failures on read-only folders
            }
        }
    }
}
