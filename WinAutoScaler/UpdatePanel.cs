using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

// Optional, isolated update panel for WinAutoScaler. Does not alter scaling engine.
internal static partial class UpdatePanel
{
    private const string Repository = "Rolmer666/WinAutoScaler";
    private static string InstalledVersion => typeof(UpdatePanel).Assembly.GetName().Version?.ToString(3) ?? "5.5.5";
    private static readonly HttpClient Http = CreateClient();
    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"WinAutoScaler/{InstalledVersion}");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private sealed class Options
    {
        public bool Install {get;set;}
        public bool AutoCheck { get; set; } = false;
        public bool IncludePreview { get; set; } = false;
        public DateTime LastCheckedUtc { get; set; } = DateTime.MinValue;
    }
    private static string OptionsFile => Path.Combine(AppPaths.Data,"update-preferences.json");
    private static Options Load()
    {
        try { return JsonSerializer.Deserialize<Options>(File.ReadAllText(OptionsFile)) ?? new Options(); }
        catch { return new Options(); }
    }
    private static void Save(Options o)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(OptionsFile)!);
        File.WriteAllText(OptionsFile, JsonSerializer.Serialize(o, new JsonSerializerOptions { WriteIndented = true }));
    }
    public static Action AddTo(FlowLayoutPanel parent,Func<string,string,string> translate,ToolTip tips,Func<string,string,string,string,string> local)
    {
        var o = options;
        var card = new GroupBox { Text = "WinAutoScaler · Actualizaciones", Width = 690, Height = 206, Margin = new Padding(0, 14, 0, 6) };
        var automatic = new CheckBox { Left = 14, Top = 28, AutoSize = true, Text = "", Checked = o.AutoCheck };
        var preview = new CheckBox { Left = 14, Top = 56, AutoSize = true, Text = "", Checked = o.IncludePreview };
        var check = new Button { Left = 14, Top = 91, Width = 190, Height = 34, Text = "" };
        var download = new Button { Left = 218, Top = 91, Width = 170, Height = 34, Text = "", Enabled = false };
        var status = new Label { Left = 14, Top = 132, Width = 630, Height = 55, AutoEllipsis = false, Text = "Instalación manual. Nunca se reemplaza la aplicación sin permiso." };
        card.Controls.AddRange(new Control[] { automatic, preview, check, download, status });
        card.AutoSize = false;
        var install=new CheckBox{Left=14,Top=192,AutoSize=true,Text="",Checked=o.Install,Enabled=o.AutoCheck};
        if(AppPaths.CanUpdate){card.Height=236;card.Controls.Add(install);}
        install.CheckedChanged+=(_,_)=>{o.Install=install.Checked;Save(o);CancelRestart();};
        parent.Controls.Add(card);
        var localFolder = new Button {Text="",AutoSize=true,Margin=new Padding(0,8,0,8)};
        parent.Controls.Add(localFolder);
        status.Text="WinAutoScaler "+InstalledVersion+" · "+(AppPaths.Installed?"Velopack":AppPaths.CanUpdate?"Portable + Velopack":"Portable");
        localFolder.Click+=async (_,_)=>{
            if (AppPaths.CanUpdate) {
                await LocalVelopackUpdate.CheckAndApplyAsync(parent);
                return;
            }
            using var dialog=new FolderBrowserDialog {Description="Selecciona la carpeta de la actualización"};
            if(dialog.ShowDialog(parent.FindForm())==DialogResult.OK)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\""+dialog.SelectedPath+"\"") {UseShellExecute=true});
        };
        // Inherit live appearance from the host tab, including DPI and theme changes.
        Color? lastBackground = null;
        void RefreshColors()
        {
            var bg = parent.BackColor;
            if (lastBackground.HasValue && lastBackground.Value.ToArgb() == bg.ToArgb()) return;
            lastBackground = bg;
            bool darkTheme = (bg.R * 299 + bg.G * 587 + bg.B * 114) / 1000 < 135;
            var foreground = darkTheme ? Color.FromArgb(235, 241, 248) : Color.FromArgb(28, 48, 70);
            var muted = darkTheme ? Color.FromArgb(184, 199, 215) : Color.FromArgb(85, 100, 118);
            var buttonBackground = darkTheme ? Color.FromArgb(56, 73, 94) : Color.FromArgb(232, 239, 247);
            card.BackColor = bg;
            card.ForeColor = foreground;
            foreach (var box in new[] { automatic, preview, install }) { box.BackColor = bg; box.ForeColor = foreground; }
            status.BackColor = bg;
            status.ForeColor = muted;
            foreach (var button in new[] { check, download, localFolder })
            {
                button.BackColor = buttonBackground;
                button.ForeColor = foreground;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = darkTheme ? Color.FromArgb(112, 135, 157) : Color.FromArgb(160, 181, 204);
                button.UseVisualStyleBackColor = false;
            }
            card.Invalidate();
        }
        parent.BackColorChanged += (_, _) => RefreshColors();
        parent.VisibleChanged += (_, _) => RefreshColors();
        parent.Paint += (_, _) => RefreshColors();
        RefreshColors();

        void FitCard()
        {
            card.Width = Math.Max(350, parent.ClientSize.Width - parent.Padding.Horizontal - 32);
            status.Width = Math.Max(300, card.ClientSize.Width - 28);
        }
        parent.Resize += (_, _) => FitCard();
        FitCard();
        automatic.CheckedChanged += (_, _) => { o.AutoCheck = automatic.Checked;install.Enabled=o.AutoCheck;CancelRestart();Save(o);Schedule(); };
        preview.CheckedChanged += (_, _) => { CancelRestart();o.IncludePreview = preview.Checked; Save(o); download.Enabled = false; };
        string? assetUrl = null;
        string? assetName = null;
        Velopack.UpdateManager? manager = null;
        Velopack.UpdateInfo? pending = null;
        async Task CheckAsync()
        {
            if(checking)return;
            if(apply!=null){status.Text=ready.Text+" · Bandeja de Windows";return;}
            checking=true;preview.Enabled=false;
            check.Enabled = false;
            download.Enabled = false;
            status.Text = "Consultando GitHub Releases...";
            try
            {
                if (AppPaths.CanUpdate) {
                    var source = new Velopack.Sources.GithubSource($"https://github.com/{Repository}", null, o.IncludePreview);
                    manager = new Velopack.UpdateManager(source, new Velopack.UpdateOptions { ExplicitChannel = "win-preview" });
                    pending = await manager.CheckForUpdatesAsync();
                    download.Enabled = pending != null;
                    status.Text = pending == null ? "Estás al día." : $"Nueva versión disponible: {pending.TargetFullRelease.Version}";
                    return;
                }
                using var response = await Http.GetAsync($"https://api.github.com/repos/{Repository}/releases?per_page=20");
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var candidates = json.RootElement.EnumerateArray().Where(r => !r.GetProperty("draft").GetBoolean() && (o.IncludePreview || !r.GetProperty("prerelease").GetBoolean())).ToArray();
                if (candidates.Length == 0) { status.Text = "No hay versiones publicadas en el canal elegido."; return; }
                var release = candidates[0];
                var tag = release.GetProperty("tag_name").GetString() ?? "";
                var normalized = tag.TrimStart('v', 'V').Split('-')[0];
                if (!Version.TryParse(normalized, out var latest) || !Version.TryParse(InstalledVersion, out var current))
                { status.Text = $"Versión publicada: {tag}. Comprueba manualmente si es más reciente."; return; }
                if (latest <= current) { status.Text = $"No hay versión superior a {InstalledVersion} en el canal seleccionado ({tag})."; return; }
                foreach (var asset in release.GetProperty("assets").EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString();
                    if (name != $"WinAutoScaler-{normalized}-Portable-win-x64.zip" && name != "WinAutoScaler-win-x64.zip") continue;
                    assetUrl = asset.GetProperty("browser_download_url").GetString();
                    assetName = name;
                    download.Enabled = !string.IsNullOrEmpty(assetUrl);
                    break;
                }
                status.Text = download.Enabled ? $"Nueva versión: {tag}. Puedes descargarla para revisarla." : $"Nueva versión: {tag}, sin paquete compatible.";
            }
            catch (Exception ex) { status.Text = "No se pudo consultar GitHub: " + ex.Message; }
            finally { checking=false;preview.Enabled=true;o.LastCheckedUtc = DateTime.UtcNow; Save(o);Schedule(); check.Enabled = true; }
        }
        check.Click += async (_, _) => await CheckAsync();
        download.Click += async (_, _) =>
        {
            if (AppPaths.CanUpdate) {
                if (manager == null || pending == null || checking) return;
                if (MessageBox.Show("¿Descargar, instalar y reiniciar WinAutoScaler?", "WinAutoScaler",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                checking=true;
                check.Enabled = preview.Enabled = localFolder.Enabled = download.Enabled = false;
                try {
                    status.Text=local("Descargando y verificando…","Downloading and verifying…","Download und Prüfung…","Téléchargement et vérification…");
                    await UpdatePackage.PrepareAsync(manager,pending);
                    manager.ApplyUpdatesAndRestart(pending);
                } catch (Exception ex) {
                    status.Text = ex.Message;
                    check.Enabled = preview.Enabled = localFolder.Enabled = download.Enabled = true;
                } finally {checking=false;}
                return;
            }
            if (string.IsNullOrWhiteSpace(assetUrl) || string.IsNullOrWhiteSpace(assetName)) return;
            if (MessageBox.Show("¿Descargar la versión desde GitHub? No se instalará automáticamente.", "WinAutoScaler", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            download.Enabled = false;
            try
            {
                var directory = Path.Combine(AppPaths.Data,"Downloads");
                Directory.CreateDirectory(directory);
                var file = Path.Combine(directory, assetName);
                var partial = file + ".partial";
                using (var response = await Http.GetAsync(assetUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();
                    using var input = await response.Content.ReadAsStreamAsync();
                    using var output = File.Create(partial);
                    await input.CopyToAsync(output);
                }
                File.Move(partial, file, true);
                status.Text = "Descarga completada. Revisa el archivo antes de instalarlo.";
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{file}\"") { UseShellExecute = true });
            }
            catch (Exception ex) { status.Text = "Error descargando: " + ex.Message; }
            finally { download.Enabled = true; }
        };
        return ()=>{
            tips.SetToolTip(automatic,local("Busca nuevas versiones una vez al día.","Checks for releases once a day.","Sucht täglich nach Updates.","Recherche des mises à jour chaque jour."));
            tips.SetToolTip(preview,local("Incluye versiones de prueba que pueden ser inestables.","Includes potentially unstable test versions.","Schließt eventuell instabile Testversionen ein.","Inclut les versions de test potentiellement instables."));
            tips.SetToolTip(check,local("Consulta ahora si hay una versión más reciente.","Checks for a newer version now.","Sucht jetzt nach einer neueren Version.","Recherche une version plus récente maintenant."));
            tips.SetToolTip(download,local("Descarga la versión disponible.","Downloads the available release.","Lädt die verfügbare Version herunter.","Télécharge la version disponible."));
            tips.SetToolTip(install,local("Instala las actualizaciones y permite aplazar el reinicio.","Installs updates with an option to postpone restart.","Installiert Updates mit aufschiebbarem Neustart.","Installe les mises à jour avec redémarrage différé."));
            tips.SetToolTip(localFolder,local("Accede a las actualizaciones locales.","Accesses local updates.","Öffnet lokale Updates.","Accède aux mises à jour locales."));
            card.Text="WinAutoScaler · "+translate("Actualizaciones","Updates");
            automatic.Text=translate("Buscar automáticamente (máximo una vez al día)","Check daily");
            preview.Text=translate("Incluir versiones preliminares","Include previews");
            check.Text=translate("Buscar actualizaciones","Check now");
            download.Text=translate(AppPaths.CanUpdate?"Actualizar":"Descargar ZIP",AppPaths.CanUpdate?"Update":"Download ZIP");
            install.Text=translate("Instalar automáticamente con reinicio aplazable (60 s)","Auto-install with deferrable restart (60 s)");
            localFolder.Text=translate(AppPaths.CanUpdate?"Actualizar desde carpeta":"Abrir carpeta de actualización","Update folder");
        };
    }
}
