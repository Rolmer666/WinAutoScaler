using System.Reflection;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class Profile { public bool Enabled {get;set;} public int Solo {get;set;} = 125; public int Multiple {get;set;} = 100; }
internal sealed class TrayApp : ApplicationContext
{
    internal static bool ShowAfterVelopackRestart = false;
    readonly NotifyIcon icon;
    string uiLanguage = new[]{"es","en","de","fr"}.Contains(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : "en";
    string uiTheme = "auto";
    bool alsSimEnabled=false;
    bool alsAutoEnabled=false;
    bool alsWindowsEnabled=false;
    bool alsRealAvailable=false;
    double? alsRealLux=null;
    Windows.Devices.Sensors.LightSensor? alsSensor=null;


    int alsLux=450,alsDark=150,alsLight=600,alsWait=3;

    int windowX=-1,windowY=-1,windowWidth=0,windowHeight=0;
    bool syncWindowsTheme=false;
    bool scheduledTheme=false;
    string scheduleLight="08:00",scheduleDark="20:00";
    readonly System.Windows.Forms.Timer scheduleTimer=new() {Interval=60000};
    string ambientEffectiveMode="light";
    string EffectiveTheme() {
        if(!scheduledTheme) return uiTheme;
        if(!TimeSpan.TryParse(scheduleLight,out var light)||!TimeSpan.TryParse(scheduleDark,out var dark)||light==dark)return uiTheme;
        var now=DateTime.Now.TimeOfDay;
        return light<dark?(now>=light && now<dark?"light":"dark"):(now>=light || now<dark?"light":"dark");
    }
    // Windows theme registry changes are not a fully supported theme-switch API.
    // Notify listeners after a real change and never write repeatedly on every timer tick.
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode, SetLastError=true)]
    static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr wParam,string lParam,uint flags,uint timeout,out IntPtr result);
    const uint WM_SETTINGCHANGE=0x001A;
    static readonly IntPtr HWND_BROADCAST=new IntPtr(0xffff);
    // General appearance and ambient light have separate Windows opt-ins.
    // Windows may require Explorer to refresh some components after a registry theme change.
    void ApplyWindowsThemeIfOptedIn() {
        if(!syncWindowsTheme || alsAutoEnabled)return;
        var mode=EffectiveTheme();
        if(mode=="auto")return; // Follow Windows, never write back to it.
        ApplyWindowsTheme(mode,"general");
    }
    void ApplyAmbientWindowsThemeIfOptedIn(string mode) {
        if(!alsAutoEnabled || !alsWindowsEnabled)return;
        ApplyWindowsTheme(mode,"ambient");
    }
    void ApplyWindowsTheme(string mode,string source) {
        if(mode!="dark" && mode!="light")return;
        int value=mode=="light"?1:0;
        try {
            using var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if(k==null)return;
            bool changed=false;
            foreach(var name in new[]{"AppsUseLightTheme","SystemUsesLightTheme"}) {
                if(k.GetValue(name) is int old && old==value)continue;
                k.SetValue(name,value,RegistryValueKind.DWord);changed=true;
            }
            if(!changed)return;
            File.AppendAllText(Log,$"{DateTime.Now} Theme changed to {mode} by {source}.{Environment.NewLine}");
            SendMessageTimeout(HWND_BROADCAST,WM_SETTINGCHANGE,IntPtr.Zero,"ImmersiveColorSet",0x0002,1000,out _);
        } catch(Exception ex) {File.AppendAllText(Log,DateTime.Now+" Theme: "+ex.Message+Environment.NewLine);}
    }
    string UiConfig => Path.Combine(baseDir,"ui-preferences-als55.json");
    sealed class UiPreferences { public int WindowX {get;set;}=-1;public int WindowY {get;set;}=-1;public int WindowWidth {get;set;}=0;public int WindowHeight {get;set;}=0; public string Language {get;set;}=""; public string Theme {get;set;}="auto"; public bool SyncWindowsTheme {get;set;}=false; public bool ScheduledTheme {get;set;}=false; public string ScheduleLight {get;set;}="08:00"; public string ScheduleDark {get;set;}="20:00"; public bool AlsAutoEnabled {get;set;}=false; public bool AlsWindowsEnabled {get;set;}=false; public bool AlsSimEnabled {get;set;}=false;public int AlsLux {get;set;}=450;public int AlsDark {get;set;}=150;public int AlsLight {get;set;}=600;public int AlsWait {get;set;}=3; }
    void SaveUi() { try { File.WriteAllText(UiConfig,JsonSerializer.Serialize(new UiPreferences {Language=uiLanguage,Theme=uiTheme,SyncWindowsTheme=syncWindowsTheme,ScheduledTheme=scheduledTheme,ScheduleLight=scheduleLight,ScheduleDark=scheduleDark,AlsAutoEnabled=alsAutoEnabled,AlsWindowsEnabled=alsWindowsEnabled,AlsSimEnabled=alsSimEnabled,AlsLux=alsLux,AlsDark=alsDark,AlsLight=alsLight,AlsWait=alsWait,WindowX=windowX,WindowY=windowY,WindowWidth=windowWidth,WindowHeight=windowHeight})); } catch {} }
    void LoadUi() { try {if(File.Exists(UiConfig)) {var v=JsonSerializer.Deserialize<UiPreferences>(File.ReadAllText(UiConfig)); if(v!=null) {if(new[]{"es","en","de","fr"}.Contains(v.Language))uiLanguage=v.Language;syncWindowsTheme=v.SyncWindowsTheme;scheduledTheme=v.ScheduledTheme;if(TimeSpan.TryParse(v.ScheduleLight,out _))scheduleLight=v.ScheduleLight;if(TimeSpan.TryParse(v.ScheduleDark,out _))scheduleDark=v.ScheduleDark;if(new[]{"auto","light","dark"}.Contains(v.Theme))uiTheme=v.Theme;alsAutoEnabled=v.AlsAutoEnabled;alsWindowsEnabled=v.AlsWindowsEnabled;alsSimEnabled=v.AlsSimEnabled;alsLux=Math.Clamp(v.AlsLux,0,20000);alsDark=Math.Clamp(v.AlsDark,0,20000);alsLight=Math.Clamp(v.AlsLight,0,20000);alsWait=Math.Clamp(v.AlsWait,0,120);windowX=v.WindowX;windowY=v.WindowY;windowWidth=v.WindowWidth;windowHeight=v.WindowHeight;}}} catch {} }

    string T(string es, string en) {
        if(uiLanguage=="es")return es;
        if(uiLanguage=="en")return en;
        var de=new Dictionary<string,string> { ["Settings"]="Einstellungen",["Display"]="Bildschirm",["Laptop / built-in"]="Laptop / integriert",["External monitor"]="Externer Monitor",["Resolution"]="Auflösung",["Manage"]="Verwalten",["Alone:"]="Allein:",["With others:"]="Mit anderen:",["Language:"]="Sprache:",["Save and apply"]="Speichern und anwenden",["Refresh monitors"]="Monitore aktualisieren",["Identify"]="Identifizieren",["Start with Windows"]="Mit Windows starten",["Light"]="Hell",["Dark"]="Dunkel",["Automatic"]="Automatisch",["Settings saved."]="Einstellungen gespeichert.", ["No active monitors detected."]="Keine aktiven Monitore erkannt."};
        var fr=new Dictionary<string,string> { ["Settings"]="Paramètres",["Display"]="Écran",["Laptop / built-in"]="Portable / intégré",["External monitor"]="Moniteur externe",["Resolution"]="Résolution",["Manage"]="Gérer",["Alone:"]="Seul :",["With others:"]="Avec autres :",["Language:"]="Langue :",["Save and apply"]="Enregistrer et appliquer",["Refresh monitors"]="Actualiser les écrans",["Identify"]="Identifier",["Start with Windows"]="Démarrer avec Windows",["Light"]="Clair",["Dark"]="Sombre",["Automatic"]="Automatique",["Settings saved."]="Paramètres enregistrés.",["No active monitors detected."]="Aucun écran actif détecté."};
        var d=uiLanguage=="de"?de:fr;return d.TryGetValue(en,out var v)?v:en;
    }
    bool Dark => EffectiveTheme() == "dark" || (EffectiveTheme() == "auto" && Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")?.GetValue("AppsUseLightTheme") is int v && v == 0);

    readonly System.Windows.Forms.Timer debounce = new() { Interval = 2500 };
    readonly string baseDir = AppPaths.Data;
    readonly string worker = Path.Combine(AppContext.BaseDirectory, "AutoEscala.exe");
    readonly Dictionary<string, Profile> profiles;
    int busy;
    Form? settings;
    readonly Mutex mutex;
    string Config => Path.Combine(baseDir, "perfiles.json");
    string Log => Path.Combine(baseDir, "pro.log");
    public TrayApp(Mutex m)
    {
        mutex=m; Directory.CreateDirectory(baseDir); LoadUi();
        try { profiles=File.Exists(Config) ? JsonSerializer.Deserialize<Dictionary<string,Profile>>(File.ReadAllText(Config)) ?? new() : new(); }
        catch { profiles=new(); }
        var iconFile=Path.Combine(AppContext.BaseDirectory,"AutoEscala.ico");
        icon=new NotifyIcon { Icon=File.Exists(iconFile) ? new Icon(iconFile) : SystemIcons.Application, Text="WinAutoScaler", Visible=true };
        var menu=new ContextMenuStrip();
        menu.Items.Add("Configurar pantallas", null, (_,_)=>OpenSettings());
        var appearanceMenu = new ToolStripMenuItem("Apariencia");
        var lightMenu = new ToolStripMenuItem("Claro");
        var darkMenu = new ToolStripMenuItem("Oscuro");
        var autoMenu = new ToolStripMenuItem("Según Windows");
        var windowsStateMenu = new ToolStripMenuItem("Estado de Windows") { Enabled = false };
        appearanceMenu.DropDownItems.AddRange(new ToolStripItem[] { lightMenu, darkMenu, autoMenu, new ToolStripSeparator(), windowsStateMenu });
        void ChooseManual(string mode) {
            if (alsAutoEnabled && (alsRealAvailable || alsSimEnabled)) {
                MessageBox.Show("El modo de luz ambiental tiene prioridad. Desactívalo en Configuración antes de elegir manualmente.", "WinAutoScaler", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings(); return;
            }
            if (scheduledTheme) {
                MessageBox.Show("La programación horaria está activa. Desactívala en Configuración antes de elegir manualmente.", "WinAutoScaler", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings(); return;
            }
            uiTheme = mode; SaveUi(); ApplyWindowsThemeIfOptedIn();
            if(settings != null && !settings.IsDisposed) settings.Invalidate(true);
        }
        lightMenu.Click += (_,_) => ChooseManual("light");
        darkMenu.Click += (_,_) => ChooseManual("dark");
        autoMenu.Click += (_,_) => ChooseManual("auto");
        menu.Opening += (_,_) => {
            var mode = EffectiveTheme();
            lightMenu.Checked = mode == "light";
            darkMenu.Checked = mode == "dark";
            autoMenu.Checked = mode == "auto";
            try {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                windowsStateMenu.Text = "Windows: " + (key?.GetValue("AppsUseLightTheme") is int n && n == 0 ? "Oscuro" : "Claro");
            } catch { windowsStateMenu.Text = "Windows: estado no disponible"; }
        };
        menu.Items.Add(appearanceMenu);

        menu.Items.Add("Comprobar ahora", null, (_,_)=>Check());
        menu.Items.Add("Salir", null, (_,_)=>ExitThread());
        icon.ContextMenuStrip=menu;
        icon.DoubleClick += (_,_)=>OpenSettings();
        debounce.Tick += (_,_)=>{debounce.Stop();Check();};
        scheduleTimer.Tick+=(_,_)=>{if(scheduledTheme && !alsAutoEnabled){ApplyWindowsThemeIfOptedIn();if(settings!=null && !settings.IsDisposed)settings.Invalidate(true);}};
        scheduleTimer.Enabled=scheduledTheme;
        SystemEvents.DisplaySettingsChanged += Changed;
        debounce.Start();
        var startupSettingsTimer=new System.Windows.Forms.Timer {Interval=750};
        startupSettingsTimer.Tick+=(_,_)=>{startupSettingsTimer.Stop();startupSettingsTimer.Dispose();OpenSettings();};
        startupSettingsTimer.Start();
        // On a Velopack restart, show the existing settings window on the UI thread.
        if (ShowAfterVelopackRestart) {
            ShowAfterVelopackRestart = false;
            var showTimer = new System.Windows.Forms.Timer { Interval = 650 };
            showTimer.Tick += (_, _) => {
                showTimer.Stop(); showTimer.Dispose();
                try {
                    OpenSettings();
                    if (settings != null && !settings.IsDisposed) {
                        if (settings.WindowState == FormWindowState.Minimized) settings.WindowState = FormWindowState.Normal;
                        settings.Show(); settings.Activate(); settings.BringToFront();
                    }
                } catch (Exception ex) {
                    File.AppendAllText(Log, DateTime.Now + " Velopack UI restart: " + ex.Message + Environment.NewLine);
                }
            };
            showTimer.Start();
        }
    }
    void Changed(object? s, EventArgs e) { debounce.Stop(); debounce.Start(); }
    string Run(string arguments)
    {
        using var p=new Process { StartInfo=new ProcessStartInfo(worker, arguments) {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true} };
        p.Start();
        var stdout=p.StandardOutput.ReadToEndAsync(); var stderr=p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(10000)) { p.Kill(true); throw new TimeoutException("Tiempo de espera agotado"); }
        string output=stdout.GetAwaiter().GetResult(); string error=stderr.GetAwaiter().GetResult();
        if (p.ExitCode!=0) throw new Exception(error + output);
        return output;
    }
    void Check()
    {
        if (Interlocked.Exchange(ref busy,1)!=0) return;
        try { string result=Run("--configured"); if(result.Contains("Resultado de Windows") || result.Contains("ABORTADO")) File.AppendAllText(Log,DateTime.Now+" "+result+Environment.NewLine); }
        catch(Exception ex) { File.AppendAllText(Log,DateTime.Now+" ERROR "+ex.Message+Environment.NewLine); }
        finally { Volatile.Write(ref busy,0); }
    }
    // Match the same adapter/target key emitted by the DPI engine. Never persist DISPLAYn as a profile key.
    Dictionary<string,string> CurrentScales() {
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in Run("--list").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            if(!line.StartsWith("MONITOR|",StringComparison.Ordinal))continue;
            var fields=line.Split('|');
            if(fields.Length>=7 && fields[1].Length>0)map[fields[1].Trim()]=fields[6].Trim();
        }
        return map;
    }
    // 5.5.1: Clasificacion autoritativa desde DisplayConfig del motor.
    // El nombre y la resolucion no determinan si una pantalla es interna.
    Dictionary<string,bool> MonitorTypeFromEngine() {
        var types=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in Run("--list").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            if(!line.StartsWith("MONITOR|",StringComparison.Ordinal))continue;
            var fields=line.Split('|');
            if(fields.Length<6)continue;
            if(fields[2].Contains("integrada",StringComparison.OrdinalIgnoreCase))types[fields[5].Trim()]=true;
            else if(fields[2].Contains("externo",StringComparison.OrdinalIgnoreCase))types[fields[5].Trim()]=false;
        }
        return types;
    }
    Dictionary<string,string> MonitorKeys() {
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var output=Run("--list");
        foreach(var line in output.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            if(!line.StartsWith("MONITOR|",StringComparison.Ordinal))continue;
            var fields=line.Split('|');
            if(fields.Length>=6 && fields[1].Length>0 && fields[5].Length>0)
                map[fields[5].Trim()]=fields[1].Trim();
        }
        return map;
    }
    // Windows DISPLAY_DEVICE metadata. DisplayName is informative only; profile identity
    // continues to use the adapter/target key from the DPI engine.
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    struct DisplayDeviceInfo {
        public int cb;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=32)] public string DeviceName;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=128)] public string DeviceString;
        public int StateFlags;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=128)] public string DeviceID;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=128)] public string DeviceKey;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string? lpDevice,uint iDevNum,ref DisplayDeviceInfo lpDisplayDevice,uint dwFlags);
    static string MonitorDescription(string device) {
        try {
            var info=new DisplayDeviceInfo {cb=System.Runtime.InteropServices.Marshal.SizeOf<DisplayDeviceInfo>()};
            if(EnumDisplayDevices(device,0,ref info,0) && !string.IsNullOrWhiteSpace(info.DeviceString))
                return info.DeviceString.Trim();
        } catch {} // Some virtual/remote monitors expose no friendly name.
        return device;
    }
    void OpenSettings()
    {
        if(settings!=null && !settings.IsDisposed) {settings.Activate();return;}
        var form=new Form {Width=860,Height=575,MinimumSize=new Size(710,430),StartPosition=FormStartPosition.CenterScreen,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi};
        bool resizingAutomatically=false;
        bool userResized=windowWidth>=710 && windowHeight>=430;
        form.ResizeEnd+=(_,_)=>{if(!resizingAutomatically && form.WindowState==FormWindowState.Normal)userResized=true;};
        settings=form;
        if(windowWidth>=710 && windowHeight>=430) {
            var candidate=new Rectangle(windowX,windowY,windowWidth,windowHeight);
            if(Screen.AllScreens.Any(sc=>sc.WorkingArea.IntersectsWith(candidate))) {
                form.StartPosition=FormStartPosition.Manual;form.Bounds=candidate;
            }
        }
        var header=new Panel {Dock=DockStyle.Top,Height=102,Padding=new Padding(18)};
        var logoFile=Path.Combine(AppContext.BaseDirectory,"Logo.png");
        Image? logo=null;
        var logoView=new PictureBox {SizeMode=PictureBoxSizeMode.Zoom,Left=18,Top=8,Width=91,Height=78};
        header.Controls.Add(logoView);
        var title=new Label {Text="WinAutoScaler",Font=new Font("Segoe UI Semibold",21),Left=121,Top=10,AutoSize=true};
        var subtitle=new Label {Left=122,Top=54,Width=540,Height=37};
        var badge=new Label {Text=("v" + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "desconocida")),AutoSize=true,Anchor=AnchorStyles.Top|AnchorStyles.Right,Left=750,Top=22,Font=new Font("Segoe UI Semibold",11)};
        header.Controls.AddRange(new Control[]{title,subtitle,badge});
        header.Resize+=(_,_)=>badge.Left=Math.Max(650,header.ClientSize.Width-badge.Width-28);
        var toolbar=new FlowLayoutPanel {Dock=DockStyle.Top,Height=48,Padding=new Padding(14,7,8,4),WrapContents=false};
        var languageLabel=new Label {AutoSize=true,Margin=new Padding(4,7,5,0)};
        var language=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=112};
        language.Items.AddRange(new object[]{"Español","English","Deutsch","Français"});
        language.SelectedIndex=uiLanguage switch {"es"=>0,"de"=>2,"fr"=>3,_=>1};
        var themeButton=new Button {Width=154,Height=29,Margin=new Padding(24,0,0,0),FlatStyle=FlatStyle.Flat};
        toolbar.Controls.AddRange(new Control[]{languageLabel,language,themeButton});
        var panel=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(18)};
        var footer=new FlowLayoutPanel {Dock=DockStyle.Bottom,Height=53,Padding=new Padding(12,12,8,5),WrapContents=false};
        var save=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var refresh=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var identify=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var startup=new CheckBox {AutoSize=true,Checked=StartupEnabled(),Margin=new Padding(8,8,0,0)};
        startup.Visible = AppPaths.Installed;
        footer.Controls.AddRange(new Control[]{save,refresh,identify,startup});
        var tabs=new TabControl {Dock=DockStyle.Fill,DrawMode=TabDrawMode.OwnerDrawFixed,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(132,38),Padding=new Point(15,7)};
        tabs.DrawItem+=(_,e)=>{
            bool selected=e.Index==tabs.SelectedIndex;
            var rect=tabs.GetTabRect(e.Index);
            var dark=Dark;
            using var back=new SolidBrush(selected?(dark?Color.FromArgb(46,64,84):Color.FromArgb(225,241,252)):(dark?Color.FromArgb(32,42,55):Color.FromArgb(239,244,249)));
            e.Graphics.FillRectangle(back,rect);
            if(selected)using(var accent=new SolidBrush(Color.FromArgb(0,152,215)))e.Graphics.FillRectangle(accent,rect.Left+5,rect.Bottom-4,rect.Width-10,4);
            TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,new Font("Segoe UI Semibold",10),rect,dark?Color.WhiteSmoke:Color.FromArgb(23,57,91),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
        var screensTab=new TabPage();var appearanceTab=new TabPage();var automationTab=new TabPage();var generalTab=new TabPage();
        tabs.TabPages.AddRange(new[]{screensTab,appearanceTab,automationTab,generalTab});
        screensTab.Controls.Add(panel);
        var automationLayout=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(18),AutoScroll=true};
        var scheduleCheck=new CheckBox {AutoSize=true,Checked=scheduledTheme};
        var lightLabel=new Label {AutoSize=true};var lightTime=new DateTimePicker {Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true,Width=110};
        var darkLabel=new Label {AutoSize=true};var darkTime=new DateTimePicker {Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true,Width=110};
        if(TimeSpan.TryParse(scheduleLight,out var startLight))lightTime.Value=DateTime.Today+startLight;
        if(TimeSpan.TryParse(scheduleDark,out var startDark))darkTime.Value=DateTime.Today+startDark;
        var syncCheck=new CheckBox {AutoSize=true,Checked=syncWindowsTheme};
        var warning=new Label {AutoSize=true,MaximumSize=new Size(670,0)};
        automationLayout.Controls.AddRange(new Control[]{scheduleCheck,lightLabel,lightTime,darkLabel,darkTime});
        automationTab.Controls.Add(automationLayout);
        var appearanceLayout=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(22,22,12,12)};
        toolbar.Dock=DockStyle.None;toolbar.Width=690;toolbar.Height=54;toolbar.Padding=new Padding(0,7,0,0);
        appearanceLayout.Controls.Add(toolbar);
        var appearanceSeparator=new Panel {Width=650,Height=2,Margin=new Padding(0,16,0,18)};
        appearanceLayout.Controls.Add(appearanceSeparator);
        syncCheck.Margin=new Padding(4,0,0,8);appearanceLayout.Controls.Add(syncCheck);
        warning.Margin=new Padding(4,0,0,12);appearanceLayout.Controls.Add(warning);
        appearanceTab.Controls.Add(appearanceLayout);
        var generalLayout=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(18)};
        var generalInfo=new Label {AutoSize=true,MaximumSize=new Size(650,0),Font=new Font("Segoe UI",11)};
        generalLayout.Controls.Add(generalInfo);generalTab.Controls.Add(generalLayout);
        // WinAutoScaler555Layout: apilar informaciÃ³n y actualizaciones, nunca lado a lado.
        generalLayout.FlowDirection=FlowDirection.TopDown;
        generalLayout.WrapContents=false;
        generalLayout.AutoScroll=true;
        generalLayout.Padding=new Padding(18,14,18,12);
        UpdatePanel.AddTo(generalLayout);
        form.Controls.Add(tabs);form.Controls.Add(footer);form.Controls.Add(header);
        void SaveAutomation() {
            scheduledTheme=scheduleCheck.Checked;syncWindowsTheme=syncCheck.Checked;
            scheduleLight=lightTime.Value.ToString("HH:mm");scheduleDark=darkTime.Value.ToString("HH:mm");
            scheduleTimer.Enabled=scheduledTheme;SaveUi();ApplyWindowsThemeIfOptedIn();
        }
        scheduleCheck.CheckedChanged+=(_,_)=>SaveAutomation();
        lightTime.ValueChanged+=(_,_)=>SaveAutomation();darkTime.ValueChanged+=(_,_)=>SaveAutomation();
        syncCheck.CheckedChanged+=(_,_)=>SaveAutomation();

        var controls=new List<(string key,CheckBox enabled,ComboBox solo,ComboBox multi)>();
        var status=new Label {Text="●",AutoSize=true,ForeColor=Color.FromArgb(35,180,115),Anchor=AnchorStyles.Top|AnchorStyles.Right,Top=66,Left=730,Font=new Font("Segoe UI Semibold",9)};
        header.Controls.Add(status);
        header.Resize+=(_,_)=>status.Left=Math.Max(610,header.ClientSize.Width-status.Width-25);
        var laptopFile=Path.Combine(AppContext.BaseDirectory,"Portatil.png");
        var externalFile=Path.Combine(AppContext.BaseDirectory,"Monitor.png");
        Image? laptopImage=null,externalImage=null;
        Image? LoadAsset(string file) {var path=Path.Combine(AppContext.BaseDirectory,file);return File.Exists(path)?Image.FromFile(path):null;}
        void RefreshAssets() {
            var suffix=Dark?"Dark":"Light";
            var newLogo=LoadAsset($"Logo-{suffix}.png") ?? LoadAsset("Logo.png");
            var newLaptop=LoadAsset($"Portatil-{suffix}.png") ?? LoadAsset("Portatil.png");
            var newExternal=LoadAsset($"Monitor-{suffix}.png") ?? LoadAsset("Monitor.png");
            logoView.Image=null;
            foreach(Control c in panel.Controls) if(c is Panel group)foreach(Control child in group.Controls)if(child is PictureBox pb)pb.Image=null;
            logo?.Dispose();laptopImage?.Dispose();externalImage?.Dispose();
            logo=newLogo;laptopImage=newLaptop;externalImage=newExternal;
            logoView.Image=logo;
            foreach(Control c in panel.Controls) if(c is Panel group) {
                foreach(Control child in group.Controls) if(child is PictureBox pb) pb.Image=pb.Tag as string=="laptop"?laptopImage:externalImage;
            }
        }
        Color bg=Color.White,card=Color.White,fg=Color.Black,muted=Color.Gray,border=Color.Gray,buttonBg=Color.White;
        // Real ambient-light sensor detection via Windows.Devices.Sensors.LightSensor.
        // No sensor polling unless user explicitly enables ambient mode.
        var alsAutoCheck=new CheckBox {Text="Activar tema según luz ambiental",AutoSize=true,Checked=alsAutoEnabled,Margin=new Padding(4,12,0,5)};
        var alsWindowsCheck=new CheckBox {Text="Aplicar también a Windows (experimental)",AutoSize=true,Checked=alsWindowsEnabled,Margin=new Padding(4,0,0,8)};
        var alsDetection=new Label {Text="Sensor: comprobando...",AutoSize=true,Margin=new Padding(4,0,0,10)};
        var detectButton=new Button {Text="Detectar sensor",AutoSize=true,Margin=new Padding(4,0,0,6)};
        appearanceLayout.Controls.AddRange(new Control[]{alsAutoCheck,alsDetection,detectButton,alsWindowsCheck});
        void DetectSensor() {
            try {
                alsSensor=Windows.Devices.Sensors.LightSensor.GetDefault();
                alsRealAvailable=alsSensor!=null;
                alsRealLux=alsSensor?.GetCurrentReading()?.IlluminanceInLux;
                alsDetection.Text=alsRealAvailable?$"Sensor real detectado · {(alsRealLux.HasValue?$"{alsRealLux.Value:0} lux":"sin lectura")}":"Sensor ambiental no disponible · simulación opcional";
            } catch(Exception ex) {
                alsSensor=null;alsRealAvailable=false;alsRealLux=null;
                alsDetection.Text="Sensor inaccesible: "+ex.GetType().Name;
            }
        }
        DetectSensor();
        detectButton.Click+=(_,_)=>{DetectSensor();};
        alsWindowsCheck.CheckedChanged+=(_,_)=>{alsWindowsEnabled=alsWindowsCheck.Checked;SaveUi();};
        // Experimental simulation: explicit fallback; never masquerade as a physical reading.

        var experiment=new GroupBox {Width=650,Height=265,Margin=new Padding(4,8,0,12)};
        var alsToggle=new CheckBox {AutoSize=true,Left=16,Top=28,Checked=alsSimEnabled};
        var alsSlider=new TrackBar {Left=14,Top=55,Width=455,Minimum=0,Maximum=20000,TickFrequency=2000,Value=alsLux};
        var luxLabel=new Label {Left=480,Top=65,Width=145,Height=26};
        var alsDarkLabel=new Label {Left=16,Top=111,Width=130,Height=24};
        var darkInput=new NumericUpDown {Left=16,Top=136,Width=100,Minimum=0,Maximum=20000,Value=alsDark};
        var alsLightLabel=new Label {Left=155,Top=111,Width=130,Height=24};
        var lightInput=new NumericUpDown {Left=155,Top=136,Width=100,Minimum=0,Maximum=20000,Value=alsLight};
        var waitLabel=new Label {Left=300,Top=111,Width=150,Height=24};
        var waitInput=new NumericUpDown {Left=300,Top=136,Width=100,Minimum=0,Maximum=120,Value=alsWait};
        var alsStatus=new Label {Left=16,Top=187,Width=600,Height=52,AutoEllipsis=false};
        experiment.Controls.AddRange(new Control[]{alsToggle,alsSlider,luxLabel,alsDarkLabel,darkInput,alsLightLabel,lightInput,waitLabel,waitInput,alsStatus});
        appearanceLayout.Controls.Add(experiment);
        string simMode=Dark?"dark":"light";
        string? pendingMode=null;
        DateTime pendingSince=DateTime.MinValue;
        var alsTimer=new System.Windows.Forms.Timer {Interval=2000};
        alsAutoCheck.CheckedChanged+=(_,_)=>{alsAutoEnabled=alsAutoCheck.Checked;alsTimer.Enabled=alsAutoEnabled || alsToggle.Checked;SaveUi();};
        // ALS deserves its own visible tab: no controls hidden beneath Appearance settings.
        var alsTab=new TabPage {Text="Luz ambiental"};
        tabs.TabPages.Insert(2,alsTab);
        var alsPage=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(16,12,16,12)};
        alsTab.Controls.Add(alsPage);
        var alsTitle=new Label {Text="Luz ambiental · Umbrales y simulación",AutoSize=true,Font=new Font("Segoe UI Semibold",12),Margin=new Padding(4,4,0,8)};
        alsPage.Controls.Add(alsTitle);
        foreach(Control c in new Control[]{alsAutoCheck,alsDetection,detectButton,alsWindowsCheck,experiment})
            appearanceLayout.Controls.Remove(c);
        // Single scroll region prevents header/content collision at 100-200% DPI.
        foreach(Control c in new Control[]{alsAutoCheck,alsDetection,detectButton,alsWindowsCheck,experiment}) {
            appearanceLayout.Controls.Remove(c);
            alsPage.Controls.Add(c);
        }
        alsAutoCheck.Margin=new Padding(4,2,0,0);
        alsDetection.Margin=new Padding(4,2,0,0);
        detectButton.Margin=new Padding(4,0,0,0);
        alsWindowsCheck.Margin=new Padding(4,0,0,0);
        experiment.Margin=new Padding(4,3,0,8);
        void FitAlsCard() {
            var width=Math.Max(370,alsPage.ClientSize.Width-alsPage.Padding.Horizontal-28);
            experiment.Width=width;
            alsStatus.Width=Math.Max(300,width-36);
            alsSlider.Width=Math.Max(180,Math.Min(455,width-190));
            luxLabel.Left=alsSlider.Right+12;
        }
        alsPage.Resize+=(_,_)=>FitAlsCard();
        alsTab.Enter+=(_,_)=>{alsPage.AutoScrollPosition=new Point(0,0);FitAlsCard();};
        FitAlsCard();

        void Simulate() {
            luxLabel.Text=$"{alsSlider.Value} lux";
            if(!alsAutoEnabled) {alsStatus.Text=T("Modo ambiental desactivado","Ambient mode disabled");return;}
            double? observed=null;
            bool real=alsRealAvailable && !alsToggle.Checked;
            if(real) {
                try {observed=alsSensor?.GetCurrentReading()?.IlluminanceInLux;}catch {observed=null;}
                alsRealLux=observed;
            } else if(alsToggle.Checked) observed=alsSlider.Value;
            if(!observed.HasValue || double.IsNaN(observed.Value) || observed.Value<0) {alsStatus.Text=T("Sin lectura válida del sensor","No valid sensor reading");return;}
            double luxNow=observed.Value;
            if(darkInput.Value>=lightInput.Value) {pendingMode=null;alsStatus.Text=T("El umbral oscuro debe ser menor que el claro","Dark threshold must be lower than light threshold");return;}
            string next=luxNow<=(int)darkInput.Value?"dark":luxNow>=(int)lightInput.Value?"light":simMode;
            if(next!=simMode) {
                if(pendingMode!=next){pendingMode=next;pendingSince=DateTime.UtcNow;}
                var left=(double)waitInput.Value-(DateTime.UtcNow-pendingSince).TotalSeconds;
                if(left>0){alsStatus.Text=$"{luxNow:0} lux · {T("Esperando","Waiting")} {Math.Ceiling(left)} s";return;}
                simMode=next;ambientEffectiveMode=next;pendingMode=null;
                ApplyAmbientWindowsThemeIfOptedIn(simMode);
                // Apply ambient appearance to AutoEscala. Windows remains unchanged in this candidate.
                bool darkPreview=simMode=="dark";
                var previewBg=darkPreview?Color.FromArgb(27,34,44):Color.FromArgb(246,249,253);
                var previewFg=darkPreview?Color.WhiteSmoke:Color.FromArgb(22,57,99);
                form.BackColor=previewBg;header.BackColor=darkPreview?Color.FromArgb(39,48,60):Color.White;
                title.ForeColor=previewFg;subtitle.ForeColor=previewFg;
                foreach(var tab in new[]{screensTab,appearanceTab,automationTab,generalTab})tab.BackColor=previewBg;
                panel.BackColor=previewBg;appearanceLayout.BackColor=previewBg;automationLayout.BackColor=previewBg;generalLayout.BackColor=previewBg;
                footer.BackColor=previewBg;alsPage.BackColor=previewBg;
                alsTitle.ForeColor=previewFg;alsAutoCheck.ForeColor=previewFg;alsDetection.ForeColor=previewFg;alsWindowsCheck.ForeColor=previewFg;
                experiment.BackColor=darkPreview?Color.FromArgb(39,49,62):Color.White;experiment.ForeColor=previewFg;
                foreach(Control c in experiment.Controls) {if(c is Label || c is CheckBox)c.ForeColor=previewFg;}
                tabs.Invalidate();
            } else pendingMode=null;
            alsStatus.Text=$"{(real?"REAL":"SIMULADO")} · {luxNow:0} lux · {T("Tema","Theme")}: "+(simMode=="dark"?T("Oscuro","Dark"):T("Claro","Light"));
        }
        void SaveSim() {
            alsSimEnabled=alsToggle.Checked;alsLux=alsSlider.Value;alsDark=(int)darkInput.Value;alsLight=(int)lightInput.Value;alsWait=(int)waitInput.Value;
            SaveUi();
        }
        string? lastAssetsTheme=null;
        void SimControls() {
            alsSlider.Enabled=alsToggle.Checked;
            foreach(Control c in new Control[]{darkInput,lightInput,waitInput})c.Enabled=true;
            alsTimer.Enabled=alsToggle.Checked || alsAutoEnabled;
            if(!alsToggle.Checked){pendingMode=null;ApplyTheme();}
            SaveSim();Simulate();
        }
        alsToggle.CheckedChanged+=(_,_)=>SimControls();
        alsSlider.Scroll+=(_,_)=>{SaveSim();Simulate();};
        darkInput.ValueChanged+=(_,_)=>{SaveSim();Simulate();};lightInput.ValueChanged+=(_,_)=>{SaveSim();Simulate();};waitInput.ValueChanged+=(_,_)=>{SaveSim();Simulate();};
        alsTimer.Tick+=(_,_)=>Simulate();
        // Keep the appearance page scrollable even at 100/125/150% DPI.
        appearanceLayout.AutoScroll=true;


        void Palette() {
            bool dark=Dark;
            bg=dark?Color.FromArgb(24,31,41):Color.FromArgb(246,249,253);
            card=dark?Color.FromArgb(39,49,62):Color.White;
            fg=dark?Color.FromArgb(239,245,250):Color.FromArgb(22,57,99);
            muted=dark?Color.FromArgb(190,204,219):Color.FromArgb(76,96,118);
            border=dark?Color.FromArgb(73,91,111):Color.FromArgb(214,222,230);
            buttonBg=dark?Color.FromArgb(54,70,88):Color.White;
        }
        void StyleButton(Button b,bool primary=false) {
            b.BackColor=primary?Color.FromArgb(0,124,195):buttonBg;
            b.ForeColor=primary?Color.White:fg;
            b.FlatAppearance.BorderColor=primary?Color.FromArgb(0,124,195):border;
            b.UseVisualStyleBackColor=false;
        }
        void ThemeText() {
            themeButton.Text=uiTheme switch {
                "light" => "☀ "+T("Claro","Light"),
                "dark" => "☾ "+T("Oscuro","Dark"),
                _ => "◐ "+T("Automático","Automatic")
            };
        }
        void ApplyTheme() {
            Palette();form.BackColor=bg;panel.BackColor=bg;toolbar.BackColor=bg;footer.BackColor=bg;
            foreach(var tab in new[]{screensTab,appearanceTab,alsTab,automationTab,generalTab})tab.BackColor=bg;
            automationLayout.BackColor=bg;generalLayout.BackColor=bg;appearanceLayout.BackColor=bg;
            alsPage.BackColor=bg;alsTitle.ForeColor=fg;
            alsAutoCheck.ForeColor=fg;alsDetection.ForeColor=muted;alsWindowsCheck.ForeColor=fg;
            StyleButton(detectButton);
            experiment.BackColor=card;experiment.ForeColor=fg;
            foreach(Control c in experiment.Controls) {
                if(c is Label label)label.ForeColor=fg;
                if(c is CheckBox box)box.ForeColor=fg;
                if(c is NumericUpDown num){num.BackColor=buttonBg;num.ForeColor=fg;}
                if(c is TrackBar slider){slider.BackColor=card;slider.ForeColor=fg;}
            }
            appearanceSeparator.BackColor=border;syncCheck.ForeColor=fg;warning.ForeColor=muted;
            tabs.Invalidate();
            foreach(Control c in automationLayout.Controls)c.ForeColor=fg;
            generalInfo.ForeColor=fg;
            header.BackColor=card;title.ForeColor=fg;subtitle.ForeColor=muted;badge.ForeColor=Dark?Color.LightSkyBlue:Color.FromArgb(0,124,195);
            languageLabel.ForeColor=fg;startup.ForeColor=fg;
            language.BackColor=buttonBg;language.ForeColor=fg;
            StyleButton(save,true);StyleButton(refresh);StyleButton(identify);StyleButton(themeButton);
            foreach(Control c in panel.Controls) {
                if(c is Panel group) {
                    group.BackColor=card;
                    foreach(Control inner in group.Controls) {
                        if(inner is Label label) label.ForeColor=label.Tag as string=="muted"?muted:fg;
                        if(inner is CheckBox box) box.ForeColor=fg;
                        if(inner is ComboBox cb) {cb.BackColor=buttonBg;cb.ForeColor=fg;}
                    }
                } else if(c is Label l) l.ForeColor=fg;
            }
            ThemeText();if(lastAssetsTheme!=(Dark?"dark":"light")) {RefreshAssets();lastAssetsTheme=Dark?"dark":"light";}
        }
        void FitWindow(int count) {
            if(userResized || form.WindowState!=FormWindowState.Normal)return;
            var work=Screen.FromControl(form).WorkingArea;
            int targetHeight=count<=1?480:count==2?585:Math.Min(760,470+count*110);
            int targetWidth=count<=1?800:count==2?855:900;
            // Respect the current monitor's available work area; WinForms will scale for DPI.
            targetWidth=Math.Min(targetWidth,Math.Max(710,work.Width-60));
            targetHeight=Math.Min(targetHeight,Math.Max(430,work.Height-60));
            resizingAutomatically=true;
            try {form.Size=new Size(targetWidth,targetHeight);} finally {resizingAutomatically=false;}
        }
        void Populate() {
            panel.SuspendLayout();
            try {
                panel.Controls.Clear();controls.Clear();
                var screens=Screen.AllScreens;
                FitWindow(screens.Length);
                var keys=MonitorKeys(); var monitorTypes=MonitorTypeFromEngine();
                var currentScales=CurrentScales();
                for(int i=0;i<screens.Length;i++) {
                    var screen=screens[i];int number=i+1;
                    string device=screen.DeviceName;
                    if(!keys.TryGetValue(device,out string? key)) {
                        throw new InvalidOperationException($"No se pudo relacionar {device} con el identificador del motor. No se guardará una configuración incorrecta.");
                    }
                    if(!profiles.TryGetValue(key,out var cfg)) {
                        // Older UI versions stored keys as \\.\DISPLAYn. Migrate only for an exact active GDI match.
                        if(profiles.TryGetValue(device,out var old)) {
                            cfg=new Profile {Enabled=old.Enabled,Solo=old.Solo,Multiple=old.Multiple};
                            profiles[key]=cfg;
                        } else cfg=new Profile {Enabled=screen.Primary};
                    }
                    bool laptop=monitorTypes.TryGetValue(device,out var isInternal) && isInternal;
                    var group=new Panel {Width=Math.Max(590,panel.ClientSize.Width-44),Height=132,Margin=new Padding(0,0,0,12),BorderStyle=BorderStyle.FixedSingle};
                    group.Controls.Add(new PictureBox {Tag=laptop?"laptop":"external",SizeMode=PictureBoxSizeMode.Zoom,Left=15,Top=16,Width=94,Height=91});
                    string model=MonitorDescription(device);
                    var name=new Label {Text=$"{T("Pantalla","Display")} {number} · {model}",Left=122,Top=12,Width=540,Height=28,AutoEllipsis=true,Font=new Font("Segoe UI Semibold",12)};
                    string actual=currentScales.TryGetValue(key,out var value) && value!="?" ? value+"%" : T("No disponible","Unavailable");
                    var resolution=new Label {Text=$"{(laptop?T("Portátil / integrada","Laptop / built-in"):T("Monitor externo","External monitor"))} · {screen.Bounds.Width} x {screen.Bounds.Height} · {device} · {T("Actual","Current")}: {actual}",Left=122,Top=42,Width=590,Height=25,AutoEllipsis=true,Tag="muted",Font=new Font("Segoe UI",9)};
                    var enabled=new CheckBox {Text=T("Gestionar","Manage"),Left=122,Top=83,Width=112,Checked=cfg.Enabled};
                    var soloLabel=new Label {Text=T("Solo:","Alone:"),Left=240,Top=84,Width=56};
                    var solo=new ComboBox {Left=300,Top=80,Width=90,DropDownStyle=ComboBoxStyle.DropDownList};
                    var multiLabel=new Label {Text=T("Con otras:","With others:"),Left=412,Top=84,Width=103};
                    var multi=new ComboBox {Left=520,Top=80,Width=90,DropDownStyle=ComboBoxStyle.DropDownList};
                    int[] scales={100,125,150,175,200,225,250,300,350,400,450,500};
                    foreach(int x in scales) {solo.Items.Add(x);multi.Items.Add(x);}
                    solo.SelectedItem=scales.Contains(cfg.Solo)?cfg.Solo:125;
                    multi.SelectedItem=scales.Contains(cfg.Multiple)?cfg.Multiple:100;
                    group.Controls.AddRange(new Control[]{name,resolution,enabled,soloLabel,solo,multiLabel,multi});
                    panel.Controls.Add(group);controls.Add((key,enabled,solo,multi));
                }
                if(screens.Length==0) panel.Controls.Add(new Label {Text=T("No se detectaron monitores activos.","No active monitors detected."),AutoSize=true});
            } catch(Exception ex) {MessageBox.Show(form,ex.Message,T("Detección","Detection"),MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            finally {panel.ResumeLayout();lastAssetsTheme=null;ApplyTheme();}
        }
        void Translate() {
            form.Text=("WinAutoScaler " + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "desconocida") + " | ")+T("Configuración","Settings");
            subtitle.Text=T("Configura la escala de cada pantalla. Detección al iniciar o al actualizar.","Set the scaling for each display. Detection on startup or refresh.");
            screensTab.Text=T("Pantallas","Displays");appearanceTab.Text=T("Apariencia","Appearance");
            automationTab.Text=T("Automatización","Automation");generalTab.Text=T("General","General");
            alsTab.Text=T("Luz ambiental","Ambient light");
            alsTitle.Text=T("Luz ambiental · Adaptación automática","Ambient light · Real sensor or simulation");
            scheduleCheck.Text=T("Activar cambio de tema por horario","Enable scheduled theme changes");
            lightLabel.Text=T("Hora de tema claro:","Light theme time:");darkLabel.Text=T("Hora de tema oscuro:","Dark theme time:");
            syncCheck.Text=T("Permitir cambiar también el tema de Windows","Allow changing the Windows theme too");
            warning.Text=T("Windows solo se modificará si activas expresamente la casilla anterior.","Windows will only be changed if you explicitly enable the option above.");
            experiment.Text=T("Luz ambiental · umbrales y pruebas","Ambient light · testing and thresholds");
            alsAutoCheck.Text=T("Activar tema según luz ambiental","Enable ambient-light theme");
            alsWindowsCheck.Text=T("Aplicar también a Windows (experimental)","Apply to Windows too (experimental)");
            detectButton.Text=T("Detectar sensor","Detect sensor");
            alsToggle.Text=T("Activar simulación (sin sensor físico)","Enable simulation (no physical sensor)");
            alsDarkLabel.Text=T("Oscuro ≤ (lux)","Dark ≤ (lux)");alsLightLabel.Text=T("Claro ≥ (lux)","Light ≥ (lux)");waitLabel.Text=T("Espera (s)","Delay (s)");
            Simulate();
            generalInfo.Text=T(("WinAutoScaler " + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "desconocida") + "\nPerfiles y preferencias se guardan en AppData local.\nLa detección de monitores sigue siendo por eventos de Windows."),"WinAutoScaler\nProfiles and preferences are saved in local AppData.\nDisplay detection still uses Windows events.");
            languageLabel.Text=T("Idioma:","Language:");
            save.Text=T("Guardar y aplicar","Save and apply");refresh.Text=T("Actualizar monitores","Refresh monitors");
            identify.Text=T("Identificar","Identify");startup.Text=T("Iniciar con Windows","Start with Windows");
            Populate();ThemeText();
        }
        language.SelectedIndexChanged+=(_,_)=>{uiLanguage=language.SelectedIndex switch {0=>"es",2=>"de",3=>"fr",_=>"en"};SaveUi();Translate();};
        themeButton.Click+=(_,_)=>{uiTheme=uiTheme switch {"auto"=>"light","light"=>"dark",_=>"auto"};SaveUi();ApplyTheme();ApplyWindowsThemeIfOptedIn();};
        refresh.Click+=(_,_)=>Populate();
        panel.Resize+=(_,_)=>{foreach(Control c in panel.Controls) if(c is Panel group)group.Width=Math.Max(590,panel.ClientSize.Width-44);};
        identify.Click+=(_,_)=>{
            var overlays=new List<Form>();int index=0;
            foreach(var screen in Screen.AllScreens) {
                index++;
                var overlay=new Form {FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
                    Bounds=new Rectangle(screen.Bounds.Left+Math.Max(0,(screen.Bounds.Width-230)/2),screen.Bounds.Top+Math.Max(0,(screen.Bounds.Height-145)/2),230,145),TopMost=true,ShowInTaskbar=false,BackColor=Color.FromArgb(19,69,115)};
                overlay.Controls.Add(new Label {Dock=DockStyle.Fill,Text=index.ToString(),ForeColor=Color.White,Font=new Font("Segoe UI Semibold",62),TextAlign=ContentAlignment.MiddleCenter});
                overlays.Add(overlay);overlay.Show();
            }
            var timer=new System.Windows.Forms.Timer {Interval=3500};
            timer.Tick+=(_,_)=>{timer.Stop();timer.Dispose();foreach(var o in overlays)o.Close();};timer.Start();
        };
        save.Click+=(_,_)=>{
            try {
                if(controls.Count!=Screen.AllScreens.Length)throw new InvalidOperationException("No se han identificado todos los monitores; se cancela el guardado.");
                foreach(var c in controls)profiles[c.key]=new Profile {Enabled=c.enabled.Checked,Solo=(int)c.solo.SelectedItem!,Multiple=(int)c.multi.SelectedItem!};
                // Preserve existing profiles, but remove legacy DISPLAYn aliases after migration.
                foreach(var alias in profiles.Keys.Where(k=>k.StartsWith(@"\\.\DISPLAY",StringComparison.OrdinalIgnoreCase)).ToList())profiles.Remove(alias);
                var backup=Config+".bak";
                if(File.Exists(Config))File.Copy(Config,backup,true);
                File.WriteAllText(Config,JsonSerializer.Serialize(profiles,new JsonSerializerOptions {WriteIndented=true}));
                SetStartup(startup.Checked);
                var result=Run("--configured");
                File.AppendAllText(Log,DateTime.Now+" [Guardar y aplicar] "+result+Environment.NewLine);
                if(result.Contains("ABORTADO",StringComparison.OrdinalIgnoreCase) || result.Contains("Resultado de Windows al cambiar DPI: ") && !result.Contains("Resultado de Windows al cambiar DPI: 0"))
                    throw new InvalidOperationException("Windows no confirmó el cambio de escala. Revisa pro.log.");
                Populate(); // Refresh actual scale after the engine has applied the selected profile.
                status.Text="● "+T("Comprobación ejecutada","Check executed");status.ForeColor=Color.FromArgb(35,180,115);
                MessageBox.Show(form,T("Configuración guardada.","Settings saved.")+"\n"+T("Motor ejecutado. Comprueba la escala real en Windows.","Engine executed. Check actual scaling in Windows."),"AutoEscala",MessageBoxButtons.OK,MessageBoxIcon.Information);
            } catch(Exception ex) {status.Text="● "+T("Error al aplicar","Apply error");status.ForeColor=Color.OrangeRed;MessageBox.Show(form,ex.Message,T("Error","Error"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
        };
        EventHandler? scheduleRefresh=null;
        scheduleRefresh=(_,_)=>{if(scheduledTheme && !alsAutoEnabled && !form.IsDisposed)ApplyTheme();};
        scheduleTimer.Tick+=scheduleRefresh;
        // A DPI change can arrive while the settings window is open. Avoid forcing a resize
        // during the transition; layout is recalculated by WinForms at the new DPI.
        form.DpiChanged+=(_,_)=>{tabs.Invalidate();panel.PerformLayout();};
        form.FormClosed+=(_,_)=>{alsTimer.Stop();alsTimer.Dispose();if(form.WindowState==FormWindowState.Normal && userResized) {windowX=form.Left;windowY=form.Top;windowWidth=form.Width;windowHeight=form.Height;SaveUi();}scheduleTimer.Tick-=scheduleRefresh;logo?.Dispose();laptopImage?.Dispose();externalImage?.Dispose();settings=null;};
        Translate();SimControls();alsTimer.Enabled=alsAutoEnabled || alsToggle.Checked;form.Show();
    }
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static bool StartupEnabled()
    {
        if (!AppPaths.Installed) return false;
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("AutoEscalaPro") != null;
    }
    static void SetStartup(bool enabled)
    {
        if (!AppPaths.Installed) return;
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue("AutoEscalaPro", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("AutoEscalaPro", false);
    }
    protected override void ExitThreadCore() {SystemEvents.DisplaySettingsChanged-=Changed;debounce.Stop();scheduleTimer.Stop();scheduleTimer.Dispose();icon.Visible=false;icon.Dispose();mutex.ReleaseMutex();base.ExitThreadCore();}
    [STAThread] static void Main()
    {
        Velopack.VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ => SetStartup(false))
            .Run();
        using var m = new Mutex(true, AppPaths.Installed ? @"Local\AutoEscalaPro40" : @"Local\WinAutoScalerPortable571", out bool owner);
        if (!owner) return;
        Application.EnableVisualStyles();
        Application.Run(new TrayApp(m));
    }
}

