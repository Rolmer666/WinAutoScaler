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
internal sealed partial class TrayApp : ApplicationContext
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


    int alsLux=450,alsDark=5000,alsLight=15000,alsWait=3;

    int windowX=-1,windowY=-1,windowWidth=0,windowHeight=0;
    bool syncWindowsTheme=false;

    string ambientEffectiveMode="light";
    static Profile InitialProfile(string? scale,bool primary)
    {
        if(!int.TryParse(scale,out var percent) || !ScaleOptions.Contains(percent))
            return new Profile { Enabled=false, Solo=100, Multiple=100 };
        return new Profile { Enabled=primary, Solo=percent, Multiple=percent };
    }
    static readonly int[] ScaleOptions={100,125,150,175,200,225,250,300,350,400,450,500};

    string EffectiveTheme() {
        if(hasLight)return ambientEffectiveMode;
        return uiTheme;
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
        if(!syncWindowsTheme || hasLight || sleeping)return;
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
    sealed class UiPreferences {
        public int WindowX {get;set;}=-1;public int WindowY {get;set;}=-1;public int WindowWidth {get;set;}=0;public int WindowHeight {get;set;}=0; public string Language {get;set;}=""; public string Theme {get;set;}="auto"; public bool SyncWindowsTheme {get;set;}=false; public bool AlsAutoEnabled {get;set;}=false; public bool AlsWindowsEnabled {get;set;}=false; public bool AlsSimEnabled {get;set;}=false;public int AlsLux {get;set;}=450;public int AlsDark {get;set;}=5000;public int AlsLight {get;set;}=15000;public int AlsWait {get;set;}=3; }
    void SaveUi() { try { File.WriteAllText(UiConfig,JsonSerializer.Serialize(new UiPreferences {Language=uiLanguage,Theme=uiTheme,SyncWindowsTheme=syncWindowsTheme,AlsAutoEnabled=alsAutoEnabled,AlsWindowsEnabled=alsWindowsEnabled,AlsSimEnabled=alsSimEnabled,AlsLux=alsLux,AlsDark=alsDark,AlsLight=alsLight,AlsWait=alsWait,WindowX=windowX,WindowY=windowY,WindowWidth=windowWidth,WindowHeight=windowHeight})); } catch {} }
    void LoadUi() {  try {if(File.Exists(UiConfig)) {var v=JsonSerializer.Deserialize<UiPreferences>(File.ReadAllText(UiConfig)); if(v!=null) {if(new[]{"es","en","de","fr"}.Contains(v.Language))uiLanguage=v.Language;syncWindowsTheme=v.SyncWindowsTheme;if(new[]{"auto","light","dark"}.Contains(v.Theme))uiTheme=v.Theme;alsAutoEnabled=v.AlsAutoEnabled;alsWindowsEnabled=v.AlsWindowsEnabled;alsSimEnabled=v.AlsSimEnabled;alsLux=Math.Clamp(v.AlsLux,0,100000);alsDark=Math.Clamp(v.AlsDark,0,100000);alsLight=Math.Clamp(v.AlsLight,0,100000);alsWait=Math.Clamp(v.AlsWait,0,120);windowX=v.WindowX;windowY=v.WindowY;windowWidth=v.WindowWidth;windowHeight=v.WindowHeight;}}} catch {} }

    string T(string es, string en) {
        if(uiLanguage=="es")return es;
        if(uiLanguage=="en")return en;
        if(Labels.TryGetValue(en,out var label))return uiLanguage=="de"?label.De:label.Fr;
        var de=new Dictionary<string,string> { ["Settings"]="Einstellungen",["Display"]="Bildschirm",["Laptop / built-in"]="Laptop / integriert",["External monitor"]="Externer Monitor",["Resolution"]="Auflösung",["Manage"]="Verwalten",["Alone:"]="Allein:",["With others:"]="Mit anderen:",["Language:"]="Sprache:",["Save and apply"]="Speichern und anwenden",["Refresh monitors"]="Monitore aktualisieren",["Identify"]="Identifizieren",["Start with Windows"]="Mit Windows starten",["Light"]="Hell",["Dark"]="Dunkel",["Automatic"]="Automatisch",["Settings saved."]="Einstellungen gespeichert.", ["No active monitors detected."]="Keine aktiven Monitore erkannt."};
        var fr=new Dictionary<string,string> { ["Settings"]="Paramètres",["Display"]="Écran",["Laptop / built-in"]="Portable / intégré",["External monitor"]="Moniteur externe",["Resolution"]="Résolution",["Manage"]="Gérer",["Alone:"]="Seul :",["With others:"]="Avec autres :",["Language:"]="Langue :",["Save and apply"]="Enregistrer et appliquer",["Refresh monitors"]="Actualiser les écrans",["Identify"]="Identifier",["Start with Windows"]="Démarrer avec Windows",["Light"]="Clair",["Dark"]="Sombre",["Automatic"]="Automatique",["Settings saved."]="Paramètres enregistrés.",["No active monitors detected."]="Aucun écran actif détecté."};
        var d=uiLanguage=="de"?de:fr;return d.TryGetValue(en,out var v)?v:en;
    }
    static bool WindowsDark(string value){
        using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue(value) is int v && v==0;
    }
    bool Dark => EffectiveTheme()=="dark" || (EffectiveTheme()=="auto" && WindowsDark("AppsUseLightTheme"));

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
        mutex=m; Directory.CreateDirectory(baseDir); firstRun=!File.Exists(UiConfig);LoadUi();LoadExtras();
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
            if (hasLight) {
                MessageBox.Show("El modo de luz ambiental tiene prioridad. Desactívalo en Configuración antes de elegir manualmente.", "WinAutoScaler", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings(); return;
            }
            uiTheme = mode; SaveUi(); ApplyWindowsThemeIfOptedIn();
            refreshTheme?.Invoke();
        }
        lightMenu.Click += (_,_) => ChooseManual("light");
        darkMenu.Click += (_,_) => ChooseManual("dark");
        autoMenu.Click += (_,_) => ChooseManual("auto");
        menu.Opening += (_,_) => {
            menu.Items[menu.Items.IndexOf(appearanceMenu)-1].Text=T("Configurar pantallas","Displays");
            menu.Items[menu.Items.IndexOf(appearanceMenu)+1].Text=T("Comprobar ahora","Check now");
            menu.Items[menu.Items.Count-1].Text=T("Salir","Exit");
            appearanceMenu.Text=T("Apariencia","Appearance");
            lightMenu.Text=T("Claro","Light");darkMenu.Text=T("Oscuro","Dark");autoMenu.Text=T("Según Windows","Automatic");
            var mode = EffectiveTheme();
            lightMenu.Checked = mode == "light";
            darkMenu.Checked = mode == "dark";
            autoMenu.Checked = mode == "auto";
            try {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                windowsStateMenu.Text = "Windows: " + (key?.GetValue("AppsUseLightTheme") is int n && n == 0 ? darkMenu.Text : lightMenu.Text);
            } catch { windowsStateMenu.Text = "Windows: estado no disponible"; }
        };
        menu.Items.Add(appearanceMenu);

        menu.Items.Add("Comprobar ahora", null, (_,_)=>Check());
        menu.Items.Add("Salir", null, (_,_)=>ExitThread());
        icon.ContextMenuStrip=menu;
        StartServices(menu);
        icon.DoubleClick += (_,_)=>OpenSettings();
        debounce.Tick += (_,_)=>{debounce.Stop();Check();};

        SystemEvents.DisplaySettingsChanged += Changed;
        debounce.Start();
        var startupSettingsTimer=new System.Windows.Forms.Timer {Interval=750};
        startupSettingsTimer.Tick+=(_,_)=>{startupSettingsTimer.Stop();startupSettingsTimer.Dispose();OpenSettings();};
        if(!extra.Minimized || firstRun) startupSettingsTimer.Start();else startupSettingsTimer.Dispose();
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
#if SMOKE_TEST
        if(arguments!="--list")throw new InvalidOperationException("Smoke tests only enumerate displays.");
#endif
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
        if (pauseTimer.Enabled)return;
        if (Interlocked.Exchange(ref busy,1)!=0) return;
        try { string result=Run("--configured"); if(result.Contains("Resultado de Windows") || result.Contains("ABORTADO")) File.AppendAllText(Log,DateTime.Now+" "+result+Environment.NewLine); }
        catch(Exception ex) { File.AppendAllText(Log,DateTime.Now+" ERROR "+ex.Message+Environment.NewLine); }
        finally { Volatile.Write(ref busy,0); }
    }
    // Match the same adapter/target key emitted by the DPI engine. Never persist DISPLAYn as a profile key.
    Dictionary<string,string> CurrentScales(string? output=null) {
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in (output??Run("--list")).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            if(!line.StartsWith("MONITOR|",StringComparison.Ordinal))continue;
            var fields=line.Split('|');
            if(fields.Length>=7 && fields[1].Length>0)map[fields[1].Trim()]=fields[6].Trim();
        }
        return map;
    }
    // 5.5.1: Clasificacion autoritativa desde DisplayConfig del motor.
    // El nombre y la resolucion no determinan si una pantalla es interna.
    Dictionary<string,bool> MonitorTypeFromEngine(string output) {
        var types=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in (output??Run("--list")).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            if(!line.StartsWith("MONITOR|",StringComparison.Ordinal))continue;
            var fields=line.Split('|');
            if(fields.Length<6)continue;
            if(fields[2].Contains("integrada",StringComparison.OrdinalIgnoreCase))types[fields[5].Trim()]=true;
            else if(fields[2].Contains("externo",StringComparison.OrdinalIgnoreCase))types[fields[5].Trim()]=false;
        }
        return types;
    }
    Dictionary<string,string> MonitorKeys(string output) {
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var row in output.Split('\n')){
            var parts=row.Trim().Split('|');
            if(parts.Length==3 && parts[0]=="ALIAS" && profiles.TryGetValue(parts[2],out var legacy))
                profiles.TryAdd(parts[1],legacy);
        }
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
        var form=new Form {Width=940,Height=680,MinimumSize=new Size(710,430),StartPosition=FormStartPosition.CenterScreen,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi};
        bool resizingAutomatically=false;
        bool userResized=windowWidth>=710 && windowHeight>=430;
        form.ResizeEnd+=(_,_)=>{if(!resizingAutomatically && form.WindowState==FormWindowState.Normal)userResized=true;};
        settings=form;
        int Px(int units)=>form.LogicalToDeviceUnits(units);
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
        var badge=new Label {Text=("v" + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "desconocida")),AutoSize=true,Left=750,Top=22,Font=new Font("Segoe UI Semibold",11)};
        header.Controls.AddRange(new Control[]{title,subtitle,badge});

        var toolbar=new FlowLayoutPanel {Dock=DockStyle.Top,Height=48,Padding=new Padding(14,7,8,4),WrapContents=false};
        var languageLabel=new Label {AutoSize=true,Margin=new Padding(4,7,5,0)};
        var language=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=112};
        language.Items.AddRange(new object[]{"Español","English","Deutsch","Français"});
        language.SelectedIndex=uiLanguage switch {"es"=>0,"de"=>2,"fr"=>3,_=>1};
        var themeButton=new Button {Width=154,Height=29,Margin=new Padding(24,0,0,0),FlatStyle=FlatStyle.Flat};
        toolbar.Controls.AddRange(new Control[]{languageLabel,language,themeButton});
        var panel=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(18)};
        var footer=new FlowLayoutPanel {Dock=DockStyle.Bottom,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(12,7,8,7),WrapContents=true};
        var save=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var refresh=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var identify=new Button {AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat};
        var startup=new CheckBox {AutoSize=true,Checked=StartupEnabled(),Margin=new Padding(8,8,0,0)};
        startup.Visible = AppPaths.Installed;
        footer.Controls.AddRange(new Control[]{save,refresh,identify,startup});
        var tabs=new TabControl {Dock=DockStyle.Fill,DrawMode=TabDrawMode.OwnerDrawFixed,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(132,38),Padding=new Point(15,7)};
        bool renderedDark=Dark;
        tabs.DrawItem+=(_,e)=>{
            bool selected=e.Index==tabs.SelectedIndex;
            var rect=tabs.GetTabRect(e.Index);
            var dark=renderedDark;
            using var back=new SolidBrush(selected?(dark?Color.FromArgb(46,64,84):Color.FromArgb(225,241,252)):(dark?Color.FromArgb(32,42,55):Color.FromArgb(239,244,249)));
            e.Graphics.FillRectangle(back,rect);
            if(selected)using(var accent=new SolidBrush(Color.FromArgb(0,152,215)))e.Graphics.FillRectangle(accent,rect.Left+5,rect.Bottom-4,rect.Width-10,4);
            using var tabFont=new Font("Segoe UI Semibold",10);
            TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,tabFont,rect,dark?Color.WhiteSmoke:Color.FromArgb(23,57,91),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
        var screensTab=new TabPage();var appearanceTab=new TabPage();var generalTab=new TabPage();
        tabs.TabPages.AddRange(new[]{screensTab,appearanceTab,generalTab});
        screensTab.Controls.Add(panel);
        var syncCheck=new CheckBox {AutoSize=true,Checked=syncWindowsTheme};
        var warning=new Label {AutoSize=true,MaximumSize=new Size(670,0)};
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
        var tips=new ToolTip {InitialDelay=350,ReshowDelay=100,AutoPopDelay=15000,ShowAlways=true};
        form.Disposed+=(_,_)=>tips.Dispose();
        var displayTranslations=new List<Action>();
        var profileSwitches=new List<Action>();
        var translateTools=AddTools(generalLayout,tabs,tips,()=>{
            foreach(var change in profileSwitches)change();
        });
        var translateUpdates=UpdatePanel.AddTo(generalLayout,T,tips,Local);
        form.Controls.Add(tabs);form.Controls.Add(footer);form.Controls.Add(header);
        syncCheck.CheckedChanged+=(_,_)=>{
            syncWindowsTheme=syncCheck.Checked;
            SaveUi();
            ApplyWindowsThemeIfOptedIn();
            refreshTheme?.Invoke();
        };

        var controls=new List<(string key,CheckBox enabled,ComboBox solo,ComboBox multi)>();
        bool? applySucceeded=null;
        var status=new Label {Text="●",AutoSize=true,ForeColor=Color.FromArgb(35,180,115),Top=66,Left=730,Font=new Font("Segoe UI Semibold",9)};
        void ShowApplyStatus(bool ok)
        {
            applySucceeded=ok;
            if(ok) { status.Text="● "+T("Comprobación ejecutada","Check executed");status.ForeColor=Color.FromArgb(35,180,115); }
            else { status.Text="● "+T("Error al aplicar","Apply error");status.ForeColor=Color.OrangeRed; }
        }
        header.Controls.Add(status);
        void LayoutHeader() {
            badge.Left=header.ClientSize.Width-badge.Width-Px(22);
            status.Left=header.ClientSize.Width-status.Width-Px(22);
            subtitle.Width=Math.Max(1,status.Left-subtitle.Left-Px(12));
            subtitle.AutoEllipsis=true;
        }
        header.Resize+=(_,_)=>LayoutHeader();
        status.SizeChanged+=(_,_)=>LayoutHeader();
        var laptopFile=Path.Combine(AppContext.BaseDirectory,"Portatil.png");
        var externalFile=Path.Combine(AppContext.BaseDirectory,"Monitor.png");
        Image? laptopImage=null,externalImage=null;
        Image? LoadAsset(string file) {var path=Path.Combine(AppContext.BaseDirectory,file);return File.Exists(path)?Image.FromFile(path):null;}
        void RefreshAssets() {
            var suffix=renderedDark?"Dark":"Light";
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
        var alsTab=new TabPage();
        tabs.TabPages.Insert(2,alsTab);
        var ambient=BuildAmbient(alsTab,tips);
        refreshLight=ambient.Refresh;
        refreshTheme=()=>{
            ambient.Refresh();
            if(renderedDark!=Dark)ApplyTheme();
            else ThemeText();
        };
        // Keep the appearance page scrollable even at 100/125/150% DPI.
        appearanceLayout.AutoScroll=true;


        void Palette() {
            bool dark=renderedDark;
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
            renderedDark=Dark;
            Palette();form.BackColor=bg;panel.BackColor=bg;toolbar.BackColor=bg;footer.BackColor=bg;
            foreach(var tab in new[]{screensTab,appearanceTab,alsTab,generalTab})tab.BackColor=bg;
            generalLayout.BackColor=bg;appearanceLayout.BackColor=bg;
            generalLayout.ForeColor=fg;
            foreach(var container in new[]{generalLayout})
                foreach(Control root in container.Controls)
                    if(root is FlowLayoutPanel flow)foreach(Control c in flow.Controls){c.ForeColor=fg;c.BackColor=buttonBg;}
                    else if(root is Button || root is CheckBox){root.ForeColor=fg;root.BackColor=bg;}
            ambient.Paint(bg,card,fg,muted,buttonBg,renderedDark);
            appearanceSeparator.BackColor=border;syncCheck.ForeColor=fg;warning.ForeColor=muted;
            tabs.Invalidate();
            generalInfo.ForeColor=fg;
            header.BackColor=card;title.ForeColor=fg;subtitle.ForeColor=muted;badge.ForeColor=renderedDark?Color.LightSkyBlue:Color.FromArgb(0,124,195);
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
            ThemeText();
            RefreshAssets();
        }
        void FitWindow(int count) {
            if(userResized || form.WindowState!=FormWindowState.Normal)return;
            var work=Screen.FromControl(form).WorkingArea;
            int targetHeight=Math.Min(850,Math.Max(680,470+count*120));
            int targetWidth=940;
            // Respect the current monitor's available work area; WinForms will scale for DPI.
            targetWidth=Math.Min(Px(targetWidth),work.Width-Px(24));
            targetHeight=Math.Min(Px(targetHeight),work.Height-Px(24));
            resizingAutomatically=true;
            try {form.Size=new Size(targetWidth,targetHeight);} finally {resizingAutomatically=false;}
        }
        void Populate() {
            panel.SuspendLayout();
            try {
                displayTranslations.Clear();profileSwitches.Clear();
                while(panel.Controls.Count>0)panel.Controls[0].Dispose();controls.Clear();
                var screens=Screen.AllScreens;
                FitWindow(screens.Length);
                var output=Run("--list");
                var keys=MonitorKeys(output); var monitorTypes=MonitorTypeFromEngine(output);
                var currentScales=CurrentScales(output);
                activeSet=Combination(keys.Values);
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
                        } else cfg=InitialProfile(currentScales.GetValueOrDefault(key),screen.Primary);
                    }
                    var standard=cfg;
                    var specific=profiles.GetValueOrDefault(activeSet+key);
                    if(extra.BySet && specific!=null)cfg=specific;
                    bool laptop=monitorTypes.TryGetValue(device,out var isInternal) && isInternal;
                    var group=new Panel {Width=Math.Max(Px(625),panel.ClientSize.Width-Px(44)),Height=132,Margin=new Padding(0,0,0,12),BorderStyle=BorderStyle.None};
                    group.Controls.Add(new Panel{Dock=DockStyle.Left,Width=4,BackColor=cfg.Enabled?Color.FromArgb(0,146,209):Color.SlateGray});
                    group.Controls.Add(new PictureBox {Tag=laptop?"laptop":"external",SizeMode=PictureBoxSizeMode.Zoom,Left=15,Top=16,Width=94,Height=91});
                    string model=MonitorDescription(device);
                    var name=new Label {Left=122,Top=12,Width=540,Height=28,AutoEllipsis=true,Font=new Font("Segoe UI Semibold",12)};
                    var resolution=new Label {Left=122,Top=42,Width=590,Height=25,AutoEllipsis=true,Tag="muted",Font=new Font("Segoe UI",9)};
                    var enabled=new CheckBox {Left=122,Top=83,Width=112,Checked=cfg.Enabled};
                    enabled.CheckedChanged+=(_,_)=>group.Controls[0].BackColor=enabled.Checked?Color.FromArgb(0,146,209):Color.SlateGray;
                    var soloLabel=new Label {Left=240,Top=84,Width=56};
                    var solo=new ComboBox {Left=300,Top=80,Width=90,DropDownStyle=ComboBoxStyle.DropDownList};
                    var multiLabel=new Label {Left=412,Top=84,Width=103};
                    var multi=new ComboBox {Left=520,Top=80,Width=90,DropDownStyle=ComboBoxStyle.DropDownList};
                    var scales=ScaleOptions;
                    foreach(int x in scales) {solo.Items.Add(x);multi.Items.Add(x);}
                    solo.SelectedItem=scales.Contains(cfg.Solo)?cfg.Solo:125;
                    multi.SelectedItem=scales.Contains(cfg.Multiple)?cfg.Multiple:100;
                    // Keep the edits for both profile scopes until the display list is refreshed.
                    Profile? standardDraft=null, specificDraft=null;
                    profileSwitches.Add(()=>{
                        var draft=new Profile {Enabled=enabled.Checked,Solo=(int)solo.SelectedItem!,Multiple=(int)multi.SelectedItem!};
                        if(extra.BySet)standardDraft=draft;else specificDraft=draft;
                        var next=extra.BySet?specificDraft??specific??draft:standardDraft??standard;
                        enabled.Checked=next.Enabled;
                        solo.SelectedItem=scales.Contains(next.Solo)?next.Solo:125;
                        multi.SelectedItem=scales.Contains(next.Multiple)?next.Multiple:100;
                    });
                    var currentText="";
                    void CompareScale() => resolution.Text=currentText+(enabled.Checked?$"  →  {(screens.Length==1?solo:multi).SelectedItem}%":"");
                    solo.SelectedIndexChanged+=(_,_)=>CompareScale();multi.SelectedIndexChanged+=(_,_)=>CompareScale();enabled.CheckedChanged+=(_,_)=>CompareScale();
                    group.Controls.AddRange(new Control[]{name,resolution,enabled,soloLabel,solo,multiLabel,multi});
                    void TranslateDisplay()
                    {
                        string actual=currentScales.TryGetValue(key,out var value) && value!="?" ? value+"%" : T("No disponible","Unavailable");
                        name.Text=$"{T("Pantalla","Display")} {number} · {model}";
                        currentText=$"{(laptop?T("Portátil / integrada","Laptop / built-in"):T("Monitor externo","External monitor"))} · {screen.Bounds.Width} x {screen.Bounds.Height} · {T("Actual","Current")}: {actual}";
                        enabled.Text=T("Gestionar","Manage");
                        soloLabel.Text=T("Solo:","Alone:");
                        multiLabel.Text=T("Con otras:","With others:");
                        CompareScale();
                        solo.AccessibleName=name.Text+" "+soloLabel.Text;multi.AccessibleName=name.Text+" "+multiLabel.Text;
                        Hint(tips,Local("Permite cambiar la escala de esta pantalla.","Allows the app to change scaling on this display.","Erlaubt der App, die Skalierung dieses Bildschirms zu ändern.","Autorise la modification de l’échelle de cet écran."),enabled);
                        Hint(tips,Local("Escala cuando solo está activa esta pantalla.","Scaling when only this display is active.","Skalierung bei nur einem aktiven Bildschirm.","Échelle si seul cet écran est actif."),soloLabel,solo);
                        Hint(tips,Local("Escala al usar varias pantallas a la vez.","Scaling when several displays are active.","Skalierung bei mehreren aktiven Bildschirmen.","Échelle si plusieurs écrans sont actifs."),multiLabel,multi);
                    }
                    displayTranslations.Add(TranslateDisplay);
                    TranslateDisplay();
                    if(form.DeviceDpi!=96) {
                        group.Scale(new SizeF(form.DeviceDpi/96f,form.DeviceDpi/96f));
                        group.Width=Math.Max(Px(625),panel.ClientSize.Width-Px(44));
                    }
                    panel.Controls.Add(group);controls.Add((key,enabled,solo,multi));
                }
                if(screens.Length==0) panel.Controls.Add(new Label {Text=T("No se detectaron monitores activos.","No active monitors detected."),AutoSize=true});
            } catch(Exception ex) {MessageBox.Show(form,ex.Message,T("Detección","Detection"),MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            finally {panel.ResumeLayout();ApplyTheme();}
        }
        void Translate() {
            form.Text=("WinAutoScaler " + (System.Reflection.Assembly.GetExecutingAssembly().GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0] ?? "desconocida") + " | ")+T("Configuración","Settings");
            subtitle.Text=T("Configura la escala de cada pantalla. Detección al iniciar o al actualizar.","Set the scaling for each display. Detection on startup or refresh.");
            screensTab.Text=T("Pantallas","Displays");appearanceTab.Text=T("Apariencia","Appearance");
            generalTab.Text=T("General","General");
            alsTab.Text=T("Luz ambiental","Ambient light");
            syncCheck.Text=T("Permitir cambiar también el tema de Windows","Allow changing the Windows theme too");
            warning.Text=T("Windows solo se modificará si activas expresamente la casilla anterior.","Windows will only be changed if you explicitly enable the option above.");
            ambient.Translate();
            var location=AppPaths.Installed?@"%LOCALAPPDATA%\AutoEscalaNative":@"%LOCALAPPDATA%\WinAutoScaler\Portable";
            generalInfo.Text=$"WinAutoScaler {badge.Text}\n"+Local(
                $"Perfiles y preferencias en {location}.",$"Profiles and preferences in {location}.",
                $"Profile und Einstellungen in {location}.",$"Profils et préférences dans {location}.");
            languageLabel.Text=T("Idioma:","Language:");
            save.Text=T("Guardar y aplicar","Save and apply");refresh.Text=T("Actualizar monitores","Refresh monitors");
            identify.Text=T("Identificar","Identify");startup.Text=T("Iniciar con Windows","Start with Windows");
            Hint(tips,Local("Guarda las escalas y las aplica a las pantallas gestionadas.","Saves and applies scaling to managed displays.","Speichert die Skalierung und wendet sie auf verwaltete Bildschirme an.","Enregistre et applique la mise à l’échelle aux écrans gérés."),save);
            Hint(tips,Local("Vuelve a detectar las pantallas y recarga los valores guardados.","Detects displays again and reloads saved settings.","Erkennt Bildschirme erneut und lädt gespeicherte Werte.","Détecte les écrans et recharge les réglages enregistrés."),refresh);
            Hint(tips,Local("Muestra un número en cada pantalla.","Shows a number on each display.","Zeigt auf jedem Bildschirm eine Nummer an.","Affiche un numéro sur chaque écran."),identify);
            Hint(tips,Local("Abre la aplicación al iniciar sesión.","Launches the app at sign-in.","Startet die App bei der Anmeldung.","Lance l’application à la connexion."),startup);
            Hint(tips,Local("Cambia el idioma de la interfaz y las ayudas.","Changes the interface and tooltip language.","Ändert die Sprache der Oberfläche und der Hinweise.","Change la langue de l’interface et des infobulles."),language,languageLabel);
            Hint(tips,Local("Alterna entre claro, oscuro y el tema de Windows.","Cycles through light, dark and the Windows theme.","Wechselt zwischen Hell, Dunkel und Windows-Design.","Alterne entre les thèmes clair, sombre et Windows."),themeButton);
            Hint(tips,Local("Aplica también a Windows los cambios manuales de tema.","Also applies manual theme changes to Windows.","Übernimmt manuelle Designänderungen auch für Windows.","Applique aussi à Windows les changements de thème manuels."),syncCheck);
            if(applySucceeded.HasValue)ShowApplyStatus(applySucceeded.Value);
            translateTools();
            translateUpdates();
            foreach(var translate in displayTranslations)translate();
            ThemeText();
            tabs.Invalidate();
        }
        language.SelectedIndexChanged+=(_,_)=>{
            if(language.SelectedIndex<0)return;
            var selected=language.SelectedIndex switch {0=>"es",2=>"de",3=>"fr",_=>"en"};
            if(selected==uiLanguage)return;
            uiLanguage=selected;
            SaveUi();
            UpdateTrayText();
            form.SuspendLayout();
            try { Translate(); }
            finally { form.ResumeLayout(true); }
            LayoutHeader();
        };
        themeButton.Click+=(_,_)=>{uiTheme=uiTheme switch {"auto"=>"light","light"=>"dark",_=>"auto"};SaveUi();refreshTheme?.Invoke();ApplyWindowsThemeIfOptedIn();};
        refresh.Click+=(_,_)=>Populate();
        panel.Resize+=(_,_)=>{foreach(Control c in panel.Controls) if(c is Panel group)group.Width=Math.Max(Px(625),panel.ClientSize.Width-Px(44));};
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
                if(pauseTimer.Enabled)throw new InvalidOperationException(T("Reanuda el escalado desde la bandeja.","Resume scaling from the tray."));
                if(controls.Count!=Screen.AllScreens.Length)throw new InvalidOperationException("No se han identificado todos los monitores; se cancela el guardado.");
                var before=CurrentScales();
                if(activeSet!=Combination(before.Keys))throw new InvalidOperationException(T("Actualiza las pantallas","Refresh displays"));
                var modified=controls.Where(c=>c.enabled.Checked && before.TryGetValue(c.key,out var current) && current!=(controls.Count==1?c.solo:c.multi).SelectedItem?.ToString()).Select(c=>c.key).ToArray();
                if(modified.Length>0)CaptureScales(before,modified);
                foreach(var c in controls)profiles[(extra.BySet?activeSet:"")+c.key]=new Profile {Enabled=c.enabled.Checked,Solo=(int)c.solo.SelectedItem!,Multiple=(int)c.multi.SelectedItem!};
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
                ShowApplyStatus(true);
                MessageBox.Show(form,T("Configuración guardada.","Settings saved.")+"\n"+T("Motor ejecutado. Comprueba la escala real en Windows.","Engine executed. Check actual scaling in Windows."),"AutoEscala",MessageBoxButtons.OK,MessageBoxIcon.Information);
            } catch(Exception ex) {ShowApplyStatus(false);MessageBox.Show(form,ex.Message,T("Error","Error"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
        };
        // A DPI change can arrive while the settings window is open. Avoid forcing a resize
        // during the transition; layout is recalculated by WinForms at the new DPI.
        void LayoutSettings() {
            tabs.ItemSize=new Size(Math.Max(Px(100),(tabs.ClientSize.Width-Px(10))/tabs.TabCount),Px(38));
            LayoutHeader();
            ambient.Fit();
        }
        form.SizeChanged+=(_,_)=>LayoutSettings();
        form.Shown+=(_,_)=>LayoutSettings();
        form.DpiChanged+=(_,_)=>form.BeginInvoke(LayoutSettings);
        form.FormClosed+=(_,_)=>{refreshLight=null;refreshTheme=null;if(form.WindowState==FormWindowState.Normal && userResized) {windowX=form.Left;windowY=form.Top;windowWidth=form.Width;windowHeight=form.Height;SaveUi();}logo?.Dispose();laptopImage?.Dispose();externalImage?.Dispose();settings=null;};
        var bounds=form.Bounds;
        form.AutoScaleDimensions=new SizeF(96,96);
        form.PerformAutoScale();
        if(userResized) form.Bounds=new Rectangle(bounds.Location,new Size(
            Math.Max(bounds.Width,form.MinimumSize.Width),Math.Max(bounds.Height,form.MinimumSize.Height)));
        Translate();Populate();LayoutSettings();form.Show();if(firstRun)ShowGuide(tabs);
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
    bool exiting;
    protected override void ExitThreadCore()
    {
        if(exiting)return;
        exiting=true;
        SystemEvents.DisplaySettingsChanged-=Changed;
        debounce.Dispose();
        StopServices();
        settings?.Close();
        // NotifyIcon still reads Icon.Handle when removing the tray entry.
        icon.Visible=false;
        icon.Dispose();
        adaptiveIcon?.Dispose();
        adaptiveIcon=null;
        mutex.ReleaseMutex();
        base.ExitThreadCore();
    }
    [STAThread] static void Main()
    {
        Velopack.VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ => SetStartup(false))
            .Run();
        using var m = new Mutex(true, AppPaths.Installed ? @"Local\AutoEscalaPro40" : @"Local\WinAutoScalerPortable571", out bool owner);
        if (!owner) return;
        try {
            if(!AppPaths.Installed)
                AppPaths.MigratePortable(AppPaths.LegacyData,AppPaths.Data);
            Directory.CreateDirectory(AppPaths.Data);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {
            MessageBox.Show(ex.Message,"WinAutoScaler",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.Run(new TrayApp(m));
    }
}

