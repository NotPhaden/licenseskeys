using System.Net.Http;
using System.Net.Http.Json;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NovaLauncher;

public partial class App : Application
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    // Replace this URL with your Vercel deployment URL before publishing.
    private const string VerifyEndpoint = "https://YOUR-VERCEL-PROJECT.vercel.app/api/license/verify";
    private static string KeyPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NovexProjects", "license.txt");

    private async Task<bool> CheckOnline(string key)
    {
        using var response = await Http.PostAsJsonAsync(VerifyEndpoint, new { licenseKey = key.Trim() });
        if (!response.IsSuccessStatusCode) return false;
        var result = await response.Content.ReadFromJsonAsync<VerifyResponse>();
        return result?.Valid == true;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new Window
        {
            Title = "Novex Projects | Activare", Width = 480, Height = 350,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Color.FromRgb(28, 15, 20)),
            Foreground = Brushes.White, ResizeMode = ResizeMode.NoResize
        };
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.Children.Add(new TextBlock { Text = "NOVEX PROJECTS", Foreground = Brushes.Salmon, FontWeight = FontWeights.Bold });
        panel.Children.Add(new TextBlock { Text = "Activare online", FontSize = 30, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Introdu cheia de licență primită de la administrator.", TextWrapping = TextWrapping.Wrap });
        var input = new TextBox { Height = 34, Margin = new Thickness(0, 12, 0, 8) };
        panel.Children.Add(input);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Salmon };
        panel.Children.Add(status);
        var button = new Button { Content = "Activează", Margin = new Thickness(0, 8, 0, 0) };
        panel.Children.Add(button);
        window.Content = panel; MainWindow = window; window.Show();

        async Task<bool> Activate(string key)
        {
            button.IsEnabled = false; status.Text = "Se verifică licența…";
            try
            {
                if (string.IsNullOrWhiteSpace(key) || !await CheckOnline(key))
                {
                    status.Text = "Licență invalidă, expirată sau dezactivată.";
                    return false;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!);
                File.WriteAllText(KeyPath, key.Trim());
                var main = new MainWindow();
                MainWindow = main; ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show(); window.Close();
                return true;
            }
            catch
            {
                status.Text = "Nu s-a putut verifica licența. Verifică conexiunea la internet și încearcă din nou.";
                return false;
            }
            finally { button.IsEnabled = true; }
        }

        button.Click += async (_, _) => await Activate(input.Text);
        window.Closed += (_, _) => { if (MainWindow == window) Shutdown(); };

        if (File.Exists(KeyPath))
        {
            input.Text = File.ReadAllText(KeyPath);
            if (!await Activate(input.Text)) input.Clear();
        }
    }

    private sealed class VerifyResponse { public bool Valid { get; set; } }
}
