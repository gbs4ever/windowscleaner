using System.Runtime.InteropServices;

namespace WindowsCleanup.CLI.Services;

public class CleanupService
{
    private const uint RecycleBinNoConfirmation = 0x00000001;
    private const uint RecycleBinNoProgressUi = 0x00000002;
    private const uint RecycleBinNoSound = 0x00000004;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHEmptyRecycleBinW(IntPtr window, string? rootPath, uint flags);

    public void CleanUserTemp()
    {
        ConsoleLogger.Info("Cleaning user temp files...");
        var path = Path.GetTempPath();

        CleanDirectory(path);

        ConsoleLogger.Success("User temp cleanup completed.");
    }


    public void CleanWindowsTemp()
    {
        ConsoleLogger.Info("Cleaning Windows temp files...");

        var path = @"C:\Windows\Temp";

        CleanDirectory(path);

        ConsoleLogger.Success("Windows temp cleanup completed.");
    }


    public void CleanWindowsUpdate()
    {
        ConsoleLogger.Info("Cleaning Windows Update cache...");
        var windowsUpdate = new WindowsUpdateService();
        windowsUpdate.Clean();
    }


    public void CleanAll()
    {
        CleanUserTemp();
        CleanWindowsTemp();
        CleanWindowsUpdate();
        CleanRecycleBinWithConfirmation();
    }

    private void CleanRecycleBinWithConfirmation()
    {
        while (true)
        {
            Console.Write("Permanently delete items in the Recycle Bin on all drives? (y/n): ");
            var response = Console.ReadLine();

            if (response is null)
            {
                ConsoleLogger.Warning("No response received; Recycle Bin cleanup skipped.");
                return;
            }

            if (response.Trim().Equals("n", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleLogger.Info("Recycle Bin cleanup skipped.");
                return;
            }

            if (response.Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                var result = SHEmptyRecycleBinW(
                    IntPtr.Zero,
                    null,
                    RecycleBinNoConfirmation | RecycleBinNoProgressUi | RecycleBinNoSound);

                if (result < 0)
                {
                    ConsoleLogger.Error($"Recycle Bin cleanup failed: {Marshal.GetExceptionForHR(result)?.Message} (0x{result:X8}).");
                    return;
                }

                ConsoleLogger.Success("Recycle Bin cleanup completed.");
                return;
            }

            ConsoleLogger.Warning("Please enter y or n.");
        }
    }


    private void CleanDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            Console.WriteLine($"Directory not found: {path}");
            return;
        }


        var files = Directory.GetFiles(
            path,
            "*",
            SearchOption.AllDirectories
        );


        foreach (var file in files)
        {
            try
            {
                File.SetAttributes(
                    file,
                    FileAttributes.Normal
                );

                File.Delete(file);

                Console.WriteLine($"Deleted: {file}");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Skipped: {file} - {ex.Message}"
                );
            }
        }
    }
}