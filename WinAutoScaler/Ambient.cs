using WinAutoScaler.Next;
using Windows.Devices.Sensors;
using System.Runtime.InteropServices;
using System.Text.Json;
using Timer = System.Windows.Forms.Timer;

internal sealed partial class TrayApp
{
    sealed class Extras
    {
        public int? LightDelay {get;set;}
        public int Sun {get;set;}=30000;
        public int Gain {get;set;}=100;
        public bool Minimized {get;set;}
        public bool BySet {get;set;}
    }
    Extras extra=new();
    string ExtraFile=>Path.Combine(baseDir,"options6.json");
    void LoadExtras()
    {
        try {extra=JsonSerializer.Deserialize<Extras>(File.ReadAllText(ExtraFile))??new();}
        catch {extra=new();}
        extra.LightDelay=Math.Clamp(extra.LightDelay??alsWait,0,120);
        extra.Gain=Math.Clamp(extra.Gain,10,500);
        extra.Sun=Math.Clamp(extra.Sun,1,100000);
    }
    void SaveExtras()=>File.WriteAllText(ExtraFile,JsonSerializer.Serialize(extra));

    readonly Timer delay=new(), retry=new(){Interval=30000}, pauseTimer=new(){Interval=900000};
    bool ambientSynced,firstRun,hasLight,sunlight,sleeping;
    string? pending;
    long since;
    double? observed;
    Action? refreshLight,refreshTheme;
    readonly Queue<(DateTime At,double Lux)> history=new();
    PowerWindow power=null!;
    sealed class PowerWindow:NativeWindow,IDisposable
    {
        [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr hwnd,ref Guid setting,uint flags);
        [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr registration);
        readonly IntPtr registration;
        readonly Control dispatcher=new();
        public void BeginInvokeOnUi(Action a)=>dispatcher.BeginInvoke(a);
        readonly Action<bool> changed;
        public PowerWindow(Action<bool> changed)
        {
            this.changed=changed;dispatcher.CreateControl();
            CreateHandle(new CreateParams());
            var display=new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");
            registration=RegisterPowerSettingNotification(Handle,ref display,0);
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x218) {
                if(m.WParam==0x8013 && m.LParam!=0) changed(Marshal.ReadInt32(m.LParam,20)==0);
                if(m.WParam==4)changed(true);
                if(m.WParam==18)changed(false);
            }
            base.WndProc(ref m);
        }
        public void Dispose(){if(registration!=0)UnregisterPowerSettingNotification(registration);dispatcher.Dispose();DestroyHandle();}
    }
    void StartServices(ContextMenuStrip menu)
    {
        var pause=new ToolStripMenuItem();
        menu.Items.Insert(menu.Items.Count-1,pause);
        void Caption()=>pause.Text=pauseTimer.Enabled?T("Reanudar escalado","Resume scaling"):T("Pausar escalado 15 min","Pause scaling for 15 min");
        Caption();menu.Opening+=(_,_)=>Caption();
        pause.Click+=(_,_)=>{pauseTimer.Enabled=!pauseTimer.Enabled;Caption();if(!pauseTimer.Enabled)Check();};
        pauseTimer.Tick+=(_,_)=>{pauseTimer.Stop();Caption();Check();};
        delay.Tick+=(_,_)=>{delay.Stop();ReadSensor();};
        retry.Tick+=(_,_)=>RestartSensor();
        power=new PowerWindow(off=>{sleeping=off;RestartSensor();});
        RefreshTrayIcon();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged+=PreferencesChanged;
        RestartSensor();
        UpdatePanel.Start(icon,menu,OpenSettings,()=>settings==null);
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    Icon? adaptiveIcon;
    bool? darkTaskbar;
    void PreferencesChanged(object sender,Microsoft.Win32.UserPreferenceChangedEventArgs args)
    {
        try{power.BeginInvokeOnUi(()=>{RefreshTrayIcon();if(EffectiveTheme()=="auto")refreshTheme?.Invoke();});}
        catch(InvalidOperationException){}
    }
    void RefreshTrayIcon()
    {
        bool dark=WindowsDark("SystemUsesLightTheme");
        if(darkTaskbar==dark)return;
        var path=Path.Combine(AppContext.BaseDirectory,dark?"Logo-Dark.png":"Logo-Light.png");
        if(!File.Exists(path))return;
        using var source=new Bitmap(path);
        using var small=new Bitmap(source,32,32);
        var handle=small.GetHicon();
        try{
            var next=(Icon)Icon.FromHandle(handle).Clone();
            icon.Icon=next;adaptiveIcon?.Dispose();adaptiveIcon=next;darkTaskbar=dark;
        }finally{DestroyIcon(handle);}
    }
    void StopServices()
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged-=PreferencesChanged;
        power.Dispose();DetachSensor();delay.Dispose();retry.Dispose();pauseTimer.Dispose();
        UpdatePanel.Stop();
    }
    void DetachSensor()
    {
        var previous=alsSensor;
        alsSensor=null;
        if(previous!=null)try {previous.ReadingChanged-=OnReading;previous.ReportInterval=0;}catch{}
    }
    void RestartSensor(bool probe=false)
    {
        DetachSensor();retry.Stop();delay.Stop();pending=null;alsRealAvailable=false;alsRealLux=null;
        if(!sleeping && (probe || alsAutoEnabled && !alsSimEnabled)){
            try{
                var device=LightSensor.GetDefault();
                if(device!=null){
                    alsRealAvailable=true;
                    if(alsAutoEnabled && !alsSimEnabled){
                        alsSensor=device;
                        device.ReportInterval=Math.Max(1000u,device.MinimumReportInterval);
                        device.ReadingChanged+=OnReading;
                    }
                    alsRealLux=device.GetCurrentReading()?.IlluminanceInLux;
                }
            }catch{DetachSensor();alsRealAvailable=false;}
        }
        EvaluateLight();
    }
    void OnReading(LightSensor sender,LightSensorReadingChangedEventArgs args)
    {
        try{ power.BeginInvokeOnUi(()=>{if(sender==alsSensor)ReadSensor();}); }catch(InvalidOperationException){}
    }
    void ReadSensor()
    {
        try{if(alsSensor!=null)alsRealLux=alsSensor.GetCurrentReading()?.IlluminanceInLux;}
        catch{alsRealLux=null;}
        EvaluateLight();
    }
    string SensorStatus()=>sleeping?T("En suspensión","Sleeping"):alsSimEnabled?T("Simulación","Simulation"):
        alsRealAvailable?$"Sensor · {alsRealLux:0.#} lux":T("Sensor sin lectura","No sensor reading");
    string LightStatus()=>!alsAutoEnabled?T("Modo ambiental desactivado","Ambient mode disabled"):
        !hasLight?T("Manual","Manual"):
        $"{observed:0.#} lux · {(sunlight?T("Luz solar intensa","Bright sunlight"):ambientEffectiveMode=="dark"?T("Oscuro","Dark"):T("Claro","Light"))}"+
        (pending==null?"":" · "+T("Esperando","Waiting"));
    void EvaluateLight()
    {
        var prior=EffectiveTheme();
        var wasActive=hasLight;
        observed=alsSimEnabled?alsLux:alsRealLux*extra.Gain/100;
        var valid=observed is double x && double.IsFinite(x) && x>=0;
        retry.Enabled=!sleeping && alsAutoEnabled && !alsSimEnabled && !valid;
        if(!wasActive)ambientEffectiveMode=Dark?"dark":"light";
        var current=ambientEffectiveMode=="light"?AppearanceTheme.Light:AppearanceTheme.Dark;
        var decision=AppearancePolicy.Evaluate(new(alsAutoEnabled && !sleeping,valid && alsDark<alsLight,
            observed??-1,current,current,alsDark,alsLight,extra.Sun,extra.Sun>alsLight));
        hasLight=decision.Mode==AppearanceMode.Ambient;
        sunlight=decision.SunlightActive;
        var target=decision.Theme==AppearanceTheme.Dark?"dark":"light";
        if(hasLight && history.Count>=180)history.Dequeue();
        if(hasLight)history.Enqueue((DateTime.Now,observed!.Value));
        if(hasLight && target!=ambientEffectiveMode){
            if(pending!=target){pending=target;since=Environment.TickCount64;}
            long remaining=1000L*(target=="dark"?alsWait:extra.LightDelay!.Value)-(Environment.TickCount64-since);
            if(remaining>0){delay.Stop();delay.Interval=(int)remaining;delay.Start();}
            else{pending=null;delay.Stop();ambientEffectiveMode=target;}
        }else{pending=null;delay.Stop();}
        if(!alsWindowsEnabled || !hasLight)ambientSynced=false;
        if(!sleeping){
            if(hasLight && pending==null && (prior!=EffectiveTheme() || !wasActive || !ambientSynced)){
                ApplyAmbientWindowsThemeIfOptedIn(ambientEffectiveMode);
                ambientSynced=alsWindowsEnabled;
            }
            else if(!hasLight)ApplyWindowsThemeIfOptedIn();
        }
        UpdateTrayText();
        if(wasActive!=hasLight || prior!=EffectiveTheme())refreshTheme?.Invoke();
        else refreshLight?.Invoke();
    }
    void UpdateTrayText()
    {
        var tip="WinAutoScaler · "+LightStatus();
        if(icon.Text!=tip)icon.Text=tip;
    }
}
