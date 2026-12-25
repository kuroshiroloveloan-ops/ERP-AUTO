using System;
using System.Collections.Generic;
using System.Linq;

namespace VonmaxErp.Core
{
    public class SpecialItemMapping
    {
        public bool Enabled { get; set; }
        public string CustomerPattern { get; set; }
        public string RawItemCode { get; set; }
        public string TargetErpCode { get; set; }
        public string Note { get; set; }

        public SpecialItemMapping()
        {
            Enabled = true;
            CustomerPattern = "";
            RawItemCode = "";
            TargetErpCode = "";
            Note = "";
        }
    }

    public class CustomerItemRule
    {
        public bool Enabled { get; set; }
        public string CustomerPattern { get; set; }
        public string CutFromDelimiter { get; set; }
        public string ReplaceSource { get; set; }
        public string ReplaceTarget { get; set; }
        public int TrimEndCount { get; set; }
        public string Prefix { get; set; }
        public string Note { get; set; }

        public CustomerItemRule()
        {
            Enabled = true;
            CustomerPattern = "";
            CutFromDelimiter = "";
            ReplaceSource = "";
            ReplaceTarget = "";
            TrimEndCount = 0;
            Prefix = "";
            Note = "";
        }
    }

    public class ItemCodeTransformResult
    {
        public string ErpItemCode { get; set; }
        public string AppliedRuleNote { get; set; }

        public ItemCodeTransformResult()
        {
            ErpItemCode = "";
            AppliedRuleNote = "";
        }
    }

    public static class ItemCodeRuleEngine
    {
        public static List<CustomerItemRule> CreateDefaultCustomerRules()
        {
            return new List<CustomerItemRule>
            {
                new CustomerItemRule
                {
                    Enabled = true,
                    CustomerPattern = "PIONEER",
                    CutFromDelimiter = "/",
                    ReplaceSource = "",
                    ReplaceTarget = "",
                    TrimEndCount = 0,
                    Prefix = "",
                    Note = "Mặc định Pioneer (TPV/TRD): Cắt sạch từ dấu / trở đi + tiền tố 4-"
                }
            };
        }

        public static ItemCodeTransformResult Transform(string rawItemCode, string customerName, AppConfig config)
        {
            string raw = (rawItemCode ?? "").Trim();
            if (string.IsNullOrEmpty(raw))
            {
                return new ItemCodeTransformResult { ErpItemCode = "", AppliedRuleNote = "" };
            }

            if (config == null) config = new AppConfig();
            string globalPrefix = config.ItemPrefix ?? "4-";
            string cust = (customerName ?? "").Trim();

            // Priority 1: Special 1-to-1 Item Mappings (customer-specific beats global)
            if (config.SpecialItems != null && config.SpecialItems.Count > 0)
            {
                SpecialItemMapping custSpecific = null;
                SpecialItemMapping globalMatch = null;

                foreach (SpecialItemMapping sp in config.SpecialItems)
                {
                    if (sp == null || !sp.Enabled) continue;
                    string spRaw = (sp.RawItemCode ?? "").Trim();
                    string spTarget = (sp.TargetErpCode ?? "").Trim();
                    if (string.IsNullOrEmpty(spRaw) || string.IsNullOrEmpty(spTarget)) continue;

                    // Match either raw as-is or raw without leading 4-
                    if (!CodeEqualsIgnorePrefix(raw, spRaw, globalPrefix)) continue;

                    string pat = (sp.CustomerPattern ?? "").Trim();
                    if (string.IsNullOrEmpty(pat) || pat == "*")
                    {
                        if (globalMatch == null) globalMatch = sp;
                    }
                    else if (!string.IsNullOrEmpty(cust) && cust.IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        custSpecific = sp;
                        break;
                    }
                }

                SpecialItemMapping chosen = custSpecific ?? globalMatch;
                if (chosen != null)
                {
                    string target = EnsurePrefix(chosen.TargetErpCode.Trim(), globalPrefix);
                    return new ItemCodeTransformResult
                    {
                        ErpItemCode = target,
                        AppliedRuleNote = "Mã đặc biệt -> " + target
                    };
                }
            }

            // Priority 2: Customer Transformation Rules
            if (config.CustomerRules != null && !string.IsNullOrEmpty(cust))
            {
                foreach (CustomerItemRule rule in config.CustomerRules)
                {
                    if (rule == null || !rule.Enabled) continue;
                    string pat = (rule.CustomerPattern ?? "").Trim();
                    if (string.IsNullOrEmpty(pat)) continue;

                    if (cust.IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string effectivePrefix = !string.IsNullOrEmpty((rule.Prefix ?? "").Trim())
                            ? rule.Prefix.Trim()
                            : globalPrefix;

                        string working = StripLeadingPrefix(raw, effectivePrefix);
                        if (!string.IsNullOrEmpty(globalPrefix))
                        {
                            working = StripLeadingPrefix(working, globalPrefix);
                        }

                        if (!string.IsNullOrEmpty(rule.CutFromDelimiter))
                        {
                            int cutIdx = working.IndexOf(rule.CutFromDelimiter, StringComparison.OrdinalIgnoreCase);
                            if (cutIdx > 0)
                            {
                                working = working.Substring(0, cutIdx).Trim();
                            }
                        }

                        if (!string.IsNullOrEmpty(rule.ReplaceSource))
                        {
                            working = ReplaceIgnoreCase(working, rule.ReplaceSource, rule.ReplaceTarget ?? "");
                        }

                        if (rule.TrimEndCount > 0 && working.Length > rule.TrimEndCount)
                        {
                            working = working.Substring(0, working.Length - rule.TrimEndCount).Trim();
                        }

                        if (string.IsNullOrEmpty(working))
                        {
                            working = StripLeadingPrefix(raw, effectivePrefix);
                        }

                        string finalCode = EnsurePrefix(working, effectivePrefix);
                        string note = !string.Equals(EnsurePrefix(raw, globalPrefix), finalCode, StringComparison.OrdinalIgnoreCase)
                            ? string.Format("Quy tắc KH [{0}]", pat)
                            : "";
                        return new ItemCodeTransformResult
                        {
                            ErpItemCode = finalCode,
                            AppliedRuleNote = note
                        };
                    }
                }
            }

            // Priority 3: Global prefix
            return new ItemCodeTransformResult
            {
                ErpItemCode = EnsurePrefix(raw, globalPrefix),
                AppliedRuleNote = ""
            };
        }

