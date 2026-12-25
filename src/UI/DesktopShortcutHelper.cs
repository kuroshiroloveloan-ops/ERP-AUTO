using System;
using System.IO;
using System.Reflection;

namespace VonmaxErp.UI
{
    public static class DesktopShortcutHelper
    {
        public static string CreateDesktopShortcut(string targetExePath, string shortcutName, string description)
        {
            if (string.IsNullOrEmpty(targetExePath) || !File.Exists(targetExePath))
            {
                throw new FileNotFoundException("Không tìm thấy file chương trình: " + targetExePath);
            }

            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string lnkPath = Path.Combine(desktopDir, shortcutName + ".lnk");

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("Không khởi tạo được WScript.Shell để tạo biểu tượng.");
            }

            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                null,
                shell,
                new object[] { lnkPath });

            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExePath });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetExePath) });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description ?? "" });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExePath + ",0" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);

            return lnkPath;
        }
    }
}
