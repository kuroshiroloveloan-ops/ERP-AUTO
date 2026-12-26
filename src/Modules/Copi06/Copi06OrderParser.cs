using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DigiFlowErp.Core;
using DigiFlowErp.Excel;

namespace DigiFlowErp.Modules.Copi06
{
    public static class Copi06OrderParser
    {
        private static readonly string[] SupportedDateFormats = new string[]
        {
            "yyyyMMdd",
            "d-MMM-yy", "dd-MMM-yy", "d-MMM-yyyy", "dd-MMM-yyyy",
            "yyyy/M/d", "yyyy/MM/dd", "yyyy-M-d", "yyyy-MM-dd",
            "d/M/yyyy", "dd/MM/yyyy", "d/M/yy", "dd/MM/yy",
            "d-M-yyyy", "dd-MM-yyyy", "d-M-yy", "dd-MM-yy",
            "yyyy.M.d", "yyyy.MM.dd", "d.M.yyyy", "dd.MM.yyyy",
            "M/d/yyyy", "MM/dd/yyyy"
        };

        public static List<Copi06OrderLine> ParseSheet(XlsxSheetData sheet, AppConfig config, string sourceFileName = null)
        {
            if (sheet == null) throw new ArgumentNullException("sheet");
            if (config == null) config = new AppConfig();

            int headerRow = DetectHeaderRow(sheet);
            bool isCompensationFile = IsCompensationText(Path.GetFileNameWithoutExtension(sourceFileName ?? ""));

            var lines = new List<Copi06OrderLine>();
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int r = headerRow + 1; r <= sheet.MaxRow; r++)
            {
                string rawDate = sheet.GetCellText(r, 1).Trim();
                string rawPo = NormalizeIdentifier(sheet.GetCellText(r, 2), sheet.GetCellNumeric(r, 2));
                string rawItem = NormalizeIdentifier(sheet.GetCellText(r, 3), sheet.GetCellNumeric(r, 3));
                string rawCust = sheet.GetCellText(r, 4).Trim();
                string rawQtyText = sheet.GetCellText(r, 5).Trim();
                double? rawQtyNum = sheet.GetCellNumeric(r, 5);

                if (string.IsNullOrEmpty(rawDate) &&
                    string.IsNullOrEmpty(rawPo) &&
                    string.IsNullOrEmpty(rawItem) &&
                    string.IsNullOrEmpty(rawQtyText) &&
                    !rawQtyNum.HasValue)
                {
                    continue;
                }

                // Skip footer markers like HSAP-003-06A when item & PO & qty are empty
                if (string.IsNullOrEmpty(rawPo) && string.IsNullOrEmpty(rawItem) && !rawQtyNum.HasValue)
                {
                    continue;
                }

                var line = new Copi06OrderLine();
                line.ExcelRow = r;
                line.CustomerPo = rawPo;
                line.RawItemCode = rawItem;
                line.CustomerName = rawCust;
                ItemCodeTransformResult tr = ItemCodeRuleEngine.Transform(rawItem, rawCust, config);
                line.ErpItemCode = tr.ErpItemCode;
                line.AppliedRuleNote = tr.AppliedRuleNote;

                DateTime orderDt;
                if (TryParseExcelDate(sheet.GetCellNumeric(r, 1), rawDate, out orderDt))
                {
                    line.HasValidOrderDate = true;
                    line.OrderDate = orderDt;
                    line.OrderDateErp = orderDt.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                }

                DateTime delivDt;
                if (TryParseExcelDate(sheet.GetCellNumeric(r, 8), sheet.GetCellText(r, 8), out delivDt))
                {
                    line.HasValidDeliveryDate = true;
                    line.DeliveryDate = delivDt;
                    line.DeliveryDateErp = delivDt.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                }

                decimal qty = 0m;
                if (rawQtyNum.HasValue)
                {
                    qty = Convert.ToDecimal(rawQtyNum.Value);
                }
                else if (!string.IsNullOrEmpty(rawQtyText))
                {
                    decimal.TryParse(rawQtyText.Replace(",", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out qty);
                }
                line.QuantityPcs = qty;

                double? weightNum = sheet.GetCellNumeric(r, 6);
                if (weightNum.HasValue)
                {
                    line.ExpectedWeightKg = Convert.ToDecimal(weightNum.Value);
                }

                string rawNote = sheet.GetCellText(r, 10).Trim();
                line.ExistingOrderType = NormalizeIdentifier(sheet.GetCellText(r, 12), sheet.GetCellNumeric(r, 12));
                line.ExistingErpOrderNo = NormalizeIdentifier(sheet.GetCellText(r, 13), sheet.GetCellNumeric(r, 13));

                if (string.IsNullOrEmpty(line.ExistingOrderType) && (isCompensationFile || IsCompensationText(rawNote)))
                {
                    line.ExistingOrderType = "2202";
                }

                var warnings = new List<string>();
                bool blocking = false;

                if (string.IsNullOrEmpty(line.RawItemCode))
                {
                    warnings.Add("Thiếu Mã Liệu");
                    blocking = true;
                }
                if (line.QuantityPcs <= 0m)
                {
                    warnings.Add("Số lượng <= 0");
                    blocking = true;
                }
                if (!line.HasValidOrderDate)
                {
                    warnings.Add("Lỗi Ngày nhận đơn");
                    blocking = true;
                }
                if (!line.HasValidDeliveryDate)
                {
                    warnings.Add("Lỗi Ngày giao hoàn thành");
                    blocking = true;
                }
                if (string.IsNullOrEmpty(line.CustomerPo) && line.ExistingOrderType != "2202")
                {
                    warnings.Add("Thiếu Số ĐH của KH (PO)");
                }
                if (line.HasValidOrderDate && line.HasValidDeliveryDate && line.DeliveryDate.Date < line.OrderDate.Date)
                {
                    warnings.Add("Cảnh báo: Ngày giao trước Ngày nhận đơn");
                }

                if (!string.IsNullOrEmpty(line.ErpItemCode))
                {
                    string dupKey = string.Format("{0}|{1}|{2}", line.CustomerPo, line.ErpItemCode, line.DeliveryDateErp);
                    if (!seenKeys.Add(dupKey))
                    {
                        warnings.Add("Cảnh báo: Trùng Mã SP + Ngày giao trong cùng PO");
                    }
                }

                line.HasBlockingError = blocking;
                line.ValidationWarning = string.Join("; ", warnings.ToArray());

                if (blocking)
                {
                    line.Selected = false;
                    line.RunStatus = "Lỗi dữ liệu: " + line.ValidationWarning;
                }
                else if (!string.IsNullOrEmpty(line.ExistingErpOrderNo))
                {
                    line.Selected = false;
                    line.RunStatus = "Đã có Mã ĐĐH: " + line.ExistingErpOrderNo;
                }
                else
                {
                    line.Selected = true;
                    if (!string.IsNullOrEmpty(line.ValidationWarning))
                        line.RunStatus = line.ValidationWarning;
                    else if (!string.IsNullOrEmpty(line.AppliedRuleNote))
                        line.RunStatus = "Chờ nhập (" + line.AppliedRuleNote + ")";
                    else
                        line.RunStatus = "Chờ nhập mới";
                }

                lines.Add(line);
            }

            return lines;
        }

