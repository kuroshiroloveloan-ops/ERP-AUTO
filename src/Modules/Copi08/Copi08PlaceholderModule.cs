using System;
using System.Drawing;
using System.Windows.Forms;
using DigiFlowErp.Core;

namespace DigiFlowErp.Modules.Copi08
{
    public class Copi08PlaceholderModule : IErpModule
    {
        public string ModuleCode { get { return "COPI08"; } }
        public string DisplayName { get { return "Đơn xuất / Bán hàng (COPI08 - Mở rộng)"; } }
        public bool IsReady { get { return false; } }

        public Control CreateView(AppConfig config, string configFilePath, Action<string> logCallback)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(28) };
            var card = new Panel
            {
                Dock = DockStyle.Top,
                Height = 260,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(24)
            };

            var lblTitle = new Label
            {
                Text = "Phân hệ mở rộng Giai đoạn 2: Đơn xuất / Đơn bán hàng (COPI08)",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(24, 22)
            };

            var lblDesc = new Label
            {
                Text = "Kiến trúc lõi của DigiFlow ERP Automator đã được thiết kế dùng chung cho toàn bộ hệ thống Digiwin Workflow ERP iGP:\r\n\r\n" +
                       "  • Bộ đọc/ghi Excel OpenXML không khóa file (XlsxWorkbook) đã sẵn sàng đọc Bảng kế hoạch xuất hàng / Packing List.\r\n" +
                       "  • Bộ điều khiển Win32 dùng chung (ErpWin32Driver) đã hỗ trợ nhận diện TdxRibbon, TStatusBar, TFDBEdit, TcxGridSite, F2 & Sao chép CT trước.\r\n" +
                       "  • Bộ lưu nhật ký đối soát CSV (AuditHistoryLogger) đã hỗ trợ phân loại theo từng ModuleCode (COPI06, COPI08...).\r\n\r\n" +
                       "Khi bạn sẵn sàng triển khai phần Đơn xuất, chỉ cần quay mẫu 1 lần thao tác COPI08 để kích hoạt trực tiếp trên Tab này.",
                Font = new Font("Segoe UI", 9.75f, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(24, 60),
                Size = new Size(880, 175)
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            panel.Controls.Add(card);
            return panel;
        }
    }
}
