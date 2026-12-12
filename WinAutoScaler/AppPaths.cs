internal static class AppPaths
{
    public static bool Installed => File.Exists(Path.Combine(AppContext.BaseDirectory, "sq.version"));
    public static string Data => Installed
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoEscalaNative")
        : Path.Combine(AppContext.BaseDirectory, "Data");
}
