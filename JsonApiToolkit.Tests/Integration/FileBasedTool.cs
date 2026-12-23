using System.Collections.Concurrent;
using System.Diagnostics;

namespace JsonApiToolkit.Tests.Integration;

internal static class FileBasedTool
{
    private static readonly string _repoRoot = FindRepoRoot();
    private static readonly SemaphoreSlim _buildLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, bool> _built = new();

    public static string PathFor(string toolFile) => Path.Combine(_repoRoot, "tools", toolFile);

    public static async Task<ToolProcessResult> RunAsync(
        string toolPath,
        IReadOnlyList<string> arguments
    )
    {
        await EnsureBuiltAsync(toolPath);

        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = _repoRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add(toolPath);
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--");
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using Process process = Process.Start(startInfo)!;
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        string[] output = await Task.WhenAll(stdoutTask, stderrTask);
        await process.WaitForExitAsync();
        return new ToolProcessResult(process.ExitCode, output[0], output[1]);
    }

    private static async Task EnsureBuiltAsync(string toolPath)
    {
        if (_built.ContainsKey(toolPath))
            return;

        await _buildLock.WaitAsync();
        try
        {
            if (_built.ContainsKey(toolPath))
                return;

            // The file-based app build cache is shared by the net10.0 and net11.0 test runs.
            await using FileStream buildFileLock = await AcquireFileLockAsync(
                Path.Combine(Path.GetTempPath(), "jsonapi-file-based-tool-build.lock")
            );

            ProcessStartInfo startInfo = new("dotnet")
            {
                WorkingDirectory = _repoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("build");
            startInfo.ArgumentList.Add(toolPath);
            startInfo.ArgumentList.Add("--nologo");

            using Process process = Process.Start(startInfo)!;
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();
            string[] output = await Task.WhenAll(stdoutTask, stderrTask);
            await process.WaitForExitAsync();
            Assert.True(
                process.ExitCode == 0,
                $"Tool build failed. Out: {output[0]}. Err: {output[1]}"
            );
            _built[toolPath] = true;
        }
        finally
        {
            _buildLock.Release();
        }
    }

    private static async Task<FileStream> AcquireFileLockAsync(string path)
    {
        while (true)
        {
            try
            {
                return new FileStream(
                    path,
                    FileMode.OpenOrCreate,
                    FileAccess.ReadWrite,
                    FileShare.None
                );
            }
            catch (IOException)
            {
                await Task.Delay(100);
            }
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "JsonApiToolkit.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not find the repository root.");
    }
}

internal sealed record ToolProcessResult(int ExitCode, string StandardOutput, string StandardError);
