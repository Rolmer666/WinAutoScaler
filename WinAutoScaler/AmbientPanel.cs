internal sealed partial class TrayApp
{
    string Local(string es,string en,string de,string fr)=>uiLanguage switch {
        "es"=>es,"de"=>de,"fr"=>fr,_=>en
    };

    static void Hint(ToolTip tips,string text,params Control[] targets)
    {
        foreach(var c in targets) {
            tips.SetToolTip(c,text);
            c.AccessibleDescription=text;
        }
    }

    sealed record AmbientPanel(Action Translate,Action Refresh,Action Fit,Action<Color,Color,Color,Color,Color,bool> Paint);

    AmbientPanel BuildAmbient(TabPage tab,ToolTip tips)
    {
        var page=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,
            AutoScroll=true,WrapContents=false,Padding=new Padding(14,10,14,10)};
        tab.Controls.Add(page);
        TableLayoutPanel Section(int columns)
        {
            var box=new TableLayoutPanel {ColumnCount=columns,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
                Padding=new Padding(12,9,12,9),Margin=new Padding(0,0,0,9)};
            for(int i=0;i<columns;i++)box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/columns));
            page.Controls.Add(box);
            return box;
        }
        Label Caption(string text,bool bold=false)=>new() {AutoSize=true,Text=text,
            Font=bold?new Font("Segoe UI Semibold",11):page.Font,Anchor=AnchorStyles.Left,
            Margin=new Padding(5,3,5,3)};
        var translations=new List<Action>();
        var sensor=Section(2);
        var enable=new CheckBox {AutoSize=true,Text="",Checked=alsAutoEnabled};
        var windows=new CheckBox {AutoSize=true,Text="",Checked=alsWindowsEnabled};
        var source=Caption("");
        var status=Caption("",true);
        var detect=Tool("",()=>RestartSensor(true));
        var historyButton=Tool("",ShowHistory);
        var actions=new FlowLayoutPanel {AutoSize=true,Margin=Padding.Empty,Dock=DockStyle.Fill};
        actions.Controls.AddRange(new Control[]{detect,historyButton});
        sensor.Controls.Add(enable,0,0);sensor.Controls.Add(windows,1,0);
        sensor.Controls.Add(source,0,1);sensor.Controls.Add(status,0,2);
        sensor.Controls.Add(actions,1,1);sensor.SetRowSpan(actions,2);

        var reading=Caption("",true);
        var grid=Section(3);
        var heading=Caption("",true);
        grid.Controls.Add(heading,0,0);grid.SetColumnSpan(heading,3);
        void Field(int col,int row,Func<string> title,Func<string> hint,int value,int min,int max,Action<int> change)
        {
            var label=Caption("");
            var input=new NumericUpDown {Minimum=min,Maximum=max,Value=value,ThousandsSeparator=true,
                Increment=max==100000?100:1,Width=132,Margin=new Padding(5,1,5,6)};
            if(row==1 && col<2)input.Name="Threshold";
            grid.Controls.Add(label,col,row);grid.Controls.Add(input,col,row+1);
            translations.Add(()=>{
                input.AccessibleName=label.Text=title();
                Hint(tips,hint(),label,input);
            });
            input.ValueChanged+=(_,_)=>{change((int)input.Value);EvaluateLight();Refresh();};
        }
        Field(0,1,()=>T("Oscuro ≤ (lux)","Dark ≤ (lux)"),()=>Local("Activa el tema oscuro al alcanzar este valor o bajar de él.","Switches to dark at or below this reading.","Aktiviert bei diesem Wert oder darunter das dunkle Design.","Active le thème sombre à ce seuil ou en dessous."),alsDark,0,100000,v=>{alsDark=v;SaveUi();});
        Field(1,1,()=>T("Claro ≥ (lux)","Light ≥ (lux)"),()=>Local("Activa el tema claro al alcanzar este valor o superarlo.","Switches to light at or above this reading.","Aktiviert bei diesem Wert oder darüber das helle Design.","Active le thème clair à ce seuil ou au-dessus."),alsLight,0,100000,v=>{alsLight=v;SaveUi();});
        Field(2,1,()=>T("Sol (lux)","Sun (lux)"),()=>Local("Marca luz intensa si supera el umbral claro. No cambia el brillo.","Flags intense sunlight when set above the light threshold. Brightness stays unchanged.","Kennzeichnet Sonnenlicht oberhalb der Hell-Schwelle. Die Helligkeit bleibt gleich.","Signale le plein soleil au-delà du seuil clair sans modifier la luminosité."),extra.Sun,1,100000,v=>{extra.Sun=v;SaveExtras();});
        Field(0,3,()=>T("Oscurecer (s)","Dark delay (s)"),()=>Local("Segundos de poca luz antes de oscurecer. Cero aplica el cambio al instante.","Seconds of low light before switching to dark. Zero switches immediately.","Sekunden bei wenig Licht vor dem Wechsel zu Dunkel. Null bedeutet sofort.","Secondes de faible lumière avant le thème sombre. Zéro pour un changement immédiat."),alsWait,0,120,v=>{alsWait=v;SaveUi();});
        Field(1,3,()=>T("Aclarar (s)","Light delay (s)"),()=>Local("Segundos de luz suficiente antes de activar el tema claro.","Seconds of sustained light before switching to light.","Sekunden bei hellem Licht vor dem Wechsel zu Hell.","Secondes de lumière suffisante avant le thème clair."),extra.LightDelay!.Value,0,120,v=>{extra.LightDelay=v;SaveExtras();});
        Field(2,3,()=>T("Calibración (%)","Calibration (%)"),()=>Local("Ajusta solo el sensor físico. 100 % conserva la lectura y 200 % la duplica.","Physical sensor only. 100% keeps the reading and 200% doubles it.","Nur für den Sensor. 100 % lässt den Messwert unverändert, 200 % verdoppelt ihn.","Capteur physique uniquement. 100 % conserve la mesure, 200 % la double."),extra.Gain,10,500,v=>{extra.Gain=v;SaveExtras();});
        var note=Caption("");
        grid.Controls.Add(note,0,5);grid.SetColumnSpan(note,3);

        var simulation=Section(2);
        simulation.ColumnStyles[0].Width=75;
        simulation.ColumnStyles[1].Width=25;
        var simulate=new CheckBox {AutoSize=true,Text="",Checked=alsSimEnabled};
        var slider=new TrackBar {Dock=DockStyle.Top,Minimum=0,Maximum=100000,TickStyle=TickStyle.None,
            Value=alsLux,SmallChange=100,LargeChange=1000,Enabled=alsSimEnabled,AutoSize=false,Height=30};

        simulation.Controls.Add(simulate,0,0);
        simulation.Controls.Add(slider,0,1);simulation.Controls.Add(reading,1,1);
        void Refresh()
        {
            reading.Text=$"{alsLux:N0} lux";
            source.Text=SensorStatus();
            status.Text=alsDark>=alsLight?Local("Oscuro debe ser menor que claro","Dark must be below light","Dunkel muss unter Hell liegen","Le seuil sombre doit être inférieur au seuil clair"):LightStatus();
        }
        enable.CheckedChanged+=(_,_)=>{alsAutoEnabled=enable.Checked;SaveUi();RestartSensor();Refresh();};
        windows.CheckedChanged+=(_,_)=>{alsWindowsEnabled=windows.Checked;SaveUi();EvaluateLight();};
        simulate.CheckedChanged+=(_,_)=>{slider.Enabled=alsSimEnabled=simulate.Checked;SaveUi();RestartSensor();Refresh();};
        slider.ValueChanged+=(_,_)=>{alsLux=slider.Value;SaveUi();EvaluateLight();Refresh();};
        void Fit()
        {
            int width=Math.Max(page.LogicalToDeviceUnits(610),page.ClientSize.Width-page.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth);
            foreach(Control box in page.Controls) {
                box.MinimumSize=new Size(width,0);
                box.MaximumSize=new Size(width,0);
            }
        }
        void Paint(Color bg,Color card,Color fg,Color muted,Color field,bool dark)
        {
            page.BackColor=bg;page.ForeColor=fg;
            foreach(Control box in page.Controls) {
                box.BackColor=card;
                foreach(Control c in box.Controls) {
                    c.ForeColor=fg;
                    c.BackColor=c is NumericUpDown?field:card;
                }
            }
            foreach(Button b in actions.Controls){b.BackColor=field;b.ForeColor=fg;}
            source.ForeColor=note.ForeColor=muted;
            status.ForeColor=reading.ForeColor=dark?Color.LightSkyBlue:Color.FromArgb(0,100,163);
        }
        page.Resize+=(_,_)=>Fit();
        tab.Enter+=(_,_)=>Fit();
        void Translate()
        {
            enable.Text=T("Activar tema según luz ambiental","Enable ambient-light theme");
            windows.Text=Local("Aplicar a Windows (experimental)","Apply to Windows (experimental)","Für Windows übernehmen (experimentell)","Appliquer à Windows (expérimental)");
            simulate.Text=T("Activar simulación (sin sensor físico)","Enable simulation (no physical sensor)");
            detect.Text=T("Detectar sensor","Detect sensor");
            historyButton.Text=T("Historial de iluminación","Light history");
            heading.Text=Local("Cambio de tema","Theme switching","Designwechsel","Changement de thème");
            note.Text=Local("Entre ambos umbrales se mantiene el tema actual.","Between the two thresholds, the current theme stays active.","Zwischen beiden Schwellen bleibt das aktuelle Design aktiv.","Entre les deux seuils, le thème actuel reste actif.");
            detect.AccessibleName=detect.Text;
            historyButton.AccessibleName=historyButton.Text;
            Hint(tips,Local("Cambia el tema según la luz. No modifica el brillo ni la escala.","Changes the theme with ambient light. Brightness and scaling stay unchanged.","Passt das Design an das Licht an. Helligkeit und Skalierung bleiben gleich.","Adapte le thème à la lumière sans changer la luminosité ni la mise à l’échelle."),enable);
            Hint(tips,Local("También cambia el tema de Windows, incluso durante la simulación.","Also changes the Windows theme, including during simulation.","Ändert auch bei der Simulation das Windows-Design.","Modifie aussi le thème Windows, même pendant la simulation."),windows);
            Hint(tips,Local("Indica si la lectura viene del sensor o de la simulación.","Shows whether readings come from the sensor or simulation.","Zeigt die Quelle des Messwerts an.","Indique la source de la mesure."),source);
            Hint(tips,Local("Vuelve a buscar el sensor de luz del equipo.","Looks for the device’s light sensor again.","Sucht erneut nach dem Lichtsensor.","Relance la détection du capteur de lumière."),detect);
            Hint(tips,Local("Muestra las últimas lecturas de esta sesión.","Plots recent readings from this session.","Zeigt die letzten Messwerte dieser Sitzung.","Affiche les dernières mesures de cette session."),historyButton);
            Hint(tips,note.Text,status,heading,note);
            Hint(tips,Local("Sustituye el sensor por una lectura de prueba. Activa el tema ambiental para ver el efecto.","Replaces the sensor with a test reading. Enable ambient-light theme to see the effect.","Ersetzt den Sensor durch einen Testwert. Für den Effekt die Lichtsteuerung aktivieren.","Remplace le capteur par une mesure fictive. Activez le thème ambiant pour voir le résultat."),simulate);
            Hint(tips,Local("Ajusta la luz simulada de 0 a 100.000 lux.","Adjusts simulated light from 0 to 100,000 lux.","Stellt das simulierte Licht von 0 bis 100.000 Lux ein.","Règle la lumière simulée de 0 à 100 000 lux."),slider,reading);
            foreach(var translate in translations)translate();
            Refresh();
        }
        Translate();
        return new(Translate,Refresh,Fit,Paint);
    }
}