        public static List<Copi06OrderBatch> BuildBatches(IEnumerable<Copi06OrderLine> lines, AppConfig config)
        {
            if (config == null) config = new AppConfig();
            var batches = new List<Copi06OrderBatch>();
            if (lines == null) return batches;

            string defaultType = string.IsNullOrEmpty(config.DefaultOrderType) ? "2201" : config.DefaultOrderType.Trim();
            string custCode = string.IsNullOrEmpty(config.DefaultCustomerCode) ? "YW01" : config.DefaultCustomerCode.Trim();

            List<Copi06OrderLine> activeLines = lines
                .Where(l => l != null && l.Selected && !l.HasBlockingError)
                .ToList();
            if (activeLines.Count == 0) return batches;

            // Preserve customer turn order as customers first appear in the Excel file
            var customerTurnOrder = new List<string>();
            var customerBuckets = new Dictionary<string, List<Copi06OrderLine>>(StringComparer.OrdinalIgnoreCase);

            foreach (Copi06OrderLine line in activeLines)
            {
                string custKey = (line.CustomerName ?? "").Trim();
                List<Copi06OrderLine> bucket;
                if (!customerBuckets.TryGetValue(custKey, out bucket))
                {
                    bucket = new List<Copi06OrderLine>();
                    customerBuckets[custKey] = bucket;
                    customerTurnOrder.Add(custKey);
                }
                bucket.Add(line);
            }

            int totalTurns = customerTurnOrder.Count;
            for (int tIdx = 0; tIdx < totalTurns; tIdx++)
            {
                string custKey = customerTurnOrder[tIdx];
                List<Copi06OrderLine> custLines = customerBuckets[custKey];
                var poMap = new Dictionary<string, Copi06OrderBatch>(StringComparer.OrdinalIgnoreCase);

                foreach (Copi06OrderLine line in custLines)
                {
                    string orderType = line.GetEffectiveOrderType(defaultType).Trim();
                    string poTrim = (line.CustomerPo ?? "").Trim();
                    string key = string.Format("{0}||{1}||{2}||{3}", custKey, orderType, line.OrderDateErp, poTrim);

                    Copi06OrderBatch batch;
                    if (!poMap.TryGetValue(key, out batch))
                    {
                        batch = new Copi06OrderBatch
                        {
                            CustomerName = custKey,
                            CustomerTurnIndex = tIdx + 1,
                            TotalCustomerTurns = totalTurns,
                            OrderType = orderType,
                            CustomerCode = custCode,
                            OrderDateErp = line.OrderDateErp,
                            CustomerPo = poTrim
                        };
                        poMap[key] = batch;
                        batches.Add(batch);
                    }
                    batch.Lines.Add(line);
                }
            }

            return batches;
        }

