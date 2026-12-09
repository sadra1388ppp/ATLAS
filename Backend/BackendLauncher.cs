using System.Diagnostics;

internal static class BackendLauncher
{
    private static int Main()
    {
        var backendDirectory = AppContext.BaseDirectory;
        var apiProject = Path.GetFullPath(
            Path.Combine(backendDirectory, "..", "..", "..", "src", "ATLAS.Api", "ATLAS.Api.csproj"));

        if (!File.Exists(apiProject))
        {
            Console.Error.WriteLine($"ATLAS API project was not found: {apiProject}");
            return 1;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = Path.GetDirectoryName(apiProject)!,
            UseShellExecute = false
        };

        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--no-restore");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(apiProject);

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            Console.Error.WriteLine("Failed to start ATLAS API.");
            return 1;
        }

        process.WaitForExit();
        return process.ExitCode;
    }
}