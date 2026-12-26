using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DigiFlowErp.Core;

[assembly: AssemblyTitle("DigiFlow ERP Automator Setup")]
[assembly: AssemblyDescription("Bộ cài đặt 1-click & khởi chạy ngay DigiFlow ERP Automator")]
[assembly: AssemblyCompany("DigiFlow Software")]
[assembly: AssemblyProduct("DigiFlow ERP Automator")]
[assembly: AssemblyCopyright("Copyright © 2026 DigiFlow Software")]
[assembly: ComVisible(false)]
#if !CUSTOM_BUILD_VERSION
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
#endif

namespace DigiFlowErp.Setup
{
    public static class SetupProgram
    {
        private const string PayloadExeResource = "DigiFlowSetup.Payload.exe";
        private const string PayloadIconResource = "DigiFlowSetup.app.ico";

        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string installDir = SetupInstaller.GetDefaultInstallDirectory();
            bool createShortcuts = true;
            bool launchAfterInstall = true;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i] ?? "";
                    if (string.Equals(a, "--install-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        installDir = args[++i];
                    }
                    else if (string.Equals(a, "--no-shortcuts", StringComparison.OrdinalIgnoreCase))
                    {
                        createShortcuts = false;
                    }
                    else if (string.Equals(a, "--no-launch", StringComparison.OrdinalIgnoreCase))
                    {
                        launchAfterInstall = false;
                    }
                }
            }

            try
            {
                byte[] exeBytes = ReadRequiredResource(PayloadExeResource);
                byte[] icoBytes = ReadOptionalResource(PayloadIconResource);

                SetupInstaller.StopRunningInstancesInDirectory(installDir);
                string installedExe = SetupInstaller.InstallPayloadBytes(installDir, exeBytes, icoBytes);

                if (createShortcuts)
                {
                    string ver = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
                    SetupInstaller.CreateShortcutsAndRegisterUninstall(installedExe, ver);
                }

                if (launchAfterInstall)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = installedExe,
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }

                return 0;
            }
            catch (Exception ex)
            {
                if (launchAfterInstall)
                {
                    MessageBox.Show(
                        "Không thể khởi tạo DigiFlow ERP Automator:\r\n" + ex.Message,
                        "DigiFlow ERP Automator Setup",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                else
                {
                    Console.Error.WriteLine(ex.ToString());
                }
                return 1;
            }
        }

        private static byte[] ReadRequiredResource(string name)
        {
            byte[] data = ReadOptionalResource(name);
            if (data == null || data.Length == 0)
            {
                throw new InvalidOperationException("Không tìm thấy gói dữ liệu nhúng trong bộ cài: " + name);
            }
            return data;
        }

        private static byte[] ReadOptionalResource(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
    }
}
