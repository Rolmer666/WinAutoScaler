using WinAutoScaler.Next;

static class Smoke
{
    [STAThread] static void Main()
    {
        if(AppPaths.Installed || File.Exists(Path.Combine(AppPaths.Data,"perfiles.json")))throw new InvalidOperationException();
        Directory.CreateDirectory(AppPaths.Data);
        File.WriteAllText(Path.Combine(AppPaths.Data,"ui-preferences-als55.json"),"""{"Language":"es","ScheduledTheme":true,"ScheduleLight":"00:00","ScheduleDark":"23:59","AlsSimEnabled":true,"AlsAutoEnabled":true,"AlsLux":700,"AlsDark":800,"AlsLight":1050,"AlsWait":0}""");
        File.WriteAllText(Path.Combine(AppPaths.Data,"update-preferences.json"),"{}");
        File.WriteAllText(Path.Combine(AppPaths.Data,"options6.json"),"{}");
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        TrayApp.Verify();
    }
}

internal sealed partial class TrayApp
{
    internal static void Verify()
    {
        void Test(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
        Test(InitialProfile("200",true) is {Enabled:true,Solo:200,Multiple:200},"preserve Windows scale");
        Test(!InitialProfile("?",true).Enabled,"unknown scale");
        Test(new UiPreferences() is {AlsDark:5000,AlsLight:15000},"lux defaults");
        using var mutex=new Mutex(true);
        using var app=new TrayApp(mutex);
        app.debounce.Stop();
        Test(app.EffectiveTheme()=="dark","initial dark");
        app.alsLux=900;app.EvaluateLight();
        Test(app.EffectiveTheme()=="dark","hysteresis");
        app.alsLux=1050;app.EvaluateLight();
        Test(app.EffectiveTheme()=="light","light boundary");
        app.alsLux=3026;app.EvaluateLight();
        Test(!app.sunlight && app.EffectiveTheme()=="light","Surface peak");
        app.alsLux=30000;app.EvaluateLight();
        Test(app.sunlight,"sun");
        app.alsWait=8;app.alsLux=800;app.EvaluateLight();
        Test(app.pending=="dark" && app.EffectiveTheme()=="light","independent delay");
        app.alsLux=890;app.EvaluateLight();
        Test(app.pending==null,"transient cancelled");
        app.alsSimEnabled=false;app.alsRealLux=double.NaN;app.uiTheme="dark";app.EvaluateLight();
        Test(!app.hasLight && app.EffectiveTheme()=="dark","invalid fallback");
        app.SaveUi();
        Test(!File.ReadAllText(app.UiConfig).Contains("Schedule"),"old schedule removed");
        app.alsSimEnabled=true;app.RestartSensor();
        Test(Combination(new[]{"b","a"})==Combination(new[]{"a","b"}),"set order");
        app.OpenSettings();
        var tabs=app.settings!.Controls.OfType<TabControl>().Single();
        Test(tabs.TabPages.Count==4 && app.CurrentScales().Count>0,"tabs and read-only display detection");
        foreach(TabPage page in tabs.TabPages)tabs.SelectedTab=page;
        Test(tabs.TabPages[2].Controls.Find("Threshold",true).Length==2,"ambient thresholds");
        tabs.SelectedIndex=2;
        var window=app.settings;
        var handle=window.Handle;
        var bounds=window.Bounds;
        var scale=tabs.TabPages[0].Controls.OfType<FlowLayoutPanel>().Single().Controls
            .OfType<Panel>().First().Controls.OfType<ComboBox>().First();
        scale.SelectedItem=175;
        var language=tabs.TabPages[1].Controls.OfType<FlowLayoutPanel>().Single().Controls
            .OfType<FlowLayoutPanel>().Single().Controls.OfType<ComboBox>().Single();
        var field=tabs.TabPages[2].Controls.Find("Threshold",true).First();
        var sets=tabs.TabPages[3].Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<CheckBox>().Last();
        var hints=new HashSet<string>();
        tabs.SelectedIndex=1;
        var initialColor=window.BackColor;
        for(int i=1;i<=16;i++) {
            language.SelectedIndex=i%4;
            if(window!=app.settings || window.Handle!=handle || window.Bounds!=bounds || tabs.SelectedIndex!=1 ||
               !Equals(scale.SelectedItem,175) || field.IsDisposed || window.BackColor!=initialColor ||
               app.uiLanguage!=new[]{"es","en","de","fr"}[i%4] || tabs.TabPages[2].Text!=app.T("Luz ambiental","Ambient light"))
                throw new Exception("Language switch reset the settings window");
            hints.Add(field.AccessibleDescription!);
        }
        Test(hints.Count==4 && !hints.Contains(""),"16 live language changes with sensor and draft scale");
        app.alsWait=0;
        app.extra.LightDelay=0;
        for(int i=1;i<=8;i++) {
            bool dark=i%2==0;
            app.alsLux=dark?100:2000;
            app.EvaluateLight();
            language.SelectedIndex=i%4;
            if(app.Dark!=dark || window.BackColor!=tabs.TabPages[2].BackColor ||
               (window.BackColor==initialColor)!=dark || app.settings!=window || !app.icon.Text.Contains(app.LightStatus()))
                throw new Exception("Inconsistent sensor theme or tray translation");
        }
        Test(window.Handle==handle && tabs.SelectedIndex==1,"8 alternating theme and language changes");
        tabs.SelectedIndex=3;
        sets.Checked=true;
        scale.SelectedItem=150;
        sets.Checked=false;
        Test(Equals(scale.SelectedItem,175) && window==app.settings && tabs.SelectedIndex==3,"profile scope keeps draft and tab");
        sets.Checked=true;
        Test(Equals(scale.SelectedItem,150),"separate combination draft");
        sets.Checked=false;
        using(var guide=app.BuildGuide(tabs)) {
            guide.Show(app.settings);
            guide.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().First().PerformClick();
            Test(tabs.SelectedIndex==0 && !guide.Visible,"guide navigation");
        }
        app.settings.Close();
        app.alsWait=0;app.alsLux=300;app.EvaluateLight();
        Test(app.settings==null && app.refreshTheme==null && app.hasLight && app.EffectiveTheme()=="dark","background light");
        app.OpenSettings();
        if(Environment.GetCommandLineArgs().Contains("--closed"))app.settings!.Close();
        Test(app.adaptiveIcon!=null,"real tray icon");
        app.power.BeginInvokeOnUi(()=>app.icon.ContextMenuStrip!.Items[^1].PerformClick());
        Application.Run(app);
        Test(app.settings==null,"tray exit");
    }
}
