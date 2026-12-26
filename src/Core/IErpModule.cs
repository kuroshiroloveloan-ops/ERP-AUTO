using System;
using System.Windows.Forms;

namespace DigiFlowErp.Core
{
    public interface IErpModule
    {
        string ModuleCode { get; }
        string DisplayName { get; }
        bool IsReady { get; }
        Control CreateView(AppConfig config, string configFilePath, Action<string> logCallback);
    }
}
