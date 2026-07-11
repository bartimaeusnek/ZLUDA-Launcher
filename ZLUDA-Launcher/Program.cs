namespace ZLUDA_Launcher;

using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

static class Program
{
    static async Task Main()
    {
        var zludaExecutableFolder = await Download() ?? throw new NullReferenceException("Could not find or download ZLUDA executable");
        var zluda = new DirectoryInfo(zludaExecutableFolder).GetFiles("zluda.exe", SearchOption.AllDirectories).FirstOrDefault() 
                 ?? throw new FileNotFoundException("Could not find ZLUDA executable in downloaded folder");
        
        //win32 api fun
        var dialogs = new Thread(() =>
        {
            Func<string, string, string?> showMethod = 
                OperatingSystem.IsWindows() ? OpenFileDialogPinvoke.Show :
                OperatingSystem.IsLinux() ? OpenFileDialogLinux.Show :
                                            throw new PlatformNotSupportedException("Open file dialog is not supported on this platform");
                
            var path = showMethod(OperatingSystem.IsWindows() ? "Application|*.exe|All files|*.*" : "", "Open CUDA executable");
            if (path is null)
                return;
            var processInfo = new ProcessStartInfo(
                zluda.FullName,
                $"\"{path}\""
            )
            {
                UseShellExecute = false
            };
            var process = new Process();
            process.StartInfo = processInfo;
            process.Start();
            process.WaitForExit();
        });
        
        if (OperatingSystem.IsWindows()) dialogs.SetApartmentState(ApartmentState.STA);
        
        dialogs.Start();
        dialogs.Join();
    }

    public static async Task<string?> Download()
    {
        GitHubRelease? latest;
        using (var apiClient = new HttpClient())
        {
            apiClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ZLUDA_Launcher", "1.0"));
            
            try
            {
                var json = await apiClient.GetStringAsync("https://api.github.com/repos/vosen/ZLUDA/releases/latest");
                latest = JsonSerializer.Deserialize<GitHubRelease>(json, GitHubJsonContext.Default.GitHubRelease);
            }
            catch (HttpRequestException ex)
            {
                await Console.Error.WriteLineAsync($"GitHub API error: {ex.Message}");
                return null;
            }
        }

        if (latest is null)
        {
            await Console.Error.WriteLineAsync("GitHub API error: could not parse release info");
            return null;
        }

        string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string applicationFolder = Path.Combine(appdata, "ZLUDA_Launcher");
        var releaseFolder = Path.Combine(applicationFolder, latest.Name);
        if (!Directory.Exists(releaseFolder))
        {
            //cleanup old stuff
            Directory.Delete(applicationFolder, true);
            Directory.CreateDirectory(applicationFolder);
            Directory.CreateDirectory(releaseFolder);
        }
        else
        {
            return releaseFolder;
        }
        foreach (var asset in latest.Assets)
        {
            bool isForThisOs = (OperatingSystem.IsWindows() && asset.Name.Contains("Windows", StringComparison.InvariantCultureIgnoreCase))
                            || (OperatingSystem.IsLinux() && asset.Name.Contains("Linux", StringComparison.InvariantCultureIgnoreCase));

            if (!isForThisOs)
                continue;
            
            // ReSharper disable once ShortLivedHttpClient
            using var http = new HttpClient();
            http.Timeout = TimeSpan.FromMinutes(10);
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ZLUDA_Launcher", "1.0"));
            var data = await http.GetStreamAsync(asset.BrowserDownloadUrl);
            await using var archive = await ZipArchive.CreateAsync(data, ZipArchiveMode.Read, false, new UTF8Encoding());
            string dest = Path.Combine(releaseFolder, asset.Name);
            await archive.ExtractToDirectoryAsync(dest);
            
            return releaseFolder;
        }
        return null;
    }
}

internal class GitHubRelease
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("assets")]
    public List<GitHubAsset> Assets { get; set; } = [];
}
internal class GitHubAsset
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("browser_download_url")]
    public string BrowserDownloadUrl { get; set; } = "";
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(GitHubRelease))]
[JsonSerializable(typeof(GitHubAsset))]
internal partial class GitHubJsonContext : JsonSerializerContext {}