using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

namespace NovaLauncher;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(30) };
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NovexProjects");
    private readonly string _installDir;
    private const string ManifestUrl = "https://YOUR-VERCEL-PROJECT.vercel.app/manifest.json";
    private AppManifest? _manifest;
    private bool _busy;
    private string _status = "Ready when you are.";
    private double _progress;

    public event PropertyChangedEventHandler? PropertyChanged;
    public string AppName => _manifest?.Name ?? "Novex Projects";
    public string Description => _manifest?.Description ?? "Download and manage your application from this launcher.";
    public string VersionLabel => _manifest is null ? "Manifest not configured" : $"Version {_manifest.Version}";
    public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }
    public double Progress { get => _progress; set { _progress = value; OnPropertyChanged(); } }
    public string MainAction => _busy ? "PLEASE WAIT…" : IsInstalled() ? "LAUNCH" : "DOWNLOAD";
    public string LibraryStatus => IsInstalled() ? "Installed on this PC" : "Not installed";
    public string Footer => $"Install location: {_installDir}";
    public string MainActionLabel => MainAction;

    public MainWindow()
    {
        InitializeComponent();
        Directory.CreateDirectory(_root);
        _installDir = Path.Combine(_root, "Application");
        _configPath = Path.Combine(AppContext.BaseDirectory, "launcher.config.json");
        DataContext = this;
        LoadManifest();
        Refresh();
    }

    private void LoadManifest()
    {
        try
        {
            _manifest = JsonSerializer.Deserialize<AppManifest>(
                Http.GetStringAsync(ManifestUrl).GetAwaiter().GetResult());
            Status = _manifest is null ? "Manifest invalid." : "Ready.";
        }
        catch (Exception ex) { Status = $"Could not load manifest: {ex.Message}"; }
    }

    private bool IsInstalled()
    {
        var marker = Path.Combine(_installDir, ".nova-version");
        return File.Exists(marker);
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(AppName)); OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(VersionLabel)); OnPropertyChanged(nameof(MainAction));
        OnPropertyChanged(nameof(MainActionLabel)); OnPropertyChanged(nameof(LibraryStatus)); OnPropertyChanged(nameof(Footer));
    }

    private async void MainAction_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (IsInstalled())
        {
            try
            {
                var exe = _manifest?.Executable;
                if (string.IsNullOrWhiteSpace(exe)) throw new InvalidOperationException("Set executable in the manifest first.");
                var full = Path.GetFullPath(Path.Combine(_installDir, exe));
                if (!full.StartsWith(Path.GetFullPath(_installDir), StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
                    throw new FileNotFoundException("The configured application executable was not found.");
                Process.Start(new ProcessStartInfo(full) { WorkingDirectory = Path.GetDirectoryName(full)! });
                Status = "Application launched.";
            }
            catch (Exception ex) { Status = ex.Message; }
        }
        else await DownloadAndInstallAsync();
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        LoadManifest();
        Refresh();
        if (_manifest is null) { Status = "Configure launcher.config.json and a hosted manifest.json."; return; }
        if (!IsInstalled()) { Status = "Application is not installed yet."; return; }
        var installed = File.ReadAllText(Path.Combine(_installDir, ".nova-version")).Trim();
        if (installed == _manifest.Version) { Status = "You already have the latest version."; return; }
        await DownloadAndInstallAsync();
    }

    private async Task DownloadAndInstallAsync()
    {
        if (_manifest is null) { Status = "Manifest unavailable. Configure launcher.config.json."; return; }
        if (string.IsNullOrWhiteSpace(_manifest.PackageUrl))
        { Status = "Set PackageUrl in manifest.json."; return; }
        bool local = !Uri.TryCreate(_manifest.PackageUrl, UriKind.Absolute, out var uri);
        if (!local && uri!.Scheme != Uri.UriSchemeHttps)
        { Status = "PackageUrl must be a relative file path or a valid HTTPS URL."; return; }

        _busy = true; Refresh(); Progress = 0;
        var temp = Path.Combine(_root, "package.tmp");
        var staging = Path.Combine(_root, "staging");
        try
        {
            Status = "Downloading application…";
            if (local)
            {
                File.Copy(Path.Combine(AppContext.BaseDirectory, _manifest.PackageUrl), temp, true);
            }
            else using (var response = await Http.GetAsync(uri!, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? -1L;
                await using var input = await response.Content.ReadAsStreamAsync();
                await using var output = File.Create(temp);
                var buffer = new byte[81920]; long readTotal = 0; int read;
                while ((read = await input.ReadAsync(buffer)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read)); readTotal += read;
                    if (total > 0) Progress = Math.Min(100, readTotal * 100d / total);
                }
            }

            Status = "Checking package…";
            if (!string.IsNullOrWhiteSpace(_manifest.Sha256))
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                await using var fs = File.OpenRead(temp);
                var hash = Convert.ToHexString(await sha.ComputeHashAsync(fs));
                if (!hash.Equals(_manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Package SHA256 does not match the manifest.");
            }

            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);
            Status = "Extracting files…";
            ZipFile.ExtractToDirectory(temp, staging, true);
            // Reject archive entries that escape the staging directory.
            var stageRoot = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
            foreach (var file in Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories))
                if (!Path.GetFullPath(file).StartsWith(stageRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unsafe package path.");

            var backup = _installDir + ".old";
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            if (Directory.Exists(_installDir)) Directory.Move(_installDir, backup);
            Directory.Move(staging, _installDir);
            File.WriteAllText(Path.Combine(_installDir, ".nova-version"), _manifest.Version);
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            Status = $"Installed version {_manifest.Version}.";
            Progress = 100;
        }
        catch (Exception ex)
        {
            Status = $"Install failed: {ex.Message}";
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
            _busy = false; Refresh();
        }
    }

    private void Home_Click(object sender, RoutedEventArgs e) => Status = "Home";
    private void Library_Click(object sender, RoutedEventArgs e) => Status = IsInstalled() ? "Your application is installed." : "Your library is empty.";
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class LauncherConfig { public string ManifestUrl { get; set; } = ""; }
public sealed class AppManifest
{
    public string Name { get; set; } = "Novex Projects";
    public string Description { get; set; } = "Application distributed through Novex Projects.";
    public string Version { get; set; } = "1.0.0";
    public string PackageUrl { get; set; } = "";
    public string Executable { get; set; } = "";
    public string Sha256 { get; set; } = "";
}
