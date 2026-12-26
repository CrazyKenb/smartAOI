using SmartAOI.Core.Localization;
using System.Windows;

namespace SmartAOI
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Loc.Initialize(Loc.ZhCN);
            base.OnStartup(e);
        }
    }
}