        public static string BuildColumnsLMClipboardText(IEnumerable<Copi06OrderLine> allLines, string defaultOrderType)
        {
            if (allLines == null) return "";
            List<Copi06OrderLine> list = allLines.OrderBy(l => l.ExcelRow).ToList();
            if (list.Count == 0) return "";

            int minRow = list.First().ExcelRow;
            int maxRow = list.Last().ExcelRow;
            var byRow = new Dictionary<int, Copi06OrderLine>();
            foreach (Copi06OrderLine l in list) byRow[l.ExcelRow] = l;

            var sb = new StringBuilder();
            for (int r = minRow; r <= maxRow; r++)
            {
                if (r > minRow) sb.Append("\r\n");
                Copi06OrderLine line;
                if (byRow.TryGetValue(r, out line))
                {
                    string erpNo = line.GetEffectiveErpOrderNo();
                    if (!string.IsNullOrEmpty(erpNo))
                    {
                        sb.Append(line.GetEffectiveOrderType(defaultOrderType));
                        sb.Append('\t');
                        sb.Append(erpNo);
                    }
                    else
                    {
                        sb.Append('\t');
                    }
                }
                else
                {
                    sb.Append('\t');
                }
            }
            return sb.ToString();
        }

        public static List<XlsxCellUpdate> BuildExcelWriteUpdates(IEnumerable<Copi06OrderLine> allLines, string defaultOrderType)
        {
            var updates = new List<XlsxCellUpdate>();
            if (allLines == null) return updates;
            foreach (Copi06OrderLine line in allLines)
            {
                if (line == null || string.IsNullOrEmpty(line.AssignedErpOrderNo)) continue;
                string ordType = line.GetEffectiveOrderType(defaultOrderType);
                updates.Add(new XlsxCellUpdate(line.ExcelRow, 12, ordType));
                updates.Add(new XlsxCellUpdate(line.ExcelRow, 13, line.AssignedErpOrderNo));
            }
            return updates;
        }

