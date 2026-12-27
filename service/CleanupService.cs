using System.Runtime.InteropServices;

namespace WindowsCleanup.CLI.Services;

public class CleanupService
{
    private const uint RecycleBinNoConfirmation = 0x00000001;
    private const uint RecycleBinNoProgressUi = 0x00000002;
    private const uint RecycleBinNoSound = 0x00000004;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHEmptyRecycleBinW(IntPtr window, string? rootPath, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHQueryRecycleBinW(string? rootPath, ref RecycleBinInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct RecycleBinInfo
    {
        public uint StructSize;
        public long TotalBytes;
        public long ItemCount;
    }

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
        // Windows returns E_UNEXPECTED ("Catastrophic failure") when asked to empty a bin that is already empty.
        if (IsRecycleBinEmpty())
        {
            ConsoleLogger.Info("Recycle Bin is already empty.");
            return;
        }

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


    private static bool IsRecycleBinEmpty()
    {
        var info = new RecycleBinInfo { StructSize = (uint)Marshal.SizeOf<RecycleBinInfo>() };

        return SHQueryRecycleBinW(null, ref info) == 0 && info.ItemCount == 0;
    }


    internal static void CleanDirectory(string path, bool listDeleted = true)
    {
        if (!Directory.Exists(path))
        {
            Console.WriteLine($"Directory not found: {path}");
            return;
        }

        // Skip folders Windows won't let us open, and don't follow links to other places.
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };

        foreach (var file in Directory.GetFiles(path, "*", options))
        {
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);

                if (listDeleted)
                {
                    Console.WriteLine($"Deleted: {file}");
                }
            }
            catch (Exception ex)
            {
                ConsoleLogger.Warning($"Skipped: {file} - {ex.Message}");
            }
        }

        // Remove the folders that are now empty, deepest first. Folders with files left in them stay.
        foreach (var folder in Directory.GetDirectories(path, "*", options).OrderByDescending(f => f.Length))
        {
            try
            {
                if (!Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    Directory.Delete(folder);
                }
            }
            catch (Exception ex)
            {
                ConsoleLogger.Warning($"Skipped folder: {folder} - {ex.Message}");
            }
        }
    }
}
