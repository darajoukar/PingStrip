using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace PingStrip;

/// <summary>Finds and installs new releases from GitHub. Contacts GitHub only when one of its methods is called.</summary>
internal static class Updater
{
    public const string LatestReleaseUrl = Releases + "/latest";

    private const string Releases = "https://github.com/darajoukar/PingStrip/releases";
    private const string FileName = "PingStrip.exe";
    private const long MaxDownloadBytes = 20 * 1024 * 1024;
    private const int CleanupAttempts = 10;
    private const int CleanupIntervalMs = 3000;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly Regex ReleasePath = new(@"^/darajoukar/PingStrip/releases/tag/v(\d{1,5}\.\d{1,5}\.\d{1,5})$", RegexOptions.IgnoreCase);
    private static readonly Regex Hash = new("^([0-9a-fA-F]{64}) ");

    public static Version CurrentVersion { get; } = new(typeof(Updater).Assembly.GetName().Version.ToString(3));

    /// <summary>Whether an exception means that an update failed for an outside reason, such as the network or file permissions.</summary>
    public static bool IsExpected(Exception exception) =>
        exception is HttpRequestException or OperationCanceledException or IOException or InvalidDataException or UnauthorizedAccessException;

    /// <summary>The latest release if it is newer than this program, otherwise null.</summary>
    public static async Task<Version?> FindNewerAsync(CancellationToken cancellation)
    {
        // GitHub answers with a redirect to the page of the latest release, whose address contains the version.
        using var client = CreateClient(false);
        using HttpResponseMessage response = await client.GetAsync(LatestReleaseUrl, HttpCompletionOption.ResponseHeadersRead, cancellation);
        Version latest = ParseRelease(response.Headers.Location)
            ?? throw new HttpRequestException("GitHub did not name the latest release (" + (int)response.StatusCode + ").");
        return latest > CurrentVersion ? latest : null;
    }

    /// <summary>Downloads a release and puts it in the place of the running program, which has to be restarted afterwards.</summary>
    public static async Task InstallAsync(Version version, string programPath, CancellationToken cancellation)
    {
        string download = $"{Releases}/download/v{version}/{FileName}";
        using var client = CreateClient(true);
        string checksum = await GetStringAsync(client, download + ".sha256", cancellation);
        byte[] program;
        using (HttpResponseMessage response = await client.GetAsync(download, cancellation))
            program = await response.EnsureSuccessStatusCode().Content.ReadAsByteArrayAsync();
        if (!MatchesChecksum(program, checksum))
            throw new InvalidDataException("The download does not match its checksum.");

        cancellation.ThrowIfCancellationRequested();
        string newPath = programPath + "." + Guid.NewGuid().ToString("N") + ".new";
        try
        {
            File.WriteAllBytes(newPath, program);
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(newPath);
            if (info.ProductName != "PingStrip" || info.ProductVersion != version.ToString())
                throw new InvalidDataException("The download is not PingStrip " + version + ".");
            Replace(programPath, newPath);
        }
        finally
        {
            File.Delete(newPath);
        }
    }

    /// <summary>Removes what earlier updates left. The previous program needs some seconds to end, so this tries for a while.</summary>
    public static async Task CleanUpAsync(string programPath)
    {
        for (int attempt = 0; attempt < CleanupAttempts; attempt++)
        {
            if (DeleteLeftovers(programPath))
                return;
            await Task.Delay(CleanupIntervalMs);
        }
    }

    internal static Version? ParseRelease(Uri? address)
    {
        if (address == null || !address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps || address.Host != "github.com")
            return null;
        Match match = ReleasePath.Match(address.AbsolutePath);
        return match.Success ? new Version(match.Groups[1].Value) : null;
    }

    internal static bool MatchesChecksum(byte[] content, string checksum)
    {
        Match match = Hash.Match(checksum);
        if (!match.Success)
            return false;
        using SHA256 sha = SHA256.Create();
        string actual = BitConverter.ToString(sha.ComputeHash(content)).Replace("-", "");
        return actual.Equals(match.Groups[1].Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Windows does not let a running program be overwritten, but it can be renamed.</summary>
    internal static void Replace(string programPath, string newPath)
    {
        string oldPath = programPath + "." + Guid.NewGuid().ToString("N") + ".old";
        File.Move(programPath, oldPath);
        try
        {
            File.Move(newPath, programPath);
        }
        catch
        {
            File.Move(oldPath, programPath);
            throw;
        }
    }

    internal static bool DeleteLeftovers(string programPath)
    {
        try
        {
            foreach (string path in Directory.GetFiles(Path.GetDirectoryName(programPath)!, Path.GetFileName(programPath) + ".*.old"))
                File.Delete(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static async Task<string> GetStringAsync(HttpClient client, string address, CancellationToken cancellation)
    {
        using HttpResponseMessage response = await client.GetAsync(address, cancellation);
        return await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
    }

    private static HttpClient CreateClient(bool followRedirects)
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = followRedirects })
        {
            Timeout = Timeout,
            MaxResponseContentBufferSize = MaxDownloadBytes
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PingStrip/" + CurrentVersion);
        return client;
    }
}
