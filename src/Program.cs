using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using VonmaxErp.Core;
using VonmaxErp.Modules.Copi06;
using VonmaxErp.Modules.Copi08;
using VonmaxErp.UI;
using VonmaxErp.Win32;

namespace VonmaxErp
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try { NativeWin32.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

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
