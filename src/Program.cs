using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using DigiFlowErp.Core;
using DigiFlowErp.Modules.Copi06;
using DigiFlowErp.Modules.Copi08;
using DigiFlowErp.UI;
using DigiFlowErp.Win32;

namespace DigiFlowErp
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try { NativeWin32.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0 && string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                DialogResult dr = MessageBox.Show(
                    "Bạn có muốn gỡ bỏ biểu tượng DigiFlow ERP Automator khỏi Desktop và Start Menu không?\r\n(Các file lịch sử đơn hàng CSV vẫn được giữ an toàn).",
                    "Gỡ cài đặt DigiFlow ERP Automator",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (dr == DialogResult.Yes)
                {
                    SetupInstaller.RemoveShortcutsAndUninstallRegistration();
                    MessageBox.Show("Đã gỡ bỏ biểu tượng DigiFlow ERP Automator thành công.", "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string configPath = Path.Combine(baseDir, "config.json");
            string logDir = Path.Combine(baseDir, "logs");

            AppConfig config = AppConfig.Load(configPath);
            var copi06 = new Copi06Module(logDir);
            var copi08 = new Copi08PlaceholderModule();
            var modules = new List<IErpModule> { copi06, copi08 };

            var mainForm = new MainForm(config, configPath, logDir, modules);
            mainForm.Shown += delegate
            {
                string initialPath = (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0]))
                    ? args[0]
                    : config.LastOpenedExcelPath;

                if (!string.IsNullOrEmpty(initialPath))
                {
                    try
                    {
                        if (File.Exists(initialPath))
                        {
                            copi06.ActiveView.LoadExcelFile(initialPath);
                        }
                    }
                    catch { }
                }
            };

            Application.Run(mainForm);
        }
    }
}
