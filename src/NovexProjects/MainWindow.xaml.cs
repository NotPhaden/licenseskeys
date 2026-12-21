
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NovaLauncher;

public partial class MainWindow : Window
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(30)
    };

    private const string BaseUrl = "https://licenseskeyss.vercel.app";

    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NovexProjects"
    );

    private readonly string _deviceId;

    private readonly Dictionary<string, bool> _busy = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TextBox> _keyInputs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TextBlock> _appStates = new(StringComparer.OrdinalIgnoreCase);

    private List<NovexApp> _apps = new();
    private bool _catalogLoaded;

    public MainWindow()
    {
        InitializeComponent();

        Directory.CreateDirectory(_root);

        var deviceFile = Path.Combine(_root, "device.id");

        if (!File.Exists(deviceFile))
        {
            File.WriteAllText(
                deviceFile,
                Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")
            );
        }

        _deviceId = File.ReadAllText(deviceFile).Trim();

        ShowInTaskbar = false;
        Visibility = Visibility.Hidden;

        Loaded += async (_, _) =>
        {
            Hide();

            await LoadCatalogAsync();

            if (!_catalogLoaded)
            {
                MessageBox.Show(
                    "Novex Projects nu s-a putut conecta la server. Verifică internetul și încearcă din nou.\n\n" + Footer.Text,
                    "Conexiune indisponibilă",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                Close();
                return;
            }

            if (_apps.Count > 0 && !await VerifySavedLicensesAsync())
            {
                Close();
                return;
            }

            ShowInTaskbar = true;
            Show();
        };
    }

    private void WriteLog(string message)
    {
        try
        {
            Directory.CreateDirectory(_root);

            File.AppendAllText(
                Path.Combine(_root, "install-error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{message}\n\n"
            );
        }
        catch
        {
            // Logging-ul nu trebuie să oprească aplicația.
        }
    }

    private async Task LoadCatalogAsync()
    {
        CatalogStatus.Text = "Se încarcă biblioteca…";

        try
        {
            var result = await Http.GetFromJsonAsync<CatalogResponse>(
                $"{BaseUrl}/api/catalog"
            );

            _apps = result?.Applications ?? new List<NovexApp>();

            _catalogLoaded = true;

            RenderApps();

            CatalogStatus.Text = _apps.Count == 0
                ? "Momentan nu există aplicații publicate."
                : $"{_apps.Count} aplicații în bibliotecă.";
        }
        catch (Exception ex)
        {
            WriteLog("CATALOG ERROR:\n" + ex);

            CatalogStatus.Text = "Nu s-a putut încărca biblioteca.";
            Footer.Text = ex.Message;
        }
    }

    private async Task<bool> VerifySavedLicensesAsync()
    {
        foreach (var app in _apps)
        {
            if (!_appStates.TryGetValue(app.Id, out var state) ||
                !_keyInputs.TryGetValue(app.Id, out var input))
                continue;

            var key = ReadKey(app.Id);

            if (!string.IsNullOrWhiteSpace(key))
            {
                state.Text = "Se verifică licența salvată...";

                try
                {
                    if (await VerifyAsync(app, key))
                    {
                        input.Text = key;
                        state.Text = "Licență validă pentru acest dispozitiv.";
                        continue;
                    }

                    SaveKey(app.Id, string.Empty);
                    input.Clear();
                }
                catch (Exception ex)
                {
                    WriteLog("SAVED LICENSE ERROR:\n" + ex);

                    MessageBox.Show(
                        this,
                        "Nu am putut verifica licența salvată.\n\n" + ex.Message,
                        "Verificare licență",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );

                    return false;
                }
            }

            while (true)
            {
                var enteredKey = ShowLicensePrompt(app);

                if (enteredKey is null)
                {
                    state.Text = "Activarea este necesară pentru a continua.";
                    return false;
                }

                state.Text = "Se verifică licența...";

                try
                {
                    if (await VerifyAsync(app, enteredKey))
                    {
                        SaveKey(app.Id, enteredKey);
                        input.Text = enteredKey;

                        state.Text = "Licență activată și verificată pentru acest dispozitiv.";

                        break;
                    }

                    MessageBox.Show(
                        this,
                        "Cheia nu este validă pentru această aplicație, este expirată sau a fost atinsă limita de dispozitive.",
                        "Licență invalidă",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                }
                catch (Exception ex)
                {
                    WriteLog("LICENSE VERIFICATION ERROR:\n" + ex);

                    MessageBox.Show(
                        this,
                        ex.Message,
                        "Eroare la verificarea licenței",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );

                    return false;
                }
            }
        }

        return true;
    }

    private string? ShowLicensePrompt(NovexApp app)
    {
        var dialog = new Window
        {
            Title = "Activare licență · " + app.Name,
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 500,
            SizeToContent = SizeToContent.Height,
            MinHeight = 300,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Foreground = Brush("#FFF5F5"),
            ShowInTaskbar = false
        };

        var shell = new Border
        {
            Background = Brush("#1B1720"),
            BorderBrush = Brush("#50303D"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(28)
        };

        var panel = new StackPanel();

        panel.Children.Add(new Border
        {
            Width = 48,
            Height = 5,
            CornerRadius = new CornerRadius(3),
            Background = Brush("#E43B55"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 20)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Activează " + app.Name,
            FontSize = 25,
            FontWeight = FontWeights.Bold,
            Foreground = Brush("#FFF5F5"),
            Margin = new Thickness(0, 0, 0, 8)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Introdu cheia emisă pentru " + app.Name +
                   ". O verificăm securizat online și asociem licența acestui dispozitiv.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("#D9B6BF"),
            Margin = new Thickness(0, 0, 0, 14)
        });

        var keyBox = new TextBox
        {
            Height = 44,
            Padding = new Thickness(12, 8, 12, 8),
            MinWidth = 420,
            FontSize = 14
        };

        panel.Children.Add(keyBox);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0)
        };

        var cancel = new Button
        {
            Content = "Mai târziu",
            Padding = new Thickness(14, 8, 14, 8),
            Margin = new Thickness(0, 0, 8, 0),
            Background = Brush("#44313D")
        };

        cancel.Click += (_, _) => dialog.DialogResult = false;

        var activate = new Button
        {
            Content = "Verifică licența",
            Padding = new Thickness(14, 8, 14, 8),
            Background = Brush("#D9364E")
        };

        activate.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(keyBox.Text))
            {
                MessageBox.Show(dialog, "Introdu cheia de licență.");
                return;
            }

            dialog.DialogResult = true;
        };

        buttons.Children.Add(cancel);
        buttons.Children.Add(activate);
        panel.Children.Add(buttons);

        panel.Children.Add(new TextBlock
        {
            Text = "ACTIVARE SECURIZATĂ · NOVEX PROJECTS",
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#8F7D89"),
            Margin = new Thickness(0, 20, 0, 0)
        });

        shell.Child = panel;
        dialog.Content = shell;

        dialog.Loaded += (_, _) => keyBox.Focus();

        return dialog.ShowDialog() == true
            ? keyBox.Text.Trim()
            : null;
    }

    private void RenderApps()
    {
        AppsPanel.Children.Clear();

        _keyInputs.Clear();
        _appStates.Clear();

        foreach (var app in _apps)
        {
            var dir = InstallDir(app);
            var marker = Path.Combine(dir, ".nova-version");

            var installed = File.Exists(marker);

            var installedVersion = installed
                ? File.ReadAllText(marker).Trim()
                : "";

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(35, 25, 31)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 43, 53)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(15),
                Padding = new Thickness(17),
                Margin = new Thickness(0, 0, 0, 12)
            };

            var grid = new Grid();

            grid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            );

            grid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = GridLength.Auto }
            );

            var info = new StackPanel();

            var name = new TextBlock
            {
                Text = app.Name,
                FontSize = 21,
                FontWeight = FontWeights.Bold
            };

            var version = new TextBlock
            {
                Text = $"{app.Category} · Versiunea {app.Version}",
                Foreground = Brush("#D59DA8"),
                FontSize = 11,
                Margin = new Thickness(0, 3, 0, 8)
            };

            var desc = new TextBlock
            {
                Text = app.Description,
                Foreground = Brush("#E3CFD3"),
                TextWrapping = TextWrapping.Wrap
            };

            var state = new TextBlock
            {
                Text = installed
                    ? installedVersion == app.Version
                        ? "Instalată · actualizată"
                        : $"Instalată · versiunea {installedVersion} (actualizare disponibilă)"
                    : "Necesită licență și instalare",

                Foreground = Brush("#FF9BA8"),
                Margin = new Thickness(0, 9, 0, 7)
            };

            var key = new TextBox
            {
                Width = 260,
                Height = 32,
                Padding = new Thickness(8, 5, 8, 5),
                ToolTip = "Cheia de licență pentru această aplicație",
                Text = ReadKey(app.Id)
            };

            _keyInputs[app.Id] = key;
            _appStates[app.Id] = state;

            info.Children.Add(name);
            info.Children.Add(version);
            info.Children.Add(desc);
            info.Children.Add(state);

            info.Children.Add(new TextBlock
            {
                Text = "LICENȚĂ INDIVIDUALĂ",
                FontSize = 10,
                Foreground = Brush("#C8A6AF"),
                Margin = new Thickness(0, 3, 0, 4)
            });

            info.Children.Add(key);

            Grid.SetColumn(info, 0);
            grid.Children.Add(info);

            var actions = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 125,
                Margin = new Thickness(15, 0, 0, 0)
            };

            var go = new Button
            {
                Content = installed && installedVersion == app.Version
                    ? "PORNEȘTE"
                    : installed ? "ACTUALIZEAZĂ" : "INSTALEAZĂ",

                Padding = new Thickness(15, 10, 15, 10),
                MinWidth = 120,
                Tag = app
            };

            go.Click += async (_, _) =>
                await AppActionAsync(app, key, go, state);

            var forget = new Button
            {
                Content = "Șterge cheia",
                Background = Brush("#412B35"),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(8, 7, 8, 7),
                Tag = app.Id
            };

            forget.Click += (_, _) =>
            {
                key.Clear();
                SaveKey(app.Id, "");
                state.Text = "Cheia locală a fost ștearsă.";
            };

            actions.Children.Add(go);
            actions.Children.Add(forget);

            Grid.SetColumn(actions, 1);
            grid.Children.Add(actions);

            card.Child = grid;
            AppsPanel.Children.Add(card);
        }
    }

    private async Task AppActionAsync(
        NovexApp app,
        TextBox keyInput,
        Button button,
        TextBlock state)
    {
        if (_busy.GetValueOrDefault(app.Id))
            return;

        var key = keyInput.Text.Trim();

        if (key.Length == 0)
            key = ReadKey(app.Id);

        if (key.Length == 0)
        {
            state.Text = "Introdu cheia de licență emisă pentru această aplicație.";
            return;
        }

        keyInput.Text = key;

        _busy[app.Id] = true;

        button.IsEnabled = false;
        button.Content = "SE VERIFICĂ…";

        try
        {
            state.Text = "Se verifică licența...";

            if (!await VerifyAsync(app, key))
            {
                state.Text = "Licență invalidă, expirată sau revocată.";
                return;
            }

            SaveKey(app.Id, key);

            var dir = InstallDir(app);
            var marker = Path.Combine(dir, ".nova-version");

            var installed = File.Exists(marker)
                ? File.ReadAllText(marker).Trim()
                : "";

            if (!installed.Equals(app.Version, StringComparison.OrdinalIgnoreCase))
            {
                await DownloadAndInstallAsync(app, dir, state, key);

                if (!File.Exists(marker) ||
                    !File.ReadAllText(marker).Trim().Equals(
                        app.Version,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Instalarea nu a putut fi confirmată."
                    );
                }
            }

            state.Text = "Se verifică din nou licența...";

            if (!await VerifyAsync(app, key))
            {
                state.Text = "Licența nu mai este validă. Aplicația nu a fost pornită.";
                return;
            }

            var exe = SafeChildPath(dir, app.Executable);

            if (!File.Exists(exe))
            {
                throw new FileNotFoundException(
                    "Executabilul configurat nu există în pachet.",
                    exe
                );
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = true
            });

            state.Text = "Aplicație pornită. Licență verificată.";
        }
        catch (Exception ex)
        {
            WriteLog(
                "APPLICATION INSTALL / LAUNCH ERROR\n" +
                "Application: " + app.Name + "\n" +
                "Application ID: " + app.Id + "\n" +
                "Install directory: " + InstallDir(app) + "\n" +
                "Executable: " + app.Executable + "\n\n" +
                ex
            );

            state.Text = "Eroare: " + ex.Message;

            MessageBox.Show(
                this,
                ex.ToString() +
                "\n\nLog salvat în:\n" +
                Path.Combine(_root, "install-error.log"),
                "Eroare Novex Projects",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
        finally
        {
            _busy[app.Id] = false;

            button.IsEnabled = true;

            var marker = Path.Combine(InstallDir(app), ".nova-version");

            button.Content = File.Exists(marker)
                ? "PORNEȘTE / ACTUALIZEAZĂ"
                : "INSTALEAZĂ";
        }
    }

    private async Task<bool> VerifyAsync(NovexApp app, string key)
    {
        using var response = await Http.PostAsJsonAsync(
            $"{BaseUrl}/api/license/verify",
            new
            {
                licenseKey = key,
                applicationId = app.Id,
                deviceId = _deviceId,
                deviceName = Environment.MachineName
            }
        );

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Serverul de licențe a răspuns cu HTTP {(int)response.StatusCode}."
            );
        }

        var result = await response.Content.ReadFromJsonAsync<VerifyResult>();

        return result?.Valid == true;
    }

    private async Task DownloadAndInstallAsync(
        NovexApp app,
        string installDir,
        TextBlock state,
        string key)
    {
        var temp = Path.Combine(_root, app.Id + ".download");
        var staging = Path.Combine(_root, app.Id + ".staging");
        var backup = installDir + ".old";

        try
        {
            Directory.CreateDirectory(_root);
            Directory.CreateDirectory(Path.GetDirectoryName(installDir)!);

            state.Text = "Se autorizează descărcarea...";

            using var packageResponse = await Http.PostAsJsonAsync(
                $"{BaseUrl}/api/package",
                new
                {
                    licenseKey = key,
                    applicationId = app.Id,
                    deviceId = _deviceId,
                    deviceName = Environment.MachineName
                }
            );

            if (!packageResponse.IsSuccessStatusCode)
            {
                var detail = await packageResponse.Content.ReadAsStringAsync();

                throw new InvalidOperationException(
                    $"Serverul a refuzat pachetul (HTTP {(int)packageResponse.StatusCode}). {detail}"
                );
            }

            var package = await packageResponse.Content.ReadFromJsonAsync<PackageResponse>()
                ?? throw new InvalidDataException("Răspuns invalid de la serviciul de pachete.");

            if (!package.Authorized)
                throw new InvalidDataException("Descărcarea nu este autorizată.");

            if (!string.Equals(package.Version, app.Version, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Versiunea pachetului nu corespunde catalogului.");

            if (!string.Equals(package.Executable, app.Executable, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Executabilul pachetului nu corespunde catalogului.");

            if (!Regex.IsMatch(package.Sha256 ?? "", "^[a-fA-F0-9]{64}$"))
                throw new InvalidDataException("Serverul nu a furnizat un SHA-256 valid.");

            if (!Uri.TryCreate(package.InstallerUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidDataException("URL-ul pachetului trebuie să fie HTTPS.");
            }

            state.Text = "Se descarcă pachetul...";

            using (var response = await Http.GetAsync(
                uri,
                HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();

                await using var input = await response.Content.ReadAsStreamAsync();
                await using var output = new FileStream(
                    temp,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None
                );

                await input.CopyToAsync(output);
            }

            state.Text = "Se verifică integritatea pachetului...";

            await using (var stream = File.OpenRead(temp))
            {
                var hash = Convert.ToHexString(
                    await SHA256.HashDataAsync(stream)
                );

                if (!hash.Equals(package.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        "Verificarea SHA-256 a eșuat. Pachetul poate fi corupt sau modificat."
                    );
                }
            }

            state.Text = "Se pregătește instalarea...";

            if (Directory.Exists(staging))
                Directory.Delete(staging, true);

            Directory.CreateDirectory(staging);

            state.Text = "Se extrage pachetul...";

            ZipFile.ExtractToDirectory(temp, staging, true);

            var exe = SafeChildPath(staging, app.Executable);

            if (!File.Exists(exe))
            {
                throw new InvalidDataException(
                    "Executabilul configurat nu există în arhiva ZIP: " + app.Executable
                );
            }

            state.Text = "Se instalează aplicația...";

            if (Directory.Exists(backup))
                Directory.Delete(backup, true);

            if (Directory.Exists(installDir))
                Directory.Move(installDir, backup);

            try
            {
                Directory.Move(staging, installDir);

                File.WriteAllText(
                    Path.Combine(installDir, ".nova-version"),
                    app.Version
                );
            }
            catch
            {
                if (Directory.Exists(installDir))
                    Directory.Delete(installDir, true);

                if (Directory.Exists(backup))
                    Directory.Move(backup, installDir);

                throw;
            }

            if (Directory.Exists(backup))
                Directory.Delete(backup, true);

            state.Text = $"Instalare finalizată · versiunea {app.Version}.";
        }
        catch (Exception ex)
        {
            WriteLog(
                "DOWNLOAD AND INSTALL ERROR\n" +
                "Application: " + app.Name + "\n" +
                "ID: " + app.Id + "\n" +
                "Root: " + _root + "\n" +
                "Install: " + installDir + "\n" +
                "Staging: " + staging + "\n" +
                "Backup: " + backup + "\n\n" +
                ex
            );

            if (Directory.Exists(staging))
                Directory.Delete(staging, true);

            if (Directory.Exists(backup) && !Directory.Exists(installDir))
                Directory.Move(backup, installDir);

            throw;
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    private string InstallDir(NovexApp app)
    {
        if (string.IsNullOrWhiteSpace(app.Id) ||
            app.Id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            app.Id.Contains('/') ||
            app.Id.Contains('\\') ||
            app.Id == "." ||
            app.Id == "..")
        {
            throw new InvalidDataException("ID-ul aplicației este invalid: " + app.Id);
        }

        return Path.Combine(_root, "Applications", app.Id);
    }

    private string KeyFile(string id)
    {
        return Path.Combine(_root, "licenses", id + ".key");
    }

    private string ReadKey(string id)
    {
        var path = KeyFile(id);

        return File.Exists(path)
            ? File.ReadAllText(path).Trim()
            : "";
    }

    private void SaveKey(string id, string key)
    {
        var path = KeyFile(id);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        if (string.IsNullOrWhiteSpace(key))
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        else
        {
            File.WriteAllText(path, key);
        }
    }

    private static string SafeChildPath(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
            throw new InvalidDataException("Calea executabilului este invalidă.");

        var normalized = relative.Replace(
            Path.AltDirectorySeparatorChar,
            Path.DirectorySeparatorChar
        );

        var fullRoot = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var full = Path.GetFullPath(Path.Combine(fullRoot, normalized));

        if (!full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Calea executabilului iese din folderul aplicației.");

        return full;
    }

    private static SolidColorBrush Brush(string hex)
    {
        return (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }

    private async void Reload_Click(object sender, RoutedEventArgs e)
    {
        await LoadCatalogAsync();
    }

    private void Home_Click(object sender, RoutedEventArgs e)
    {
        CatalogStatus.Text = $"Products · {_apps.Count} aplicații publicate.";
        RenderApps();
    }

    private async void Library_Click(object sender, RoutedEventArgs e)
    {
        CatalogStatus.Text = "Se încarcă noutățile…";
        AppsPanel.Children.Clear();
        try
        {
            var result = await Http.GetFromJsonAsync<CatalogResponse>($"{BaseUrl}/api/catalog");
            var updates = result?.Updates ?? new List<NovexUpdate>();
            if (updates.Count == 0)
            {
                CatalogStatus.Text = "Updates · Nu există noutăți publicate momentan.";
                return;
            }

            CatalogStatus.Text = $"Updates · {updates.Count} noutăți publicate";
            foreach (var update in updates)
            {
                var card = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(17, 20, 27)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(40, 48, 68)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(18),
                    Margin = new Thickness(0, 0, 0, 12)
                };
                var content = new StackPanel();
                var heading = new TextBlock
                {
                    Text = $"{update.Title}  ·  v{update.Version}",
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                };
                var meta = new TextBlock
                {
                    Text = $"{update.Kind}  ·  {update.PublishedAt:dd.MM.yyyy}",
                    Foreground = new SolidColorBrush(Color.FromRgb(157, 176, 255)),
                    Margin = new Thickness(0, 5, 0, 10)
                };
                var body = new TextBlock
                {
                    Text = update.Body,
                    Foreground = new SolidColorBrush(Color.FromRgb(199, 208, 232)),
                    TextWrapping = TextWrapping.Wrap
                };
                content.Children.Add(heading);
                content.Children.Add(meta);
                content.Children.Add(body);
                card.Child = content;
                AppsPanel.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            CatalogStatus.Text = "Nu am putut încărca Updates.";
            Footer.Text = ex.Message;
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        CatalogStatus.Text = "Settings · Licențele și identificatorul dispozitivului sunt gestionate securizat local.";
    }

    private sealed class CatalogResponse
    {
        public List<NovexApp> Applications { get; set; } = new();
        public List<NovexUpdate> Updates { get; set; } = new();
    }

    private sealed class NovexUpdate
    {
        public string Title { get; set; } = "";
        public string Version { get; set; } = "";
        public string Kind { get; set; } = "Update";
        public string Body { get; set; } = "";
        public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
    }

    private sealed class VerifyResult
    {
        public bool Valid { get; set; }
        public string? Reason { get; set; }
    }

    private sealed class PackageResponse
    {
        public bool Authorized { get; set; }
        public string InstallerUrl { get; set; } = "";
        public string Version { get; set; } = "";
        public string Executable { get; set; } = "";
        public string Sha256 { get; set; } = "";
    }
}

public sealed class NovexApp
{
    public string Id { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Executable { get; set; } = "";

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = "";

    [JsonPropertyName("icon_url")]
    public string IconUrl { get; set; } = "";

    public string Category { get; set; } = "Aplicații";
}
