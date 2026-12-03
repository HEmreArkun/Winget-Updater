using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using WingetUpdater.Models;

namespace WingetUpdater.Services;

public sealed class WingetService
{
    public async Task<(IReadOnlyList<UpdateItem> Updates, string Output)> CheckUpdatesAsync(
        IProgress<string>? progress, CancellationToken cancellationToken, string language = "en")
    {
        var result = await RunWingetAsync(
            new[] { "upgrade", "--include-unknown", "--accept-source-agreements" }, progress, cancellationToken, language);

        if (result.ExitCode != 0 &&
            !result.Output.Contains("No applicable upgrade found", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(result.Output)
                ? (language == "tr"
                    ? $"winget upgrade komutu {result.ExitCode} çıkış koduyla tamamlandı."
                    : $"The winget upgrade command exited with code {result.ExitCode}.")
                : result.Output);
        }

        return (ParseUpgradeTable(result.Output), result.Output);
    }

    /// <summary>
    /// Asks WinGet to upgrade all currently applicable packages. WinGet handles package discovery
    /// and applicability itself, instead of depending on parsed console table rows.
    /// </summary>
    public Task<(int ExitCode, string Output)> UpgradeAllAsync(
        IProgress<string>? progress, CancellationToken cancellationToken, string language = "en")
    {
        return RunWingetAsync(
            new[]
            {
                "upgrade", "--all", "--silent", "--include-unknown",
                "--accept-package-agreements", "--accept-source-agreements"
            }, progress, cancellationToken, language);
    }

    private static async Task<(int ExitCode, string Output)> RunWingetAsync(
        IReadOnlyList<string> arguments, IProgress<string>? progress, CancellationToken cancellationToken, string language)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "winget",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        foreach (string argument in arguments)
            psi.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var output = new StringBuilder();
        var outputLock = new object();

        void CaptureLine(string? line)
        {
            if (line is null) return;
            lock (outputLock) output.AppendLine(line);
            progress?.Report(line);
        }

        process.OutputDataReceived += (_, e) => CaptureLine(e.Data);
        process.ErrorDataReceived += (_, e) => CaptureLine(e.Data);

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                (language == "tr"
                    ? "winget başlatılamadı. Windows App Installer'ın kurulu olduğunu ve winget komutunun terminalde çalıştığını kontrol edin."
                    : "WinGet could not be started. Make sure Windows App Installer is installed and the winget command works in a terminal."), ex);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancellationToken);
            // Ensures asynchronous output event handlers have drained all remaining output.
            process.WaitForExit();
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch { /* Best-effort process cleanup. */ }
            throw;
        }

        string finalOutput;
        lock (outputLock) finalOutput = output.ToString();
        return (process.ExitCode, finalOutput);
    }

    private static IReadOnlyList<UpdateItem> ParseUpgradeTable(string output)
    {
        var updates = new List<UpdateItem>();
        var lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        bool tableStarted = false;

        foreach (string line in lines)
        {
            // Supports both continuous separators and column-separated separators used by WinGet versions.
            if (Regex.IsMatch(line, @"^\s*(?:-{5,}|-{3,}(?:\s+-{3,})+)\s*$"))
            {
                tableStarted = true;
                continue;
            }

            if (!tableStarted) continue;

            string[] columns = Regex.Split(line.Trim(), @"\s{2,}");
            if (columns.Length < 4) continue;
            if (columns[0].Equals("Name", StringComparison.OrdinalIgnoreCase)) continue;
            if (columns[1].Equals("Id", StringComparison.OrdinalIgnoreCase)) continue;

            string name = columns[0].Trim();
            string id = columns[1].Trim();
            string installed = columns[2].Trim();
            string available = columns[3].Trim();
            string source = columns.Length > 4 ? columns[4].Trim() : string.Empty;

            // Package identifiers are not required to contain a period.
            if (Regex.IsMatch(id, @"^[A-Za-z0-9][A-Za-z0-9._+\-]*$") &&
                !name.Equals("No applicable upgrade found", StringComparison.OrdinalIgnoreCase))
            {
                updates.Add(new UpdateItem(name, id, installed, available, source));
            }
        }

        return updates;
    }
}
