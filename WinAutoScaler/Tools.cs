using System.Text.Json;

internal sealed partial class TrayApp
{
    string activeSet="";
    static string Combination(IEnumerable<string> keys)=>"set:"+string.Join(",",keys.Order(StringComparer.Ordinal))+":";
    string Previous=>Path.Combine(baseDir,"previous-scales.json");
    void CaptureScales(Dictionary<string,string> scales,IEnumerable<string> enabled)
    {
        var old=new Dictionary<string,Profile>();
        foreach(var key in enabled)
            if(scales.TryGetValue(key,out var text)&&int.TryParse(text,out int scale))
                old[key]=new(){Enabled=true,Solo=scale,Multiple=scale};
        if(old.Count>0)File.WriteAllText(Previous,JsonSerializer.Serialize(old));
    }
    void Restore()
    {
        if(!File.Exists(Previous)){MessageBox.Show(T("No hay escalas guardadas.","No saved scales."));return;}
        if(MessageBox.Show(T("¿Restaurar las escalas anteriores y pausar el escalado 15 minutos?","Restore previous scales and pause scaling for 15 minutes?"),"WinAutoScaler",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        pauseTimer.Stop();pauseTimer.Start();
        MessageBox.Show(Run("--restore"),"WinAutoScaler");
    }
    static Button Tool(string text,Action action)
    {
        var button=new Button{Text=text,AutoSize=true,Padding=new Padding(8,3,8,3),FlatStyle=FlatStyle.Flat,AccessibleName=text};
        button.Click+=(_,_)=>{try{action();}catch(Exception e){MessageBox.Show(e.Message,"WinAutoScaler");}};
        return button;
    }
    void ShowHistory()
    {
        var points=history.ToArray();
        if(points.Length==0){MessageBox.Show(T("Activa la luz ambiental para registrar lecturas.","Enable ambient light to record readings."));return;}
        using var chart=new Form{Text=T("Iluminación · sesión actual","Light · current session"),ClientSize=new Size(650,300),StartPosition=FormStartPosition.CenterParent,BackColor=Color.FromArgb(21,34,52),ForeColor=Color.White,Font=new Font("Segoe UI",11)};
        chart.AutoScaleMode=AutoScaleMode.Dpi;
        chart.AutoScaleDimensions=new SizeF(96,96);
        chart.PerformAutoScale();
        chart.Paint+=(_,e)=>{
            var g=e.Graphics;
            float factor=chart.DeviceDpi/96f;
            g.ScaleTransform(factor,factor);
            using var font=new Font("Segoe UI",11*96f/72,GraphicsUnit.Pixel);
            var w=(int)(chart.ClientSize.Width/factor)-56;
            var h=(int)(chart.ClientSize.Height/factor)-114;
            double max=Math.Max(1,points.Max(p=>p.Lux));
            g.DrawString($"{points[0].At:T}  –  {points[^1].At:T}     ·     {points.Length}     ·     {points.Min(p=>p.Lux):0.#} – {max:0.#} lux",font,Brushes.White,24,16);
            if(w<1||h<1)return;
            using var pen=new Pen(Color.DeepSkyBlue,2);
            for(int j=0;j<=4;j++)g.DrawLine(Pens.SlateGray,28,58+j*h/4,28+w,58+j*h/4);
            var line=points.Select((p,i)=>new PointF(28+i*w/(float)Math.Max(1,points.Length-1),58+h*(float)(1-p.Lux/max))).ToArray();
            if(line.Length>1)g.DrawLines(pen,line);
            g.FillEllipse(Brushes.DeepSkyBlue,line[^1].X-4,line[^1].Y-4,8,8);
            g.DrawString($"{points[^1].Lux:0.#} lux",font,Brushes.DeepSkyBlue,24,h+68);
        };
        chart.Resize+=(_,_)=>chart.Invalidate();
        chart.ShowDialog(settings);
    }
    sealed record Backup(UiPreferences Preferences,Extras Options,Dictionary<string,Profile> Profiles);
    void Transfer(bool import)
    {
        using FileDialog dialog=import?new OpenFileDialog():new SaveFileDialog{FileName="WinAutoScaler-6.json"};
        dialog.Filter="JSON|*.json";
        if(dialog.ShowDialog(settings)!=DialogResult.OK)return;
        SaveUi();
        var original=new Backup(JsonSerializer.Deserialize<UiPreferences>(File.ReadAllText(UiConfig))!,extra,profiles);
        if(!import){File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(original));return;}
        var data=JsonSerializer.Deserialize<Backup>(File.ReadAllText(dialog.FileName));
        if(data?.Preferences==null || data.Options==null || data.Profiles==null || data.Profiles.Values.Any(p=>p==null))throw new InvalidDataException();
        if(MessageBox.Show(T("¿Sustituir perfiles y preferencias? Se desactivará la sincronización con Windows.","Replace profiles and preferences? Windows theme sync will be disabled."),"WinAutoScaler",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        File.WriteAllText(Config+".before-import",JsonSerializer.Serialize(original));
        data.Preferences.SyncWindowsTheme=data.Preferences.AlsWindowsEnabled=false;
        settings?.Close();
        File.WriteAllText(UiConfig,JsonSerializer.Serialize(data.Preferences));
        File.WriteAllText(Config,JsonSerializer.Serialize(data.Profiles));
        File.WriteAllText(ExtraFile,JsonSerializer.Serialize(data.Options));
        profiles.Clear();foreach(var pair in data.Profiles)profiles.Add(pair.Key,pair.Value);
        LoadUi();LoadExtras();RestartSensor();OpenSettings();
    }
    Action AddTools(FlowLayoutPanel page,TabControl tabs,ToolTip tips,Action changeProfiles)
    {
        var minimized=new CheckBox{Checked=extra.Minimized,AutoSize=true};
        minimized.CheckedChanged+=(_,_)=>{extra.Minimized=minimized.Checked;SaveExtras();};
        var sets=new CheckBox{Checked=extra.BySet,AutoSize=true};
        sets.CheckedChanged+=(_,_)=>{extra.BySet=sets.Checked;SaveExtras();changeProfiles();};
        page.Controls.AddRange(new Control[]{minimized,sets});
        var tools=new FlowLayoutPanel{Width=640,AutoSize=true,MaximumSize=new Size(640,0)};
        tools.Controls.Add(Tool("",()=>ShowGuide(tabs)));
        tools.Controls.Add(Tool("",Restore));
        tools.Controls.Add(Tool("",()=>Transfer(false)));
        tools.Controls.Add(Tool("",()=>Transfer(true)));
        tools.Controls.Add(Tool("",()=>MessageBox.Show($"WinAutoScaler {typeof(TrayApp).Assembly.GetName().Version?.ToString(3)} · {(AppPaths.Installed?"Velopack":"Portable")}\n{Screen.AllScreens.Length} {T("pantallas","displays")}\n{SensorStatus()}\n{LightStatus()}\n{Environment.WorkingSet/1048576.0:0.#} MB","WinAutoScaler")));
        page.Controls.Add(tools);
        return ()=>{
            minimized.Text=T("Iniciar en la bandeja","Start in tray");
            sets.Text=T("Guardar un perfil por combinación de pantallas","Save one profile per display combination");
            tools.Controls[0].AccessibleName=tools.Controls[0].Text=T("Asistente","Setup");
            tools.Controls[1].AccessibleName=tools.Controls[1].Text=T("Restaurar escalas","Restore scales");
            tools.Controls[2].AccessibleName=tools.Controls[2].Text=T("Exportar","Export");
            tools.Controls[3].AccessibleName=tools.Controls[3].Text=T("Importar","Import");
            tools.Controls[4].AccessibleName=tools.Controls[4].Text=T("Diagnóstico","Diagnostics");
            Hint(tips,Local("Inicia sin abrir Configuración.","Starts without opening Settings.","Startet ohne Einstellungsfenster.","Démarre sans ouvrir les paramètres."),minimized);
            Hint(tips,Local("Recuerda escalas distintas para cada conjunto de pantallas.","Remembers scaling for each set of displays.","Speichert die Skalierung je Bildschirmkombination.","Mémorise l’échelle de chaque combinaison d’écrans."),sets);
            Hint(tips,Local("Abre la guía de configuración.","Opens the setup guide.","Öffnet den Assistenten.","Ouvre le guide de configuration."),tools.Controls[0]);
            Hint(tips,Local("Recupera las escalas anteriores y pausa los cambios 15 minutos.","Restores previous scales and pauses changes for 15 minutes.","Stellt die vorige Skalierung wieder her und pausiert 15 Minuten.","Rétablit les échelles précédentes et suspend les changements pendant 15 minutes."),tools.Controls[1]);
            Hint(tips,Local("Guarda perfiles y preferencias en un archivo JSON.","Saves profiles and preferences to a JSON file.","Speichert Profile und Einstellungen als JSON.","Enregistre les profils et préférences au format JSON."),tools.Controls[2]);
            Hint(tips,Local("Sustituye los ajustes con una copia y desactiva la sincronización con Windows.","Replaces settings from a backup and disables Windows sync.","Lädt eine Sicherung und deaktiviert die Windows-Synchronisierung.","Restaure une sauvegarde et désactive la synchronisation Windows."),tools.Controls[3]);
            Hint(tips,Local("Consulta pantallas, sensor y uso de memoria.","Shows displays, sensor status and memory use.","Zeigt Bildschirme, Sensorstatus und Speicherverbrauch.","Affiche les écrans, le capteur et la mémoire utilisée."),tools.Controls[4]);
        };
    }
}