        public static void UpsertSpecialItem(AppConfig config, string customerPattern, string rawItemCode, string targetErpCode, string note)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (config.SpecialItems == null) config.SpecialItems = new List<SpecialItemMapping>();

            string cleanPat = (customerPattern ?? "").Trim();
            string cleanRaw = (rawItemCode ?? "").Trim();
            string cleanTarget = EnsurePrefix((targetErpCode ?? "").Trim(), config.ItemPrefix ?? "4-");

            SpecialItemMapping existing = config.SpecialItems.FirstOrDefault(s =>
                s != null &&
                string.Equals((s.CustomerPattern ?? "").Trim(), cleanPat, StringComparison.OrdinalIgnoreCase) &&
                string.Equals((s.RawItemCode ?? "").Trim(), cleanRaw, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.Enabled = true;
                existing.TargetErpCode = cleanTarget;
                if (!string.IsNullOrEmpty(note)) existing.Note = note;
            }
            else
            {
                config.SpecialItems.Insert(0, new SpecialItemMapping
                {
                    Enabled = true,
                    CustomerPattern = cleanPat,
                    RawItemCode = cleanRaw,
                    TargetErpCode = cleanTarget,
                    Note = note ?? ""
                });
            }
        }

        public static string EnsurePrefix(string code, string prefix)
        {
            string c = (code ?? "").Trim();
            if (string.IsNullOrEmpty(c)) return "";
            string p = (prefix ?? "").Trim();
            if (string.IsNullOrEmpty(p)) return c;
            if (c.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return c;
            return p + c;
        }

        private static string StripLeadingPrefix(string code, string prefix)
        {
            string c = (code ?? "").Trim();
            string p = (prefix ?? "").Trim();
            if (!string.IsNullOrEmpty(p) && c.Length > p.Length && c.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            {
                return c.Substring(p.Length).Trim();
            }
            return c;
        }

        private static bool CodeEqualsIgnorePrefix(string rawA, string rawB, string prefix)
        {
            if (string.Equals(rawA, rawB, StringComparison.OrdinalIgnoreCase)) return true;
            string a = StripLeadingPrefix(rawA, prefix);
            string b = StripLeadingPrefix(rawB, prefix);
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static string ReplaceIgnoreCase(string input, string search, string replacement)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(search)) return input;
            int idx = input.IndexOf(search, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return input;

            var sb = new System.Text.StringBuilder();
            int pos = 0;
            while (idx >= 0)
            {
                sb.Append(input, pos, idx - pos);
                sb.Append(replacement);
                pos = idx + search.Length;
                idx = input.IndexOf(search, pos, StringComparison.OrdinalIgnoreCase);
            }
            sb.Append(input, pos, input.Length - pos);
            return sb.ToString();
        }
    }
}
