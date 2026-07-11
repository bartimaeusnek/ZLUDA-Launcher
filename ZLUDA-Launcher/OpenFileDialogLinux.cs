namespace ZLUDA_Launcher;

using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;

[SupportedOSPlatform("linux")]
public static class OpenFileDialogLinux
{
    public static string? Show(
        string unused,
        string title)
    {
        if (IsToolAvailable("zenity"))
            return ShowZenity(title);

        if (IsToolAvailable("kdialog"))
            return ShowKDialog(title);

        return null;
    }

    private static bool IsToolAvailable(string toolName)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "which",
                Arguments = toolName,
                RedirectStandardOutput = true,
                UseShellExecute = false
            });
            proc!.WaitForExit();
            return proc.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string? ShowZenity(string title)
    {
        var args = new StringBuilder("--file-selection");

        args.Append(" --title=").Append(Quote(title));

        return RunAndReadLine("zenity", args.ToString());
    }

    private static string? ShowKDialog(string title)
    {
        var args = new StringBuilder("--getopenfilename");
        
        args.Append(" .");  // startDir
        
        args.Append(" --title ").Append(Quote(title));

        return RunAndReadLine("kdialog", args.ToString());
    }

    private static string? RunAndReadLine(string exe, string arguments)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = arguments,
                RedirectStandardOutput = true,
                UseShellExecute = false
            });

            string output = proc!.StandardOutput.ReadToEnd().TrimEnd('\n', '\r');
            proc.WaitForExit();

            return proc.ExitCode == 0 && !String.IsNullOrEmpty(output) ? output : null;
        }
        catch
        {
            return null;
        }
    }

    private static string Quote(string s)
    {
        return "\"" + s.Replace("\"", "\\\"") + "\"";
    }
}