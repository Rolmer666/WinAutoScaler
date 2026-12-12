using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Velopack;

// Preview 5: user-friendly, local-only update flow. No background downloads.
internal static class LocalVelopackUpdate
{
    private static string InstalledVersion()
    {
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "sq.version");
            if (File.Exists(file))
                return XDocument.Load(file).Descendants().First(x => x.Name.LocalName == "version").Value;
        }
        catch { }
        return "No disponible (ejecutar instalación Velopack)";
    }

    public static async Task CheckAndApplyAsync(IWin32Window owner)
    {
        using var window = new Form {
            Text = "WinAutoScaler | Actualización local", Width = 690, Height = 365, MinimumSize = new Size(500, 340),
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.Sizable,
            MinimizeBox = false, MaximizeBox = true, ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.Dpi,
            Font = new Font("Segoe UI", 10)
        };
        // Responsive layout: never rely on absolute coordinates at 125%-200% DPI.
        var root = new TableLayoutPanel {
            Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 5,
            AutoScroll = true, BackColor = SystemColors.Control
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var info = new Label { Dock = DockStyle.Fill, AutoSize = false,
            Text = "Selecciona la carpeta que contiene los manifiestos y paquetes Velopack.\nNo es necesario seleccionar un archivo." };
        var pathRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        var path = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Margin = new Padding(0, 4, 8, 4) };
        var browse = new Button { Dock = DockStyle.Fill, Text = "Examinar...", Margin = new Padding(0, 0, 0, 5) };
        pathRow.Controls.Add(path, 0, 0); pathRow.Controls.Add(browse, 1, 0);
        var installed = new Label { Dock = DockStyle.Fill, Text = "Versión instalada: " + InstalledVersion() };
        var status = new Label { Dock = DockStyle.Fill, AutoSize = false,
            Text = "Selecciona una carpeta. Comprobaremos que contiene un manifiesto válido." };
        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        var check = new Button { Dock = DockStyle.Fill, Text = "Comprobar carpeta", Enabled = false };
        var cancel = new Button { Dock = DockStyle.Fill, Text = "Cerrar" };
        buttons.Controls.Add(check, 0, 0); buttons.Controls.Add(cancel, 2, 0);
        root.Controls.Add(info, 0, 0);
        root.Controls.Add(pathRow, 0, 1);
        root.Controls.Add(installed, 0, 2);
        root.Controls.Add(status, 0, 3);
        root.Controls.Add(buttons, 0, 4);
        window.Controls.Add(root);
        cancel.Click += (_, _) => window.Close();
        string? selected = null;
        void Validate(string? candidate)
        {
            selected = null;
            check.Enabled = false;
            if (string.IsNullOrWhiteSpace(candidate) || !Directory.Exists(candidate)) {
                status.Text = "Carpeta no disponible. Selecciona una ruta existente."; status.ForeColor = Color.Firebrick; return;
            }
            var manifest = Path.Combine(candidate, "releases.win-preview.json");
            if (!File.Exists(manifest)) {
                status.Text = "Carpeta incorrecta: no contiene releases.win-preview.json.\nBusca dist\\v56\\velopack.";
                status.ForeColor = Color.Firebrick; return;
            }
            if (!Directory.EnumerateFiles(candidate, "*-full.nupkg").Any()) {
                status.Text = "Carpeta incompleta: falta al menos un paquete completo .nupkg.";
                status.ForeColor = Color.Firebrick; return;
            }
            selected = candidate;
            status.Text = "✓ Carpeta correcta. Manifiesto y paquetes encontrados.\nPulsa Comprobar carpeta para consultar la versión disponible.";
            status.ForeColor = Color.DarkGreen;
            check.Enabled = true;
        }
        browse.Click += (_, _) => {
            using var picker = new FolderBrowserDialog {
                Description = "Selecciona la carpeta velopack (los archivos no se muestran en este selector)",
                ShowNewFolderButton = false
            };
            if (picker.ShowDialog(window) == DialogResult.OK) { path.Text = picker.SelectedPath; Validate(path.Text); }
        };
        check.Click += async (_, _) => {
            if (selected == null) return;
            check.Enabled = false; browse.Enabled = false;
            status.Text = "Consultando actualización local...";
            try {
                var manager = new UpdateManager(selected, new UpdateOptions { ExplicitChannel = "win-preview" });
                if (!manager.IsInstalled) {
                    status.Text = "Ejecuta la versión instalada con Velopack, no el ejecutable de desarrollo.";
                    status.ForeColor = Color.Firebrick; return;
                }
                var update = await manager.CheckForUpdatesAsync();
                if (update == null) {
                    status.Text = "Ya tienes la última versión disponible en esta carpeta.";
                    status.ForeColor = Color.DarkGreen; return;
                }
                var next = update.TargetFullRelease.Version.ToString();
                var answer = MessageBox.Show(window,
                    "Versión instalada: " + InstalledVersion() + "\nVersión disponible: " + next +
                    "\n\nLa aplicación se cerrará y reiniciará al actualizar. ¿Descargar y aplicar?",
                    "WinAutoScaler | Confirmar actualización", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) { status.Text = "Actualización cancelada por el usuario."; return; }
                status.Text = "Descargando y preparando actualización...";
                await UpdatePackage.PrepareAsync(manager,update);
                manager.ApplyUpdatesAndRestart(update);
            }
            catch (Exception ex) { status.Text = "Error: " + ex.Message; status.ForeColor = Color.Firebrick; }
            finally { if (!window.IsDisposed) { check.Enabled = selected != null; browse.Enabled = true; } }
        };
        window.ShowDialog(owner);
    }
}
