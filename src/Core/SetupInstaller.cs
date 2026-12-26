using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace DigiFlowErp.Core
{
    public static class SetupInstaller
    {
        private const string UninstallRegSubKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DigiFlowErpAutomator";
        private const string LegacyUninstallRegSubKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DigiFlowErpAutomator";
        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static string GetDefaultInstallDirectory()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(Path.Combine(localAppData, "Programs"), "DigiFlowErpAutomator");
        }

        public static void StopRunningInstancesInDirectory(string installDir)
        {
            if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir)) return;
            string fullDir = Path.GetFullPath(installDir).TrimEnd('\\') + "\\";
            int currentPid = Process.GetCurrentProcess().Id;

            string[] procNames = new string[] { "DigiFlowErpAutomator", "DigiFlowErpAutomator" };
            foreach (string procName in procNames)
            {
                Process[] procs = Process.GetProcessesByName(procName);
                foreach (Process p in procs)
                {
                    try
                    {
                        if (p.Id == currentPid) continue;
                        string exePath = p.MainModule != null ? p.MainModule.FileName : "";
                        if (!string.IsNullOrEmpty(exePath) &&
                            exePath.StartsWith(fullDir, StringComparison.OrdinalIgnoreCase))
                        {
                            if (p.CloseMainWindow())
                            {
                                if (p.WaitForExit(1500)) continue;
                            }
                            p.Kill();
                            p.WaitForExit(1500);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        public static string InstallPayloadBytes(string installDir, byte[] exePayload, byte[] iconPayload)
        {
            if (string.IsNullOrEmpty(installDir))
                throw new ArgumentException("Thư mục cài đặt không hợp lệ.");
            if (exePayload == null || exePayload.Length == 0)
                throw new ArgumentException("Dữ liệu bộ cài rỗng.");

            if (!Directory.Exists(installDir))
            {
                Directory.CreateDirectory(installDir);
            }

            string targetExe = Path.Combine(installDir, "DigiFlowErpAutomator.exe");
            string tempExe = Path.Combine(installDir, "DigiFlowErpAutomator.exe.new");

            File.WriteAllBytes(tempExe, exePayload);

            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    if (File.Exists(targetExe))
                    {
                        File.Delete(targetExe);
                    }
                    File.Move(tempExe, targetExe);
                    break;
                }
                catch (IOException)
                {
                    if (attempt == 5) throw;
                    Thread.Sleep(250);
                }
            }

            if (iconPayload != null && iconPayload.Length > 0)
            {
                string targetIco = Path.Combine(installDir, "app.ico");
                try { File.WriteAllBytes(targetIco, iconPayload); } catch { }
            }

            return targetExe;
        }

        public static void CreateShortcutsAndRegisterUninstall(string installedExePath, string appVersion)
        {
            if (string.IsNullOrEmpty(installedExePath) || !File.Exists(installedExePath)) return;
            string installDir = Path.GetDirectoryName(installedExePath) ?? "";
            string icoPath = Path.Combine(installDir, "app.ico");
            string iconLocation = File.Exists(icoPath) ? (icoPath + ",0") : (installedExePath + ",0");

            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);

            // Clean up legacy brand shortcuts if upgrading
            try
            {
                string oldDesktopLnk = Path.Combine(desktopDir, "DigiFlow ERP Automator.lnk");
                if (File.Exists(oldDesktopLnk)) File.Delete(oldDesktopLnk);
                string oldStartDir = Path.Combine(programsDir, "DigiFlow ERP Automator");
                if (Directory.Exists(oldStartDir)) Directory.Delete(oldStartDir, true);
                Registry.CurrentUser.DeleteSubKeyTree(LegacyUninstallRegSubKey, false);
            }
            catch { }

            string desktopLnk = Path.Combine(desktopDir, "DigiFlow ERP Automator.lnk");
            string startMenuDir = Path.Combine(programsDir, "DigiFlow ERP Automator");
            if (!Directory.Exists(startMenuDir))
            {
                try { Directory.CreateDirectory(startMenuDir); } catch { }
            }
            string startMenuLnk = Path.Combine(startMenuDir, "DigiFlow ERP Automator.lnk");

            CreateWshShortcut(desktopLnk, installedExePath, installDir, iconLocation);
            CreateWshShortcut(startMenuLnk, installedExePath, installDir, iconLocation);

            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallRegSubKey))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "DigiFlow ERP Automator", RegistryValueKind.String);
                        key.SetValue("Publisher", "DigiFlow Software", RegistryValueKind.String);
                        key.SetValue("DisplayVersion", string.IsNullOrEmpty(appVersion) ? "1.0.0" : appVersion, RegistryValueKind.String);
                        key.SetValue("DisplayIcon", installedExePath, RegistryValueKind.String);
                        key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                        key.SetValue("UninstallString", "\"" + installedExePath + "\" --uninstall", RegistryValueKind.String);
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
            }

            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
            }
        }

        public static void RemoveShortcutsAndUninstallRegistration()
        {
            try
            {
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "DigiFlow ERP Automator.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "DigiFlow ERP Automator");
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);
            }
            catch
            {
            }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegSubKey, false);
                Registry.CurrentUser.DeleteSubKeyTree(LegacyUninstallRegSubKey, false);
            }
            catch
            {
            }

            try
            {
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
            }
        }

        private static void CreateWshShortcut(string lnkPath, string targetExePath, string workingDir, string iconLocation)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = sc.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetExePath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Tự động nhập liệu Đơn hàng Excel vào Workflow ERP iGP" });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconLocation });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch
            {
            }
        }
    }
}
