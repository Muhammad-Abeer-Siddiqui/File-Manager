using System.Windows;
using OfflineSmartFileManager.Data;

namespace OfflineSmartFileManager;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        await LocalDatabase.InitializeAsync();
    }
}
