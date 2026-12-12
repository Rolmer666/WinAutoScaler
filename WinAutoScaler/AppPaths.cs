internal static class AppPaths
{
    // Both Velopack distributions contain current/sq.version. Only the ZIP has
    // a .portable marker alongside the launcher, outside the replaceable folder.
    public static string PackageRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
    public static bool Packaged => File.Exists(Path.Combine(AppContext.BaseDirectory,"sq.version"));
    public static bool PortableBundle => Packaged && File.Exists(Path.Combine(PackageRoot,".portable"));
    public static bool Installed => Packaged && !PortableBundle;
    public static bool CanUpdate => Packaged && File.Exists(Path.Combine(PackageRoot,"Update.exe"));
    public static string LegacyData => Path.Combine(PortableBundle?PackageRoot:AppContext.BaseDirectory,"Data");
    internal static string ProfilePath(string local, bool installed)
    {
        if(!Path.IsPathFullyQualified(local))
            throw new IOException("Windows did not provide a local application data folder.");
        return installed ? Path.Combine(local,"AutoEscalaNative")
                         : Path.Combine(local,"WinAutoScaler","Portable");
    }

#if SMOKE_TEST
    // The smoke harness creates and modifies preferences. Never use the real profile.
    public static string Data {get;} = Directory.CreateTempSubdirectory("WinAutoScalerSmoke-").FullName;
#else
    public static string Data => ProfilePath(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Installed);
#endif

    // Only the UI, after acquiring the single-instance mutex, imports legacy settings.
    // Commit the entire directory at once so a failed copy can be retried on next launch.
    internal static void MigratePortable(string legacy,string destination)
    {
        if(Directory.Exists(destination) || !Directory.Exists(legacy))return;
        string[] names={"perfiles.json","perfiles.json.bak","perfiles.json.before-import",
            "previous-scales.json","ui-preferences-als55.json","options6.json",
            "update-preferences.json","pro.log","diagnostico40.txt"};
        var files=names.Where(name=>File.Exists(Path.Combine(legacy,name))).ToArray();
        if(files.Length==0)return;
        var staging=destination+".migrating-"+Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try {
            foreach(var name in files)
                File.Copy(Path.Combine(legacy,name),Path.Combine(staging,name));
            Directory.Move(staging,destination);
        }
        finally {
            if(Directory.Exists(staging))Directory.Delete(staging,true);
        }
    }
}
