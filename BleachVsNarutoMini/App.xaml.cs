using System.Windows;

namespace BleachVsNarutoMini
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            new BleachVsNarutoMini.UI.GameWindow().Show();
        }
    }

}
