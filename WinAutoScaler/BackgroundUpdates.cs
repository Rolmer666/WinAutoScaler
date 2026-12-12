using System.Text.Json;
using Velopack;
using Velopack.Sources;

internal static partial class UpdatePanel
{
    static readonly System.Windows.Forms.Timer timer=new();
    static readonly Options options=Load();
    static bool checking;
    static NotifyIcon tray=null!;
    static ToolStripMenuItem ready=null!;
    static Func<Task>? apply;
    static bool stopped;
    static bool applying;
    static async Task ApplyPendingAsync()
    {
        var restart=apply;
        if(restart==null || applying || stopped)return;
        applying=true;
        countdown.Stop();
        later.Visible=false;
        try { await restart(); }
        catch(Exception ex) {
            CancelRestart();
            if(!stopped)MessageBox.Show(ex.Message,"WinAutoScaler");
        }
        finally { applying=false; }
    }
    static readonly System.Windows.Forms.Timer countdown=new(){Interval=60000};
    static ToolStripMenuItem later=null!;
    static void CancelRestart()
    {
        countdown.Stop();later.Visible=false;ready.Visible=false;apply=null;
    }
    static void Schedule()
    {
        timer.Stop();
        if(stopped || !options.AutoCheck)return;
        var ms=(options.LastCheckedUtc.AddDays(1)-DateTime.UtcNow).TotalMilliseconds;
        timer.Interval=(int)Math.Clamp(ms,5000,86400000);
        timer.Start();
    }
    public static void Start(NotifyIcon icon,ContextMenuStrip menu,Action open,Func<bool> canRestart)
    {
        tray=icon;
        ready=new("Reiniciar para actualizar"){Visible=false};
        ready.Click+=async (_,_)=>await ApplyPendingAsync();
        menu.Items.Insert(0,ready);
        later=new("Aplazar reinicio"){Visible=false};
        menu.Items.Insert(1,later);
        later.Click+=(_,_)=>{countdown.Stop();later.Visible=false;};
        countdown.Tick+=async (_,_)=>{
            countdown.Stop();later.Visible=false;
            if(canRestart())await ApplyPendingAsync();
        };
        tray.BalloonTipClicked+=(_,_)=>open();
        timer.Tick+=async (_,_)=>await BackgroundCheck();
        Schedule();
    }
    public static void Stop(){stopped=true;apply=null;countdown.Dispose();timer.Dispose();}
    static async Task BackgroundCheck()
    {
        timer.Stop();
        if(apply!=null){timer.Interval=86400000;timer.Start();return;}
        if(checking || !options.AutoCheck){Schedule();return;}
        checking=true;
        var preview=options.IncludePreview;
        try{
            options.LastCheckedUtc=DateTime.UtcNow;Save(options);
            if(!AppPaths.CanUpdate){
                using var result=JsonDocument.Parse(await Http.GetStringAsync($"https://api.github.com/repos/{Repository}/releases?per_page=20"));
                foreach(var r in result.RootElement.EnumerateArray()){
                    if(r.GetProperty("draft").GetBoolean()||(!preview&&r.GetProperty("prerelease").GetBoolean()))continue;
                    var tag=r.GetProperty("tag_name").GetString()??"";
                    if(Version.TryParse(tag.TrimStart('v','V').Split('-')[0],out var v)&&v>Version.Parse(InstalledVersion)){
                        tray.ShowBalloonTip(8000,"WinAutoScaler "+tag,"ZIP disponible en General.",ToolTipIcon.Info);break;
                    }
                }
                return;
            }
            var manager=new UpdateManager(new GithubSource($"https://github.com/{Repository}",null,preview),new UpdateOptions{ExplicitChannel="win-preview"});
            var update=await manager.CheckForUpdatesAsync();
            if(update==null||!options.AutoCheck||preview!=options.IncludePreview)return;
            var version=update.TargetFullRelease.Version.ToString();
            if(!options.Install){
                tray.ShowBalloonTip(8000,"WinAutoScaler "+version,"Actualización disponible en General.",ToolTipIcon.Info);return;
            }
            await UpdatePackage.PrepareAsync(manager,update);
            if(stopped||!options.AutoCheck||!options.Install||preview!=options.IncludePreview)return;
            apply=async ()=>{
                await UpdatePackage.VerifyAsync(update.TargetFullRelease);
                if(stopped || apply==null || !options.AutoCheck || !options.Install || preview!=options.IncludePreview)return;
                manager.ApplyUpdatesAndRestart(update);
            };
            ready.Visible=true;later.Visible=true;countdown.Start();
            ready.Text="Reiniciar para instalar "+version;
            tray.ShowBalloonTip(10000,"WinAutoScaler "+version,"Reinicio en 60 s si Configuración está cerrada. Puedes aplazarlo en la bandeja.",ToolTipIcon.Info);
        }catch(Exception e){if(!stopped)tray.ShowBalloonTip(8000,"WinAutoScaler","Actualización interrumpida. Reintenta en General. "+e.GetType().Name,ToolTipIcon.Warning);}
        finally{checking=false;if(!stopped)Schedule();}
    }
}
