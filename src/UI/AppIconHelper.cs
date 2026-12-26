using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DigiFlowErp.UI
{
    public static class AppIconHelper
    {
        public const string EmbeddedResourceName = "DigiFlowErp.app.ico";
        private static Icon _cachedIcon;

        public static Icon GetAppIcon()
        {
            if (_cachedIcon != null) return _cachedIcon;

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(EmbeddedResourceName))
                {
                    if (s != null)
                    {
                        _cachedIcon = new Icon(s);
                        return _cachedIcon;
                    }
                }
            }
            catch
            {
            }

            try
            {
                string loc = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(loc) && File.Exists(loc))
                {
                    _cachedIcon = Icon.ExtractAssociatedIcon(loc);
                    return _cachedIcon;
                }
            }
            catch
            {
            }

            return null;
        }

        public static void Apply(Form form)
        {
            if (form == null) return;
            Icon ico = GetAppIcon();
            if (ico != null)
            {
                form.Icon = ico;
                form.Tag = "DigiFlowCustomIcon";
            }
        }

        public static bool HasCustomIconApplied(Form form)
        {
            if (form == null || form.Icon == null) return false;
            Icon appIco = GetAppIcon();
            return appIco != null && form.Icon.Handle == appIco.Handle;
        }
    }
}
