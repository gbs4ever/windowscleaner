using System.ServiceProcess;

namespace WindowsCleanup.CLI.Services;

public class WindowsUpdateService 
{
    public void Clean()
    {
        ConsoleLogger.Info(
            "Cleaning Windows Update cache..."
        );


        try
        {
            StopService("wuauserv");
            StopService("BITS");

            CleanupService.CleanDirectory(@"C:\Windows\SoftwareDistribution\Download", listDeleted: false);

            ConsoleLogger.Success("Windows Update cleanup completed.");
        }
        catch (Exception ex)
        {
            ConsoleLogger.Error($"Windows Update cleanup failed: {ex.Message}");
        }
        finally
        {
            // Always turn the services back on, even if something above failed.
            TryStartService("BITS");
            TryStartService("wuauserv");
        }
    }


    private void TryStartService(string name)
    {
        try
        {
            StartService(name);
        }
        catch (Exception ex)
        {
            ConsoleLogger.Error($"Could not restart {name}: {ex.Message}");
        }
    }


    private void StopService(string name)
    {
        using var service =
            new ServiceController(name);


        if (service.Status != ServiceControllerStatus.Stopped)
        {
            ConsoleLogger.Info(
                $"Stopping {name}"
            );

            service.Stop();

            service.WaitForStatus(
                ServiceControllerStatus.Stopped,
                TimeSpan.FromSeconds(30)
            );
        }
    }


    private void StartService(string name)
    {
        using var service =
            new ServiceController(name);


        if (service.Status != ServiceControllerStatus.Running)
        {
            ConsoleLogger.Info(
                $"Starting {name}"
            );

            service.Start();

            service.WaitForStatus(
                ServiceControllerStatus.Running,
                TimeSpan.FromSeconds(30)
            );
        }
    }
}
