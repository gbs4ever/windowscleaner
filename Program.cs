using System.Diagnostics;
using System.Security.Principal;
using WindowsCleanup.CLI.Services;

var cleanup = new CleanupService();
const string TempCommand = "--temp";
const string WindowsTempCommand = "--windows-temp";
const string UpdateCommand = "--update-cache";
const string AllCommand = "--all";
// No arguments means it was launched from the desktop icon: run everything, elevated, and keep the window open.
if (args.Length == 0)
{
    if (!IsRunningAsAdmin())
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            ConsoleLogger.Error("Administrator permission was declined.");
            Pause();
        }
        return;
    }

    Console.Title = "Windows Cleanup";
    var userEndedIt = cleanup.CleanAll();
    ConsoleLogger.Success("All cleanup tasks finished.");
    if (!userEndedIt)
    {
        Pause();
    }
    return;
}

if (args.Length > 1)
{
    Console.WriteLine("Only one command is supported at a time.");
    ShowHelp();
    return;
}



switch (args[0].ToLower())
{
    case "--v":
    case "--version":
        AppInfo.ShowVersion();
        break;
    case TempCommand:
        cleanup.CleanUserTemp();
        break;

    case WindowsTempCommand:
        if (!IsRunningAsAdmin()) { ConsoleLogger.Error("This command requires administrator privileges. Run as admin and try again."); return; }
        cleanup.CleanWindowsTemp();
        break;

    case UpdateCommand:
        if (!IsRunningAsAdmin()) { ConsoleLogger.Error("This command requires administrator privileges. Run as admin and try again."); return; }
        cleanup.CleanWindowsUpdate();
        break;

    case AllCommand:
        if (!IsRunningAsAdmin()) { ConsoleLogger.Error("This command requires administrator privileges. Run as admin and try again."); return; }
        cleanup.CleanAll();
        break;
    case "--help":
    case "-h":
        ShowHelp();
        break;

    default:
        Console.WriteLine("Unknown command");
        ShowHelp();
        break;
}





static void Pause()
{
    Console.WriteLine("Press any key to close...");
    Console.ReadKey(true);
}

static bool IsRunningAsAdmin()
{
    using var identity = WindowsIdentity.GetCurrent();
    var principal = new WindowsPrincipal(identity);
    return principal.IsInRole(WindowsBuiltInRole.Administrator);
}

static void ShowHelp()
{
    Console.WriteLine("""
    Windows Cleanup Utility

    Usage:

      WindowsCleanup.exe [command]

    Run with no command (e.g. double-click) to elevate and run all cleanup tasks.
    It then offers a menu to empty the Recycle Bin or shrink the Linux (WSL) disk.

    Commands:

    --temp              Clean user temp files
    --windows-temp      Clean Windows temp files
    --update-cache      Clean Windows Update cache
    --all               Run all cleanup tasks, then show the optional menu
    --help              Show help
    --version           Show application version
    """);
}