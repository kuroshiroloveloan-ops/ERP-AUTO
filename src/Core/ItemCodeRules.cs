using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace DigiFlowErp.Core
{
    public class RulesBackupBundle
    {
        public string ItemPrefix { get; set; }
        public List<CustomerItemRule> CustomerRules { get; set; }
        public List<SpecialItemMapping> SpecialItems { get; set; }
    }
    public static class CustomerRuleModes
    {
        public const string KeepOriginal = "KeepOriginal";
        public const string BeforeDelimiter = "BeforeDelimiter";
        public const string AfterDelimiter = "AfterDelimiter";
        public const string BetweenDelimiters = "BetweenDelimiters";
        public const string SegmentByDelimiter = "SegmentByDelimiter";
        public const string LongestDigits = "LongestDigits";
        public const string AllDigits = "AllDigits";
        public const string TrimChars = "TrimChars";
        public const string Substring = "Substring";
        public const string RegexExtract = "RegexExtract";

        public static string GetDisplayTitle(string mode)
        {
            switch (mode ?? "")
            {
                case BeforeDelimiter: return "Lấy phần TRƯỚC ký tự phân cách (VD: trước '/')";
                case AfterDelimiter: return "Lấy phần SAU ký tự phân cách (VD: sau '-')";
                case BetweenDelimiters: return "Lấy phần ở GIỮA 2 ký tự (chữ + số)";
                case SegmentByDelimiter: return "Tách theo dấu, lấy phần thứ K (1, 2, 3...)";
                case LongestDigits: return "Chỉ lấy CỤM SỐ CHÍNH (VD: C12-769311 -> 769311)";
                case AllDigits: return "Chỉ lấy TẤT CẢ chữ số 0-9 (bỏ hết chữ cái)";
                case TrimChars: return "Cắt bỏ N ký tự đầu / M ký tự cuối";
                case Substring: return "Lấy theo vị trí (từ ký tự X, lấy Y ký tự)";
                case RegexExtract: return "Biểu thức nâng cao (Regex)";
                default: return "Giữ nguyên mã gốc (chỉ thêm 4-)";
            }
        }
    }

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

        public SpecialItemMapping Clone()
        {
            return new SpecialItemMapping
            {
                Enabled = Enabled,
                CustomerPattern = CustomerPattern,
                RawItemCode = RawItemCode,
                TargetErpCode = TargetErpCode,
                Note = Note
            };
        }
    }

    public class CustomerItemRule
    {
        public bool Enabled { get; set; }
        public string CustomerPattern { get; set; }
        public string RuleMode { get; set; }
        public string Delimiter1 { get; set; }
        public string Delimiter2 { get; set; }
        public int NumberParam1 { get; set; }
        public int NumberParam2 { get; set; }
        public string RegexPattern { get; set; }

        // Post-processing / legacy compatible fields
        public string CutFromDelimiter { get; set; }
        public string ReplaceSource { get; set; }
        public string ReplaceTarget { get; set; }
        public int TrimStartCount { get; set; }
        public int TrimEndCount { get; set; }
        public string Prefix { get; set; }
        public string Note { get; set; }

        public CustomerItemRule()
        {
            Enabled = true;
            CustomerPattern = "";
            RuleMode = CustomerRuleModes.KeepOriginal;
            Delimiter1 = "";
            Delimiter2 = "";
            NumberParam1 = 1;
            NumberParam2 = 0;
            RegexPattern = "";
            CutFromDelimiter = "";
            ReplaceSource = "";
            ReplaceTarget = "";
            TrimStartCount = 0;
            TrimEndCount = 0;
            Prefix = "";
            Note = "";
        }

        public void NormalizeLegacyFields()
        {
            if (string.IsNullOrEmpty(RuleMode))
            {
                RuleMode = CustomerRuleModes.KeepOriginal;
            }
            if (RuleMode == CustomerRuleModes.KeepOriginal && !string.IsNullOrEmpty(CutFromDelimiter))
            {
                RuleMode = CustomerRuleModes.BeforeDelimiter;
                if (string.IsNullOrEmpty(Delimiter1)) Delimiter1 = CutFromDelimiter;
            }
            if (RuleMode == CustomerRuleModes.BeforeDelimiter && string.IsNullOrEmpty(Delimiter1) && !string.IsNullOrEmpty(CutFromDelimiter))
            {
                Delimiter1 = CutFromDelimiter;
            }
        }

        public CustomerItemRule Clone()
        {
            return new CustomerItemRule
            {
                Enabled = Enabled,
                CustomerPattern = CustomerPattern ?? "",
                RuleMode = RuleMode ?? CustomerRuleModes.KeepOriginal,
                Delimiter1 = Delimiter1 ?? "",
                Delimiter2 = Delimiter2 ?? "",
                NumberParam1 = NumberParam1,
                NumberParam2 = NumberParam2,
                RegexPattern = RegexPattern ?? "",
                CutFromDelimiter = CutFromDelimiter ?? "",
                ReplaceSource = ReplaceSource ?? "",
                ReplaceTarget = ReplaceTarget ?? "",
                TrimStartCount = TrimStartCount,
                TrimEndCount = TrimEndCount,
                Prefix = Prefix ?? "",
                Note = Note ?? ""
            };
        }

        public string BuildSummaryDescription()
        {
            NormalizeLegacyFields();
            string desc;
            switch (RuleMode)
            {
                case CustomerRuleModes.BeforeDelimiter:
                    desc = string.Format("Lấy phần TRƯỚC '{0}'", Delimiter1);
                    break;
                case CustomerRuleModes.AfterDelimiter:
                    desc = string.Format("Lấy phần SAU '{0}'", Delimiter1);
                    break;
                case CustomerRuleModes.BetweenDelimiters:
                    desc = string.Format("Lấy phần GIỮA '{0}' và '{1}'", Delimiter1, Delimiter2);
                    break;
                case CustomerRuleModes.SegmentByDelimiter:
                    desc = string.Format("Tách theo '{0}', lấy phần thứ {1}", Delimiter1, Math.Max(1, NumberParam1));
                    break;
                case CustomerRuleModes.LongestDigits:
                    desc = "Chỉ lấy CỤM SỐ CHÍNH (dãy số dài nhất)";
                    break;
                case CustomerRuleModes.AllDigits:
                    desc = "Chỉ lấy TẤT CẢ chữ số (0-9)";
                    break;
                case CustomerRuleModes.TrimChars:
                    desc = string.Format("Bỏ {0} ký tự đầu, bỏ {1} ký tự cuối", Math.Max(0, TrimStartCount), Math.Max(0, TrimEndCount));
                    break;
                case CustomerRuleModes.Substring:
                    desc = string.Format("Từ vị trí {0}, lấy {1} ký tự", Math.Max(1, NumberParam1), Math.Max(1, NumberParam2));
                    break;
                case CustomerRuleModes.RegexExtract:
                    desc = string.Format("Mẫu Regex: {0}", RegexPattern);
                    break;
                default:
                    desc = "Giữ nguyên mã gốc";
                    break;
            }

            if (!string.IsNullOrEmpty(ReplaceSource))
            {
                desc += string.Format(" + Thay '{0}'->'{1}'", ReplaceSource, ReplaceTarget ?? "");
            }
            if (RuleMode != CustomerRuleModes.TrimChars && (TrimStartCount > 0 || TrimEndCount > 0))
            {
                desc += string.Format(" + Cắt({0} đầu, {1} cuối)", Math.Max(0, TrimStartCount), Math.Max(0, TrimEndCount));
            }
            return desc;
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
                    RuleMode = CustomerRuleModes.BeforeDelimiter,
                    Delimiter1 = "/",
                    CutFromDelimiter = "/",
                    Note = "Pioneer (TPV/TRD): Cắt sạch từ dấu / trở đi (VD: TYF7482-A/VI -> 4-TYF7482-A)"
                },
                new CustomerItemRule
                {
                    Enabled = true,
                    CustomerPattern = "ESTEC, EVS, EVP, EIP",
                    RuleMode = CustomerRuleModes.LongestDigits,
                    Note = "ESTEC (EVS/EVP/EIP): Chỉ lấy cụm số chính (VD: C12-769311 -> 4-769311)"
                }
            };
        }

        public static bool CustomerMatchesPattern(string customerName, string patternList)
        {
            string cust = (customerName ?? "").Trim();
            string pat = (patternList ?? "").Trim();
            if (string.IsNullOrEmpty(cust) || string.IsNullOrEmpty(pat)) return false;

            string[] tokens = pat.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawTok in tokens)
            {
                string tok = rawTok.Trim();
                if (tok.Length == 0) continue;
                if (tok == "*" || cust.IndexOf(tok, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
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

                    if (!CodeEqualsIgnorePrefix(raw, spRaw, globalPrefix)) continue;

                    string pat = (sp.CustomerPattern ?? "").Trim();
                    if (string.IsNullOrEmpty(pat) || pat == "*")
                    {
                        if (globalMatch == null) globalMatch = sp;
                    }
                    else if (CustomerMatchesPattern(cust, pat))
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
                    if (!CustomerMatchesPattern(cust, rule.CustomerPattern)) continue;

                    rule.NormalizeLegacyFields();
                    string effectivePrefix = !string.IsNullOrEmpty((rule.Prefix ?? "").Trim())
                        ? rule.Prefix.Trim()
                        : globalPrefix;

                    string baseRaw = StripLeadingPrefix(raw, effectivePrefix);
                    if (!string.IsNullOrEmpty(globalPrefix))
                    {
                        baseRaw = StripLeadingPrefix(baseRaw, globalPrefix);
                    }

                    string working = ApplyPrimaryRuleMode(baseRaw, rule);

                    // Optional extra Replace & Trim modifiers
                    if (!string.IsNullOrEmpty(rule.ReplaceSource))
                    {
                        working = ReplaceIgnoreCase(working, rule.ReplaceSource, rule.ReplaceTarget ?? "");
                    }

                    if (rule.RuleMode != CustomerRuleModes.TrimChars)
                    {
                        if (rule.TrimStartCount > 0 && working.Length > rule.TrimStartCount)
                        {
                            working = working.Substring(rule.TrimStartCount).Trim();
                        }
                        if (rule.TrimEndCount > 0 && working.Length > rule.TrimEndCount)
                        {
                            working = working.Substring(0, working.Length - rule.TrimEndCount).Trim();
                        }
                    }

                    if (string.IsNullOrEmpty(working))
                    {
                        working = baseRaw;
                    }

                    string finalCode = EnsurePrefix(working, effectivePrefix);
                    string note = !string.Equals(EnsurePrefix(raw, globalPrefix), finalCode, StringComparison.OrdinalIgnoreCase)
                        ? string.Format("Quy tắc KH [{0}]", (rule.CustomerPattern ?? "").Trim())
                        : "";
                    return new ItemCodeTransformResult
                    {
                        ErpItemCode = finalCode,
                        AppliedRuleNote = note
                    };
                }
            }

            // Priority 3: Global prefix
            return new ItemCodeTransformResult
            {
                ErpItemCode = EnsurePrefix(raw, globalPrefix),
                AppliedRuleNote = ""
            };
        }

        private static string ApplyPrimaryRuleMode(string input, CustomerItemRule rule)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string d1 = !string.IsNullOrEmpty(rule.Delimiter1) ? rule.Delimiter1 : (rule.CutFromDelimiter ?? "");
            string d2 = rule.Delimiter2 ?? "";

            switch (rule.RuleMode ?? CustomerRuleModes.KeepOriginal)
            {
                case CustomerRuleModes.BeforeDelimiter:
                {
                    if (!string.IsNullOrEmpty(d1))
                    {
                        int idx = input.IndexOf(d1, StringComparison.OrdinalIgnoreCase);
                        if (idx > 0) return input.Substring(0, idx).Trim();
                    }
                    return input;
                }

                case CustomerRuleModes.AfterDelimiter:
                {
                    if (!string.IsNullOrEmpty(d1))
                    {
                        int idx = input.IndexOf(d1, StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0 && idx + d1.Length < input.Length)
                        {
                            return input.Substring(idx + d1.Length).Trim();
                        }
                    }
                    return input;
                }

                case CustomerRuleModes.BetweenDelimiters:
                {
                    string sub = input;
                    if (!string.IsNullOrEmpty(d1))
                    {
                        int idx1 = sub.IndexOf(d1, StringComparison.OrdinalIgnoreCase);
                        if (idx1 >= 0 && idx1 + d1.Length < sub.Length)
                        {
                            sub = sub.Substring(idx1 + d1.Length);
                        }
                    }
                    if (!string.IsNullOrEmpty(d2))
                    {
                        int idx2 = sub.IndexOf(d2, StringComparison.OrdinalIgnoreCase);
                        if (idx2 > 0)
                        {
                            sub = sub.Substring(0, idx2);
                        }
                    }
                    return sub.Trim();
                }

                case CustomerRuleModes.SegmentByDelimiter:
                {
                    if (!string.IsNullOrEmpty(d1))
                    {
                        string[] parts = input.Split(new string[] { d1 }, StringSplitOptions.None);
                        int targetIdx = Math.Max(1, rule.NumberParam1) - 1;
                        if (targetIdx >= 0 && targetIdx < parts.Length)
                        {
                            string candidate = parts[targetIdx].Trim();
                            if (!string.IsNullOrEmpty(candidate)) return candidate;
                        }
                    }
                    return input;
                }

                case CustomerRuleModes.LongestDigits:
                {
                    MatchCollection matches = Regex.Matches(input, @"\d+");
                    string longest = "";
                    foreach (Match m in matches)
                    {
                        // If tie in length, prefer the later numeric block (e.g. prefix C123-456 -> 456)
                        if (m.Value.Length >= longest.Length && m.Value.Length > 0)
                        {
                            longest = m.Value;
                        }
                    }
                    return !string.IsNullOrEmpty(longest) ? longest : input;
                }

                case CustomerRuleModes.AllDigits:
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < input.Length; i++)
                    {
                        if (char.IsDigit(input[i])) sb.Append(input[i]);
                    }
                    return sb.Length > 0 ? sb.ToString() : input;
                }

                case CustomerRuleModes.TrimChars:
                {
                    string s = input;
                    int dropStart = Math.Max(0, rule.TrimStartCount);
                    int dropEnd = Math.Max(0, rule.TrimEndCount);
                    if (dropStart + dropEnd < s.Length)
                    {
                        return s.Substring(dropStart, s.Length - dropStart - dropEnd).Trim();
                    }
                    return s;
                }

                case CustomerRuleModes.Substring:
                {
                    int startIdx = Math.Max(1, rule.NumberParam1) - 1;
                    int len = rule.NumberParam2;
                    if (startIdx < input.Length)
                    {
                        if (len <= 0 || startIdx + len >= input.Length)
                            return input.Substring(startIdx).Trim();
                        return input.Substring(startIdx, len).Trim();
                    }
                    return input;
                }

                case CustomerRuleModes.RegexExtract:
                {
                    if (!string.IsNullOrEmpty(rule.RegexPattern))
                    {
                        try
                        {
                            Match m = Regex.Match(input, rule.RegexPattern, RegexOptions.IgnoreCase);
                            if (m.Success)
                            {
                                string val = (m.Groups.Count > 1 && m.Groups[1].Success)
                                    ? m.Groups[1].Value
                                    : m.Value;
                                if (!string.IsNullOrEmpty(val)) return val.Trim();
                            }
                        }
                        catch { }
                    }
                    return input;
                }

                default:
                    return input;
            }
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

        public static string ExportRulesJson(AppConfig config)
        {
            if (config == null) config = new AppConfig();
            var bundle = new RulesBackupBundle
            {
                ItemPrefix = config.ItemPrefix ?? "4-",
                CustomerRules = config.CustomerRules ?? new List<CustomerItemRule>(),
                SpecialItems = config.SpecialItems ?? new List<SpecialItemMapping>()
            };
            var ser = new JavaScriptSerializer();
            return ser.Serialize(bundle);
        }

        public static void ImportRulesJson(AppConfig targetConfig, string json)
        {
            if (targetConfig == null) throw new ArgumentNullException("targetConfig");
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("Dữ liệu file quy tắc trống.");

            var ser = new JavaScriptSerializer();
            RulesBackupBundle bundle = ser.Deserialize<RulesBackupBundle>(json);
            if (bundle == null) throw new InvalidOperationException("Định dạng file quy tắc không hợp lệ.");

            if (!string.IsNullOrEmpty(bundle.ItemPrefix))
            {
                targetConfig.ItemPrefix = bundle.ItemPrefix;
            }
            if (bundle.CustomerRules != null)
            {
                foreach (CustomerItemRule r in bundle.CustomerRules)
                {
                    if (r != null) r.NormalizeLegacyFields();
                }
                targetConfig.CustomerRules = bundle.CustomerRules;
            }
            if (bundle.SpecialItems != null)
            {
                targetConfig.SpecialItems = bundle.SpecialItems;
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

            var sb = new StringBuilder();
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
