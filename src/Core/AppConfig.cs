using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace VonmaxErp.Core
{
    public class AppConfig
    {
        public const string EmbeddedDefaultRulesResourceName = "VonmaxErp.default_rules.json";
        public string DefaultOrderType { get; set; }
        public string DefaultCustomerCode { get; set; }
        public string ItemPrefix { get; set; }
        public string TargetUnit { get; set; }
        public string TargetPricingUnit { get; set; }
        public bool AutoConfirmAfterSave { get; set; }
        public bool AutoWriteBackExcel { get; set; }
        public string SpeedProfile { get; set; }
        public string DefaultOrdersFolder { get; set; }
        public string LastOpenedExcelPath { get; set; }
        public bool RulesInitialized { get; set; }
        public int RuleSchemaVersion { get; set; }
        public List<CustomerItemRule> CustomerRules { get; set; }
        public List<SpecialItemMapping> SpecialItems { get; set; }
        public Dictionary<string, string> ModuleSettings { get; set; }

        public AppConfig()
        {
            DefaultOrderType = "2201";
            DefaultCustomerCode = "YW01";
            ItemPrefix = "4-";
            TargetUnit = "PCS";
            TargetPricingUnit = "KG";
            AutoConfirmAfterSave = false;
            AutoWriteBackExcel = true;
            SpeedProfile = "Chuẩn";
            DefaultOrdersFolder = @"\\VONMAX-TERMINALB\業務部(Kinh doanh)\ĐƠN KHÁCH HÀNG\2026";
            LastOpenedExcelPath = "";
            RulesInitialized = true;
            RuleSchemaVersion = 2;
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
                var fresh = new AppConfig();
                TrySeedFromSharedDefaultRules(fresh, path);
                return fresh;
            }
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                bool hadExplicitAutoWriteFalse = json.IndexOf("\"AutoWriteBackExcel\":false", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 json.IndexOf("\"AutoWriteBackExcel\": false", StringComparison.OrdinalIgnoreCase) >= 0;
                bool hadSchemaV2InFile = json.IndexOf("\"RuleSchemaVersion\":2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                         json.IndexOf("\"RuleSchemaVersion\": 2", StringComparison.OrdinalIgnoreCase) >= 0;
                var ser = new JavaScriptSerializer();
                AppConfig cfg = ser.Deserialize<AppConfig>(json);
                if (cfg == null) return new AppConfig();
                if (!hadExplicitAutoWriteFalse) cfg.AutoWriteBackExcel = true;
                if (string.IsNullOrEmpty(cfg.DefaultOrderType)) cfg.DefaultOrderType = "2201";
                if (string.IsNullOrEmpty(cfg.DefaultCustomerCode)) cfg.DefaultCustomerCode = "YW01";
                if (cfg.ItemPrefix == null) cfg.ItemPrefix = "4-";
                if (string.IsNullOrEmpty(cfg.TargetUnit)) cfg.TargetUnit = "PCS";
                if (string.IsNullOrEmpty(cfg.TargetPricingUnit)) cfg.TargetPricingUnit = "KG";
                if (string.IsNullOrEmpty(cfg.SpeedProfile)) cfg.SpeedProfile = "Chuẩn";
                if (cfg.CustomerRules == null) cfg.CustomerRules = ItemCodeRuleEngine.CreateDefaultCustomerRules();
                foreach (CustomerItemRule r in cfg.CustomerRules)
                {
                    if (r != null) r.NormalizeLegacyFields();
                }

                // Upgrade v1 config.json to also seed built-in ESTEC/EVS/EVP rule if missing
                if (!hadSchemaV2InFile)
                {
                    bool hasEstec = false;
                    foreach (CustomerItemRule r in cfg.CustomerRules)
                    {
                        if (r != null && (r.CustomerPattern ?? "").IndexOf("EVS", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasEstec = true;
                            break;
                        }
                    }
                    if (!hasEstec)
                    {
                        cfg.CustomerRules.Add(new CustomerItemRule
                        {
                            Enabled = true,
                            CustomerPattern = "ESTEC, EVS, EVP, EIP",
                            RuleMode = CustomerRuleModes.LongestDigits,
                            Note = "ESTEC (EVS/EVP/EIP): Chỉ lấy cụm số chính (VD: C12-769311 -> 4-769311)"
                        });
                    }
                }
                cfg.RuleSchemaVersion = 2;
                if (cfg.SpecialItems == null) cfg.SpecialItems = new List<SpecialItemMapping>();
                cfg.RulesInitialized = true;
                if (cfg.ModuleSettings == null) cfg.ModuleSettings = new Dictionary<string, string>();

                // Merge any newly pushed team CustomerRules & SpecialItems from shared/embedded default_rules.json
                // without overwriting any rule or setting customized locally by this user
                MergeMissingSharedRules(cfg, path);
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void SyncSharedDefaultRulesIfPresent(string configPath)
        {
            if (string.IsNullOrEmpty(configPath)) return;
            try
            {
                string cfgDir = Path.GetDirectoryName(Path.GetFullPath(configPath));
                if (string.IsNullOrEmpty(cfgDir)) return;

                // Check sibling ../rules/ directory (standard repo layout: bin/config.json -> rules/default_rules.json)
                DirectoryInfo parent = Directory.GetParent(cfgDir);
                if (parent != null)
                {
                    string repoRulesDir = Path.Combine(parent.FullName, "rules");
                    if (Directory.Exists(repoRulesDir))
                    {
                        string target = Path.Combine(repoRulesDir, "default_rules.json");
                        File.WriteAllText(target, ItemCodeRuleEngine.ExportRulesJson(this), Encoding.UTF8);
                    }
                }

                // Also update local default_rules.json if running inside a portable shared package
                string portableRules = Path.Combine(cfgDir, "default_rules.json");
                if (File.Exists(portableRules))
                {
                    File.WriteAllText(portableRules, ItemCodeRuleEngine.ExportRulesJson(this), Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        public static bool HasEmbeddedDefaultRulesResource()
        {
            try
            {
                Assembly asm = typeof(AppConfig).Assembly;
                using (Stream s = asm.GetManifestResourceStream(EmbeddedDefaultRulesResourceName))
                {
                    return s != null && s.Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void TrySeedFromSharedDefaultRules(AppConfig target, string configPath)
        {
            if (target == null) return;
            try
            {
                string json = ReadBestAvailableSharedRulesJson(configPath);
                if (!string.IsNullOrEmpty(json))
                {
                    ItemCodeRuleEngine.ImportRulesJson(target, json);
                }
            }
            catch
            {
            }
        }

        private static void MergeMissingSharedRules(AppConfig target, string configPath)
        {
            if (target == null) return;
            try
            {
                string json = ReadBestAvailableSharedRulesJson(configPath);
                if (string.IsNullOrEmpty(json)) return;

                var sharedHolder = new AppConfig();
                sharedHolder.CustomerRules.Clear();
                sharedHolder.SpecialItems.Clear();
                ItemCodeRuleEngine.ImportRulesJson(sharedHolder, json);

                if (target.CustomerRules == null) target.CustomerRules = new List<CustomerItemRule>();
                if (sharedHolder.CustomerRules != null)
                {
                    foreach (CustomerItemRule sr in sharedHolder.CustomerRules)
                    {
                        if (sr == null || string.IsNullOrEmpty((sr.CustomerPattern ?? "").Trim())) continue;
                        bool exists = false;
                        foreach (CustomerItemRule er in target.CustomerRules)
                        {
                            if (er != null && string.Equals((er.CustomerPattern ?? "").Trim(), sr.CustomerPattern.Trim(), StringComparison.OrdinalIgnoreCase))
                            {
                                exists = true;
                                break;
                            }
                        }
                        if (!exists)
                        {
                            target.CustomerRules.Add(sr.Clone());
                        }
                    }
                }

                if (target.SpecialItems == null) target.SpecialItems = new List<SpecialItemMapping>();
                if (sharedHolder.SpecialItems != null)
                {
                    foreach (SpecialItemMapping sm in sharedHolder.SpecialItems)
                    {
                        if (sm == null || string.IsNullOrEmpty((sm.RawItemCode ?? "").Trim())) continue;
                        bool exists = false;
                        foreach (SpecialItemMapping em in target.SpecialItems)
                        {
                            if (em != null &&
                                string.Equals((em.CustomerPattern ?? "").Trim(), (sm.CustomerPattern ?? "").Trim(), StringComparison.OrdinalIgnoreCase) &&
                                string.Equals((em.RawItemCode ?? "").Trim(), sm.RawItemCode.Trim(), StringComparison.OrdinalIgnoreCase))
                            {
                                exists = true;
                                break;
                            }
                        }
                        if (!exists)
                        {
                            target.SpecialItems.Add(sm.Clone());
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static string ReadBestAvailableSharedRulesJson(string configPath)
        {
            if (!string.IsNullOrEmpty(configPath))
            {
                string cfgDir = Path.GetDirectoryName(Path.GetFullPath(configPath));
                if (!string.IsNullOrEmpty(cfgDir))
                {
                    string localRules = Path.Combine(cfgDir, "default_rules.json");
                    if (File.Exists(localRules))
                    {
                        return File.ReadAllText(localRules, Encoding.UTF8);
                    }

                    DirectoryInfo parent = Directory.GetParent(cfgDir);
                    if (parent != null)
                    {
                        string repoRules = Path.Combine(parent.FullName, "rules", "default_rules.json");
                        if (File.Exists(repoRules))
                        {
                            return File.ReadAllText(repoRules, Encoding.UTF8);
                        }
                    }
                }
            }

            Assembly asm = typeof(AppConfig).Assembly;
            using (Stream s = asm.GetManifestResourceStream(EmbeddedDefaultRulesResourceName))
            {
                if (s != null)
                {
                    using (var sr = new StreamReader(s, Encoding.UTF8))
                    {
                        return sr.ReadToEnd();
                    }
                }
            }
            return null;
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
