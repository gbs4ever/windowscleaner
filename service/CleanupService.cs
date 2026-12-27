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


    // Returns true if the last thing the user did was finish or cancel, so there is no need to ask for another key.
    public bool CleanAll()
    {
        CleanUserTemp();
        CleanWindowsTemp();
        CleanWindowsUpdate();
        return ShowOptionalMenu();
    }

    // Extra cleanup you choose with one key press. Choices that don't apply are not shown.
    private static bool ShowOptionalMenu()
    {
        if (Console.IsInputRedirected)
        {
            ConsoleLogger.Warning("Optional cleanup skipped, because there is no keyboard to ask.");
            return false;
        }

        var bin = GetRecycleBinInfo();
        var disks = WslDiskCleaner.FindDisks();
        var hasBin = bin.ItemCount > 0;
        var hasDisks = disks.Count > 0;

        Console.WriteLine();
        if (!hasBin && !hasDisks)
        {
            ConsoleLogger.Info("Recycle Bin is already empty.");
            return false;
        }

        WriteMenu("Optional cleanup:");
        if (hasBin)
        {
            WriteMenu($"  1 = Permanently empty the Recycle Bin ({bin.ItemCount:N0} items, {FormatSize(bin.TotalBytes)})");
        }
        if (hasDisks)
        {
            WriteMenu($"  2 = [EXPERIMENTAL] Shrink the Linux disk ({FormatSize(disks.Sum(d => d.Size))} now)");
        }
        if (hasBin && hasDisks)
        {
            WriteMenu("  3 = Both");
        }
        WriteMenu("  Any other key = finish");

        var choice = ReadFreshKey();

        var emptyBin = hasBin && (choice == '1' || (choice == '3' && hasDisks));
        var shrinkDisks = hasDisks && (choice == '2' || (choice == '3' && hasBin));

        if (emptyBin)
        {
            EmptyRecycleBin();
        }
        if (shrinkDisks)
        {
            return !ShrinkLinuxDisks(disks);
        }

        return !emptyBin;
    }


    // Returns false if the user cancelled.
    private static bool ShrinkLinuxDisks(List<WslDiskCleaner.WslDisk> disks)
    {
        Console.WriteLine();
        ConsoleLogger.Error("WARNING: This feature is experimental. It shuts down WSL. Any unsaved work in Linux could be lost.");
        ConsoleLogger.Error("Save your work and close all WSL and Linux windows first, including VS Code.");
        WriteMenu("Press 2 to confirm and continue, or any other key to cancel.");

        if (ReadFreshKey() != '2')
        {
            ConsoleLogger.Info("Linux disk skipped.");
            return false;
        }

        new WslDiskCleaner().Shrink(disks);
        return true;
    }


    private static void EmptyRecycleBin()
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
    }


    private static RecycleBinInfo GetRecycleBinInfo()
    {
        var info = new RecycleBinInfo { StructSize = (uint)Marshal.SizeOf<RecycleBinInfo>() };

        return SHQueryRecycleBinW(null, ref info) == 0 ? info : default;
    }


    // Ignores keys pressed while the cleanup was running, so an old key press can't pick a choice.
    private static char ReadFreshKey()
    {
        while (Console.KeyAvailable)
        {
            Console.ReadKey(true);
        }

        return Console.ReadKey(true).KeyChar;
    }


    private static void WriteMenu(string message)
    {
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine(message);
        Console.ResetColor();
    }


    internal static string FormatSize(long bytes) =>
        bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):N1} GB" : $"{bytes / (double)(1L << 20):N1} MB";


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
