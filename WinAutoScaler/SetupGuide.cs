internal sealed partial class TrayApp
{
    void ShowGuide(TabControl tabs)
    {
        firstRun=false;
        SaveUi();
        using var guide=BuildGuide(tabs);
        guide.ShowDialog(settings);
    }

    Form BuildGuide(TabControl tabs)
    {
        var guide=new Form {Text="WinAutoScaler 6",StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(570,450),Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi,
            BackColor=Dark?Color.FromArgb(24,31,41):Color.FromArgb(241,246,251),
            ForeColor=Dark?Color.WhiteSmoke:Color.FromArgb(22,48,75),MinimizeBox=false,MaximizeBox=false};
        var tips=new ToolTip {InitialDelay=350,AutoPopDelay=12000};
        guide.Disposed+=(_,_)=>tips.Dispose();
        var body=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(24,18,12,16),
            FlowDirection=FlowDirection.TopDown,WrapContents=false};
        guide.Controls.Add(body);
        var accent=Dark?Color.LightSkyBlue:Color.FromArgb(0,104,171);
        body.Controls.Add(new Label {AutoSize=true,Text="WinAutoScaler",ForeColor=accent,Font=new Font("Segoe UI Semibold",11)});
        body.Controls.Add(new Label {AutoSize=true,Text=Local("¿Qué quieres configurar?","What would you like to set up?","Was möchten Sie einrichten?","Que souhaitez-vous configurer ?"),
            Font=new Font("Segoe UI Semibold",17),Margin=new Padding(2,4,0,15)});
        string[] descriptions={
            Local("Ajusta la escala de cada pantalla sin perder tu punto de partida.","Set scaling for each display, starting from your Windows settings.","Skalierung pro Bildschirm ausgehend von Windows anpassen.","Ajustez l’échelle de chaque écran à partir des réglages Windows."),
            Local("Elige el idioma y un tema claro, oscuro o según Windows.","Choose a language and a light, dark or Windows theme.","Sprache und helles, dunkles oder Windows-Design wählen.","Choisissez la langue et le thème clair, sombre ou Windows."),
            Local("Usa el sensor o simula la luz para probar los cambios de tema.","Use the sensor or simulate light to test theme changes.","Designwechsel mit Sensor oder simuliertem Licht testen.","Testez le thème avec le capteur ou une lumière simulée.")
        };
        for(int i=0;i<descriptions.Length;i++) {
            int index=i;
            var button=new Button {AccessibleName=tabs.TabPages[i].Text,
                Size=new Size(506,84),Margin=new Padding(3,0,0,9),FlatStyle=FlatStyle.Flat,
                BackColor=Dark?Color.FromArgb(39,51,67):Color.White,Cursor=Cursors.Hand};
            button.FlatAppearance.BorderSize=0;
            button.FlatAppearance.MouseOverBackColor=Dark?Color.FromArgb(45,68,91):Color.FromArgb(220,238,253);

            button.Paint+=(_,e)=>{
                int P(int n)=>button.LogicalToDeviceUnits(n);
                using var heading=new Font("Segoe UI Semibold",12);
                TextRenderer.DrawText(e.Graphics,$"0{index+1}",heading,new Point(P(14),P(12)),accent);
                TextRenderer.DrawText(e.Graphics,button.AccessibleName,heading,new Point(P(56),P(11)),guide.ForeColor);
                TextRenderer.DrawText(e.Graphics,descriptions[index],button.Font,new Rectangle(P(56),P(37),button.Width-P(72),P(44)),
                    guide.ForeColor,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
            };
            Hint(tips,descriptions[i],button);
            button.Click+=(_,_)=>{tabs.SelectedIndex=index;guide.Close();};
            body.Controls.Add(button);
        }
        var skip=Tool(Local("Ahora no","Not now","Später","Plus tard"),guide.Close);
        skip.BackColor=guide.BackColor;skip.ForeColor=accent;skip.FlatAppearance.BorderSize=0;
        Hint(tips,Local("Puedes volver desde General.","Reopen from General.","Unter Allgemein erneut öffnen.","Rouvrir depuis Général."),skip);
        guide.CancelButton=skip;
        body.Controls.Add(skip);
        guide.AutoScaleDimensions=new SizeF(96,96);
        guide.PerformAutoScale();
        return guide;
    }
}
