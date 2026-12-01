using System.Diagnostics;
using System.Net.Sockets;

namespace VetClinicApp.Data;

public static class LocalPostgresBootstrapper
{
    public static void EnsureStartedIfPresent(int port = 5433)
    {
        if (!OperatingSystem.IsWindows() || IsPortOpen("127.0.0.1", port))
        {
            return;
        }

        var pgCtlPath = @"C:\Program Files\PostgreSQL\18\bin\pg_ctl.exe";
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var pgDataPath = Path.Combine(localAppData, "VetClinicPgData");

        if (!File.Exists(pgCtlPath) || !File.Exists(Path.Combine(pgDataPath, "PG_VERSION")))
        {
            return;
        }

        var postmasterPid = Path.Combine(pgDataPath, "postmaster.pid");
        if (File.Exists(postmasterPid))
        {
            // Clean up stale pid if previous non-service process was terminated abruptly
            RunPgCtl(pgCtlPath, $"stop -m immediate -D \"{pgDataPath}\"");
        }

        var logPath = Path.Combine(pgDataPath, "postgres.log");
        RunPgCtl(pgCtlPath, $"start -w -D \"{pgDataPath}\" -l \"{logPath}\"");
    }

    private static bool IsPortOpen(string host, int port)
    {
        try
        {
            using var client = new TcpClient();
            return client.ConnectAsync(host, port).Wait(TimeSpan.FromMilliseconds(300));
        }
        catch
        {
            return false;
        }
    }

    private static void RunPgCtl(string fileName, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            CreateNoWindow = true,
            UseShellExecute = false
        });

        process?.WaitForExit(15_000);
    }
}