        public static void ReevaluateItemCodes(IList<Copi06OrderLine> lines, AppConfig config)
        {
            if (lines == null) return;
            if (config == null) config = new AppConfig();

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Copi06OrderLine line in lines)
            {
                if (line == null) continue;
                ItemCodeTransformResult tr = ItemCodeRuleEngine.Transform(line.RawItemCode, line.CustomerName, config);
                line.ErpItemCode = tr.ErpItemCode;
                line.AppliedRuleNote = tr.AppliedRuleNote;

                // Rebuild non-blocking duplicate warning cleanly
                var warnings = new List<string>();
                if (string.IsNullOrEmpty(line.RawItemCode)) warnings.Add("Thiếu Mã Liệu");
                if (line.QuantityPcs <= 0m) warnings.Add("Số lượng <= 0");
                if (!line.HasValidOrderDate) warnings.Add("Lỗi Ngày nhận đơn");
                if (!line.HasValidDeliveryDate) warnings.Add("Lỗi Ngày giao hoàn thành");
                if (string.IsNullOrEmpty(line.CustomerPo)) warnings.Add("Thiếu Số ĐH của KH (PO)");
                if (line.HasValidOrderDate && line.HasValidDeliveryDate && line.DeliveryDate.Date < line.OrderDate.Date)
                {
                    warnings.Add("Cảnh báo: Ngày giao trước Ngày nhận đơn");
                }
                if (!string.IsNullOrEmpty(line.ErpItemCode))
                {
                    string dupKey = string.Format("{0}|{1}|{2}", line.CustomerPo, line.ErpItemCode, line.DeliveryDateErp);
                    if (!seenKeys.Add(dupKey))
                    {
                        warnings.Add("Cảnh báo: Trùng Mã SP + Ngày giao trong cùng PO");
                    }
                }
                line.ValidationWarning = string.Join("; ", warnings.ToArray());

                if (string.IsNullOrEmpty(line.AssignedErpOrderNo))
                {
                    if (line.HasBlockingError)
                    {
                        line.RunStatus = "Lỗi dữ liệu: " + line.ValidationWarning;
                    }
                    else if (!string.IsNullOrEmpty(line.ExistingErpOrderNo))
                    {
                        line.RunStatus = !string.IsNullOrEmpty(line.AppliedRuleNote)
                            ? string.Format("Đã có Mã ĐĐH: {0} ({1})", line.ExistingErpOrderNo, line.AppliedRuleNote)
                            : ("Đã có Mã ĐĐH: " + line.ExistingErpOrderNo);
                    }
                    else if (!string.IsNullOrEmpty(line.ValidationWarning))
                    {
                        line.RunStatus = line.ValidationWarning;
                    }
                    else if (!string.IsNullOrEmpty(line.AppliedRuleNote))
                    {
                        line.RunStatus = "Chờ nhập (" + line.AppliedRuleNote + ")";
                    }
                    else
                    {
                        line.RunStatus = "Chờ nhập mới";
                    }
                }
            }
        }

        public static string ApplyItemPrefix(string rawItem, string prefix)
        {
            return ItemCodeRuleEngine.EnsurePrefix(rawItem, prefix);
        }

        public static bool TryParseExcelDate(double? numericValue, string textValue, out DateTime date)
        {
            date = default(DateTime);
            if (numericValue.HasValue && numericValue.Value > 25000 && numericValue.Value < 90000)
            {
                try
                {
                    date = DateTime.FromOADate(numericValue.Value).Date;
                    return true;
                }
                catch { }
            }

            string txt = (textValue ?? "").Trim();
            if (string.IsNullOrEmpty(txt)) return false;

            DateTime parsed;
            if (DateTime.TryParseExact(txt, SupportedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out parsed))
            {
                date = parsed.Date;
                return true;
            }
            if (DateTime.TryParse(txt, new CultureInfo("vi-VN"), DateTimeStyles.AllowWhiteSpaces, out parsed))
            {
                date = parsed.Date;
                return true;
            }
            if (DateTime.TryParse(txt, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out parsed))
            {
                date = parsed.Date;
                return true;
            }
            return false;
        }

        private static int DetectHeaderRow(XlsxSheetData sheet)
        {
            int limit = Math.Min(12, sheet.MaxRow);
            for (int r = 1; r <= limit; r++)
            {
                string c2 = sheet.GetCellText(r, 2);
                string c3 = sheet.GetCellText(r, 3);
                if ((c3.IndexOf("Mã Liệu", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (c3.IndexOf("料", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (c2.IndexOf("Số đơn hàng", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return r;
                }
            }
            return 4;
        }

        private static bool IsCompensationText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return Regex.IsMatch(text, @"(^|[\s\-_(\[\.])bù($|[\s\-_)\]\.])", RegexOptions.IgnoreCase);
        }

        private static string NormalizeIdentifier(string rawText, double? numericValue)
        {
            string txt = (rawText ?? "").Trim();
            if (string.IsNullOrEmpty(txt) && !numericValue.HasValue) return "";
            if (numericValue.HasValue && (txt.IndexOf('E') >= 0 || txt.IndexOf('e') >= 0 || txt.EndsWith(".0")))
            {
                double v = numericValue.Value;
                if (Math.Abs(v - Math.Round(v)) < 1e-6 && Math.Abs(v) < 1e16)
                {
                    return ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
                }
            }
            return txt;
        }
    }
}
