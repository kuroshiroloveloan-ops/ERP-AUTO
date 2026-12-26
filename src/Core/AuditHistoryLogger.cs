using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace DigiFlowErp.Core
{
    public class AuditHistoryEntry
    {
        public DateTime Timestamp { get; set; }
        public string ModuleCode { get; set; }
        public string SourceFile { get; set; }
        public string CustomerPo { get; set; }
        public string OrderType { get; set; }
        public string ErpOrderNo { get; set; }
        public int LineCount { get; set; }
        public decimal TotalQuantity { get; set; }
        public bool Confirmed { get; set; }
        public string Note { get; set; }
    }

    public static class AuditHistoryLogger
    {
        private static readonly object SyncLock = new object();

        public static string Append(string logDirectory, AuditHistoryEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (string.IsNullOrEmpty(logDirectory))
            {
                logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            }
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            DateTime ts = entry.Timestamp == default(DateTime) ? DateTime.Now : entry.Timestamp;
            string fileName = string.Format("history_{0:yyyyMM}.csv", ts);
            string fullPath = Path.Combine(logDirectory, fileName);

            lock (SyncLock)
            {
                string targetPath = fullPath;
                try
                {
                    WriteEntryToFile(targetPath, ts, entry);
                    return targetPath;
                }
                catch (IOException)
                {
                    string fallbackPath = Path.Combine(logDirectory, string.Format("history_{0:yyyyMM}_pending.csv", ts));
                    WriteEntryToFile(fallbackPath, ts, entry);
                    return fallbackPath;
                }
            }
        }

        private static void WriteEntryToFile(string path, DateTime ts, AuditHistoryEntry entry)
        {
            bool writeHeader = !File.Exists(path);
            var sb = new StringBuilder();
            if (writeHeader)
            {
                sb.AppendLine("Timestamp,ModuleCode,SourceFile,CustomerPo,OrderType,ErpOrderNo,LineCount,TotalQuantity,Confirmed,Note");
            }
            sb.AppendLine(string.Join(",", new string[]
            {
                EscapeCsv(ts.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(entry.ModuleCode),
                EscapeCsv(entry.SourceFile),
                EscapeCsv(entry.CustomerPo),
                EscapeCsv(entry.OrderType),
                EscapeCsv(entry.ErpOrderNo),
                entry.LineCount.ToString(CultureInfo.InvariantCulture),
                entry.TotalQuantity.ToString(CultureInfo.InvariantCulture),
                entry.Confirmed ? "YES" : "NO",
                EscapeCsv(entry.Note)
            }));

            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string EscapeCsv(string val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            if (val.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + val.Replace("\"", "\"\"") + "\"";
            }
            return val;
        }
    }
}
