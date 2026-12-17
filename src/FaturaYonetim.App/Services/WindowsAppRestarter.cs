using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FaturaYonetim.App.Services;

public class WindowsAppRestarter : IAppRestarter
{
    public void RestartOrExit(string message)
    {
        var processPath = Environment.ProcessPath;
        var canRelaunch = !string.IsNullOrWhiteSpace(processPath)
                          && !string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase);

        if (canRelaunch)
        {
            MessageBox.Show(message, "Yedek", MessageBoxButton.OK, MessageBoxImage.Information);
            Process.Start(new ProcessStartInfo(processPath!) { UseShellExecute = true });
        }
        else
        {
            MessageBox.Show(
                message + Environment.NewLine + Environment.NewLine + "Uygulamayı Calistir.bat ile tekrar açın.",
                "Yedek",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        Application.Current.Shutdown();
    }
}
