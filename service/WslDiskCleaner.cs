using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace WindowsCleanup.CLI.Services;

// WSL keeps Linux in one big file (ext4.vhdx) that grows but never shrinks by itself.
// This hands the empty space in that file back to Windows. It does not lower the limit Linux can grow to.
public class WslDiskCleaner
{
    public sealed record WslDisk(string Distro, string Path)
    {
        public long Size => new FileInfo(Path).Length;
    }

    // The WSL 2 Linux systems installed for this user.
    public static List<WslDisk> FindDisks()
    {
        var disks = new List<WslDisk>();

        using var lxss = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss");
        if (lxss is null)
        {
            return disks;
        }

        foreach (var id in lxss.GetSubKeyNames())
        {
            using var key = lxss.OpenSubKey(id);

            if (key?.GetValue("DistributionName") is not string name ||
                key.GetValue("BasePath") is not string folder ||
                name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (folder.StartsWith(@"\\?\"))
            {
                folder = folder[4..];
            }

            var file = Path.Combine(folder, key.GetValue("VhdFileName") as string ?? "ext4.vhdx");
            if (File.Exists(file))
            {
                disks.Add(new WslDisk(name, file));
            }
        }

        return disks;
    }

    public void Shrink(List<WslDisk> disks)
    {
        try
        {
            // Mark deleted space as empty. Without this there is almost nothing to give back.
            foreach (var disk in disks)
            {
                ConsoleLogger.Info($"Marking empty space in {disk.Distro}...");
                if (RunWsl("-d", disk.Distro, "-u", "root", "--", "fstrim", "-v", "/") != 0)
                {
                    ConsoleLogger.Warning($"Could not mark empty space in {disk.Distro}. It may shrink less.");
                }
            }

            ConsoleLogger.Info("Shutting down Linux...");
            if (RunWsl("--shutdown") != 0)
            {
                ConsoleLogger.Error("Linux did not shut down, so its disk was left alone.");
                return;
            }
        }
        catch (Win32Exception ex)
        {
            ConsoleLogger.Error($"Could not run WSL: {ex.Message}");
            return;
        }

        foreach (var disk in disks)
        {
            ShrinkDisk(disk);
        }
    }

    private static void ShrinkDisk(WslDisk disk)
    {
        if (File.GetAttributes(disk.Path).HasFlag(FileAttributes.SparseFile))
        {
            ConsoleLogger.Info($"{disk.Distro}: Windows already shrinks this disk by itself, so it was skipped.");
            return;
        }

        var before = disk.Size;
        ConsoleLogger.Info($"Shrinking the {disk.Distro} disk ({CleanupService.FormatSize(before)}). This can take several minutes. Please don't close this window.");

        try
        {
            using (var handle = OpenDisk(disk.Path))
            {
                // Attached this way, Windows detaches the disk as soon as the handle closes,
                // even if something fails or this window is closed.
                Check(AttachVirtualDisk(handle, IntPtr.Zero, AttachReadOnly | AttachNoDriveLetter, 0, IntPtr.Zero, IntPtr.Zero));

                var compact = Task.Run(() => CompactVirtualDisk(handle, 0, IntPtr.Zero, IntPtr.Zero));
                var timer = Stopwatch.StartNew();
                while (!compact.Wait(TimeSpan.FromSeconds(15)))
                {
                    Console.WriteLine($"  Still working... {timer.Elapsed:mm\\:ss}");
                }

                Check(compact.Result);
                Check(DetachVirtualDisk(handle, 0, 0));
            }

            var after = disk.Size;
            ConsoleLogger.Success($"{disk.Distro} disk: {CleanupService.FormatSize(before)} -> {CleanupService.FormatSize(after)}, freed {CleanupService.FormatSize(Math.Max(0, before - after))}.");

            if (IsReleased(disk.Path))
            {
                ConsoleLogger.Success("The disk has been let go. You can open Linux again.");
            }
            else
            {
                ConsoleLogger.Warning("Something is still holding the disk. If Linux won't start, restart the computer.");
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorSharingViolation)
        {
            ConsoleLogger.Error($"The {disk.Distro} disk is still in use. Close VS Code and any Linux windows, then try again.");
        }
        catch (Win32Exception ex)
        {
            ConsoleLogger.Error($"Could not shrink the {disk.Distro} disk: {ex.Message} (0x{ex.NativeErrorCode:X8})");
        }
    }

    // Linux can take a few seconds to let go of the file after shutdown, so keep trying for 30 seconds.
    private static SafeFileHandle OpenDisk(string path)
    {
        var type = new VirtualStorageType { DeviceId = 3, VendorId = new Guid("EC984AEC-A0F9-47E9-901F-71415A66345B") };

        for (var attempt = 1; ; attempt++)
        {
            var result = OpenVirtualDisk(ref type, path, AccessAttachReadOnly | AccessDetach | AccessMetaOps, 0, IntPtr.Zero, out var handle);
            if (result == 0)
            {
                return handle;
            }

            handle.Dispose();
            if (result != ErrorSharingViolation || attempt == 15)
            {
                throw new Win32Exception(result);
            }

            Thread.Sleep(2000);
        }
    }

    // Linux can't start while anything still has the file open, so make sure it is free.
    private static bool IsReleased(string path)
    {
        for (var attempt = 0; attempt < 15; attempt++)
        {
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                Thread.Sleep(2000);
            }
        }

        return false;
    }

    private static int RunWsl(params string[] arguments)
    {
        var start = new ProcessStartInfo("wsl.exe") { UseShellExecute = false };
        start.Environment["WSL_UTF8"] = "1";
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        return process.ExitCode;
    }

    private static void Check(int result)
    {
        if (result != 0)
        {
            throw new Win32Exception(result);
        }
    }


    private const int ErrorSharingViolation = 32;
    private const uint AccessAttachReadOnly = 0x00010000;
    private const uint AccessDetach = 0x00040000;
    private const uint AccessMetaOps = 0x00200000;
    private const uint AttachReadOnly = 0x00000001;
    private const uint AttachNoDriveLetter = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct VirtualStorageType
    {
        public uint DeviceId;
        public Guid VendorId;
    }

    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int OpenVirtualDisk(ref VirtualStorageType type, string path, uint access, uint flags, IntPtr parameters, out SafeFileHandle handle);

    [DllImport("virtdisk.dll", ExactSpelling = true)]
    private static extern int AttachVirtualDisk(SafeFileHandle handle, IntPtr security, uint flags, uint providerFlags, IntPtr parameters, IntPtr overlapped);

    [DllImport("virtdisk.dll", ExactSpelling = true)]
    private static extern int CompactVirtualDisk(SafeFileHandle handle, uint flags, IntPtr parameters, IntPtr overlapped);

    [DllImport("virtdisk.dll", ExactSpelling = true)]
    private static extern int DetachVirtualDisk(SafeFileHandle handle, uint flags, uint providerFlags);
}
