using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace DigiFlowErp.Core
{
    public static class PortablePackageBuilder
    {
        public static string BuildShareableZip(string targetZipPath, string currentExePath, AppConfig currentConfig)
        {
            if (string.IsNullOrEmpty(targetZipPath))
                throw new ArgumentException("Đường dẫn file .zip không hợp lệ.");
            if (string.IsNullOrEmpty(currentExePath) || !File.Exists(currentExePath))
                throw new FileNotFoundException("Không tìm thấy file chương trình gốc: " + currentExePath);

            string outDir = Path.GetDirectoryName(targetZipPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }
            if (File.Exists(targetZipPath))
            {
                File.Delete(targetZipPath);
            }

            AppConfig cfg = currentConfig ?? new AppConfig();
            string rulesJson = ItemCodeRuleEngine.ExportRulesJson(cfg);

            string launcherBat = string.Join("\r\n", new string[]
            {
                "@echo off",
                "chcp 65001 >nul",
                "cd /d \"%~dp0\"",
                "powershell -NoProfile -ExecutionPolicy Bypass -Command \"Get-ChildItem -Path '%~dp0' -Recurse -File | Unblock-File -ErrorAction SilentlyContinue\"",
                "start \"\" \"%~dp0DigiFlowErpAutomator.exe\""
            }) + "\r\n";

            string quickGuide = string.Join("\r\n", new string[]
            {
                "====================================================================",
                "  HƯỚNG DẪN SỬ DỤNG NHANH — DIGIFLOW ERP AUTOMATOR (CHẠY OFFLINE)",
                "====================================================================",
                "",
                "1. Giải nén toàn bộ thư mục [DigiFlowErpAutomator] ra ổ đĩa (VD: D:\\DigiFlowErpAutomator).",
                "2. Nhấp đúp vào [Chay_DigiFlow_ERP_Automator.bat] hoặc [DigiFlowErpAutomator.exe] để mở.",
                "   - Có thể bấm nút [Tạo biểu tượng Desktop] ở góc trên bên phải để ghim ra màn hình chính.",
                "   - Bộ quy tắc Mã SP khách hàng (Pioneer, ESTEC/EVS/EVP & Mã đặc biệt) đã được tích hợp sẵn",
                "     trong file default_rules.json đi kèm.",
                "",
                "3. Quy trình nhập đơn hàng lên ERP (COPI06):",
                "   - Bước 1: Đăng nhập Digiwin Workflow ERP iGP và mở sẵn màn hình COPI06 ở chế độ xem (Browse).",
                "   - Bước 2: Mở hoặc kéo-thả file Excel (.xlsx) Bảng sắp xếp đơn hàng kinh doanh vào ứng dụng.",
                "   - Bước 3: Kiểm tra danh sách đơn (ĐV mặc định = PCS, ĐV giá = KG) -> Bấm [BẮT ĐẦU NHẬP VÀO COPI06].",
                "   - Bước 4: Phần mềm tự động tách theo từng Khách hàng, nhập đơn, đối soát Tổng SL & Đơn vị,",
                "             lưu đơn và tự động điền Loại ĐĐH + Mã ĐĐH vào file Excel.",
                "",
                "4. Dừng khẩn cấp bất cứ lúc nào: Nhấn phím [ESC] hoặc [F12] trên bàn phím.",
                "===================================================================="
            }) + "\r\n";

            using (var fs = new FileStream(targetZipPath, FileMode.Create, FileAccess.ReadWrite))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                ZipArchiveEntry exeEntry = zip.CreateEntry("DigiFlowErpAutomator/DigiFlowErpAutomator.exe", CompressionLevel.Optimal);
                using (var src = new FileStream(currentExePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var dst = exeEntry.Open())
                {
                    src.CopyTo(dst);
                }

                WriteTextEntry(zip, "DigiFlowErpAutomator/default_rules.json", rulesJson, new UTF8Encoding(false));
                WriteTextEntry(zip, "DigiFlowErpAutomator/Chay_DigiFlow_ERP_Automator.bat", launcherBat, new UTF8Encoding(false));
                WriteTextEntry(zip, "DigiFlowErpAutomator/HUONG_DAN_NHANH.txt", quickGuide, new UTF8Encoding(true));
            }

            return targetZipPath;
        }

        private static void WriteTextEntry(ZipArchive zip, string entryPath, string text, Encoding encoding)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryPath, CompressionLevel.Optimal);
            using (var sw = new StreamWriter(entry.Open(), encoding))
            {
                sw.Write(text);
            }
        }
    }
}
